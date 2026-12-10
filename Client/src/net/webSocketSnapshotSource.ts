import type { ISnapshotSource, Snapshot } from './snapshot';

export class WebSocketSnapshotSource implements ISnapshotSource {
  private readonly listeners: ((snapshot: Snapshot) => void)[] = [];

  constructor(private readonly url: string) {
    this.connect();
  }

  subscribe(listener: (snapshot: Snapshot) => void) {
    this.listeners.push(listener);
  }

  private connect() {
    const socket = new WebSocket(this.url);
    socket.onmessage = (event) => {
      const snapshot = JSON.parse(event.data) as Snapshot;
      for (const listener of this.listeners) listener(snapshot);
    };
    // The server may be restarting: try again.
    socket.onclose = () => setTimeout(() => this.connect(), 1000);
  }
}
