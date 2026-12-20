import { useCallback, useEffect, useMemo, useState } from "react";
import { HubConnectionBuilder, LogLevel, type HubConnection } from "@microsoft/signalr";
import { obterPainelPublico } from "./api/cliente";
import type { PainelPublicoApi } from "./modelos";
import { obterMensagemSituacaoEtapa, obterSituacaoEtapaExibicao, obterTextoSituacaoEtapa } from "./utilitarios/etapa";

export async function recuperarPainelPublicoAposReconexao(
  conexao: Pick<HubConnection, "invoke">,
  rodadaId: string,
  carregar: () => Promise<void>
): Promise<void> {
  await conexao.invoke("InscreverRodada", rodadaId);
  await carregar();
}

const nomesEtapas: Record<string, string> = {
  UMA_LINHA: "Uma linha",
  DUAS_LINHAS: "Duas linhas",
  CARTELA_CHEIA: "Bingo principal",
  QUADRA: "Quadra",
  BINGO_CONSOLACAO: "Bingo Consolação"
};

export function PainelPublico({ rodadaId }: { rodadaId: string }) {
  const [painel, setPainel] = useState<PainelPublicoApi | null>(null);
  const [erro, setErro] = useState<string | null>(null);
  const [atualizadoEm, setAtualizadoEm] = useState<Date | null>(null);

  const carregar = useCallback(async () => {
    try {
      const resultado = await obterPainelPublico(rodadaId);
      setPainel(resultado);
      setAtualizadoEm(new Date());
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível atualizar o painel.");
    }
  }, [rodadaId]);

  useEffect(() => {
    void carregar();
    const intervalo = window.setInterval(() => void carregar(), 15000);
    return () => window.clearInterval(intervalo);
  }, [carregar]);


  useEffect(() => {
    const base = (import.meta.env.VITE_API_URL ?? "").replace(/\/$/, "");
    const conexao = new HubConnectionBuilder()
      .withUrl(`${base}/hubs/painel-publico`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    const aoAtualizar = (evento: { rodadaId?: string }) => {
      if (evento.rodadaId === rodadaId) void carregar();
    };

    conexao.on("PainelAtualizado", aoAtualizar);
    conexao.onreconnected(async () => {
      try {
        await recuperarPainelPublicoAposReconexao(conexao, rodadaId, carregar);
      } catch {
        // O polling HTTP continua como contingência se a inscrição falhar.
      }
    });

    void conexao.start()
      .then(() => conexao.invoke("InscreverRodada", rodadaId))
      .then(() => carregar())
      .catch(() => {
        // O polling HTTP permanece ativo se o SignalR estiver indisponível.
      });

    return () => {
      conexao.off("PainelAtualizado", aoAtualizar);
      void conexao.stop();
    };
  }, [rodadaId, carregar]);

  const sorteadas = useMemo(
    () => new Set(painel?.bolas.map((bola) => bola.numero) ?? []),
    [painel]
  );
  const ultima = painel?.bolas.at(-1);

  if (!painel && erro) {
    return (
      <main className="painel-publico pagina-central">
        <section className="cartao">
          <div className="marca">NEA <span>LOTO BINGO</span></div>
          <h1>Painel público indisponível</h1>
          <p>{erro}</p>
          <button className="botao principal" onClick={() => void carregar()}>Tentar novamente</button>
        </section>
      </main>
    );
  }

  return (
    <main className="painel-publico">
      <header className="publico-cabecalho">
        <div>
          <div className="marca">NEA <span>LOTO BINGO</span></div>
          <p>{painel?.nomeSala ?? "Painel de sorteio"} · LOTO 90</p>
        </div>
        <div className="publico-estado">
          <span className="ponto online" />
          <strong>{painel?.estadoRodada ?? "CONECTANDO"}</strong>
          <small>{atualizadoEm ? `Atualizado às ${atualizadoEm.toLocaleTimeString("pt-BR")}` : "Aguardando dados…"}</small>
        </div>
      </header>

      {erro && <div className="mensagem aviso">{erro} · tentando novamente automaticamente.</div>}

      <section className="publico-destaque">
        <div className="publico-ultima">
          <span>ÚLTIMA BOLA</span>
          <strong>{ultima?.numero ?? "—"}</strong>
          <small>{ultima ? `Bola ${ultima.sequencia} de 90` : "Aguardando início do sorteio"}</small>
        </div>
        <div className="publico-contagem">
          <span>BOLAS SORTEADAS</span>
          <strong>{painel?.bolas.length ?? 0}<small> / 90</small></strong>
          <div className="barra-progresso">
            <span style={{ width: `${((painel?.bolas.length ?? 0) / 90) * 100}%` }} />
          </div>
        </div>
      </section>

      <div className="publico-conteudo">
        <section className="publico-grade cartao">
          <div className="titulo-secao">
            <div>
              <span className="rotulo">HISTÓRICO DO SORTEIO</span>
              <h2>Bolas de 1 a 90</h2>
            </div>
          </div>
          <div className="grade-90">
            {Array.from({ length: 90 }, (_, indice) => indice + 1).map((numero) => (
              <span key={numero} className={sorteadas.has(numero) ? "numero-sorteado" : ""}>{numero}</span>
            ))}
          </div>
          <div className="historico-bolas">
            {(painel?.bolas ?? []).slice().reverse().map((bola) => (
              <span className="bola-historico" key={bola.sequencia}>{bola.numero}</span>
            ))}
          </div>
        </section>

        <section className="publico-etapas cartao">
          <div className="titulo-secao">
            <div>
              <span className="rotulo">PREMIAÇÃO TRADICIONAL</span>
              <h2>Ganhadores</h2>
            </div>
          </div>
          {painel && (
            <article className="etapa-publica acumulado-publico">
              <div className="etapa-cabecalho">
                <div>
                  <span className="rotulo">PREMIAÇÃO PADRÃO</span>
                  <h3>Acumulado / Top Bola</h3>
                </div>
                <span className={
                  !painel.acumulado ? "estado aberta" :
                  painel.acumulado.resultadoCodigo === "ELEGIVEL" ? "estado encerrada" :
                  "estado sem-ganhador"
                }>
                  {!painel.acumulado ? "Aguardando" :
                   painel.acumulado.resultadoCodigo === "ELEGIVEL" ? "Elegível" :
                   painel.acumulado.resultadoCodigo === "PRESERVADO" ? "Preservado" : "Sem Bingo"}
                </span>
              </div>
              {painel.acumulado ? (
                <>
                  {painel.acumulado.resultadoCodigo === "ELEGIVEL" ? (
                    <p>Bingo principal na bola {painel.acumulado.sequenciaBola}. Ganhadores elegíveis ao Acumulado/Top Bola.</p>
                  ) : painel.acumulado.resultadoCodigo === "PRESERVADO" ? (
                    <p>Bingo principal após a bola {painel.acumulado.limiteBolas}. O acumulado permanece preservado para a próxima rodada.</p>
                  ) : (
                    <p>As 90 bolas foram esgotadas sem Bingo principal. O acumulado permanece preservado.</p>
                  )}
                  <small>
                    Limite fixo: {painel.acumulado.limiteBolas} bolas ·
                    Cartelas vencedoras: {painel.acumulado.cartelasVencedoras} ·
                    Jogadores distintos: {painel.acumulado.jogadoresDistintos}
                  </small>
                </>
              ) : (
                <>
                  <p>Premiação padrão da rodada. O servidor verificará a elegibilidade após o Bingo principal.</p>
                  <small>Limite fixo: 40 bolas, inclusive.</small>
                </>
              )}
            </article>
          )}
          {(painel?.etapas ?? []).map((etapa) => {
            const situacao = obterSituacaoEtapaExibicao(
              etapa.estado, etapa.ganhadores.length, painel?.estadoRodada
            );
            return (
              <article className="etapa-publica" key={etapa.codigo}>
                <div className="etapa-cabecalho">
                  <div>
                    <span className="rotulo">ETAPA {etapa.ordem}</span>
                    <h3>{nomesEtapas[etapa.codigo] ?? etapa.codigo}</h3>
                  </div>
                  <span className={
                    situacao === "CONCLUIDA" ? "estado encerrada" :
                    situacao === "SEM_GANHADOR" || situacao === "CANCELADA" ? "estado sem-ganhador" :
                    "estado aberta"
                  }>
                    {obterTextoSituacaoEtapa(situacao)}
                  </span>
                </div>
                {etapa.ganhadores.length > 0 ? (
                  <ul className="ganhadores">
                    {etapa.ganhadores.map((ganhador, indice) => (
                      <li key={`${ganhador.nomeExibicao}-${ganhador.sequenciaBola}-${indice}`}>
                        <span>{ganhador.nomeExibicao}</span>
                        <small>Validação na bola {ganhador.sequenciaBola}</small>
                      </li>
                    ))}
                  </ul>
                ) : <p className="texto-suave">{obterMensagemSituacaoEtapa(situacao)}</p>}
              </article>
            );
          })}
        </section>
      </div>
      <footer>NEA Loto Bingo Online · Painel público somente leitura</footer>
    </main>
  );
}
