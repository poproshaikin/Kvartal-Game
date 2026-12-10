import { Container, Graphics } from 'pixi.js';
import type { IView, Viewport } from '../view/view';
import type { Point } from './mapData';

interface Tile<T> {
  items: T[];
  left: number;
  top: number;
  right: number;
  bottom: number;
  graphics?: Graphics;
}

export interface TileLayerOptions<T> {
  items: T[];
  points: (item: T) => Point[];
  draw: (graphics: Graphics, items: T[]) => void;
  /** Side of a tile, meters. */
  tileSize: number;
  /** Hidden when zoomed out further than this, pixels per meter. */
  minScale?: number;
}

// Building geometry may take this long per frame, so that panning never stalls.
const BUILD_BUDGET_MS = 4;

/** Static geometry split into tiles: built when first seen, hidden when off screen. */
export class TileLayer<T> implements IView {
  readonly container = new Container();
  private readonly tiles: Tile<T>[];

  constructor(private readonly options: TileLayerOptions<T>) {
    const byCell = new Map<string, Tile<T>>();
    for (const item of options.items) {
      const points = options.points(item);
      const [x, y] = points[0];
      const key = `${Math.floor(x / options.tileSize)},${Math.floor(y / options.tileSize)}`;
      let tile = byCell.get(key);
      if (!tile) {
        tile = { items: [], left: x, top: y, right: x, bottom: y };
        byCell.set(key, tile);
      }
      tile.items.push(item);
      // Items may stick out of their cell, so the tile keeps its real bounds.
      for (const [px, py] of points) {
        tile.left = Math.min(tile.left, px);
        tile.top = Math.min(tile.top, py);
        tile.right = Math.max(tile.right, px);
        tile.bottom = Math.max(tile.bottom, py);
      }
    }
    this.tiles = [...byCell.values()];
  }

  update(view: Viewport) {
    this.container.visible = view.scale >= (this.options.minScale ?? 0);
    if (!this.container.visible) return;

    const deadline = performance.now() + BUILD_BUDGET_MS;
    for (const tile of this.tiles) {
      const seen = tile.right >= view.left && tile.left <= view.right
        && tile.bottom >= view.top && tile.top <= view.bottom;
      if (seen && !tile.graphics && performance.now() < deadline) {
        tile.graphics = new Graphics();
        this.options.draw(tile.graphics, tile.items);
        this.container.addChild(tile.graphics);
      }
      if (tile.graphics) tile.graphics.visible = seen;
    }
  }
}
