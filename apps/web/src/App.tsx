import { type FormEvent, useEffect, useMemo, useState } from "react";
import { AuthProvider, useAuth } from "react-oidc-context";
import { WebStorageStateStore } from "oidc-client-ts";
import { obterCartelas, obterIdentidade, obterPerfil, obterPremiacoes, salvarPerfil, solicitarMarcacaoManual, solicitarReivindicacaoGanhador } from "./api/cliente";
import { PainelOperador } from "./PainelOperador";
import { PainelSalasJogador } from "./PainelSalasJogador";
import { PainelPublico } from "./PainelPublico";
import { PainelAuditoria } from "./PainelAuditoria";
import { useEventosRodada } from "./hooks/useEventosRodada";
import type { CartelaApi, EtapaPremiacao, IdentidadeApi, PerfilJogador } from "./modelos";
import { obterChavePosicao, obterLinhasCompactas } from "./utilitarios/cartela";
import { obterMensagemSituacaoEtapa, obterSituacaoEtapaExibicao, obterTextoSituacaoEtapa } from "./utilitarios/etapa";

const autoridade = import.meta.env.VITE_OIDC_AUTHORITY;
const clienteOidc = import.meta.env.VITE_OIDC_CLIENT_ID;
const audienciaOidc = import.meta.env.VITE_OIDC_AUDIENCE;
const escoposOidc = [
  "openid",
  "profile",
  "email",
  "read:profile",
  "read:rooms",
  "create:rooms",
  "update:rooms",
  "read:rounds",
  "create:rounds",
  "schedule:rounds",
  "start:rounds",
  "draw:balls",
  "read:cards",
  "assign:cards",
  "mark:cards",
  "validate:winners",
  "read:history",
  "read:audit",
  "manage:users",
  "manage:prizes",
  "manage:settings"
].join(" ");
const redirecionamento = import.meta.env.VITE_OIDC_REDIRECT_URI
  ?? window.location.origin;

const nomesEtapas: Record<string, string> = {
  UMA_LINHA: "Uma linha",
  DUAS_LINHAS: "Duas linhas",
  CARTELA_CHEIA: "Cartela cheia"
};

export default function Aplicacao() {
  const rodadaPublica = new URLSearchParams(window.location.search).get("publica");
  if (rodadaPublica) return <PainelPublico rodadaId={rodadaPublica} />;

  if (!autoridade || !clienteOidc || !audienciaOidc) {
    return (
      <main className="pagina-central">
        <section className="cartao aviso-configuracao">
          <div className="marca">NEA <span>LOTO BINGO</span></div>
          <h1>Configuração de identidade pendente</h1>
          <p>O painel web está preparado, mas precisa das variáveis OIDC para autenticar jogadores.</p>
          <p className="texto-tecnico">Configure VITE_OIDC_AUTHORITY, VITE_OIDC_CLIENT_ID e VITE_OIDC_AUDIENCE no ambiente de execução.</p>
        </section>
      </main>
    );
  }

  return (
    <AuthProvider
      authority={autoridade}
      client_id={clienteOidc}
      redirect_uri={redirecionamento}
      scope={escoposOidc}
      userStore={new WebStorageStateStore({ store: window.sessionStorage })}
      extraQueryParams={{ audience: audienciaOidc }}
      onSigninCallback={() => {
        window.history.replaceState({}, document.title, window.location.pathname);
      }}
    >
      <PainelJogador />
    </AuthProvider>
  );
}

function PainelJogador() {
  const autenticacao = useAuth();
  const token = autenticacao.user?.access_token;
  const [perfil, setPerfil] = useState<PerfilJogador | null>(null);
  const [identidade, setIdentidade] = useState<IdentidadeApi | null>(null);
  const [nomeExibicao, setNomeExibicao] = useState("");
  const [rodadaDigitada, setRodadaDigitada] = useState(
    new URLSearchParams(window.location.search).get("rodada") ?? ""
  );
  const [rodadaId, setRodadaId] = useState("");
  const [cartelas, setCartelas] = useState<CartelaApi[]>([]);
  const [etapas, setEtapas] = useState<EtapaPremiacao[]>([]);
  const [layout, setLayout] = useState<"3x9" | "3x5">("3x9");
  const [carregando, setCarregando] = useState(false);
  const [erro, setErro] = useState<string | null>(null);

  const podeJogar = Boolean(identidade?.papeis.some((papel) => ["administrador", "operador", "jogador"].includes(papel.toLowerCase())));
  const { eventos, conectado, erro: erroTempoReal, recuperar } =
    useEventosRodada(podeJogar ? token : undefined, podeJogar ? rodadaId : "");

  useEffect(() => {
    if (!token) {
      setIdentidade(null);
      return;
    }
    setIdentidade(null);
    let ativo = true;
    void obterIdentidade(token)
      .then((resultado) => { if (ativo) setIdentidade(resultado); })
      .catch((falha: unknown) => {
        if (ativo) setErro(falha instanceof Error ? falha.message : "Falha ao consultar permissões.");
      });
    return () => { ativo = false; };
  }, [token]);

  useEffect(() => {
    if (!token || !podeJogar) {
      setPerfil(null);
      return;
    }

    let ativo = true;
    void obterPerfil(token)
      .then((resultado) => {
        if (!ativo) return;
        setPerfil(resultado);
        setNomeExibicao(resultado.nomeExibicao);
      })
      .catch((falha: unknown) => {
        if (!ativo) return;
        const mensagem = falha instanceof Error ? falha.message : "Falha ao consultar perfil.";
        if (mensagem.includes("404")) {
          setPerfil(null);
          return;
        }
        setErro(mensagem);
      });

    return () => { ativo = false; };
  }, [token, podeJogar]);

  useEffect(() => {
    if (!token || !podeJogar || !rodadaId) {
      setCartelas([]);
      setEtapas([]);
      return;
    }

    let ativo = true;
    setCarregando(true);
    setErro(null);

    void Promise.all([
      obterCartelas(token, rodadaId),
      obterPremiacoes(token, rodadaId)
    ]).then(([resultadoCartelas, resultadoEtapas]) => {
      if (!ativo) return;
      setCartelas(resultadoCartelas);
      setEtapas(resultadoEtapas);
    }).catch((falha: unknown) => {
      if (ativo) setErro(falha instanceof Error ? falha.message : "Não foi possível carregar a rodada.");
    }).finally(() => {
      if (ativo) setCarregando(false);
    });

    return () => { ativo = false; };
  }, [token, podeJogar, rodadaId]);

  useEffect(() => {
    if (!token || !podeJogar || !rodadaId || eventos.length === 0) return;
    let ativo = true;
    void Promise.all([
      obterCartelas(token, rodadaId),
      obterPremiacoes(token, rodadaId)
    ]).then(([resultadoCartelas, resultadoEtapas]) => {
      if (!ativo) return;
      setCartelas(resultadoCartelas);
      setEtapas(resultadoEtapas);
    }).catch((falha: unknown) => {
      if (ativo) setErro(falha instanceof Error ? falha.message : "Falha ao atualizar marcações e premiações.");
    });
    return () => { ativo = false; };
  }, [token, podeJogar, rodadaId, eventos.length, eventos.at(-1)?.eventoId]);

  useEffect(() => {
    if (!token || !podeJogar || !rodadaId) return;
    const intervalo = window.setInterval(() => {
      void obterPremiacoes(token, rodadaId)
        .then(setEtapas)
        .catch(() => undefined);
    }, 10000);
    return () => window.clearInterval(intervalo);
  }, [token, podeJogar, rodadaId]);

  const bolas = useMemo(
    () => eventos.filter((evento) => evento.tipoEvento === "BOLA_SORTEADA" && evento.numeroBola !== null),
    [eventos]
  );
  const numerosSorteados = useMemo(
    () => new Set(bolas.map((evento) => evento.numeroBola as number)),
    [bolas]
  );

  async function salvarNome(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    if (!token) return;
    try {
      const atualizado = await salvarPerfil(token, nomeExibicao);
      setPerfil(atualizado);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível salvar o perfil.");
    }
  }

  function abrirRodada(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    const identificador = rodadaDigitada.trim();
    if (!identificador) return;
    setRodadaId(identificador);
    window.history.replaceState({}, document.title, `?rodada=${encodeURIComponent(identificador)}`);
  }

  if (autenticacao.isLoading) {
    return <main className="pagina-central"><div className="carregando">Validando sua sessão…</div></main>;
  }

  if (autenticacao.error) {
    return (
      <main className="pagina-central">
        <section className="cartao">
          <h1>Não foi possível autenticar</h1>
          <p>{autenticacao.error.message}</p>
          <button className="botao secundario" onClick={() => void autenticacao.signinRedirect()}>Tentar novamente</button>
        </section>
      </main>
    );
  }

  if (!autenticacao.isAuthenticated || !token) {
    return (
      <main className="pagina-central">
        <section className="cartao boas-vindas">
          <div className="marca">NEA <span>LOTO BINGO</span></div>
          <div className="selo">LOTO 90 · TEMPO REAL</div>
          <h1>Seu bingo, em qualquer tela.</h1>
          <p>Entre para acompanhar suas cartelas, as bolas sorteadas e as etapas de premiação.</p>
          <button className="botao principal" onClick={() => void autenticacao.signinRedirect()}>Entrar com segurança</button>
          <small>Autenticação protegida pelo provedor OIDC.</small>
        </section>
      </main>
    );
  }

  return (
    <main className="aplicacao">
      <header className="cabecalho">
        <div>
          <div className="marca">NEA <span>LOTO BINGO</span></div>
          <p>Plataforma de bingo online · 90 bolas</p>
        </div>
        <div className="usuario">
          <span>{perfil?.nomeExibicao ?? autenticacao.user?.profile.name ?? "Jogador"}</span>
          <button className="botao pequeno secundario" onClick={() => void autenticacao.signoutRedirect()}>Sair</button>
        </div>
      </header>

      {token && identidade?.papeis.some((papel) => ["administrador", "operador"].includes(papel.toLowerCase())) && (
        <PainelOperador
          token={token}
          aoAbrirRodada={(id) => {
            setRodadaDigitada(id);
            setRodadaId(id);
            window.history.replaceState({}, document.title, `?rodada=${encodeURIComponent(id)}`);
          }}
        />
      )}

      {token && identidade?.papeis.some((papel) => ["administrador", "auditor"].includes(papel.toLowerCase())) && (
        <PainelAuditoria token={token} />
      )}

      {token && podeJogar && (
        <PainelSalasJogador
          token={token}
          aoAbrirRodada={(id) => {
            setRodadaDigitada(id);
            setRodadaId(id);
            window.history.replaceState({}, document.title, `?rodada=${encodeURIComponent(id)}`);
          }}
        />
      )}

      {podeJogar && <section className="barra-rodada cartao">
        <form onSubmit={abrirRodada} className="formulario-rodada">
          <label htmlFor="rodada">Identificador da rodada</label>
          <div className="linha-formulario">
            <input
              id="rodada"
              value={rodadaDigitada}
              onChange={(evento) => setRodadaDigitada(evento.target.value)}
              placeholder="Cole o identificador da rodada"
              spellCheck={false}
            />
            <button className="botao principal" type="submit">Abrir rodada</button>
          </div>
        </form>
        {podeJogar && rodadaId && (
          <div className="estado-conexao">
            <span className={conectado ? "ponto online" : "ponto offline"} />
            {conectado ? "Conectado em tempo real" : "Reconectando…"}
            <button className="botao texto" onClick={() => void recuperar()}>Sincronizar</button>
          </div>
        )}
      </section>}

      {erro && <div className="mensagem erro" role="alert">{erro}</div>}
      {podeJogar && erroTempoReal && <div className="mensagem aviso" role="status">Sincronização: {erroTempoReal}</div>}

      {podeJogar && !perfil && (
        <section className="cartao perfil">
          <h2>Como devemos chamar você?</h2>
          <form onSubmit={salvarNome} className="linha-formulario">
            <input
              value={nomeExibicao}
              onChange={(evento) => setNomeExibicao(evento.target.value)}
              maxLength={100}
              placeholder="Nome de exibição"
              required
            />
            <button className="botao principal" type="submit">Salvar perfil</button>
          </form>
        </section>
      )}

      {podeJogar && rodadaId && (
        <>
          <section className="resumo-rodada">
            <div className="cartao indicador">
              <span className="rotulo">Bolas sorteadas</span>
              <strong>{bolas.length}<small> / 90</small></strong>
            </div>
            <div className="cartao indicador">
              <span className="rotulo">Minhas cartelas</span>
              <strong>{cartelas.length}</strong>
            </div>
            <div className="cartao indicador">
              <span className="rotulo">Etapas concluídas</span>
              <strong>{etapas.filter((etapa) => etapa.estado === "ENCERRADA").length}<small> / 3</small></strong>
            </div>
          </section>

          <section className="cartao painel-bolas">
            <div className="titulo-secao">
              <div>
                <span className="rotulo">SORTEIO AO VIVO</span>
                <h2>Última bola</h2>
              </div>
              <span className={conectado ? "estado texto-online" : "estado texto-offline"}>
                {conectado ? "AO VIVO" : "SEM CONEXÃO"}
              </span>
            </div>
            <div className="ultima-bola">
              <div className="bola-destaque">{bolas.at(-1)?.numeroBola ?? "—"}</div>
              <div>
                <strong>{bolas.at(-1) ? `Bola ${bolas.at(-1)?.sequenciaBola ?? bolas.length}` : "Aguardando sorteio"}</strong>
                <p>{bolas.at(-1) ? formatarData(bolas.at(-1)!.ocorridoEmUtc) : "A próxima bola aparecerá aqui."}</p>
              </div>
            </div>
            <div className="historico-bolas" aria-label="Histórico de bolas sorteadas">
              {bolas.slice().reverse().map((evento) => (
                <span className="bola-historico" key={evento.eventoId}>{evento.numeroBola}</span>
              ))}
            </div>
            <div className="grade-90">
              {Array.from({ length: 90 }, (_, indice) => indice + 1).map((numero) => (
                <span key={numero} className={numerosSorteados.has(numero) ? "numero-sorteado" : ""}>{numero}</span>
              ))}
            </div>
          </section>

          <section className="cartao">
            <div className="titulo-secao">
              <div>
                <span className="rotulo">MINHA ÁREA</span>
                <h2>Minhas cartelas</h2>
              </div>
              <div className="alternador-layout" role="group" aria-label="Apresentação da cartela">
                <button className={layout === "3x9" ? "selecionado" : ""} onClick={() => setLayout("3x9")}>3 × 9</button>
                <button className={layout === "3x5" ? "selecionado" : ""} onClick={() => setLayout("3x5")}>3 × 5</button>
              </div>
            </div>
            {carregando && <p className="texto-suave">Carregando cartelas…</p>}
            {!carregando && cartelas.length === 0 && <p className="texto-suave">Nenhuma cartela ativa foi encontrada para esta rodada.</p>}
            <div className="lista-cartelas">
              {cartelas.map((cartela) => (
                <CartelaVisual
                  cartela={cartela}
                  layout={layout}
                  token={token}
                  aoAtualizar={async () => setCartelas(await obterCartelas(token, rodadaId))}
                  key={cartela.distribuida.id}
                />
              ))}
            </div>
          </section>

          <section className="cartao">
            <div className="titulo-secao">
              <div>
                <span className="rotulo">PREMIAÇÃO TRADICIONAL</span>
                <h2>Etapas e ganhadores</h2>
              </div>
            </div>
            <div className="lista-etapas">
              {etapas.map((etapa) => {
                const situacao = obterSituacaoEtapaExibicao(
                  etapa.estado, etapa.ganhadores.length
                );
                return (
                  <article className="etapa" key={etapa.codigo}>
                    <div className="etapa-cabecalho">
                      <div>
                        <span className="rotulo">ETAPA {etapa.ordem}</span>
                        <h3>{nomesEtapas[etapa.codigo] ?? etapa.codigo}</h3>
                      </div>
                      <span className={
                        situacao === "CONCLUIDA" ? "estado encerrada" :
                        situacao === "SEM_GANHADOR" ? "estado sem-ganhador" : "estado aberta"
                      }>
                        {obterTextoSituacaoEtapa(situacao)}
                      </span>
                    </div>
                    {etapa.ganhadores.length > 0 ? (
                      <ul className="ganhadores">
                        {etapa.ganhadores.map((ganhador) => (
                          <li key={ganhador.cartelaId}>
                            <span>{ganhador.nomeExibicao}</span>
                            <small>Cartela · {ganhador.cartelaId.slice(0, 8)} · bola {ganhador.sequenciaBola}</small>
                          </li>
                        ))}
                      </ul>
                    ) : <p className="texto-suave">{obterMensagemSituacaoEtapa(situacao)}</p>}
                  </article>
                );
              })}
            </div>
          </section>
        </>
      )}
      <footer>NEA Loto Bingo Online · Entretenimento · Produção permanece em homologação</footer>
    </main>
  );
}

function CartelaVisual({
  cartela, layout, token, aoAtualizar
}: {
  cartela: CartelaApi;
  layout: "3x9" | "3x5";
  token: string;
  aoAtualizar: () => Promise<void>;
}) {
  const marcados = new Set(cartela.numerosMarcados);
  const matriz = cartela.distribuida.matriz.matriz3x9;
  const numeros = cartela.distribuida.cartela.numeros;
  const [solicitando, setSolicitando] = useState<Set<number>>(new Set());
  const [chaves, setChaves] = useState<Record<number, string>>({});
  const [feedback, setFeedback] = useState<string | null>(null);
  const [etapaReivindicada, setEtapaReivindicada] = useState("UMA_LINHA");
  const [chavesReivindicacao, setChavesReivindicacao] = useState<Record<string, string>>({});
  const [feedbackReivindicacao, setFeedbackReivindicacao] = useState<string | null>(null);
  const [reivindicando, setReivindicando] = useState(false);

  async function solicitar(numero: number) {
    const chave = chaves[numero] ?? crypto.randomUUID();
    setChaves((atuais) => ({ ...atuais, [numero]: chave }));
    setSolicitando((atuais) => new Set(atuais).add(numero));
    try {
      const resultado = await solicitarMarcacaoManual(
        token, cartela.distribuida.rodadaId, cartela.distribuida.id, numero, chave
      );
      setChaves((atuais) => {
        const novas = { ...atuais };
        delete novas[numero];
        return novas;
      });
      if (resultado.resultado === "ACEITA") {
        setFeedback(`Número ${numero}: marcação confirmada pelo servidor.`);
        await aoAtualizar();
      } else {
        setFeedback(`Número ${numero}: solicitação rejeitada (${resultado.motivo}).`);
      }
    } catch (falha) {
      setFeedback(falha instanceof Error ? falha.message : "Não foi possível validar a marcação.");
    } finally {
      setSolicitando((atuais) => {
        const novas = new Set(atuais);
        novas.delete(numero);
        return novas;
      });
    }
  }

  async function reivindicar() {
    const etapa = etapaReivindicada;
    const chave = chavesReivindicacao[etapa] ?? crypto.randomUUID();
    setChavesReivindicacao((atuais) => ({ ...atuais, [etapa]: chave }));
    setReivindicando(true);
    try {
      const resultado = await solicitarReivindicacaoGanhador(
        token, cartela.distribuida.rodadaId, cartela.distribuida.id,
        etapa, chave
      );
      setChavesReivindicacao((atuais) => {
        const novas = { ...atuais };
        delete novas[etapa];
        return novas;
      });
      setFeedbackReivindicacao(
        resultado.resultado === "CONFIRMADA"
          ? `Reivindicação confirmada na bola ${resultado.sequenciaBola}.`
          : `Reivindicação rejeitada: ${resultado.motivo}.`
      );
    } catch (falha) {
      setFeedbackReivindicacao(falha instanceof Error ? falha.message : "Não foi possível validar a reivindicação.");
    } finally {
      setReivindicando(false);
    }
  }

  function celula(numero: number | null, chave: string) {
    if (numero === null) {
      return <div key={chave} className="celula vazia" aria-hidden="true" />;
    }
    const marcada = marcados.has(numero);
    return (
      <button
        key={chave}
        type="button"
        disabled={marcada || solicitando.has(numero)}
        className={marcada ? "celula marcada" : "celula"}
        onClick={() => void solicitar(numero)}
        aria-label={marcada ? `Número ${numero} marcado` : `Solicitar validação manual do número ${numero}`}
        title={marcada ? "Número já marcado pelo servidor" : "Solicitar validação manual ao servidor"}
      >
        {numero}
      </button>
    );
  }

  return (
    <article className="cartela">
      <div className="cartela-cabecalho">
        <strong>Cartela {cartela.distribuida.ordem}</strong>
        <span>{marcados.size} marcados</span>
      </div>
      {layout === "3x9" ? (
        <div className="matriz-3x9" role="group" aria-label="Cartela tradicional 3 por 9">
          {matriz.flatMap((linha, indiceLinha) =>
            linha.map((numero, indiceColuna) =>
              celula(numero, obterChavePosicao(indiceLinha, indiceColuna))
            )
          )}
        </div>
      ) : (
        <div className="matriz-3x5" role="group" aria-label="Cartela compacta 3 por 5">
          {obterLinhasCompactas(numeros).flatMap((linhaNumeros, indiceLinha) =>
            linhaNumeros.map((numero, indiceColuna) =>
              celula(numero, obterChavePosicao(indiceLinha, indiceColuna))
            )
          )}
        </div>
      )}
      {feedback && <p className="feedback-marcacao" role="status">{feedback}</p>}
      <div className="reivindicacao-cartela">
        <select value={etapaReivindicada} disabled={reivindicando} onChange={(evento) => setEtapaReivindicada(evento.target.value)} aria-label="Etapa a reivindicar">
          <option value="UMA_LINHA">Uma linha</option>
          <option value="DUAS_LINHAS">Duas linhas</option>
          <option value="CARTELA_CHEIA">Cartela cheia</option>
        </select>
        <button className="botao pequeno secundario" disabled={reivindicando} onClick={() => void reivindicar()}>
          {reivindicando ? "Validando…" : "Reivindicar prêmio"}
        </button>
      </div>
      {feedbackReivindicacao && <p className="feedback-marcacao" role="status">{feedbackReivindicacao}</p>}
      <p className="legenda-cartela">As duas apresentações representam a mesma cartela. Marcações e reivindicações são validadas pelo servidor.</p>
    </article>
  );
}

function formatarData(valor: string) {
  return new Intl.DateTimeFormat("pt-BR", {
    dateStyle: "short",
    timeStyle: "medium"
  }).format(new Date(valor));
}
