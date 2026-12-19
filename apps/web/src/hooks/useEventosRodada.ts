import { useCallback, useEffect, useRef, useState } from "react";
import {
  HubConnectionBuilder,
  HubConnectionState,
  type HubConnection,
  LogLevel
} from "@microsoft/signalr";
import { obterEventos } from "../api/cliente";
import type { EventoRodada } from "../modelos";

const baseApi = import.meta.env.VITE_API_URL ?? "";

export function useEventosRodada(token: string | undefined, rodadaId: string) {
  const [eventos, setEventos] = useState<EventoRodada[]>([]);
  const [conectado, setConectado] = useState(false);
  const [erro, setErro] = useState<string | null>(null);
  const cursor = useRef(0);
  const conexao = useRef<HubConnection | null>(null);

  const recuperar = useCallback(async () => {
    if (!token || !rodadaId) return;

    try {
      let continuar = true;
      while (continuar) {
        const resposta = await obterEventos(token, rodadaId, cursor.current);
        if (resposta.eventos.length > 0) {
          setEventos((atuais) => {
            const porId = new Map(atuais.map((evento) => [evento.eventoId, evento]));
            for (const evento of resposta.eventos) porId.set(evento.eventoId, evento);
            return [...porId.values()].sort((a, b) => a.sequencia - b.sequencia);
          });
        }
        cursor.current = Math.max(cursor.current, resposta.ultimaSequencia);
        continuar = resposta.eventos.length === 200 && resposta.ultimaSequencia > 0;
      }
      setErro(null);
    } catch (falha) {
      setErro(falha instanceof Error ? falha.message : "Não foi possível recuperar os eventos.");
    }
  }, [token, rodadaId]);

  useEffect(() => {
    cursor.current = 0;
    setEventos([]);
    setErro(null);
    setConectado(false);

    if (!token || !rodadaId) return;

    let ativo = true;
    const urlHub = baseApi ? `${baseApi.replace(/\/$/, "")}/hubs/bingo` : "/hubs/bingo";
    const novaConexao = new HubConnectionBuilder()
      .withUrl(urlHub, { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    conexao.current = novaConexao;

    novaConexao.on("EventoRodada", () => {
      if (ativo) void recuperar();
    });

    novaConexao.onreconnecting(() => {
      if (ativo) setConectado(false);
    });

    novaConexao.onreconnected(() => {
      if (ativo) {
        setConectado(true);
        void recuperar();
      }
    });

    novaConexao.onclose(() => {
      if (ativo) setConectado(false);
    });

    let temporizador: number | undefined;

    const iniciar = async () => {
      if (!ativo || novaConexao.state !== HubConnectionState.Disconnected) return;
      try {
        await novaConexao.start();
        if (!ativo) return;
        setConectado(novaConexao.state === HubConnectionState.Connected);
        setErro(null);
        await recuperar();
      } catch (falha: unknown) {
        if (!ativo) return;
        setConectado(false);
        setErro(falha instanceof Error ? falha.message : "Falha ao conectar ao painel em tempo real.");
        temporizador = window.setTimeout(() => void iniciar(), 5000);
      }
    };

    novaConexao.onclose(() => {
      if (!ativo) return;
      setConectado(false);
      temporizador = window.setTimeout(() => void iniciar(), 5000);
    });

    void iniciar();

    return () => {
      ativo = false;
      if (temporizador !== undefined) window.clearTimeout(temporizador);
      conexao.current = null;
      void novaConexao.stop();
    };
  }, [token, rodadaId, recuperar]);

  return { eventos, conectado, erro, recuperar };
}
