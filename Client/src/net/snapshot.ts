// Mirrors the server's JsonSnapshotSerializer.
export type PersonSnapshot = [id: number, x: number, y: number];

export interface SiteSnapshot {
  id: number;
  x: number;
  y: number;
  headquarters: boolean;
  produces: string[];
  stock: Record<string, number>;
  capacity: Record<string, number>;
  daysLeft: Record<string, number>;
  residents: number | null;
}

export interface WorkerSnapshot {
  id: number;
  cargo: number;
  idle: string | null;
  repairing: boolean;
  assignments: { id: number; priority: number; resource: string; route: number | null; from: number | null; to: number | null; amount: number | null; substation: number | null; vehicle: number | null }[];
}

export interface Snapshot {
  tick: number;
  speed: number;
  actualSpeed: number;
  areaVersion: number;
  people: PersonSnapshot[];
  sites: SiteSnapshot[];
  routes: { id: number; from: number; to: number }[];
  workers: WorkerSnapshot[];
  communities: CommunitySnapshot[];
  /** Only the ones somebody has worked on. */
  substations: { id: number; progress: number; quarters: number[] }[];
  vehicles: VehicleSnapshot[];
}

export interface VehicleSnapshot {
  id: number;
  kind: string;
  x: number;
  y: number;
  holder: number | null;
}

export interface CommunitySnapshot {
  quarter: number;
  supplyPoint: number;
  /** 0 to 100. */
  influence: number;
  deeds: Record<string, number>;
}

export interface ISnapshotSource {
  subscribe(listener: (snapshot: Snapshot) => void): void;
}

// Mirrors the server's JsonCommandReader.
export type Command =
  | { type: 'setSpeed'; speed: number }
  | { type: 'assign'; person: number; route: number; resource: string; priority: number }
  | { type: 'deliver'; person: number; from?: number; to: number; resource: string; amount: number; priority: number }
  | { type: 'repair'; person: number; substation: number; priority: number }
  | { type: 'take'; person: number; vehicle: number; priority: number }
  | { type: 'leave'; person: number }
  | { type: 'unassign'; person: number; assignment: number };

export interface ICommandSender {
  send(command: Command): void;
}
