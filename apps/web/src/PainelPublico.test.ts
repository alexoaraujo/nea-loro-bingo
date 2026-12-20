import { describe, expect, it, vi } from "vitest";
import type { HubConnection } from "@microsoft/signalr";
import { recuperarPainelPublicoAposReconexao } from "./PainelPublico";

describe("recuperação do painel público após reconexão SignalR", () => {
  it("reinscreve a rodada antes de buscar novamente o estado HTTP", async () => {
    const rodadaId = "3f8a0f16-44ef-4b68-8b91-2e4c8f4c2f19";
    const invoke = vi.fn().mockResolvedValue(undefined);
    const conexao = { invoke } as unknown as Pick<HubConnection, "invoke">;
    const carregar = vi.fn().mockResolvedValue(undefined);

    await recuperarPainelPublicoAposReconexao(conexao, rodadaId, carregar);

    expect(invoke).toHaveBeenCalledOnce();
    expect(invoke).toHaveBeenCalledWith("InscreverRodada", rodadaId);
    expect(carregar).toHaveBeenCalledOnce();
    expect(invoke.mock.invocationCallOrder[0]).toBeLessThan(
      carregar.mock.invocationCallOrder[0]
    );
  });

  it("não considera o painel recuperado se a reinscrição falhar", async () => {
    const rodadaId = "3f8a0f16-44ef-4b68-8b91-2e4c8f4c2f19";
    const invoke = vi.fn().mockRejectedValue(new Error("Hub indisponível"));
    const conexao = { invoke } as unknown as Pick<HubConnection, "invoke">;
    const carregar = vi.fn().mockResolvedValue(undefined);

    await expect(
      recuperarPainelPublicoAposReconexao(conexao, rodadaId, carregar)
    ).rejects.toThrow("Hub indisponível");

    expect(carregar).not.toHaveBeenCalled();
  });
});
