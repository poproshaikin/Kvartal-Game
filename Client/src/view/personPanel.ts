import { Container, Graphics } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { Command, ICommandSender, ISnapshotSource, SiteSnapshot, Snapshot, WorkerSnapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { Camera } from './camera';
import type { PeopleView } from './peopleView';
import type { IView, Viewport } from './view';

const CLICK_RADIUS_PIXELS = 12;
const ONE_OFF_AMOUNT = 20;

/** Click one of your people to see and change their assignments. Also draws the selection ring. */
export class PersonPanel implements IView {
  readonly container = new Container();
  private readonly ring = new Graphics().circle(0, 0, 11).stroke({ width: 2, color: theme.people.selection });
  private selected?: number;
  private snapshot?: Snapshot;
  // The panel is rebuilt only when its content changes, otherwise clicks on buttons would get lost.
  private shown = '';

  constructor(
    private readonly element: HTMLElement,
    private readonly people: PeopleView,
    camera: Camera,
    source: ISnapshotSource,
    private readonly sender: ICommandSender,
  ) {
    this.container.addChild(this.ring);
    source.subscribe((snapshot) => {
      this.snapshot = snapshot;
      this.render();
    });
    camera.onClick((x, y, scale) => this.select(x, y, scale));
    window.addEventListener('keydown', (e) => {
      if (e.code !== 'Escape') return;
      this.selected = undefined;
      this.render();
    });
  }

  update(view: Viewport) {
    const position = this.selected === undefined ? undefined : this.people.positionOf(this.selected);
    this.ring.visible = position !== undefined;
    if (!position) return;
    this.ring.position.copyFrom(position);
    this.ring.scale.set(1 / view.scale);
  }

  private select(x: number, y: number, scale: number) {
    let best = CLICK_RADIUS_PIXELS / scale;
    this.selected = undefined;
    for (const worker of this.snapshot?.workers ?? []) {
      const position = this.people.positionOf(worker.id);
      if (!position) continue;
      const distance = Math.hypot(position.x - x, position.y - y);
      if (distance <= best) {
        best = distance;
        this.selected = worker.id;
      }
    }
    this.render();
  }

  private render() {
    const snapshot = this.snapshot;
    const index = snapshot?.workers.findIndex((w) => w.id === this.selected) ?? -1;
    this.element.hidden = index < 0;
    if (!snapshot || index < 0) {
      this.shown = '';
      return;
    }

    const worker = snapshot.workers[index];
    const title = `${uk.worker} ${index + 1}`;
    const status = this.status(worker);
    const rows = worker.assignments.map((a) => ({ id: a.id, text: this.describe(snapshot, a) }));
    const offers = this.offers(snapshot, worker.id);

    const content = JSON.stringify([worker.id, status, rows, offers]);
    if (content === this.shown) return;
    this.shown = content;

    this.element.replaceChildren(
      line(title),
      line(status),
      ...rows.map((row) => {
        const div = line(row.text);
        div.append(this.button('✕', { type: 'unassign', person: worker.id, assignment: row.id }));
        return div;
      }),
      ...offers.map((offer) => this.button(`+ ${offer.text}`, offer.command)),
    );
  }

  private status(worker: WorkerSnapshot) {
    if (worker.idle) return uk.idle[worker.idle] ?? worker.idle;
    return worker.cargo > 0 ? `${uk.carries} ${Math.round(worker.cargo)}` : uk.walking;
  }

  private describe(snapshot: Snapshot, a: WorkerSnapshot['assignments'][number]) {
    const resource = uk.resources[a.resource] ?? a.resource;
    const route = snapshot.routes.find((r) => r.id === a.route);
    if (route) return uk.haul(resource, siteName(snapshot, route.from), siteName(snapshot, route.to));
    return uk.deliver(resource, Math.ceil(a.amount ?? 0), siteName(snapshot, a.to));
  }

  /** What can be ordered: hauling along every route, and one delivery to each headquarters. */
  private offers(snapshot: Snapshot, person: number): { text: string; command: Command }[] {
    const offers: { text: string; command: Command }[] = [];
    for (const route of snapshot.routes) {
      const from = snapshot.sites.find((s) => s.id === route.from);
      for (const resource of from?.produces ?? []) {
        const name = uk.resources[resource] ?? resource;
        offers.push({
          text: uk.haul(name, siteName(snapshot, route.from), siteName(snapshot, route.to)),
          command: { type: 'assign', person, route: route.id, resource, priority: 1 },
        });
        for (const home of snapshot.sites.filter((s) => s.headquarters)) {
          offers.push({
            text: uk.deliver(name, ONE_OFF_AMOUNT, siteName(snapshot, home.id)),
            command: { type: 'deliver', person, to: home.id, resource, amount: ONE_OFF_AMOUNT, priority: 1 },
          });
        }
      }
    }
    return offers;
  }

  private button(text: string, command: Command) {
    const button = document.createElement('button');
    button.textContent = text;
    // Keeps the focus away, so that space still pauses.
    button.addEventListener('mousedown', (e) => e.preventDefault());
    button.addEventListener('click', () => this.sender.send(command));
    return button;
  }
}

function line(text: string) {
  const div = document.createElement('div');
  div.textContent = text;
  return div;
}

export function siteName(snapshot: Snapshot, id: number | null) {
  const site: SiteSnapshot | undefined = snapshot.sites.find((s) => s.id === id);
  if (!site) return uk.nearest;
  return site.headquarters ? uk.headquarters : site.produces.includes('water') ? uk.pump : uk.site;
}
