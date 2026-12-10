import { Container, Graphics, Text } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { MapData, Point, Poi, Quarter } from '../map/mapData';
import type { ISnapshotSource, Snapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { IView, Viewport } from './view';

// Mirrors the server's PowerGridLoader.FirstSiteId.
const FIRST_SITE_ID = 1000;

/** Substations, and lights in the windows of the quarters the working ones supply. */
export class PowerView implements IView {
  readonly container = new Container();
  private readonly lights = new Graphics();
  private readonly markers = new Graphics();
  private readonly labels = new Container();
  // Same order as on the server: a site id is FIRST_SITE_ID plus the index here.
  private readonly substations: Poi[];
  private working = new Set<number>();
  private drawn = '';
  private litKey = '';

  constructor(private readonly map: MapData, source: ISnapshotSource) {
    this.substations = map.pois.filter((p) => p.kind === 'substation');
    this.container.addChild(this.lights, this.markers, this.labels);
    this.drawMarkers();
    source.subscribe((snapshot) => this.show(snapshot));
  }

  update(view: Viewport) {
    const near = view.scale >= theme.power.minScale;
    this.markers.visible = near;
    this.labels.visible = near;
    for (const label of this.labels.children) label.scale.set(1 / view.scale);
  }

  /** The site id of the broken substation at this point, if any. */
  brokenAt(x: number, y: number, radius: number): number | undefined {
    const reach = Math.max(radius, theme.power.size);
    const index = this.substations.findIndex((s) => Math.hypot(s.x - x, s.y - y) <= reach);
    return index < 0 || this.working.has(index) ? undefined : FIRST_SITE_ID + index;
  }

  nameOf(site: number) {
    return this.substations[site - FIRST_SITE_ID]?.name ?? uk.kinds.substation;
  }

  private show(snapshot: Snapshot) {
    const touched = snapshot.sites.filter((s) => s.kind === 'substation');
    // Substation index, percent repaired, and what to say while it is not.
    const state = touched.map((s): [number, number, string] => {
      const percent = Math.floor((s.repair ?? 1) * 100);
      const brought = Object.entries(s.needs).map(([id, need]) =>
        uk.brought(uk.resources[id] ?? id, Math.floor(s.stock[id] ?? 0), need),
      );
      const text = percent > 0 ? `${percent}%` : brought.join('\n');
      return [s.id - FIRST_SITE_ID, percent, text];
    });
    const key = JSON.stringify(state);
    if (key === this.drawn) return;
    this.drawn = key;

    this.working = new Set(state.filter(([, percent]) => percent >= 100).map(([id]) => id));
    this.drawMarkers();

    this.labels.removeChildren().forEach((label) => label.destroy());
    for (const [id, , text] of state.filter(([, percent]) => percent < 100)) {
      const label = new Text({ text, style: theme.sites.label });
      label.anchor.set(0.5, 1);
      label.position.set(this.substations[id].x, this.substations[id].y - theme.power.size);
      this.labels.addChild(label);
    }

    const lit = touched.flatMap((s) => s.lit);
    const litKey = lit.join();
    if (litKey === this.litKey) return;
    this.litKey = litKey;
    this.drawLights(this.map.quarters.filter((q) => lit.includes(q.id)));
  }

  private drawMarkers() {
    const { size, broken, working, outline } = theme.power;
    this.markers.clear();
    this.substations.forEach((s, id) => {
      this.markers
        .rect(s.x - size / 2, s.y - size / 2, size, size)
        .fill(this.working.has(id) ? working : broken)
        .stroke({ width: size / 6, color: outline });
    });
  }

  private drawLights(quarters: Quarter[]) {
    this.lights.clear();
    for (const quarter of quarters) {
      const xs = quarter.outer.map((p) => p[0]);
      const ys = quarter.outer.map((p) => p[1]);
      const [left, right, top, bottom] = [Math.min(...xs), Math.max(...xs), Math.min(...ys), Math.max(...ys)];
      this.lights.poly(quarter.outer.flat()).fill(theme.power.glow);
      for (const building of this.map.buildings) {
        const [x, y] = building.outer[0];
        if (x < left || x > right || y < top || y > bottom || !inside(building.outer[0], quarter.outer)) continue;
        if (theme.power.dark.includes(building.class)) continue;
        this.lights.poly(building.outer.flat()).fill(theme.power.window);
      }
    }
  }
}

// Ray casting: an odd number of edges to the right means the point is inside.
function inside([x, y]: Point, polygon: Point[]) {
  let result = false;
  for (let i = 0, j = polygon.length - 1; i < polygon.length; j = i++) {
    const [xi, yi] = polygon[i];
    const [xj, yj] = polygon[j];
    if (yi > y !== yj > y && x < ((xj - xi) * (y - yi)) / (yj - yi) + xi) result = !result;
  }
  return result;
}
