import { Container, Graphics } from 'pixi.js';
import { uk } from '../i18n/uk';
import type { Command, ICommandSender, ISnapshotSource, SiteSnapshot, Snapshot, WorkerSnapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { Box, Camera } from './camera';
import type { PeopleView } from './peopleView';
import type { PowerView } from './powerView';
import { nameOf } from './siteName';
import type { VehiclesView } from './vehiclesView';
import type { IView, Viewport } from './view';

const CLICK_RADIUS_PIXELS = 12;
const ONE_OFF_AMOUNT = 20;
const MAX_KEEP = 3;
const NEXT_REACTION = { Give: 'Flee', Flee: 'Fight', Fight: 'Give' } as const;

/**
 * Selecting your people (click or box), their assignments and direct orders (right click, X, V).
 * Also draws the selection rings and the box.
 */
export class PersonPanel implements IView {
  readonly container = new Container();
  private readonly rings = new Container();
  private readonly boxShape = new Graphics();
  private box?: Box;
  private selected: number[] = [];
  // After P the next click places or removes a post.
  private placing = false;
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
    this.container.addChild(this.boxShape, this.rings);
    source.subscribe((snapshot) => {
      this.snapshot = snapshot;
      // The dead drop out of the selection.
      this.selected = this.selected.filter((id) => snapshot.workers.some((w) => w.id === id));
      this.render();
    });
    camera.onClick((x, y, scale) => this.select(x, y, scale));
    camera.onRightClick((x, y, scale) => this.order(x, y, scale));
    camera.onBox((box, done) => {
      this.box = done ? undefined : box;
      if (done) this.selectInside(box);
    });
    window.addEventListener('keydown', (e) => {
      if (e.code === 'Escape') {
        this.selected = [];
        this.placing = false;
        this.render();
      } else if (e.code === 'KeyP') {
        this.placing = !this.placing;
        this.render();
      } else if (this.selected.length > 0 && (e.code === 'KeyX' || e.code === 'KeyV')) {
        this.sender.send({ type: e.code === 'KeyX' ? 'run' : 'release', people: this.selected });
      }
    });
  }

  update(view: Viewport) {
    while (this.rings.children.length < this.selected.length) {
      this.rings.addChild(new Graphics().circle(0, 0, 11).stroke({ width: 2, color: theme.people.selection }));
    }
    this.rings.children.forEach((ring, i) => {
      const position = i < this.selected.length ? this.people.positionOf(this.selected[i]) : undefined;
      ring.visible = position !== undefined;
      if (!position) return;
      ring.position.copyFrom(position);
      ring.scale.set(1 / view.scale);
    });

    this.boxShape.clear();
    if (this.box) {
      const { left, top, right, bottom } = this.box;
      this.boxShape
        .rect(left, top, right - left, bottom - top)
        .fill({ color: theme.people.selection, alpha: 0.12 })
        .stroke({ width: 1 / view.scale, color: theme.people.selection });
    }
  }

  private selectInside(box: Box) {
    this.selected = (this.snapshot?.workers ?? [])
      .filter((worker) => {
        const p = this.people.positionOf(worker.id);
        return p && p.x >= box.left && p.x <= box.right && p.y >= box.top && p.y <= box.bottom;
      })
      .map((worker) => worker.id);
    this.render();
  }

  /** Right click: attack a stranger under the cursor, otherwise walk there. */
  private order(x: number, y: number, scale: number) {
    if (this.selected.length === 0) return;
    const target = this.nearest(this.snapshot?.hostiles ?? [], x, y, CLICK_RADIUS_PIXELS / scale);
    this.sender.send(
      target === undefined
        ? { type: 'move', people: this.selected, x, y }
        : { type: 'attack', people: this.selected, target },
    );
  }

  private nearest(ids: number[], x: number, y: number, best: number) {
    let found: number | undefined;
    for (const id of ids) {
      const position = this.people.positionOf(id);
      if (!position) continue;
      const distance = Math.hypot(position.x - x, position.y - y);
      if (distance <= best) {
        best = distance;
        found = id;
      }
    }
    return found;
  }

  private select(x: number, y: number, scale: number) {
    const best = CLICK_RADIUS_PIXELS / scale;
    const post = this.snapshot?.sites.find((s) => s.keep !== null && Math.hypot(s.x - x, s.y - y) <= best);
    if (this.placing) {
      this.placing = false;
      this.sender.send(post ? { type: 'removePost', site: post.id } : { type: 'placePost', x, y });
      this.render();
      return;
    }
    // A post: with people selected they are assigned to it, otherwise it changes how many must stay.
    if (post && this.nearest(this.selected, x, y, best) === undefined) {
      for (const person of this.selected) {
        // Below other work, so that a guard still goes for water when it is needed.
        this.sender.send({ type: 'guard', person, site: post.id, priority: 2 });
      }
      if (this.selected.length === 0) {
        this.sender.send({ type: 'keep', site: post.id, keep: (post.keep! + 1) % (MAX_KEEP + 1) });
      }
      return;
    }
    const previous = this.selected.length === 1 ? this.selected[0] : undefined;
    // With a person selected, clicking a standing cart sends them to take it.
    const vehicle = this.vehicles.freeAt(x, y, best);
    if (previous !== undefined && vehicle !== undefined) {
      this.sender.send({ type: 'take', person: previous, vehicle, priority: 1 });
      return;
    }
    const workers = (this.snapshot?.workers ?? []).map((w) => w.id);
    const clicked = this.nearest(workers, x, y, best);
    this.selected = clicked === undefined ? [] : [clicked];
    // With a person selected, clicking a broken substation sends them to repair it.
    const substation = this.power.brokenAt(x, y, best);
    if (clicked === undefined && previous !== undefined && substation !== undefined) {
      this.selected = [previous];
      this.sender.send({ type: 'repair', person: previous, site: substation, priority: 1 });
    }
    this.render();
  }

  /** Several selected: only what makes sense for all of them at once. */
  private renderGroup() {
    const content = JSON.stringify(this.selected);
    if (content === this.shown) return;
    this.shown = content;
    const people = [...this.selected];

    const reactions = (['Give', 'Flee', 'Fight'] as const).map((reaction) => {
      const button = this.button(uk.onThreat[reaction]);
      button.addEventListener('click', () => {
        for (const person of people) this.sender.send({ type: 'reaction', person, reaction });
      });
      return button;
    });

    this.element.replaceChildren(
      line(`${uk.selected} ${people.length}`),
      line(uk.orderHint),
      line(uk.postHint),
      this.button(uk.run, { type: 'run', people }),
      this.button(uk.release, { type: 'release', people }),
      ...reactions,
    );
  }

  private render() {
    const snapshot = this.snapshot;
    if (this.placing) {
      this.element.hidden = false;
      if (this.shown !== uk.placingPost) this.element.replaceChildren(line(uk.placingPost));
      this.shown = uk.placingPost;
      return;
    }
    if (snapshot && this.selected.length > 1) {
      this.element.hidden = false;
      this.renderGroup();
      return;
    }
    const index = snapshot?.workers.findIndex((w) => w.id === this.selected[0]) ?? -1;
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
      line(uk.orderHint),
      this.button(uk.run, { type: 'run', people: [worker.id] }),
      this.button(uk.release, { type: 'release', people: [worker.id] }),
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
      line(uk.postHint),
    );
  }

  private status(worker: WorkerSnapshot) {
    if (worker.danger) return uk.danger[worker.danger];
    if (worker.idle) return uk.idle[worker.idle] ?? worker.idle;
    if (worker.repairing) return uk.repairing;
    return worker.cargo > 0 ? `${uk.carries} ${Math.round(worker.cargo)}` : uk.walking;
  }

  private describe(snapshot: Snapshot, a: WorkerSnapshot['assignments'][number]) {
    if (a.vehicle !== null) return a.to !== null ? uk.driveCart(siteName(snapshot, a.to)) : uk.takeCart;
    if (a.post !== null) return uk.guard;
    if (a.repair !== null) return uk.repair(this.power.nameOf(a.repair));
    const resource = uk.resources[a.resource] ?? a.resource;
    const route = snapshot.routes.find((r) => r.id === a.route);
    if (route) return uk.haul(resource, siteName(snapshot, route.from), siteName(snapshot, route.to));
    const amount = Math.ceil(a.amount ?? 0);
    // Either end of a delivery may be a cart.
    const end = (site: number | null, cart: number | null) =>
      cart !== null ? uk.cart : site !== null ? siteName(snapshot, site) : null;
    const from = end(a.from, a.fromVehicle);
    const to = end(a.to, a.toVehicle) ?? '';
    return from !== null ? uk.take(resource, amount, from, to) : uk.deliver(resource, amount, to);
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

  private button(text: string, command?: Command) {
    const button = document.createElement('button');
    button.textContent = text;
    // Keeps the focus away, so that space still pauses.
    button.addEventListener('mousedown', (e) => e.preventDefault());
    if (command) button.addEventListener('click', () => this.sender.send(command));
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
