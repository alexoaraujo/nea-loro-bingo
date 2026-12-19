import { type FormEvent, useState } from "react";
import { obterAuditoriaMarcacoes, obterAuditoriaReivindicacoes } from "./api/cliente";
import type { MarcacaoManualAuditoriaApi, ReivindicacaoGanhadorAuditoriaApi } from "./modelos";

export function PainelAuditoria({ token }: { token: string }) {
  const [rodadaId, setRodadaId] = useState("");
  const [registros, setRegistros] = useState<MarcacaoManualAuditoriaApi[]>([]);
  const [reivindicacoes, setReivindicacoes] = useState<ReivindicacaoGanhadorAuditoriaApi[]>([]);
  const [erro, setErro] = useState<string | null>(null);
  const [carregando, setCarregando] = useState(false);

  async function consultar(evento: FormEvent<HTMLFormElement>) {
    evento.preventDefault();
    if (!rodadaId.trim()) return;
    setCarregando(true);
    try {
      const [marcacoes, reivindicacoesObtidas] = await Promise.all([
        obterAuditoriaMarcacoes(token, rodadaId.trim()),
        obterAuditoriaReivindicacoes(token, rodadaId.trim())
      ]);
      setRegistros(marcacoes);
      setReivindicacoes(reivindicacoesObtidas);
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível consultar a auditoria.");
      setRegistros([]);
      setReivindicacoes([]);
    } finally {
      setCarregando(false);
    }
  }

  return (
    <section className="cartao painel-auditoria">
      <div className="titulo-secao">
        <div>
          <span className="rotulo">ACESSO RESTRITO · AUDITORIA</span>
          <h2>Solicitações de marcação manual</h2>
        </div>
        <span className="estado encerrada">AUDITOR</span>
      </div>
      <form className="linha-formulario" onSubmit={consultar}>
        <input
          value={rodadaId}
          onChange={(evento) => setRodadaId(evento.target.value)}
          placeholder="Identificador da rodada"
          spellCheck={false}
          required
        />
        <button className="botao principal" type="submit" disabled={carregando}>
          {carregando ? "Consultando…" : "Consultar"}
        </button>
      </form>
      {erro && <p className="mensagem erro" role="alert">{erro}</p>}
      {registros.length > 0 ? (
        <div className="tabela-auditoria">
          <table>
            <thead>
              <tr>
                <th>Data/hora</th>
                <th>Jogador (sub)</th>
                <th>Cartela</th>
                <th>Número</th>
                <th>Resultado</th>
                <th>Motivo</th>
                <th>Bola</th>
              </tr>
            </thead>
            <tbody>
              {registros.map((registro) => (
                <tr key={registro.id}>
                  <td>{new Date(registro.criadaEmUtc).toLocaleString("pt-BR")}</td>
                  <td>{registro.usuarioSub}</td>
                  <td>{registro.cartelaId.slice(0, 8)}</td>
                  <td>{registro.numero}</td>
                  <td>
                    <span className={registro.resultado === "ACEITA" ? "resultado-aceito" : "resultado-rejeitado"}>
                      {registro.resultado}
                    </span>
                  </td>
                  <td>{registro.motivo}</td>
                  <td>{registro.sequenciaBola ?? "—"}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      ) : (
        !carregando && rodadaId && !erro && <p className="texto-suave">Nenhuma solicitação encontrada.</p>
      )}
      {reivindicacoes.length > 0 && (
        <div className="secao-auditoria-reivindicacoes">
          <h3>Reivindicações de ganhador</h3>
          <div className="tabela-auditoria">
            <table>
              <thead>
                <tr>
                  <th>Data/hora</th>
                  <th>Jogador (sub)</th>
                  <th>Cartela</th>
                  <th>Etapa</th>
                  <th>Resultado</th>
                  <th>Motivo</th>
                  <th>Bola</th>
                </tr>
              </thead>
              <tbody>
                {reivindicacoes.map((item) => (
                  <tr key={item.id}>
                    <td>{new Date(item.criadaEmUtc).toLocaleString("pt-BR")}</td>
                    <td>{item.usuarioSub}</td>
                    <td>{item.cartelaId.slice(0, 8)}</td>
                    <td>{item.etapaCodigo}</td>
                    <td>
                      <span className={item.resultado === "CONFIRMADA" ? "resultado-aceito" : "resultado-rejeitado"}>
                        {item.resultado}
                      </span>
                    </td>
                    <td>{item.motivo}</td>
                    <td>{item.sequenciaBola ?? "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </div>
      )}
      {registros.length === 0 && reivindicacoes.length === 0 && !carregando && rodadaId && !erro && (
        <p className="texto-suave">Nenhuma solicitação encontrada.</p>
      )}
      <p className="texto-suave">Exibindo até 200 registros por categoria. Chaves de idempotência não são exibidas.</p>
    </section>
  );
}
