import { Container, Graphics } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { Command, ICommandSender, ISnapshotSource, SiteSnapshot, Snapshot, WorkerSnapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { Camera } from './camera';
import type { PeopleView } from './peopleView';
import type { PowerView } from './powerView';
import { nameOf } from './siteName';
import type { VehiclesView } from './vehiclesView';
import type { IView, Viewport } from './view';

const CLICK_RADIUS_PIXELS = 12;
const ONE_OFF_AMOUNT = 20;
const NEXT_REACTION = { Give: 'Flee', Flee: 'Fight', Fight: 'Give' } as const;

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
    private readonly power: PowerView,
    private readonly vehicles: VehiclesView,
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
    const previous = this.selected;
    // With a person selected, clicking a standing cart sends them to take it.
    const vehicle = this.vehicles.freeAt(x, y, best);
    if (previous !== undefined && vehicle !== undefined) {
      this.sender.send({ type: 'take', person: previous, vehicle, priority: 1 });
      return;
    }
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
    // With a person selected, clicking a broken substation sends them to repair it.
    const substation = this.power.brokenAt(x, y, CLICK_RADIUS_PIXELS / scale);
    if (this.selected === undefined && previous !== undefined && substation !== undefined) {
      this.selected = previous;
      this.sender.send({ type: 'repair', person: previous, site: substation, priority: 1 });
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
    const title = `${uk.worker} ${index + 1}, ${uk.health} ${Math.ceil(worker.health)}`;
    const status = this.status(worker);
    const rows = worker.assignments.map((a) => ({ id: a.id, text: this.describe(snapshot, a) }));
    const offers = this.offers(snapshot, worker.id);

    const pushing = this.vehicles.heldBy(worker.id) !== undefined;

    const content = JSON.stringify([worker.id, title, status, rows, offers, pushing, worker.onThreat]);
    if (content === this.shown) return;
    this.shown = content;

    this.element.replaceChildren(
      line(title),
      line(status),
      // Clicking goes round the choices.
      this.button(uk.onThreat[worker.onThreat], {
        type: 'reaction',
        person: worker.id,
        reaction: NEXT_REACTION[worker.onThreat],
      }),
      ...rows.map((row) => {
        const div = line(row.text);
        div.append(this.button('✕', { type: 'unassign', person: worker.id, assignment: row.id }));
        return div;
      }),
      ...offers.map((offer) => this.button(`+ ${offer.text}`, offer.command)),
      ...(pushing ? [this.button(uk.leaveCart, { type: 'leave', person: worker.id })] : [line(uk.takeHint)]),
      line(uk.repairHint),
    );
  }

  private status(worker: WorkerSnapshot) {
    if (worker.danger) return uk.danger[worker.danger];
    if (worker.idle) return uk.idle[worker.idle] ?? worker.idle;
    if (worker.repairing) return uk.repairing;
    return worker.cargo > 0 ? `${uk.carries} ${Math.round(worker.cargo)}` : uk.walking;
  }

  private describe(snapshot: Snapshot, a: WorkerSnapshot['assignments'][number]) {
    if (a.vehicle !== null) return uk.takeCart;
    if (a.repair !== null) return uk.repair(this.power.nameOf(a.repair));
    const resource = uk.resources[a.resource] ?? a.resource;
    const route = snapshot.routes.find((r) => r.id === a.route);
    if (route) return uk.haul(resource, siteName(snapshot, route.from), siteName(snapshot, route.to));
    const amount = Math.ceil(a.amount ?? 0);
    if (a.from !== null) return uk.take(resource, amount, siteName(snapshot, a.from), siteName(snapshot, a.to));
    return uk.deliver(resource, amount, siteName(snapshot, a.to));
  }

  /** What can be ordered: hauling along every route, and one delivery to its destination. */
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
        offers.push({
          text: uk.deliver(name, ONE_OFF_AMOUNT, siteName(snapshot, route.to)),
          command: { type: 'deliver', person, to: route.to, resource, amount: ONE_OFF_AMOUNT, priority: 1 },
        });
      }
    }
    // Taking from a community, to the headquarters.
    const home = snapshot.sites.find((s) => s.headquarters);
    for (const community of snapshot.communities) {
      const point = snapshot.sites.find((s) => s.id === community.supplyPoint);
      if (!home || !point) continue;
      // By capacity, so the buttons do not come and go with the stock.
      for (const resource of Object.keys(point.capacity)) {
        offers.push({
          text: uk.take(uk.resources[resource] ?? resource, ONE_OFF_AMOUNT, nameOf(point), nameOf(home)),
          command: { type: 'deliver', person, from: point.id, to: home.id, resource, amount: ONE_OFF_AMOUNT, priority: 1 },
        });
      }
    }
    // Taking back from a lair, or off a body.
    for (const site of snapshot.sites) {
      if (!home || (site.kind !== 'lair' && site.kind !== 'body')) continue;
      for (const [resource, amount] of Object.entries(site.stock)) {
        if (amount < 1) continue;
        const portion = Math.min(ONE_OFF_AMOUNT, Math.floor(amount));
        offers.push({
          text: uk.take(uk.resources[resource] ?? resource, portion, nameOf(site), nameOf(home)),
          command: { type: 'deliver', person, from: site.id, to: home.id, resource, amount: portion, priority: 1 },
        });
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
  return site ? nameOf(site) : uk.nearest;
}
