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
  /** Where they are now; the sprite may be drawn aside, to be seen in a bunch. */
  x: number;
  y: number;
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
    const notable: Person[] = [];
    for (const p of this.people.values()) {
      p.x = p.fromX + (p.toX - p.fromX) * t;
      p.y = p.fromY + (p.toY - p.fromY) * t;
      p.sprite.position.set(p.x, p.y);
      p.sprite.setSize(p.side === 'crowd' ? size : size * theme.people.workerSize);
      if (p.side !== 'crowd') notable.push(p);
    }
    this.fanOut(notable, size * theme.people.workerSize);
  }

  /** Ours and hostiles standing on one spot are drawn in a ring, so each is seen and can be clicked. */
  private fanOut(people: Person[], dot: number) {
    const bunches: Person[][] = [];
    for (const p of people) {
      const bunch = bunches.find((b) => Math.hypot(b[0].x - p.x, b[0].y - p.y) < dot * 0.7);
      if (bunch) bunch.push(p);
      else bunches.push([p]);
    }
    for (const bunch of bunches) {
      if (bunch.length < 2) continue;
      // Wide enough for neighbours in the ring not to cover each other.
      const radius = dot * Math.max(0.55, bunch.length / 6);
      bunch.forEach((p, i) => {
        const angle = (2 * Math.PI * i) / bunch.length;
        p.sprite.position.set(bunch[0].x + Math.cos(angle) * radius, bunch[0].y + Math.sin(angle) * radius);
      });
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
        person = { sprite, fromX: x, fromY: y, toX: x, toY: y, x, y };
        this.people.set(id, person);
      }
      // A new person, or one who changed sides.
      if (person.side !== side) {
        person.side = side;
        person.sprite.texture = this.textures[side];
        (side === 'crowd' ? this.crowd : this.notable).addChild(person.sprite);
      }
      person.fromX = person.x;
      person.fromY = person.y;
      person.toX = x;
      person.toY = y;
    }
    for (const id of gone) {
      this.people.get(id)!.sprite.destroy();
      this.people.delete(id);
    }
  }
}
