import { useEffect, useState } from "react";
import { entrarRodadaPublica, obterRodadasSala, obterSalas } from "./api/cliente";
import type { RodadaSalaApi, SalaApi } from "./modelos";

export function PainelSalasJogador({
  token,
  aoAbrirRodada
}: {
  token: string;
  aoAbrirRodada: (rodadaId: string) => void;
}) {
  const [salas, setSalas] = useState<SalaApi[]>([]);
  const [salaId, setSalaId] = useState("");
  const [rodadas, setRodadas] = useState<RodadaSalaApi[]>([]);
  const [erro, setErro] = useState<string | null>(null);

  useEffect(() => {
    let ativo = true;
    void obterSalas(token)
      .then((lista) => {
        if (!ativo) return;
        const publicas = lista.filter((sala) => sala.tipoAcesso === "PUBLICA" && sala.estado === "ATIVA");
        setSalas(publicas);
        if (publicas.length > 0) setSalaId(publicas[0].id);
      })
      .catch((falha: unknown) => {
        if (ativo) setErro(falha instanceof Error ? falha.message : "Não foi possível listar salas públicas.");
      });
    return () => { ativo = false; };
  }, [token]);

  useEffect(() => {
    if (!salaId) {
      setRodadas([]);
      return;
    }
    let ativo = true;
    void obterRodadasSala(token, salaId)
      .then((lista) => { if (ativo) setRodadas(lista); })
      .catch((falha: unknown) => {
        if (ativo) setErro(falha instanceof Error ? falha.message : "Não foi possível listar rodadas.");
      });
    return () => { ativo = false; };
  }, [token, salaId]);

  async function participar(rodadaId: string) {
    try {
      await entrarRodadaPublica(token, rodadaId);
      aoAbrirRodada(rodadaId);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível entrar na rodada.");
    }
  }

  if (salas.length === 0 && !erro) return null;

  return (
    <section className="cartao painel-salas-jogador">
      <div className="titulo-secao">
        <div>
          <span className="rotulo">SALAS PÚBLICAS</span>
          <h2>Encontre uma rodada</h2>
        </div>
      </div>
      {erro && <p className="mensagem aviso" role="status">{erro}</p>}
      {salas.length > 0 && (
        <>
          <label className="seletor-sala">Sala
            <select value={salaId} onChange={(evento) => setSalaId(evento.target.value)}>
              {salas.map((sala) => (
                <option value={sala.id} key={sala.id}>{sala.nome} · {sala.codigo}</option>
              ))}
            </select>
          </label>
          <div className="lista-rodadas-publicas">
            {rodadas.map((rodada) => (
              <article key={rodada.id} className="rodada-publica">
                <div>
                  <strong>Rodada {rodada.id.slice(0, 8)}</strong>
                  <small>{rodada.estado} · {new Date(rodada.criadaEmUtc).toLocaleString("pt-BR")}</small>
                </div>
                {["RASCUNHO", "PRONTA"].includes(rodada.estado) ? (
                  <button className="botao pequeno principal" onClick={() => void participar(rodada.id)}>Participar</button>
                ) : (
                  <button className="botao pequeno secundario" onClick={() => aoAbrirRodada(rodada.id)}>Acessar</button>
                )}
              </article>
            ))}
            {rodadas.length === 0 && <p className="texto-suave">Esta sala ainda não possui rodadas.</p>}
          </div>
          <p className="texto-suave">Em salas públicas, o jogador pode entrar antes da abertura. Salas privadas exigem associação pelo operador.</p>
        </>
      )}
    </section>
  );
}
