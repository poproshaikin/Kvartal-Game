import { Container, Graphics, Text } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { CommunitySnapshot, ISnapshotSource, SiteSnapshot } from '../net/snapshot';
import { theme } from '../theme';
import { nameOf } from './siteName';
import type { IView, Viewport } from './view';

interface Marker {
  container: Container;
  label: Text;
}

/** Sites with their stock. Markers keep the same size on screen at any zoom. */
export class SitesView implements IView {
  readonly container = new Container();
  private readonly markers = new Map<number, Marker>();

  constructor(source: ISnapshotSource) {
    source.subscribe((snapshot) => {
      const sites = snapshot.sites
        // Substations are drawn by the power view.
        .filter((site) => site.kind !== 'substation');
      sites.forEach((site) => this.show(site, snapshot.communities.find((c) => c.supplyPoint === site.id)));

      // Posts can be removed.
      const present = new Set(sites.map((s) => s.id));
      for (const [id, marker] of this.markers) {
        if (present.has(id)) continue;
        marker.container.destroy({ children: true });
        this.markers.delete(id);
      }
    });
  }

  update(view: Viewport) {
    for (const marker of this.markers.values()) marker.container.scale.set(1 / view.scale);
  }

  private show(site: SiteSnapshot, community?: CommunitySnapshot) {
    let marker = this.markers.get(site.id);
    if (!marker) {
      const color = site.headquarters ? theme.sites.headquarters : theme.sites.other;
      const box = new Graphics().rect(-8, -8, 16, 16).fill(color).stroke({ width: 2, color: theme.sites.outline });
      const label = new Text({ style: theme.sites.label });
      label.anchor.set(0.5, 0);
      label.position.set(0, 12);
      const container = new Container();
      container.position.set(site.x, site.y);
      container.addChild(box, label);
      this.container.addChild(container);
      marker = { container, label };
      this.markers.set(site.id, marker);
    }

    const name = nameOf(site);
    const residents = site.residents === null ? [] : [uk.residents(site.residents)];
    const stock = Object.entries(site.stock).map(([id, amount]) => {
      const limit = site.capacity[id] === undefined ? '' : ` / ${site.capacity[id]}`;
      return `${uk.resources[id] ?? id} ${Math.floor(amount)}${limit}`;
    });
    const left = Object.entries(site.daysLeft).map(([id, days]) => uk.lasts(uk.resources[id] ?? id, days.toFixed(1)));
    const regard: string[] = [];
    if (community) {
      regard.push(uk.influence(community.influence.toFixed(1)));
      for (const [kind, points] of Object.entries(community.deeds)) {
        regard.push(`  ${uk.deeds[kind] ?? kind} ${points >= 0 ? '+' : ''}${points.toFixed(1)}`);
      }
    }
    const post = site.keep === null ? [] : [uk.postState(site.guarding ?? 0, site.keep)];
    marker.label.text = [name, ...post, ...residents, ...stock, ...left, ...regard].join('\n');
  }
}
