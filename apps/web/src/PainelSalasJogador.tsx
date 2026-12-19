import { useEffect, useState } from "react";
import { obterRodadasSala, obterSalas } from "./api/cliente";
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
        setSalas(lista);
        if (lista.length > 0) setSalaId(lista[0].id);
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
                <button className="botao pequeno secundario" onClick={() => aoAbrirRodada(rodada.id)}>Acessar</button>
              </article>
            ))}
            {rodadas.length === 0 && <p className="texto-suave">Esta sala ainda não possui rodadas.</p>}
          </div>
          <p className="texto-suave">O acesso à cartela depende de sua associação à rodada pelo operador.</p>
        </>
      )}
    </section>
  );
}
