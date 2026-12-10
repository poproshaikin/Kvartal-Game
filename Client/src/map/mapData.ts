// The part of map.json the client draws, see maps/FORMAT.md. Coordinates are meters, y points down.
export type Point = [x: number, y: number];

export interface Area {
  kind: string;
  outer: Point[];
  holes?: Point[][];
}

export interface Road {
  class: string;
  width: number;
  line: Point[];
}

export interface Building {
  class: string;
  outer: Point[];
  holes?: Point[][];
}

export interface Quarter {
  id: number;
  /** A point inside the quarter. */
  x: number;
  y: number;
  pop: number;
  outer: Point[];
}

export interface Poi {
  kind: string;
  x: number;
  y: number;
  name?: string;
}

export interface MapData {
  attribution: string;
  pois: Poi[];
  quarters: Quarter[];
  areas: Area[];
  roads: Road[];
  buildings: Building[];
}

export async function loadMap(url: string): Promise<MapData> {
  // Always ask the server: otherwise the browser keeps showing an old map after it was rebuilt.
  const response = await fetch(url, { cache: 'no-cache' });
  if (!response.ok) throw new Error(`Map request failed: ${response.status}`);
  return response.json();
}
