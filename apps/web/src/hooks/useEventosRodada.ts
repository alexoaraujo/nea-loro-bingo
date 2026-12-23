import { useCallback, useEffect, useRef, useState } from "react";
import {
  HubConnectionBuilder,
  HubConnectionState,
  type HubConnection,
  LogLevel
} from "@microsoft/signalr";
import { obterEventos } from "../api/cliente";
import type { EventoRodada } from "../modelos";
import { deveBuscarProximaPagina, mesclarEventosRodada } from "../utilitarios/eventosRodada";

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
        const cursorAnterior = cursor.current;
        const resposta = await obterEventos(token, rodadaId, cursorAnterior);
        if (resposta.eventos.length > 0) {
          setEventos((atuais) => mesclarEventosRodada(atuais, resposta.eventos));
        }
        cursor.current = Math.max(cursorAnterior, resposta.ultimaSequencia);
        continuar = deveBuscarProximaPagina(
          resposta.eventos.length,
          cursorAnterior,
          resposta.ultimaSequencia
        );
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
    let temporizador: number | undefined;
    const urlHub = baseApi ? `${baseApi.replace(/\/$/, "")}/hubs/bingo` : "/hubs/bingo";
    const novaConexao = new HubConnectionBuilder()
      .withUrl(urlHub, { accessTokenFactory: () => token })
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    conexao.current = novaConexao;

    const agendarReconexao = () => {
      if (temporizador !== undefined) return;
      temporizador = window.setTimeout(() => {
        temporizador = undefined;
        void iniciar();
      }, 5000);
    };

    const iniciar = async () => {
      if (!ativo || novaConexao.state !== HubConnectionState.Disconnected) return;
      try {
        await novaConexao.start();
        if (!ativo) return;
        setConectado(true);
        setErro(null);
        await recuperar();
      } catch (falha: unknown) {
        if (!ativo) return;
        setConectado(false);
        setErro(falha instanceof Error ? falha.message : "Falha ao conectar ao painel em tempo real.");
        agendarReconexao();
      }
    };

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
      if (!ativo) return;
      setConectado(false);
      agendarReconexao();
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
