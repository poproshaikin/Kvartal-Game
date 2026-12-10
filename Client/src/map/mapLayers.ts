import type { Graphics } from 'pixi.js';
import { theme } from '../theme';
import type { IView } from '../view/view';
import type { Area, Building, MapData, Road } from './mapData';
import { TileLayer } from './tileLayer';

function drawPolygon(g: Graphics, shape: Area | Building, color: number) {
  g.poly(shape.outer.flat()).fill(color);
  for (const hole of shape.holes ?? []) g.poly(hole.flat()).cut();
}

function drawRoads(g: Graphics, roads: Road[]) {
  for (const road of roads) {
    const [first, ...rest] = road.line;
    g.moveTo(...first);
    for (const point of rest) g.lineTo(...point);
    g.stroke({
      width: road.width,
      color: theme.roads.colors[road.class] ?? theme.roads.unknown,
      cap: 'round',
      join: 'round',
    });
  }
}

function roadLayer(map: MapData, classes: string[], tileSize: number, minScale?: number) {
  return new TileLayer<Road>({
    items: map.roads.filter((r) => classes.includes(r.class)),
    points: (r) => r.line,
    draw: drawRoads,
    tileSize,
    minScale,
  });
}

/** Layers in drawing order. */
export function createMapLayers(map: MapData): IView[] {
  return [
    // Areas are sorted for drawing and overlap each other, so they stay in one tile to keep the order.
    new TileLayer<Area>({
      items: map.areas,
      points: (a) => a.outer,
      draw: (g, areas) => areas.forEach((a) => drawPolygon(g, a, theme.areas[a.kind] ?? theme.ground)),
      tileSize: Infinity,
    }),
    roadLayer(map, ['footway', 'steps'], 800, theme.roads.footwayMinScale),
    roadLayer(map, ['driveway'], 800, theme.roads.drivewayMinScale),
    roadLayer(map, ['street', 'main', 'arterial'], 2000),
    new TileLayer<Building>({
      items: map.buildings,
      points: (b) => b.outer,
      draw: (g, buildings) => buildings.forEach((b) => drawPolygon(g, b, theme.building.color)),
      tileSize: 800,
      minScale: theme.building.minScale,
    }),
  ];
}
