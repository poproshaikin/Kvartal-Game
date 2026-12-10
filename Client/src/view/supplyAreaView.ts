import { Container, Graphics } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { ISnapshotSource } from '../net/snapshot';
import { theme } from '../theme';
import { LayerToggle } from './layerToggle';
import type { IView } from './view';

// Mirrors the server's SupplyArea: segments are x1, y1, x2, y2 repeated.
interface SupplyArea {
  site: number;
  segments: number[];
}

/** Highlights the streets that headquarters supply. */
export class SupplyAreaView implements IView {
  readonly container = new Container();
  private readonly graphics = new Graphics();
  private version = 0;

  constructor(source: ISnapshotSource, controls: HTMLElement) {
    new LayerToggle(this.container, controls, uk.supplyArea, 'KeyR');
    this.container.addChild(this.graphics);
    this.container.alpha = theme.supplyArea.alpha;
    source.subscribe((snapshot) => {
      if (snapshot.areaVersion === this.version) return;
      this.version = snapshot.areaVersion;
      void this.load();
    });
  }

  update() {}

  private async load() {
    const response = await fetch('/areas');
    if (!response.ok) return;
    const areas: SupplyArea[] = await response.json();
    this.graphics.clear();
    for (const { segments } of areas) {
      for (let i = 0; i < segments.length; i += 4) {
        this.graphics.moveTo(segments[i], segments[i + 1]).lineTo(segments[i + 2], segments[i + 3]);
      }
    }
    this.graphics.stroke({ width: theme.supplyArea.width, color: theme.supplyArea.color, cap: 'round' });
  }
}
