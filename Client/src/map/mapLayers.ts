import type { Graphics } from 'pixi.js';
import type { IView } from '../view/view';
import type { Area, Building, MapData, Road } from './mapData';
import { TileLayer } from './tileLayer';

export const BACKGROUND = 0x1d2023;

const AREA_COLORS: Record<string, number> = {
  water: 0x1f3a52, forest: 0x1f3326, bushes: 0x24382a, park: 0x253a2b, grass: 0x27362a,
  sand: 0x4a4535, pitch: 0x2d4436, playground: 0x3d3a30, parking: 0x2b2e33,
  construction: 0x3a3530, offmap: 0x131517,
};
const BUILDING_COLOR = 0x4a4f57;
const ROAD_COLORS: Record<string, number> = {
  arterial: 0x8a8471, main: 0x77746a, street: 0x62625f, driveway: 0x4b4d4f, footway: 0x44474a, steps: 0x44474a,
};
const MINOR_ROADS = new Set(['driveway', 'footway', 'steps']);

function drawPolygon(g: Graphics, shape: Area | Building, color: number) {
  g.poly(shape.outer.flat()).fill(color);
  for (const hole of shape.holes ?? []) g.poly(hole.flat()).cut();
}

function drawRoads(g: Graphics, roads: Road[]) {
  for (const road of roads) {
    const [first, ...rest] = road.line;
    g.moveTo(...first);
    for (const point of rest) g.lineTo(...point);
    g.stroke({ width: road.width, color: ROAD_COLORS[road.class] ?? 0x55575a, cap: 'round', join: 'round' });
  }
}

/** Layers in drawing order. */
export function createMapLayers(map: MapData): IView[] {
  return [
    // Areas are sorted for drawing and overlap each other, so they stay in one tile to keep the order.
    new TileLayer<Area>({
      items: map.areas,
      points: (a) => a.outer,
      draw: (g, areas) => areas.forEach((a) => drawPolygon(g, a, AREA_COLORS[a.kind] ?? BACKGROUND)),
      tileSize: Infinity,
    }),
    new TileLayer<Road>({
      items: map.roads.filter((r) => MINOR_ROADS.has(r.class)),
      points: (r) => r.line,
      draw: drawRoads,
      tileSize: 800,
      minScale: 0.2,
    }),
    new TileLayer<Road>({
      items: map.roads.filter((r) => !MINOR_ROADS.has(r.class)),
      points: (r) => r.line,
      draw: drawRoads,
      tileSize: 2000,
    }),
    new TileLayer<Building>({
      items: map.buildings,
      points: (b) => b.outer,
      draw: (g, buildings) => buildings.forEach((b) => drawPolygon(g, b, BUILDING_COLOR)),
      tileSize: 800,
      minScale: 0.12,
    }),
  ];
}
