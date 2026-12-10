import type { Graphics } from 'pixi.js';
import { theme } from '../theme';
import type { IView } from '../view/view';
import type { Area, Building, MapData, Road } from './mapData';
import { TileLayer } from './tileLayer';

function drawPolygon(g: Graphics, shape: Area | Building, color: number) {
  g.poly(shape.outer.flat()).fill(color);
  for (const hole of shape.holes ?? []) g.poly(hole.flat()).cut();
}

function drawBuildings(g: Graphics, buildings: Building[]) {
  const { roofs, unknown, outline } = theme.buildings;
  for (const b of buildings) {
    drawPolygon(g, b, roofs[b.class] ?? unknown);
    g.poly(b.outer.flat()).stroke(outline);
  }
}

function strokeRoad(g: Graphics, road: Road, width: number, color: number) {
  const [first, ...rest] = road.line;
  g.moveTo(...first);
  for (const point of rest) g.lineTo(...point);
  g.stroke({ width, color, cap: 'round', join: 'round' });
}

const roadStyle = (road: Road) => theme.roads.classes[road.class] ?? theme.roads.unknown;

function drawSurfaces(g: Graphics, roads: Road[]) {
  for (const r of roads) strokeRoad(g, r, r.width, roadStyle(r).color);
}

function drawKerbs(g: Graphics, roads: Road[]) {
  for (const r of roads) strokeRoad(g, r, r.width + roadStyle(r).kerbWidth, roadStyle(r).kerb);
}

/** Layers in drawing order. */
export function createMapLayers(map: MapData): IView[] {
  // Less important roads first, so the bigger ones lie on top.
  const groups = [
    { classes: ['footway', 'steps'], tileSize: 800, minScale: theme.roads.footwayMinScale },
    { classes: ['driveway'], tileSize: 800, minScale: theme.roads.drivewayMinScale },
    { classes: ['street', 'main', 'arterial'], tileSize: 2000, minScale: 0 },
  ].map((group) => ({ ...group, items: map.roads.filter((r) => group.classes.includes(r.class)) }));

  const roadLayer = (items: Road[], draw: typeof drawKerbs, tileSize: number, minScale: number) =>
    new TileLayer<Road>({ items, points: (r) => r.line, draw, tileSize, minScale });

  return [
    // Areas are sorted for drawing and overlap each other, so they stay in one tile to keep the order.
    new TileLayer<Area>({
      items: map.areas,
      points: (a) => a.outer,
      draw: (g, areas) => areas.forEach((a) => drawPolygon(g, a, theme.areas[a.kind] ?? theme.ground)),
      tileSize: Infinity,
    }),
    // All kerbs go under all surfaces, so junctions merge cleanly.
    ...groups.map((g) => roadLayer(g.items, drawKerbs, 800, Math.max(g.minScale, theme.roads.kerbMinScale))),
    ...groups.map((g) => roadLayer(g.items, drawSurfaces, g.tileSize, g.minScale)),
    new TileLayer<Building>({
      items: map.buildings,
      points: (b) => b.outer,
      draw: drawBuildings,
      tileSize: 800,
      minScale: theme.buildings.minScale,
    }),
  ];
}
