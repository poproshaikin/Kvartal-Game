import { Container, Graphics } from 'pixi.js';
import type { ISnapshotSource, VehicleSnapshot } from '../net/snapshot';
import { theme } from '../theme';
import type { PeopleView } from './peopleView';
import type { IView, Viewport } from './view';

/** Carts: standing where they were left, or beside whoever pushes them. Same size on screen at any zoom. */
export class VehiclesView implements IView {
  readonly container = new Container();
  private readonly markers = new Map<number, Graphics>();
  private vehicles: VehicleSnapshot[] = [];

  constructor(private readonly people: PeopleView, source: ISnapshotSource) {
    source.subscribe((snapshot) => (this.vehicles = snapshot.vehicles));
  }

  update(view: Viewport) {
    for (const vehicle of this.vehicles) {
      let marker = this.markers.get(vehicle.id);
      if (!marker) {
        marker = cart();
        this.markers.set(vehicle.id, marker);
        this.container.addChild(marker);
      }
      const pusher = vehicle.holder === null ? undefined : this.people.positionOf(vehicle.holder);
      // Pushed along, it is drawn beside the person so both stay visible.
      if (pusher) marker.position.set(pusher.x + theme.vehicles.beside / view.scale, pusher.y);
      else marker.position.set(vehicle.x, vehicle.y);
      marker.scale.set(1 / view.scale);
    }
  }

  /** The standing vehicle at this point, if any. */
  freeAt(x: number, y: number, radius: number): number | undefined {
    return this.vehicles.find((v) => v.holder === null && Math.hypot(v.x - x, v.y - y) <= radius)?.id;
  }

  heldBy(person: number) {
    return this.vehicles.find((v) => v.holder === person);
  }
}

// A tray with a handle on two wheels, in screen pixels.
function cart() {
  const { body, outline, wheel } = theme.vehicles;
  return new Graphics()
    .rect(-8, -6, 14, 8)
    .fill(body)
    .stroke({ width: 1.5, color: outline })
    .moveTo(6, -4)
    .lineTo(11, -9)
    .stroke({ width: 2, color: wheel })
    .circle(-5, 5, 3)
    .circle(3, 5, 3)
    .fill(wheel)
    .stroke({ width: 1, color: outline });
}
