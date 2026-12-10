// Mirrors the server's JsonSnapshotSerializer.
export type PersonSnapshot = [id: number, x: number, y: number];

export interface Snapshot {
  tick: number;
  people: PersonSnapshot[];
}

export interface ISnapshotSource {
  subscribe(listener: (snapshot: Snapshot) => void): void;
}
