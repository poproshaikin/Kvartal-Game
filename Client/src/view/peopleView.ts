import { Container, Graphics, Sprite, type Renderer, type Texture } from 'pixi.js';
import type { ISnapshotSource, Snapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { IView, Viewport } from './view';

const TEXTURE_RADIUS = 16;

type Side = 'crowd' | 'worker' | 'hostile';

interface Person {
  sprite: Sprite;
  side?: Side;
  fromX: number;
  fromY: number;
  toX: number;
  toY: number;
}

/** Draws people, gliding between the two latest snapshots. */
export class PeopleView implements IView {
  readonly container = new Container();
  private readonly crowd = new Container();
  // Our workers and hostiles are drawn above passers-by.
  private readonly notable = new Container();
  private readonly people = new Map<number, Person>();
  private readonly textures: Record<Side, Texture>;
  private receivedAt = 0;
  private interval = 100;

  constructor(renderer: Renderer, source: ISnapshotSource) {
    const dot = (color: number) => renderer.generateTexture(
      new Graphics()
        .circle(0, 0, TEXTURE_RADIUS).fill(theme.people.outline)
        .circle(0, 0, TEXTURE_RADIUS * 0.7).fill(color));
    this.textures = {
      crowd: dot(theme.people.color),
      worker: dot(theme.people.workerColor),
      hostile: dot(theme.people.hostileColor),
    };
    this.container.addChild(this.crowd, this.notable);
    source.subscribe((snapshot) => this.receive(snapshot));
  }

  /** Where the person is drawn right now. */
  positionOf(id: number) {
    return this.people.get(id)?.sprite.position;
  }

  update(view: Viewport) {
    const t = Math.min(1, (performance.now() - this.receivedAt) / this.interval);
    const size = 2 * Math.max(theme.people.radiusMeters, theme.people.minRadiusPixels / view.scale);
    for (const p of this.people.values()) {
      p.sprite.position.set(p.fromX + (p.toX - p.fromX) * t, p.fromY + (p.toY - p.fromY) * t);
      p.sprite.setSize(p.side === 'crowd' ? size : size * theme.people.workerSize);
    }
  }

  private receive(snapshot: Snapshot) {
    const now = performance.now();
    if (this.receivedAt) this.interval = Math.min(500, now - this.receivedAt);
    this.receivedAt = now;

    const workers = new Set(snapshot.workers.map((w) => w.id));
    const hostiles = new Set(snapshot.hostiles);
    const gone = new Set(this.people.keys());
    for (const [id, x, y] of snapshot.people) {
      gone.delete(id);
      const side: Side = workers.has(id) ? 'worker' : hostiles.has(id) ? 'hostile' : 'crowd';
      let person = this.people.get(id);
      if (!person) {
        const sprite = new Sprite();
        sprite.anchor.set(0.5);
        sprite.position.set(x, y);
        person = { sprite, fromX: x, fromY: y, toX: x, toY: y };
        this.people.set(id, person);
      }
      // A new person, or one who changed sides.
      if (person.side !== side) {
        person.side = side;
        person.sprite.texture = this.textures[side];
        (side === 'crowd' ? this.crowd : this.notable).addChild(person.sprite);
      }
      person.fromX = person.sprite.x;
      person.fromY = person.sprite.y;
      person.toX = x;
      person.toY = y;
    }
    for (const id of gone) {
      this.people.get(id)!.sprite.destroy();
      this.people.delete(id);
    }
  }
}
