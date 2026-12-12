// Mirrors the server's JsonSnapshotSerializer.
export type PersonSnapshot = [id: number, x: number, y: number];

export interface SiteSnapshot {
  id: number;
  kind: string;
  x: number;
  y: number;
  headquarters: boolean;
  produces: string[];
  stock: Record<string, number>;
  capacity: Record<string, number>;
  daysLeft: Record<string, number>;
  residents: number | null;
  /** How far the repair is, 0 to 1; null if the site never was broken. */
  repair: number | null;
  /** What the repair needs; empty when nothing is left to repair. */
  needs: Record<string, number>;
  /** The quarters it lights. */
  lit: number[];
  /** Guard posts only: how many stand there now, and how many must stay. */
  guarding: number | null;
  keep: number | null;
}

export interface WorkerSnapshot {
  id: number;
  cargo: number;
  idle: string | null;
  repairing: boolean;
  onThreat: Reaction;
  danger: 'threatened' | 'fleeing' | 'fighting' | 'recovering' | 'moving' | 'holding' | 'attacking' | 'intercepting' | 'toPost' | 'onPost' | null;
  health: number;
  assignments: { id: number; priority: number; resource: string; route: number | null; from: number | null; to: number | null; amount: number | null; repair: number | null; vehicle: number | null; post: number | null; fromVehicle: number | null; toVehicle: number | null }[];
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
  vehicles: VehicleSnapshot[];
  /** Ids of other players' people. */
  hostiles: number[];
}

export type Reaction = 'Give' | 'Flee' | 'Fight';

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
  | { type: 'repair'; person: number; site: number; priority: number }
  | { type: 'take'; person: number; vehicle: number; priority: number }
  | { type: 'drive'; person: number; vehicle: number; site: number; priority: number }
  | { type: 'carry'; person: number; from?: number; fromVehicle?: number; to?: number; toVehicle?: number; resource: string; amount: number; priority: number }
  | { type: 'leave'; person: number }
  | { type: 'reaction'; person: number; reaction: Reaction }
  | { type: 'move'; people: number[]; x: number; y: number }
  | { type: 'attack'; people: number[]; target: number }
  | { type: 'run' | 'release'; people: number[] }
  | { type: 'placePost'; x: number; y: number }
  | { type: 'removePost'; site: number }
  | { type: 'keep'; site: number; keep: number }
  | { type: 'guard'; person: number; site: number; priority: number }
  | { type: 'unassign'; person: number; assignment: number };

export interface ICommandSender {
  send(command: Command): void;
}
