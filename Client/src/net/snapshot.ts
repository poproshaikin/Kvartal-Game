// Mirrors the server's JsonSnapshotSerializer.
export type PersonSnapshot = [id: number, x: number, y: number];

export interface SiteSnapshot {
  id: number;
  x: number;
  y: number;
  headquarters: boolean;
  produces: string[];
  stock: Record<string, number>;
}

export interface WorkerSnapshot {
  id: number;
  cargo: number;
  idle: string | null;
}

export interface Snapshot {
  tick: number;
  speed: number;
  people: PersonSnapshot[];
  sites: SiteSnapshot[];
  workers: WorkerSnapshot[];
}

export interface ISnapshotSource {
  subscribe(listener: (snapshot: Snapshot) => void): void;
}

// Mirrors the server's JsonCommandReader.
export type Command = { type: 'setSpeed'; speed: number };

export interface ICommandSender {
  send(command: Command): void;
}
