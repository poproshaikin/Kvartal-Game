import { Container, Graphics, Sprite, type Renderer, type Texture } from 'pixi.js';
import type { ISnapshotSource, Snapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { IView, Viewport } from './view';

const TEXTURE_RADIUS = 16;

interface Person {
  sprite: Sprite;
  worker: boolean;
  fromX: number;
  fromY: number;
  toX: number;
  toY: number;
}

/** Draws people, gliding between the two latest snapshots. */
export class PeopleView implements IView {
  readonly container = new Container();
  private readonly crowd = new Container();
  // Our workers are drawn above passers-by.
  private readonly workers = new Container();
  private readonly people = new Map<number, Person>();
  private readonly crowdTexture: Texture;
  private readonly workerTexture: Texture;
  private receivedAt = 0;
  private interval = 100;

  constructor(renderer: Renderer, source: ISnapshotSource) {
    const dot = (color: number) => renderer.generateTexture(
      new Graphics()
        .circle(0, 0, TEXTURE_RADIUS).fill(theme.people.outline)
        .circle(0, 0, TEXTURE_RADIUS * 0.7).fill(color));
    this.crowdTexture = dot(theme.people.color);
    this.workerTexture = dot(theme.people.workerColor);
    this.container.addChild(this.crowd, this.workers);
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
      p.sprite.setSize(p.worker ? size * theme.people.workerSize : size);
    }
  }

  private receive(snapshot: Snapshot) {
    const now = performance.now();
    if (this.receivedAt) this.interval = Math.min(500, now - this.receivedAt);
    this.receivedAt = now;

    const workers = new Set(snapshot.workers.map((w) => w.id));
    const gone = new Set(this.people.keys());
    for (const [id, x, y] of snapshot.people) {
      gone.delete(id);
      const worker = workers.has(id);
      let person = this.people.get(id);
      if (!person) {
        const sprite = new Sprite();
        sprite.anchor.set(0.5);
        sprite.position.set(x, y);
        person = { sprite, worker: !worker, fromX: x, fromY: y, toX: x, toY: y };
        this.people.set(id, person);
      }
      // A new person, or one who got or lost assignments.
      if (person.worker !== worker) {
        person.worker = worker;
        person.sprite.texture = worker ? this.workerTexture : this.crowdTexture;
        (worker ? this.workers : this.crowd).addChild(person.sprite);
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
