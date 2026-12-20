using System.Text.Json;
using NeaLotoBingo.Dominio.Apuracao;
using NeaLotoBingo.Dominio.Cartelas;
using Npgsql;
using NpgsqlTypes;

namespace NeaLotoBingo.Persistencia.PostgreSQL;

/// <summary>
/// Apura modalidades habilitadas na configuração congelada da rodada.
/// O Bingo Consolação é processado exclusivamente na bola imediatamente
/// posterior ao corte do Bingo principal.
/// </summary>
internal static class ApuradorTradicionalPostgreSQL
{
    public static async Task ApurarAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        Guid bolaId,
        int sequenciaBola,
        int numeroBola,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        var configuracao = await GarantirEtapasAsync(
            conexao, transacao, rodadaId, ocorridoEmUtc, cancelamento);
        var etapasAbertas = await ObterEtapasAbertasAsync(
            conexao, transacao, rodadaId, cancelamento);
        var sequenciaReferenciaConsolacao = await ObterConsolacaoAguardandoAsync(
            conexao, transacao, rodadaId, cancelamento);

        if (etapasAbertas.Count == 0 && sequenciaReferenciaConsolacao is null)
            return;

        var cartelas = await ObterCartelasAtivasAsync(
            conexao, transacao, rodadaId, cancelamento);
        if (cartelas.Count == 0)
        {
            if (sequenciaBola == 90)
                await RegistrarAcumuladoSemBingoAsync(
                    conexao, transacao, rodadaId, bolaId, sequenciaBola,
                    configuracao.LimiteAcumuladoEmBolas, ocorridoEmUtc, cancelamento);
            return;
        }

        var numerosSorteados = await ObterNumerosSorteadosAsync(
            conexao, transacao, rodadaId, cancelamento);
        var candidatos = ApuradorTradicional.Apurar(cartelas, numerosSorteados, configuracao);

        foreach (var etapaCodigo in etapasAbertas)
        {
            var etapa = ConverterEtapa(etapaCodigo);
            var vencedores = candidatos.Where(x => x.Etapa == etapa).ToArray();
            if (vencedores.Length == 0)
                continue;

            foreach (var ganhador in vencedores)
            {
                await using var comandoGanhador = new NpgsqlCommand(
                    """
                    INSERT INTO ganhadores
                        (id, rodada_id, etapa_codigo, cartela_id, usuario_sub,
                         bola_id, sequencia_bola, validado_em_utc)
                    VALUES
                        (@id, @rodada_id, @etapa, @cartela_id, @usuario_sub,
                         @bola_id, @sequencia_bola, @validado_em_utc)
                    ON CONFLICT (rodada_id, etapa_codigo, cartela_id) DO NOTHING
                    """, conexao, transacao);
                comandoGanhador.Parameters.AddWithValue("id", Guid.NewGuid());
                comandoGanhador.Parameters.AddWithValue("rodada_id", rodadaId);
                comandoGanhador.Parameters.AddWithValue("etapa", etapaCodigo);
                comandoGanhador.Parameters.AddWithValue("cartela_id", ganhador.CartelaId);
                comandoGanhador.Parameters.AddWithValue("usuario_sub", ganhador.UsuarioSub);
                comandoGanhador.Parameters.AddWithValue("bola_id", bolaId);
                comandoGanhador.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
                comandoGanhador.Parameters.AddWithValue("validado_em_utc", ocorridoEmUtc);
                await comandoGanhador.ExecuteNonQueryAsync(cancelamento);
            }

            await using (var comandoEtapa = new NpgsqlCommand(
                """
                UPDATE etapas_premiacao_rodada
                   SET estado = 'ENCERRADA',
                       bola_id = @bola_id,
                       sequencia_bola = @sequencia_bola,
                       encerrada_em_utc = @encerrada_em_utc
                 WHERE rodada_id = @rodada_id
                   AND etapa_codigo = @etapa
                   AND estado = 'ABERTA'
                """, conexao, transacao))
            {
                comandoEtapa.Parameters.AddWithValue("bola_id", bolaId);
                comandoEtapa.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
                comandoEtapa.Parameters.AddWithValue("encerrada_em_utc", ocorridoEmUtc);
                comandoEtapa.Parameters.AddWithValue("rodada_id", rodadaId);
                comandoEtapa.Parameters.AddWithValue("etapa", etapaCodigo);
                await comandoEtapa.ExecuteNonQueryAsync(cancelamento);
            }

            await RegistrarEventoEtapaAsync(
                conexao, transacao, rodadaId, etapaCodigo, vencedores,
                bolaId, sequenciaBola, numeroBola, ocorridoEmUtc, cancelamento);

            if (etapa == EtapaPremiacaoTradicional.CartelaCheia)
            {
                await RegistrarResultadoAcumuladoAsync(
                    conexao, transacao, rodadaId, bolaId, sequenciaBola,
                    configuracao.LimiteAcumuladoEmBolas, vencedores,
                    ocorridoEmUtc, cancelamento);
            }

            if (etapa == EtapaPremiacaoTradicional.CartelaCheia
                && configuracao.BingoConsolacaoHabilitado)
            {
                await CriarEtapaConsolacaoAsync(
                    conexao, transacao, rodadaId, bolaId, sequenciaBola,
                    numeroBola, ocorridoEmUtc, cancelamento);
            }
        }

        if (sequenciaBola == 90)
        {
            await RegistrarAcumuladoSemBingoAsync(
                conexao, transacao, rodadaId, bolaId, sequenciaBola,
                configuracao.LimiteAcumuladoEmBolas, ocorridoEmUtc, cancelamento);
        }

        if (sequenciaReferenciaConsolacao.HasValue
            && sequenciaBola > sequenciaReferenciaConsolacao.Value)
        {
            if (sequenciaBola != sequenciaReferenciaConsolacao.Value + 1)
                throw new InvalidOperationException(
                    "A apuração da Consolação perdeu a bola imediatamente posterior ao Bingo principal.");

            await ApurarConsolacaoAsync(
                conexao, transacao, rodadaId, bolaId, sequenciaBola,
                numeroBola, ocorridoEmUtc, candidatos, cancelamento);
        }
    }

    private static async Task<ConfiguracaoPremiacaoRodada> GarantirEtapasAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        await using (var comando = new NpgsqlCommand(
            """
            INSERT INTO configuracoes_premiacao_rodada
                (rodada_id, versao, quadra_habilitada, dupla_linha_habilitada,
                 bingo_consolacao_habilitado, limite_acumulado_bolas,
                 configurada_por, configurada_em_utc)
            VALUES
                (@rodada_id, 1, FALSE, FALSE, FALSE, 40,
                 'sistema:configuracao-padrao', @agora)
            ON CONFLICT (rodada_id) DO NOTHING
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("agora", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancelamento);
        }

        bool quadra;
        bool duplaLinha;
        bool consolacao;
        int limiteAcumulado;
        await using (var comando = new NpgsqlCommand(
            """
            SELECT quadra_habilitada, dupla_linha_habilitada,
                   bingo_consolacao_habilitado, limite_acumulado_bolas
              FROM configuracoes_premiacao_rodada
             WHERE rodada_id = @rodada_id
             FOR UPDATE
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
            if (!await leitor.ReadAsync(cancelamento))
                throw new InvalidOperationException("A configuração de premiação da rodada não foi criada.");
            quadra = leitor.GetBoolean(0);
            duplaLinha = leitor.GetBoolean(1);
            consolacao = leitor.GetBoolean(2);
            limiteAcumulado = leitor.GetInt16(3);
        }

        if (limiteAcumulado != 40)
            throw new InvalidOperationException("O limite persistido do Acumulado diverge da regra fixa de 40 bolas.");

        var configuracao = new ConfiguracaoPremiacaoRodada(
            quadraHabilitada: quadra,
            duplaLinhaHabilitada: duplaLinha,
            bingoConsolacaoHabilitado: consolacao);

        await using (var comando = new NpgsqlCommand(
            """
            INSERT INTO etapas_premiacao_rodada (rodada_id, etapa_codigo, ordem)
            SELECT @rodada_id, etapa_codigo,
                   ordem_base::SMALLINT
              FROM (
                    SELECT 'UMA_LINHA'::VARCHAR(24) AS etapa_codigo, 1 AS ordem_base
                    UNION ALL
                    SELECT 'DUAS_LINHAS', 2 WHERE @dupla_linha
                    UNION ALL
                    SELECT 'CARTELA_CHEIA', 3
                    UNION ALL
                    SELECT 'QUADRA', 4 WHERE @quadra
                   ) etapas
            ON CONFLICT (rodada_id, etapa_codigo) DO NOTHING
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("quadra", quadra);
            comando.Parameters.AddWithValue("dupla_linha", duplaLinha);
            await comando.ExecuteNonQueryAsync(cancelamento);
        }

        await using (var comando = new NpgsqlCommand(
            """
            UPDATE configuracoes_premiacao_rodada
               SET congelada_em_utc = COALESCE(congelada_em_utc, @agora)
             WHERE rodada_id = @rodada_id
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("agora", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancelamento);
        }

        return configuracao;
    }

    private static async Task<List<string>> ObterEtapasAbertasAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        CancellationToken cancelamento)
    {
        var etapas = new List<string>();
        await using var comando = new NpgsqlCommand(
            """
            SELECT etapa_codigo
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada_id
               AND estado = 'ABERTA'
             ORDER BY ordem
             FOR UPDATE
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
            etapas.Add(leitor.GetString(0));
        return etapas;
    }

    private static async Task<int?> ObterConsolacaoAguardandoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        CancellationToken cancelamento)
    {
        await using var comando = new NpgsqlCommand(
            """
            SELECT sequencia_bola
              FROM etapas_premiacao_rodada
             WHERE rodada_id = @rodada_id
               AND etapa_codigo = 'BINGO_CONSOLACAO'
               AND estado = 'AGUARDANDO'
             FOR UPDATE
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        var resultado = await comando.ExecuteScalarAsync(cancelamento);
        return resultado is short sequencia ? sequencia : null;
    }

    private static async Task CriarEtapaConsolacaoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        Guid bolaId,
        int sequenciaBola,
        int numeroBola,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        var estado = sequenciaBola >= 90 ? "SEM_GANHADOR" : "AGUARDANDO";
        await using var comando = new NpgsqlCommand(
            """
            INSERT INTO etapas_premiacao_rodada
                (rodada_id, etapa_codigo, ordem, estado, bola_id,
                 sequencia_bola, encerrada_em_utc)
            VALUES
                (@rodada_id, 'BINGO_CONSOLACAO', 5, @estado, @bola_id,
                 @sequencia_bola, @encerrada_em_utc)
            ON CONFLICT (rodada_id, etapa_codigo) DO NOTHING
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        comando.Parameters.AddWithValue("estado", estado);
        comando.Parameters.AddWithValue("bola_id", bolaId);
        comando.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
        comando.Parameters.Add("encerrada_em_utc", NpgsqlDbType.TimestampTz).Value =
            estado == "SEM_GANHADOR" ? ocorridoEmUtc : DBNull.Value;
        await comando.ExecuteNonQueryAsync(cancelamento);

        if (estado == "SEM_GANHADOR")
        {
            await RegistrarEventoEtapaAsync(
                conexao, transacao, rodadaId, "BINGO_CONSOLACAO",
                Array.Empty<GanhadorEtapa>(), bolaId, sequenciaBola,
                numeroBola, ocorridoEmUtc, cancelamento);
        }
    }

    private static async Task ApurarConsolacaoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        Guid bolaId,
        int sequenciaBola,
        int numeroBola,
        DateTimeOffset ocorridoEmUtc,
        IReadOnlyList<GanhadorEtapa> candidatos,
        CancellationToken cancelamento)
    {
        var cartelasBingoPrincipal = new HashSet<Guid>();
        await using (var comando = new NpgsqlCommand(
            """
            SELECT cartela_id
              FROM ganhadores
             WHERE rodada_id = @rodada_id
               AND etapa_codigo = 'CARTELA_CHEIA'
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
            while (await leitor.ReadAsync(cancelamento))
                cartelasBingoPrincipal.Add(leitor.GetGuid(0));
        }

        var vencedores = candidatos
            .Where(x => x.Etapa == EtapaPremiacaoTradicional.CartelaCheia)
            .Where(x => !cartelasBingoPrincipal.Contains(x.CartelaId))
            .Select(x => new GanhadorEtapa(
                x.CartelaId, x.RodadaId, x.UsuarioSub,
                EtapaPremiacaoTradicional.BingoConsolacao))
            .ToArray();

        foreach (var ganhador in vencedores)
        {
            await using var comando = new NpgsqlCommand(
                """
                INSERT INTO ganhadores
                    (id, rodada_id, etapa_codigo, cartela_id, usuario_sub,
                     bola_id, sequencia_bola, validado_em_utc)
                VALUES
                    (@id, @rodada_id, 'BINGO_CONSOLACAO', @cartela_id, @usuario_sub,
                     @bola_id, @sequencia_bola, @validado_em_utc)
                ON CONFLICT (rodada_id, etapa_codigo, cartela_id) DO NOTHING
                """, conexao, transacao);
            comando.Parameters.AddWithValue("id", Guid.NewGuid());
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("cartela_id", ganhador.CartelaId);
            comando.Parameters.AddWithValue("usuario_sub", ganhador.UsuarioSub);
            comando.Parameters.AddWithValue("bola_id", bolaId);
            comando.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
            comando.Parameters.AddWithValue("validado_em_utc", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancelamento);
        }

        var estadoFinal = vencedores.Length > 0 ? "ENCERRADA" : "SEM_GANHADOR";
        await using (var comando = new NpgsqlCommand(
            """
            UPDATE etapas_premiacao_rodada
               SET estado = @estado,
                   bola_id = @bola_id,
                   sequencia_bola = @sequencia_bola,
                   encerrada_em_utc = @encerrada_em_utc
             WHERE rodada_id = @rodada_id
               AND etapa_codigo = 'BINGO_CONSOLACAO'
               AND estado = 'AGUARDANDO'
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("estado", estadoFinal);
            comando.Parameters.AddWithValue("bola_id", bolaId);
            comando.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
            comando.Parameters.AddWithValue("encerrada_em_utc", ocorridoEmUtc);
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            if (await comando.ExecuteNonQueryAsync(cancelamento) != 1)
                throw new InvalidOperationException("A etapa Bingo Consolação perdeu sua reserva de apuração.");
        }

        await RegistrarEventoEtapaAsync(
            conexao, transacao, rodadaId, "BINGO_CONSOLACAO", vencedores,
            bolaId, sequenciaBola, numeroBola, ocorridoEmUtc, cancelamento);
    }

    private static async Task RegistrarResultadoAcumuladoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        Guid bolaId,
        int sequenciaBola,
        int limiteBolas,
        IReadOnlyList<GanhadorEtapa> vencedores,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        var codigo = sequenciaBola <= limiteBolas ? "ELEGIVEL" : "PRESERVADO";
        var quantidadeCartelas = vencedores.Count;
        var quantidadeJogadores = vencedores.Select(x => x.UsuarioSub).Distinct(StringComparer.Ordinal).Count();

        await using var comando = new NpgsqlCommand(
            """
            INSERT INTO resultados_acumulado_rodada
                (rodada_id, resultado_codigo, bola_id, sequencia_bola,
                 limite_bolas, cartelas_vencedoras, jogadores_distintos, registrado_em_utc)
            VALUES
                (@rodada_id, @codigo, @bola_id, @sequencia_bola,
                 @limite, @cartelas, @jogadores, @registrado)
            ON CONFLICT (rodada_id) DO NOTHING
            RETURNING rodada_id
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        comando.Parameters.AddWithValue("codigo", codigo);
        comando.Parameters.AddWithValue("bola_id", bolaId);
        comando.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
        comando.Parameters.AddWithValue("limite", checked((short)limiteBolas));
        comando.Parameters.AddWithValue("cartelas", quantidadeCartelas);
        comando.Parameters.AddWithValue("jogadores", quantidadeJogadores);
        comando.Parameters.AddWithValue("registrado", ocorridoEmUtc);
        if (await comando.ExecuteScalarAsync(cancelamento) is not Guid)
            return;

        await RegistrarEventoAcumuladoAsync(
            conexao, transacao, rodadaId, codigo, bolaId, sequenciaBola,
            limiteBolas, quantidadeCartelas, quantidadeJogadores,
            ocorridoEmUtc, cancelamento);
    }

    private static async Task RegistrarAcumuladoSemBingoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        Guid bolaId,
        int sequenciaBola,
        int limiteBolas,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        await using var comando = new NpgsqlCommand(
            """
            INSERT INTO resultados_acumulado_rodada
                (rodada_id, resultado_codigo, bola_id, sequencia_bola,
                 limite_bolas, cartelas_vencedoras, jogadores_distintos, registrado_em_utc)
            VALUES
                (@rodada_id, 'SEM_BINGO', @bola_id, @sequencia_bola,
                 @limite, 0, 0, @registrado)
            ON CONFLICT (rodada_id) DO NOTHING
            RETURNING rodada_id
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        comando.Parameters.AddWithValue("bola_id", bolaId);
        comando.Parameters.AddWithValue("sequencia_bola", checked((short)sequenciaBola));
        comando.Parameters.AddWithValue("limite", checked((short)limiteBolas));
        comando.Parameters.AddWithValue("registrado", ocorridoEmUtc);
        if (await comando.ExecuteScalarAsync(cancelamento) is not Guid)
            return;

        await RegistrarEventoAcumuladoAsync(
            conexao, transacao, rodadaId, "SEM_BINGO", bolaId,
            sequenciaBola, limiteBolas, 0, 0, ocorridoEmUtc, cancelamento);
    }

    private static async Task RegistrarEventoAcumuladoAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        string resultadoCodigo,
        Guid bolaId,
        int sequenciaBola,
        int limiteBolas,
        int quantidadeCartelas,
        int quantidadeJogadores,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        var eventoId = Guid.NewGuid();
        int sequenciaEvento;
        await using (var comando = new NpgsqlCommand(
            "SELECT COALESCE(MAX(sequencia), 0) + 1 FROM eventos_rodada WHERE rodada_id = @rodada_id",
            conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            sequenciaEvento = Convert.ToInt32(await comando.ExecuteScalarAsync(cancelamento));
        }

        var motivo = resultadoCodigo switch
        {
            "ELEGIVEL" => $"Acumulado/Top Bola elegível: Bingo principal na bola {sequenciaBola}.",
            "PRESERVADO" => $"Acumulado preservado: Bingo principal após o limite de {limiteBolas} bolas.",
            _ => "Acumulado preservado: rodada encerrada sem Bingo principal."
        };

        await using (var comando = new NpgsqlCommand(
            """
            INSERT INTO eventos_rodada
                (id, rodada_id, sequencia, tipo_evento, estado_anterior,
                 estado_novo, motivo, ator_referencia, ocorrido_em_utc)
            VALUES
                (@id, @rodada_id, @sequencia, 'ACUMULADO_RESULTADO_APURADO',
                 'SORTEANDO', 'SORTEANDO', @motivo, 'sistema:apuracao', @ocorrido)
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", eventoId);
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("sequencia", sequenciaEvento);
            comando.Parameters.AddWithValue("motivo", motivo);
            comando.Parameters.AddWithValue("ocorrido", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancelamento);
        }

        var conteudo = JsonSerializer.Serialize(new
        {
            evento_id = eventoId,
            rodada_id = rodadaId,
            sequencia = sequenciaEvento,
            tipo_evento = "ACUMULADO_RESULTADO_APURADO",
            resultado_codigo = resultadoCodigo,
            bola_id = bolaId,
            sequencia_bola = sequenciaBola,
            limite_bolas = limiteBolas,
            cartelas_vencedoras = quantidadeCartelas,
            jogadores_distintos = quantidadeJogadores
        });

        await using var comandoOutbox = new NpgsqlCommand(
            """
            INSERT INTO outbox_mensagens
                (id, agregado_id, tipo_evento, conteudo_json, criada_em_utc)
            VALUES
                (@id, @rodada_id, 'ACUMULADO_RESULTADO_APURADO', @conteudo, @criada)
            """, conexao, transacao);
        comandoOutbox.Parameters.AddWithValue("id", Guid.NewGuid());
        comandoOutbox.Parameters.AddWithValue("rodada_id", rodadaId);
        comandoOutbox.Parameters.AddWithValue("conteudo", NpgsqlDbType.Jsonb, conteudo);
        comandoOutbox.Parameters.AddWithValue("criada", ocorridoEmUtc.AddTicks(60));
        await comandoOutbox.ExecuteNonQueryAsync(cancelamento);
    }

    private static async Task<List<CartelaDistribuida>> ObterCartelasAtivasAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        CancellationToken cancelamento)
    {
        var cartelas = new List<CartelaDistribuida>();
        await using var comando = new NpgsqlCommand(
            """
            SELECT c.id, c.usuario_sub, c.ordem, c.criada_em_utc,
                   n.posicao, n.linha, n.coluna, n.numero
              FROM cartelas c
              JOIN cartela_numeros n ON n.cartela_id = c.id
              JOIN participantes_rodada p
                ON p.rodada_id = c.rodada_id
               AND p.usuario_sub = c.usuario_sub
               AND p.revogado_em_utc IS NULL
             WHERE c.rodada_id = @rodada_id
               AND c.estado = 'ATIVA'
             ORDER BY c.id, n.posicao
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);

        Guid? idAtual = null;
        string usuarioSubAtual = "";
        short ordemAtual = 0;
        DateTimeOffset criadaAtual = default;
        var posicoes = new List<PosicaoCartela90>(Cartela90.QuantidadeNumeros);

        void FinalizarAtual()
        {
            if (idAtual is null) return;
            if (posicoes.Count != Cartela90.QuantidadeNumeros)
                throw new InvalidOperationException("Cartela incompleta encontrada durante a apuração.");
            cartelas.Add(CartelaDistribuida.Criar(
                idAtual.Value, rodadaId, usuarioSubAtual, ordemAtual,
                new Cartela90(posicoes), criadaAtual));
        }

        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
        {
            var id = leitor.GetGuid(0);
            if (idAtual != id)
            {
                FinalizarAtual();
                posicoes.Clear();
                idAtual = id;
                usuarioSubAtual = leitor.GetString(1);
                ordemAtual = leitor.GetInt16(2);
                criadaAtual = leitor.GetFieldValue<DateTimeOffset>(3);
            }

            var posicao = leitor.GetInt16(4);
            if (posicao != posicoes.Count)
                throw new InvalidOperationException("Sequência de posições da cartela inconsistente durante a apuração.");
            posicoes.Add(new PosicaoCartela90(
                leitor.GetInt16(5), leitor.GetInt16(6), leitor.GetInt16(7)));
        }

        FinalizarAtual();
        return cartelas;
    }

    private static async Task<List<int>> ObterNumerosSorteadosAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        CancellationToken cancelamento)
    {
        var numeros = new List<int>();
        await using var comando = new NpgsqlCommand(
            """
            SELECT numero
              FROM bolas_sorteadas
             WHERE rodada_id = @rodada_id
             ORDER BY sequencia
            """, conexao, transacao);
        comando.Parameters.AddWithValue("rodada_id", rodadaId);
        await using var leitor = await comando.ExecuteReaderAsync(cancelamento);
        while (await leitor.ReadAsync(cancelamento))
            numeros.Add(leitor.GetInt16(0));
        return numeros;
    }

    private static async Task RegistrarEventoEtapaAsync(
        NpgsqlConnection conexao,
        NpgsqlTransaction transacao,
        Guid rodadaId,
        string etapaCodigo,
        IReadOnlyList<GanhadorEtapa> vencedores,
        Guid bolaId,
        int sequenciaBola,
        int numeroBola,
        DateTimeOffset ocorridoEmUtc,
        CancellationToken cancelamento)
    {
        var eventoId = Guid.NewGuid();
        int sequenciaEvento;
        await using (var comando = new NpgsqlCommand(
            "SELECT COALESCE(MAX(sequencia), 0) + 1 FROM eventos_rodada WHERE rodada_id = @rodada_id",
            conexao, transacao))
        {
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            sequenciaEvento = Convert.ToInt32(await comando.ExecuteScalarAsync(cancelamento));
        }

        var motivo = vencedores.Count == 0
            ? $"Etapa {etapaCodigo} encerrada sem ganhador."
            : $"Etapa {etapaCodigo} concluída com {vencedores.Count} cartela(s) vencedora(s).";
        await using (var comando = new NpgsqlCommand(
            """
            INSERT INTO eventos_rodada
                (id, rodada_id, sequencia, tipo_evento, estado_anterior,
                 estado_novo, motivo, ator_referencia, ocorrido_em_utc)
            VALUES
                (@id, @rodada_id, @sequencia, 'ETAPA_PREMIACAO_CONCLUIDA',
                 'SORTEANDO', 'SORTEANDO', @motivo, 'sistema:apuracao', @ocorrido)
            """, conexao, transacao))
        {
            comando.Parameters.AddWithValue("id", eventoId);
            comando.Parameters.AddWithValue("rodada_id", rodadaId);
            comando.Parameters.AddWithValue("sequencia", sequenciaEvento);
            comando.Parameters.AddWithValue("motivo", motivo);
            comando.Parameters.AddWithValue("ocorrido", ocorridoEmUtc);
            await comando.ExecuteNonQueryAsync(cancelamento);
        }

        var conteudo = JsonSerializer.Serialize(new
        {
            evento_id = eventoId,
            rodada_id = rodadaId,
            sequencia = sequenciaEvento,
            tipo_evento = "ETAPA_PREMIACAO_CONCLUIDA",
            etapa_codigo = etapaCodigo,
            bola_id = bolaId,
            sequencia_bola = sequenciaBola,
            numero_bola = numeroBola,
            ganhadores = vencedores.Select(x => new { cartela_id = x.CartelaId })
        });

        await using var comandoOutbox = new NpgsqlCommand(
            """
            INSERT INTO outbox_mensagens
                (id, agregado_id, tipo_evento, conteudo_json, criada_em_utc)
            VALUES
                (@id, @rodada_id, 'ETAPA_PREMIACAO_CONCLUIDA', @conteudo, @criada)
            """, conexao, transacao);
        comandoOutbox.Parameters.AddWithValue("id", Guid.NewGuid());
        comandoOutbox.Parameters.AddWithValue("rodada_id", rodadaId);
        comandoOutbox.Parameters.AddWithValue("conteudo", NpgsqlDbType.Jsonb, conteudo);
        comandoOutbox.Parameters.AddWithValue("criada",
            ocorridoEmUtc.AddTicks(10 * (int)ConverterEtapa(etapaCodigo)));
        await comandoOutbox.ExecuteNonQueryAsync(cancelamento);
    }

    private static EtapaPremiacaoTradicional ConverterEtapa(string codigo) =>
        codigo switch
        {
            "UMA_LINHA" => EtapaPremiacaoTradicional.UmaLinha,
            "QUADRA" => EtapaPremiacaoTradicional.Quadra,
            "DUAS_LINHAS" => EtapaPremiacaoTradicional.DuasLinhas,
            "CARTELA_CHEIA" => EtapaPremiacaoTradicional.CartelaCheia,
            "BINGO_CONSOLACAO" => EtapaPremiacaoTradicional.BingoConsolacao,
            _ => throw new InvalidOperationException($"Etapa de premiação desconhecida: {codigo}.")
        };
}
