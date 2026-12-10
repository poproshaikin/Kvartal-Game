import type { Command, ICommandSender, ISnapshotSource, Snapshot } from './snapshot';

export class WebSocketSnapshotSource implements ISnapshotSource, ICommandSender {
  private socket?: WebSocket;
  private readonly listeners: ((snapshot: Snapshot) => void)[] = [];

  constructor(private readonly url: string) {
    this.connect();
  }

  subscribe(listener: (snapshot: Snapshot) => void) {
    this.listeners.push(listener);
  }

  send(command: Command) {
    if (this.socket?.readyState === WebSocket.OPEN) this.socket.send(JSON.stringify(command));
  }

  private connect() {
    const socket = new WebSocket(this.url);
    this.socket = socket;
    socket.onmessage = (event) => {
      const snapshot = JSON.parse(event.data) as Snapshot;
      for (const listener of this.listeners) listener(snapshot);
    };
    // The server may be restarting: try again.
    socket.onclose = () => setTimeout(() => this.connect(), 1000);
  }
}
