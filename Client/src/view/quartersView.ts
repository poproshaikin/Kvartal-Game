import { Container, Text } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { Quarter } from '../map/mapData';
import { TileLayer } from '../map/tileLayer';
import { theme } from '../theme';
import type { IView, Viewport } from './view';

// Creating a text is costly, so only a few appear per frame.
const NEW_LABELS_PER_FRAME = 10;

/** Quarter outlines, shaded by the number of residents, with the number itself. The K key hides them. */
export class QuartersView implements IView {
  readonly container = new Container();
  private readonly outlines: TileLayer<Quarter>;
  private readonly labels = new Container();
  private readonly texts = new Map<Quarter, Text>();
  private readonly inhabited: Quarter[];

  constructor(quarters: Quarter[], controls: HTMLElement) {
    this.outlines = new TileLayer<Quarter>({
      items: quarters,
      points: (q) => q.outer,
      draw: (g, items) =>
        items.forEach((q) => {
          const { color, maxAlpha, fullAt } = theme.quarters.fill;
          const alpha = maxAlpha * Math.min(1, q.pop / fullAt);
          g.poly(q.outer.flat()).fill({ color, alpha }).stroke(theme.quarters.outline);
        }),
      tileSize: 2000,
      minScale: theme.quarters.minScale,
    });
    this.inhabited = quarters.filter((q) => q.pop > 0);
    this.container.addChild(this.outlines.container, this.labels);
    const button = document.createElement('button');
    button.textContent = uk.population;
    button.className = 'active';
    controls.appendChild(button);
    const toggle = () => {
      this.container.visible = !this.container.visible;
      button.classList.toggle('active', this.container.visible);
    };
    button.addEventListener('click', () => {
      toggle();
      // Otherwise the space key would press the button again instead of pausing.
      button.blur();
    });
    window.addEventListener('keydown', (e) => {
      if (e.code === 'KeyK') toggle();
    });
  }

  update(view: Viewport) {
    if (!this.container.visible) return;
    this.outlines.update(view);
    this.labels.visible = view.scale >= theme.quarters.labelMinScale;
    if (!this.labels.visible) return;

    let budget = NEW_LABELS_PER_FRAME;
    for (const q of this.inhabited) {
      const seen = q.x >= view.left && q.x <= view.right && q.y >= view.top && q.y <= view.bottom;
      let text = this.texts.get(q);
      if (seen && !text && budget > 0) {
        budget--;
        text = new Text({ text: String(q.pop), style: theme.quarters.label });
        text.anchor.set(0.5);
        text.position.set(q.x, q.y);
        this.texts.set(q, text);
        this.labels.addChild(text);
      }
      if (!text) continue;
      text.visible = seen;
      text.scale.set(1 / view.scale);
    }
  }
}
