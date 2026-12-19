import * as signalR from "@microsoft/signalr";
import type { QueryClient } from "@tanstack/react-query";

let connection: signalR.HubConnection | null = null;

export function startLive(client: QueryClient, onState: (online: boolean) => void) {
  if (connection) return;
  connection = new signalR.HubConnectionBuilder()
    .withUrl("/hubs/live")
    .withAutomaticReconnect([0, 2000, 5000, 10000, 20000])
    .configureLogging(signalR.LogLevel.None)
    .build();
  let pending: number | undefined;
  connection.on("changed", () => {
    window.clearTimeout(pending);
    pending = window.setTimeout(() => { void client.invalidateQueries(); }, 250);
  });
  connection.onreconnecting(() => onState(false));
  connection.onreconnected(() => { onState(true); void client.invalidateQueries(); });
  connection.onclose(() => onState(false));
  connection.start().then(() => onState(true)).catch(() => onState(false));
}

export function stopLive() {
  void connection?.stop();
  connection = null;
}
