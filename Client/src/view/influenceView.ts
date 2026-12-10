import { Container, Graphics } from 'pixi.js';
import type { Quarter } from '../map/mapData';
import type { ISnapshotSource } from '../net/snapshot';
import { theme } from '../theme';
import type { IView } from './view';

/** Quarters where the player has influence turn the player's color, the more the stronger. */
export class InfluenceView implements IView {
  readonly container = new Container();
  private readonly graphics = new Graphics();
  private drawn = '';

  constructor(quarters: Quarter[], source: ISnapshotSource) {
    this.container.addChild(this.graphics);
    const byId = new Map(quarters.map((q) => [q.id, q]));
    source.subscribe((snapshot) => {
      // Redrawn only when a whole percent changes.
      const shown = snapshot.communities
        .map((c) => [c.quarter, Math.ceil(c.influence)])
        .filter(([, percent]) => percent > 0);
      const key = JSON.stringify(shown);
      if (key === this.drawn) return;
      this.drawn = key;

      const { color, minAlpha, maxAlpha } = theme.influence;
      this.graphics.clear();
      for (const [id, percent] of shown) {
        const alpha = minAlpha + ((maxAlpha - minAlpha) * percent) / 100;
        this.graphics.poly(byId.get(id)!.outer.flat()).fill({ color, alpha });
      }
    });
  }

  update() {}
}
