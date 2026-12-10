import { Container, Graphics, Sprite, type Renderer, type Texture } from 'pixi.js';
import type { ISnapshotSource, Snapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { IView, Viewport } from './view';

const TEXTURE_RADIUS = 16;

interface Person {
  sprite: Sprite;
  fromX: number;
  fromY: number;
  toX: number;
  toY: number;
}

/** Draws people, gliding between the two latest snapshots. */
export class PeopleView implements IView {
  readonly container = new Container();
  private readonly people = new Map<number, Person>();
  private readonly texture: Texture;
  private receivedAt = 0;
  private interval = 100;

  constructor(renderer: Renderer, source: ISnapshotSource) {
    this.texture = renderer.generateTexture(
      new Graphics()
        .circle(0, 0, TEXTURE_RADIUS).fill(theme.people.outline)
        .circle(0, 0, TEXTURE_RADIUS * 0.7).fill(theme.people.color));
    source.subscribe((snapshot) => this.receive(snapshot));
  }

  update(view: Viewport) {
    const t = Math.min(1, (performance.now() - this.receivedAt) / this.interval);
    const size = 2 * Math.max(theme.people.radiusMeters, theme.people.minRadiusPixels / view.scale);
    for (const p of this.people.values()) {
      p.sprite.position.set(p.fromX + (p.toX - p.fromX) * t, p.fromY + (p.toY - p.fromY) * t);
      p.sprite.setSize(size);
    }
  }

  private receive(snapshot: Snapshot) {
    const now = performance.now();
    if (this.receivedAt) this.interval = Math.min(500, now - this.receivedAt);
    this.receivedAt = now;

    const gone = new Set(this.people.keys());
    for (const [id, x, y] of snapshot.people) {
      gone.delete(id);
      const known = this.people.get(id);
      if (known) {
        known.fromX = known.sprite.x;
        known.fromY = known.sprite.y;
        known.toX = x;
        known.toY = y;
        continue;
      }
      const sprite = new Sprite(this.texture);
      sprite.anchor.set(0.5);
      sprite.position.set(x, y);
      this.container.addChild(sprite);
      this.people.set(id, { sprite, fromX: x, fromY: y, toX: x, toY: y });
    }
    for (const id of gone) {
      this.people.get(id)!.sprite.destroy();
      this.people.delete(id);
    }
  }
}
