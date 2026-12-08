import type { HubConnection } from "@microsoft/signalr";
import {
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from "@microsoft/signalr";

let connection: HubConnection | null = null;

export function buildRealtimeHubUrl(): string {
  const base = (process.env.NEXT_PUBLIC_BACKEND_URL || "http://localhost:5130")
    .trim()
    .replace(/\/+$/, "");
  const url = new URL("/hubs/realtime", `${base}/`);
  return url.toString();
}

export function getRealtimeConnection(): HubConnection {
  if (connection) return connection;

  connection = new HubConnectionBuilder()
    .withUrl(buildRealtimeHubUrl(), { withCredentials: true })
    .withAutomaticReconnect({
      nextRetryDelayInMilliseconds: (retryContext) => {
        // Backoff exponencial con tope de 30s para reconectar indefinidamente cuando la API vuelva
        if (retryContext.previousRetryCount === 0) return 1_000;
        if (retryContext.previousRetryCount < 3) return 3_000;
        if (retryContext.previousRetryCount < 6) return 10_000;
        return 30_000;
      },
    })
    .configureLogging({
      log: (logLevel, message) => {
        // En desarrollo silenciamos el spam de network error cuando la API está apagada
        if (logLevel >= LogLevel.Error) {
          if (
            message.includes("NetworkError") ||
            message.includes("Failed to start the transport")
          ) {
            console.debug(
              "[realtime] Backend desconectado, esperando reanudación...",
            );
            return;
          }
          console.warn("[realtime]", message);
        }
      },
    })
    .build();

  return connection;
}

export async function startConnection(): Promise<HubConnection> {
  const conn = getRealtimeConnection();

  if (conn.state === HubConnectionState.Disconnected) {
    try {
      await conn.start();
    } catch {
      // Fallback silencioso: no rompe la UI si el backend está caído
      console.debug(
        "[realtime] Conexión inicial en espera de que la API esté activa.",
      );
    }
  }

  return conn;
}

export async function stopConnection(): Promise<void> {
  if (connection) {
    try {
      await connection.stop();
    } catch {
      // ignore
    }
    connection = null;
  }
}
