import { type FormEvent, useEffect, useState } from "react";
import {
  alterarEstadoSala,
  associarParticipante,
  criarRodadaNaSala,
  criarSala,
  distribuirCartela,
  obterRodadasSala,
  obterSalas,
  sortearProximaBola,
  transicionarRodada,
  obterConfiguracaoPremiacaoRodada,
  configurarPremiacaoRodada,
  obterAgendamentoRodada,
  criarAgendamentoRodada,
  reagendarRodada,
  cancelarAgendamentoRodada,
  listarAgendamentos
} from "./api/cliente";
import type { AgendamentoRodadaApi, ConfiguracaoPremiacaoRodadaApi, PaginaAgendamentosRodadaApi, RodadaSalaApi, SalaApi } from "./modelos";
import { converterDataHoraLocalParaUtc } from "./utilitarios/dataHoraLocal";

interface PropriedadesPainelOperador {
  token: string;
  aoAbrirRodada: (rodadaId: string) => void;
}

const proximosEstados: Record<string, string[]> = {
  RASCUNHO: ["PRONTA"],
  PRONTA: ["ABERTA", "CANCELADA"],
  ABERTA: ["PAUSADA", "SORTEANDO", "CANCELADA"],
  PAUSADA: ["ABERTA", "CANCELADA"],
  SORTEANDO: ["PAUSADA", "FINALIZANDO", "CANCELADA"],
  FINALIZANDO: ["CONCLUIDA"],
  CONCLUIDA: [],
  CANCELADA: []
};

function paraDataHoraLocal(valorUtc: string): string {
  const data = new Date(valorUtc);
  const deslocamento = data.getTimezoneOffset() * 60_000;
  return new Date(data.getTime() - deslocamento).toISOString().slice(0, 16);
}

export function PainelOperador({ token, aoAbrirRodada }: PropriedadesPainelOperador) {
  const [salas, setSalas] = useState<SalaApi[]>([]);
  const [rodadas, setRodadas] = useState<Record<string, RodadaSalaApi[]>>({});
  const [nome, setNome] = useState("");
  const [descricao, setDescricao] = useState("");
  const [tipoAcesso, setTipoAcesso] = useState("PUBLICA");
  const [capacidade, setCapacidade] = useState("90");
  const [erro, setErro] = useState<string | null>(null);
  const [mensagem, setMensagem] = useState<string | null>(null);
  const [paginaAgendamentos, setPaginaAgendamentos] = useState<PaginaAgendamentosRodadaApi | null>(null);
  const [estadoAgendamentoFiltro, setEstadoAgendamentoFiltro] = useState("");
  const [deAgendamentoFiltro, setDeAgendamentoFiltro] = useState("");
  const [ateAgendamentoFiltro, setAteAgendamentoFiltro] = useState("");
  const [carregandoAgendamentos, setCarregandoAgendamentos] = useState(false);
  const tamanhoPaginaAgendamentos = 10;

  async function carregarAgendamentos(pagina = 1) {
    setCarregandoAgendamentos(true);
    try {
      const de = deAgendamentoFiltro
        ? converterDataHoraLocalParaUtc(deAgendamentoFiltro)
        : undefined;
      const ate = ateAgendamentoFiltro
        ? converterDataHoraLocalParaUtc(ateAgendamentoFiltro)
        : undefined;
      if (de && ate && new Date(de).getTime() > new Date(ate).getTime()) {
        throw new Error("A data inicial não pode ser posterior à data final.");
      }
      const resultado = await listarAgendamentos(token, {
        estado: estadoAgendamentoFiltro || undefined,
        de,
        ate,
        pagina,
        tamanho: tamanhoPaginaAgendamentos
      });
      setPaginaAgendamentos(resultado);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error
        ? falha.message
        : "Não foi possível consultar os agendamentos.");
    } finally {
      setCarregandoAgendamentos(false);
    }
  }

  async function carregarSalas() {
    try {
      setSalas(await obterSalas(token));
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível listar as salas.");
    }
  }

  useEffect(() => {
    void carregarSalas();
    void carregarAgendamentos(1);
  }, [token]);

  async function criar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    try {
      const sala = await criarSala(token, {
        nome,
        descricao: descricao || null,
        tipoAcesso,
        capacidadeJogadores: Number(capacidade)
      });
      setSalas((atuais) => [...atuais, sala].sort((a, b) => a.nome.localeCompare(b.nome, "pt-BR")));
      setNome("");
      setDescricao("");
      setMensagem(`Sala criada. Código de acesso: ${sala.codigo}`);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível criar a sala.");
    }
  }

  async function carregarRodadas(salaId: string) {
    try {
      const lista = await obterRodadasSala(token, salaId);
      setRodadas((atuais) => ({ ...atuais, [salaId]: lista }));
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível consultar as rodadas.");
    }
  }

  async function criarRodada(salaId: string) {
    try {
      const criada = await criarRodadaNaSala(token, salaId);
      await carregarRodadas(salaId);
      setMensagem(`Rodada criada: ${criada.rodadaId}`);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível criar a rodada.");
    }
  }

  async function mudarEstadoSala(sala: SalaApi) {
    const novoEstado = sala.estado === "ATIVA" ? "INATIVA" : "ATIVA";
    if (novoEstado === "INATIVA" &&
        !window.confirm("Inativar esta sala? Rodadas em andamento impedem a operação.")) return;
    try {
      const atualizada = await alterarEstadoSala(token, sala.id, novoEstado);
      setSalas((atuais) => atuais.map((item) => item.id === sala.id ? atualizada : item));
      setMensagem(`Sala ${atualizada.nome}: ${atualizada.estado.toLowerCase()}.`);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível alterar a sala.");
    }
  }

  return (
    <section className="cartao painel-operador">
      <div className="titulo-secao">
        <div>
          <span className="rotulo">CONTROLE OPERACIONAL</span>
          <h2>Salas e rodadas</h2>
        </div>
        <span className="estado texto-online">OPERADOR</span>
      </div>

      <form className="form-sala" onSubmit={criar}>
        <h3>Criar sala</h3>
        <div className="grade-form-sala">
          <label>Nome da sala
            <input value={nome} onChange={(evento) => setNome(evento.target.value)} maxLength={100} required />
          </label>
          <label>Descrição
            <input value={descricao} onChange={(evento) => setDescricao(evento.target.value)} maxLength={500} />
          </label>
          <label>Acesso
            <select value={tipoAcesso} onChange={(evento) => setTipoAcesso(evento.target.value)}>
              <option value="PUBLICA">Pública</option>
              <option value="PRIVADA">Privada</option>
            </select>
          </label>
          <label>Capacidade
            <input type="number" min="1" max="500" value={capacidade} onChange={(evento) => setCapacidade(evento.target.value)} />
          </label>
        </div>
        <button className="botao principal" type="submit">Criar sala</button>
      </form>

      {mensagem && <p className="mensagem sucesso" role="status">{mensagem}</p>}
      {erro && <p className="mensagem erro" role="alert">{erro}</p>}

      <section className="config-premiacao-operador" aria-label="Lista geral de agendamentos">
        <div>
          <strong>Agendamentos programados</strong>
          <small>Consulta por estado e período. Os horários são apresentados no fuso local deste dispositivo.</small>
        </div>
        <div className="form-associar">
          <label>Estado
            <select value={estadoAgendamentoFiltro} onChange={(evento) => setEstadoAgendamentoFiltro(evento.target.value)}>
              <option value="">Todos</option>
              <option value="AGENDADO">Agendado</option>
              <option value="PROCESSANDO">Processando</option>
              <option value="EXECUTADO">Executado</option>
              <option value="CANCELADO">Cancelado</option>
              <option value="OBSOLETO">Obsoleto</option>
              <option value="FALHA_REPROCESSAVEL">Falha reprocessável</option>
            </select>
          </label>
          <label>De
            <input type="datetime-local" value={deAgendamentoFiltro} onChange={(evento) => setDeAgendamentoFiltro(evento.target.value)} />
          </label>
          <label>Até
            <input type="datetime-local" value={ateAgendamentoFiltro} onChange={(evento) => setAteAgendamentoFiltro(evento.target.value)} />
          </label>
          <button className="botao pequeno secundario" disabled={carregandoAgendamentos} onClick={() => void carregarAgendamentos(1)}>
            {carregandoAgendamentos ? "Consultando…" : "Consultar agendamentos"}
          </button>
        </div>
        {paginaAgendamentos && (
          <>
            <div className="lista-salas">
              {paginaAgendamentos.itens.map((item) => (
                <article className="sala-operador" key={item.id}>
                  <div className="sala-cabecalho">
                    <div>
                      <strong>Rodada {item.rodadaId.slice(0, 8)}</strong>
                      <small>
                        {new Date(item.programadaParaUtc).toLocaleString("pt-BR")}
                        {" · "}{item.tentativas} tentativa(s)
                      </small>
                    </div>
                    <span className="estado">{item.estado}</span>
                  </div>
                  {item.ultimaFalha && <p className="mensagem erro">{item.ultimaFalha}</p>}
                  <div className="acoes-sala">
                    <button className="botao pequeno texto" onClick={() => aoAbrirRodada(item.rodadaId)}>Abrir rodada</button>
                  </div>
                </article>
              ))}
              {paginaAgendamentos.itens.length === 0 && <p className="texto-suave">Nenhum agendamento encontrado para os filtros informados.</p>}
            </div>
            <div className="acoes-sala">
              <button
                className="botao pequeno secundario"
                disabled={carregandoAgendamentos || paginaAgendamentos.pagina <= 1}
                onClick={() => void carregarAgendamentos(paginaAgendamentos.pagina - 1)}
              >
                Anterior
              </button>
              <small>
                Página {paginaAgendamentos.pagina} de {Math.max(1, Math.ceil(paginaAgendamentos.total / paginaAgendamentos.tamanho))}
                {" · "}{paginaAgendamentos.total} registro(s)
              </small>
              <button
                className="botao pequeno secundario"
                disabled={carregandoAgendamentos || paginaAgendamentos.pagina >= Math.ceil(paginaAgendamentos.total / paginaAgendamentos.tamanho)}
                onClick={() => void carregarAgendamentos(paginaAgendamentos.pagina + 1)}
              >
                Próxima
              </button>
            </div>
          </>
        )}
      </section>

      <div className="lista-salas">
        {salas.map((sala) => (
          <article className="sala-operador" key={sala.id}>
            <div className="sala-cabecalho">
              <div>
                <strong>{sala.nome}</strong>
                <small>Código {sala.codigo} · {sala.tipoAcesso.toLowerCase()} · {sala.capacidadeJogadores} jogadores</small>
              </div>
              <span className={sala.estado === "ATIVA" ? "estado aberta" : "estado encerrada"}>{sala.estado}</span>
            </div>
            {sala.descricao && <p>{sala.descricao}</p>}
            <div className="acoes-sala">
              <button className="botao pequeno secundario" onClick={() => void carregarRodadas(sala.id)}>Listar rodadas</button>
              <button className="botao pequeno secundario" disabled={sala.estado !== "ATIVA"} onClick={() => void criarRodada(sala.id)}>Nova rodada</button>
              <button className="botao pequeno texto" onClick={() => void mudarEstadoSala(sala)}>
                {sala.estado === "ATIVA" ? "Inativar" : "Ativar"}
              </button>
            </div>
            {(rodadas[sala.id] ?? []).map((rodada) => (
              <CartaoRodadaOperador
                key={rodada.id}
                token={token}
                rodada={rodada}
                aoAbrir={() => aoAbrirRodada(rodada.id)}
                aoAtualizar={() => void carregarRodadas(sala.id)}
                aoAtualizarAgendamentos={() => void carregarAgendamentos(paginaAgendamentos?.pagina ?? 1)}
                aoInformar={setMensagem}
                aoErro={setErro}
              />
            ))}
          </article>
        ))}
        {salas.length === 0 && <p className="texto-suave">Nenhuma sala cadastrada.</p>}
      </div>
    </section>
  );
}

function CartaoRodadaOperador({
  token, rodada, aoAbrir, aoAtualizar, aoAtualizarAgendamentos, aoInformar, aoErro
}: {
  token: string;
  rodada: RodadaSalaApi;
  aoAbrir: () => void;
  aoAtualizar: () => void;
  aoAtualizarAgendamentos: () => void;
  aoInformar: (mensagem: string) => void;
  aoErro: (mensagem: string | null) => void;
}) {
  const [proximoEstado, setProximoEstado] = useState(proximosEstados[rodada.estado]?.[0] ?? "");
  const [usuarioSub, setUsuarioSub] = useState("");
  const [ordemCartela, setOrdemCartela] = useState("1");
  const [chaveSorteio, setChaveSorteio] = useState<string | null>(null);
  const [configuracaoPremiacao, setConfiguracaoPremiacao] = useState<ConfiguracaoPremiacaoRodadaApi | null>(null);
  const [carregandoPremiacao, setCarregandoPremiacao] = useState(false);
  const [salvandoPremiacao, setSalvandoPremiacao] = useState(false);
  const [agendamento, setAgendamento] = useState<AgendamentoRodadaApi | null>(null);
  const [consultandoAgendamento, setConsultandoAgendamento] = useState(true);
  const [dataHoraAgendada, setDataHoraAgendada] = useState("");
  const [salvandoAgendamento, setSalvandoAgendamento] = useState(false);
  const opcoes = proximosEstados[rodada.estado] ?? [];

  useEffect(() => {
    setProximoEstado(opcoes[0] ?? "");
  }, [rodada.estado]);


  useEffect(() => {
    let ativo = true;
    setCarregandoPremiacao(true);
    void obterConfiguracaoPremiacaoRodada(token, rodada.id)
      .then((configuracao) => {
        if (ativo) setConfiguracaoPremiacao(configuracao);
      })
      .catch((falha: unknown) => {
        if (ativo) {
          setConfiguracaoPremiacao(null);
          aoErro(falha instanceof Error
            ? falha.message
            : "Não foi possível consultar a configuração de premiação.");
        }
      })
      .finally(() => {
        if (ativo) setCarregandoPremiacao(false);
      });
    return () => { ativo = false; };
  }, [token, rodada.id, rodada.estado]);

  useEffect(() => {
    let ativo = true;
    setAgendamento(null);
    setConsultandoAgendamento(true);
    void obterAgendamentoRodada(token, rodada.id)
      .then((resultado) => {
        if (!ativo) return;
        setAgendamento(resultado);
        setDataHoraAgendada(paraDataHoraLocal(resultado.programadaParaUtc));
      })
      .catch((falha: unknown) => {
        if (!ativo) return;
        if (falha instanceof Error && falha.message.includes("HTTP 404")) {
          setAgendamento(null);
          return;
        }
        aoErro(falha instanceof Error
          ? falha.message
          : "Não foi possível consultar o agendamento da rodada.");
      })
      .finally(() => {
        if (ativo) setConsultandoAgendamento(false);
      });
    return () => { ativo = false; };
  }, [token, rodada.id, rodada.estado]);

  const podeConfigurarPremiacao = Boolean(
    configuracaoPremiacao &&
    !configuracaoPremiacao.congelada &&
    ["RASCUNHO", "PRONTA", "ABERTA"].includes(rodada.estado)
  );

  function alterarConfiguracaoPremiacao(
    campo: "quadraHabilitada" | "duplaLinhaHabilitada" | "bingoConsolacaoHabilitado",
    valor: boolean
  ) {
    setConfiguracaoPremiacao((atual) => atual ? { ...atual, [campo]: valor } : atual);
  }

  async function salvarConfiguracaoPremiacao() {
    if (!configuracaoPremiacao || !podeConfigurarPremiacao) return;
    setSalvandoPremiacao(true);
    try {
      await configurarPremiacaoRodada(token, rodada.id, {
        quadraHabilitada: configuracaoPremiacao.quadraHabilitada,
        duplaLinhaHabilitada: configuracaoPremiacao.duplaLinhaHabilitada,
        bingoConsolacaoHabilitado: configuracaoPremiacao.bingoConsolacaoHabilitado
      });
      const atualizada = await obterConfiguracaoPremiacaoRodada(token, rodada.id);
      setConfiguracaoPremiacao(atualizada);
      aoInformar("Premiações especiais da rodada salvas.");
      aoErro(null);
    } catch (falha) {
      aoErro(falha instanceof Error
        ? falha.message
        : "Não foi possível salvar as premiações especiais.");
    } finally {
      setSalvandoPremiacao(false);
    }
  }

  async function salvarAgendamento() {
    if (!dataHoraAgendada || salvandoAgendamento) return;
    if (Number.isNaN(dataLocal.getTime()) || dataLocal.getTime() <= Date.now()) {
      aoErro("Escolha uma data e hora futuras.");
      return;
    }
    setSalvandoAgendamento(true);
    try {
      const horarioIsoUtc = converterDataHoraLocalParaUtc(dataHoraAgendada);
      const salvo = agendamento
        ? await reagendarRodada(token, rodada.id, horarioIsoUtc)
        : await criarAgendamentoRodada(token, rodada.id, horarioIsoUtc);
      setAgendamento(salvo);
      aoInformar(agendamento ? "Agendamento atualizado." : "Rodada agendada para abertura.");
      aoErro(null);
      aoAtualizarAgendamentos();
    } catch (falha) {
      aoErro(falha instanceof Error ? falha.message : "Não foi possível salvar o agendamento.");
    } finally {
      setSalvandoAgendamento(false);
    }
  }

  async function cancelarAgendamento() {
    if (!agendamento || agendamento.estado !== "AGENDADO") return;
    if (!window.confirm("Cancelar o agendamento desta rodada?")) return;
    setSalvandoAgendamento(true);
    try {
      await cancelarAgendamentoRodada(token, rodada.id);
      setAgendamento({ ...agendamento, estado: "CANCELADO", atualizadoEmUtc: new Date().toISOString() });
      aoInformar("Agendamento cancelado.");
      aoErro(null);
      aoAtualizarAgendamentos();
    } catch (falha) {
      aoErro(falha instanceof Error ? falha.message : "Não foi possível cancelar o agendamento.");
    } finally {
      setSalvandoAgendamento(false);
    }
  }

  async function transicionar() {
    if (!proximoEstado) return;
    const cancelar = proximoEstado === "CANCELADA";
    if (cancelar && !window.confirm("Confirma o cancelamento desta rodada?")) return;
    try {
      await transicionarRodada(token, rodada.id, proximoEstado, "Transição solicitada pelo operador.", cancelar);
      aoInformar(`Rodada atualizada para ${proximoEstado}.`);
      aoErro(null);
      aoAtualizar();
    } catch (falha) {
      aoErro(falha instanceof Error ? falha.message : "Não foi possível alterar a rodada.");
    }
  }

  async function sortear() {
    try {
      const chave = chaveSorteio ?? crypto.randomUUID();
      setChaveSorteio(chave);
      const bola = await sortearProximaBola(token, rodada.id, chave);
      setChaveSorteio(null);
      aoInformar(`Bola ${bola.numero} sorteada (sequência ${bola.sequencia}).`);
      aoErro(null);
      aoAtualizar();
    } catch (falha) {
      aoErro(falha instanceof Error ? falha.message : "Não foi possível sortear a próxima bola.");
    }
  }

  async function distribuir() {
    try {
      const ordem = Number(ordemCartela);
      await distribuirCartela(token, rodada.id, usuarioSub, ordem);
      setOrdemCartela(String(ordem + 1));
      aoInformar(`Cartela ${ordem} distribuída para o jogador.`);
      aoErro(null);
    } catch (falha) {
      aoErro(falha instanceof Error ? falha.message : "Não foi possível distribuir a cartela.");
    }
  }

  async function associar() {
    try {
      await associarParticipante(token, rodada.id, usuarioSub);
      aoInformar("Jogador associado à rodada.");
      aoErro(null);
    } catch (falha) {
      aoErro(falha instanceof Error ? falha.message : "Não foi possível associar o jogador.");
    }
  }

  return (
    <div className="rodada-operador">
      <div className="rodada-operador-cabecalho">
        <div>
          <strong>Rodada {rodada.id.slice(0, 8)}</strong>
          <small>{rodada.estado} · {new Date(rodada.criadaEmUtc).toLocaleString("pt-BR")}</small>
        </div>
        <button className="botao pequeno texto" onClick={aoAbrir}>Abrir painel</button>
      </div>

      <section className="config-premiacao-operador" aria-label="Configuração de premiações da rodada">
        <div>
          <strong>Premiações da rodada</strong>
          <small>Linha, Bingo e Acumulado são padrão. Acumulado/Top Bola: limite fixo de 40 bolas.</small>
        </div>
        {carregandoPremiacao && <small>Carregando configuração…</small>}
        {configuracaoPremiacao && (
          <>
            <div className="opcoes-premiacao" role="group" aria-label="Modalidades especiais">
              <label>
                <input
                  type="checkbox"
                  checked={configuracaoPremiacao.quadraHabilitada}
                  disabled={!podeConfigurarPremiacao || salvandoPremiacao}
                  onChange={(evento) => alterarConfiguracaoPremiacao("quadraHabilitada", evento.target.checked)}
                />
                Quadra
              </label>
              <label>
                <input
                  type="checkbox"
                  checked={configuracaoPremiacao.duplaLinhaHabilitada}
                  disabled={!podeConfigurarPremiacao || salvandoPremiacao}
                  onChange={(evento) => alterarConfiguracaoPremiacao("duplaLinhaHabilitada", evento.target.checked)}
                />
                Dupla-Linha
              </label>
              <label>
                <input
                  type="checkbox"
                  checked={configuracaoPremiacao.bingoConsolacaoHabilitado}
                  disabled={!podeConfigurarPremiacao || salvandoPremiacao}
                  onChange={(evento) => alterarConfiguracaoPremiacao("bingoConsolacaoHabilitado", evento.target.checked)}
                />
                Bingo Consolação
              </label>
            </div>
            {podeConfigurarPremiacao ? (
              <button
                className="botao pequeno secundario"
                disabled={salvandoPremiacao}
                onClick={() => void salvarConfiguracaoPremiacao()}
              >
                {salvandoPremiacao ? "Salvando…" : "Salvar premiações especiais"}
              </button>
            ) : (
              <p className="texto-suave">Configuração bloqueada após o início do sorteio ou congelamento da rodada.</p>
            )}
          </>
        )}
      </section>
      <section className="config-premiacao-operador" aria-label="Agendamento da rodada">
        <div>
          <strong>Agendamento de abertura</strong>
          <small>O horário abre a rodada. O sorteio continua dependendo do comando do operador e de dois jogadores ativos.</small>
        </div>
        {consultandoAgendamento && <small>Consultando agendamento existente…</small>}
        {agendamento && (
          <p className="texto-suave">
            Agendado para {new Date(agendamento.programadaParaUtc).toLocaleString("pt-BR")}
            {" · "}{agendamento.estado}
          </p>
        )}
        {(!agendamento || agendamento.estado === "AGENDADO") && (
          <div className="form-associar">
            <label>
              Data e hora local
              <input
                type="datetime-local"
                value={dataHoraAgendada}
                onChange={(evento) => setDataHoraAgendada(evento.target.value)}
                disabled={salvandoAgendamento}
              />
            </label>
            <button
              className="botao pequeno secundario"
              disabled={consultandoAgendamento || !dataHoraAgendada || salvandoAgendamento}
              onClick={() => void salvarAgendamento()}
            >
              {salvandoAgendamento ? "Salvando…" : agendamento ? "Reagendar" : "Agendar abertura"}
            </button>
            {agendamento?.estado === "AGENDADO" && (
              <button
                className="botao pequeno texto"
                disabled={consultandoAgendamento || salvandoAgendamento}
                onClick={() => void cancelarAgendamento()}
              >
                Cancelar agendamento
              </button>
            )}
          </div>
        )}
      </section>
      <div className="acoes-rodada">
        {opcoes.length > 0 && (
          <>
            <select value={proximoEstado} onChange={(evento) => setProximoEstado(evento.target.value)}>
              {opcoes.map((estado) => <option key={estado} value={estado}>{estado}</option>)}
            </select>
            <button className="botao pequeno secundario" onClick={() => void transicionar()}>Alterar estado</button>
          </>
        )}
        {(rodada.estado === "ABERTA" || rodada.estado === "SORTEANDO") && (
          <button className="botao pequeno principal" onClick={() => void sortear()}>Sortear bola</button>
        )}
      </div>
      <form className="form-associar" onSubmit={(evento) => { evento.preventDefault(); void associar(); }}>
        <input value={usuarioSub} onChange={(evento) => setUsuarioSub(evento.target.value)} placeholder="Identificador sub do jogador" required />
        <button className="botao pequeno secundario" type="submit">Associar jogador</button>
      </form>
      {["RASCUNHO", "PRONTA"].includes(rodada.estado) && (
        <div className="form-associar">
          <input type="number" min="1" max="500" value={ordemCartela} onChange={(evento) => setOrdemCartela(evento.target.value)} aria-label="Ordem da cartela" />
          <button className="botao pequeno secundario" disabled={!usuarioSub.trim()} onClick={() => void distribuir()}>Distribuir cartela</button>
        </div>
      )}
    </div>
  );
}
