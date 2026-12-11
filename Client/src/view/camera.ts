import type { Container } from 'pixi.js';
import type { Viewport } from './view';

const MIN_SCALE = 0.03;
const MAX_SCALE = 20;
// A press that moved less than this is a click, pixels.
const CLICK_SLACK = 4;
const KEY_PIXELS_PER_SECOND = 800;

const PAN_KEYS: Record<string, [number, number]> = { KeyW: [0, -1], KeyA: [-1, 0], KeyS: [0, 1], KeyD: [1, 0] };

export interface Box {
  left: number;
  top: number;
  right: number;
  bottom: number;
}

type ClickListener = (x: number, y: number, scale: number) => void;
type BoxListener = (box: Box, done: boolean) => void;

/**
 * WASD or dragging with the right or middle button pans, wheel zooms towards the cursor.
 * The left button belongs to selection: clicks and boxes are reported in world meters.
 */
export class Camera {
  private x = 0;
  private y = 0;
  private scale = 1;
  private readonly held = new Set<string>();
  private movedAt = performance.now();
  private press?: { button: number; x: number; y: number; dragged: boolean };
  private readonly clicks: ClickListener[] = [];
  private readonly rightClicks: ClickListener[] = [];
  private readonly boxes: BoxListener[] = [];

  constructor(private readonly canvas: HTMLCanvasElement) {
    canvas.addEventListener('contextmenu', (e) => e.preventDefault());
    canvas.addEventListener('pointerdown', (e) => {
      // No autoscroll on the middle button.
      e.preventDefault();
      canvas.setPointerCapture(e.pointerId);
      this.press = { button: e.button, x: e.offsetX, y: e.offsetY, dragged: false };
    });
    canvas.addEventListener('pointermove', (e) => {
      const press = this.press;
      if (!press) return;
      press.dragged ||= Math.hypot(e.offsetX - press.x, e.offsetY - press.y) > CLICK_SLACK;
      if (!press.dragged) return;
      if (press.button === 0) {
        this.report(this.boxFrom(press, e), false);
      } else {
        this.x -= e.movementX / this.scale;
        this.y -= e.movementY / this.scale;
      }
    });
    canvas.addEventListener('pointerup', (e) => {
      const press = this.press;
      if (!press || press.button !== e.button) return;
      this.press = undefined;
      if (press.dragged) {
        if (press.button === 0) this.report(this.boxFrom(press, e), true);
        return;
      }
      const listeners = press.button === 0 ? this.clicks : press.button === 2 ? this.rightClicks : [];
      const [x, y] = this.toWorld(e.offsetX, e.offsetY);
      for (const listener of listeners) listener(x, y, this.scale);
    });
    canvas.addEventListener('wheel', (e) => {
      e.preventDefault();
      const dx = e.offsetX - canvas.clientWidth / 2;
      const dy = e.offsetY - canvas.clientHeight / 2;
      const next = Math.min(MAX_SCALE, Math.max(MIN_SCALE, this.scale * Math.exp(-e.deltaY * 0.0015)));
      // Keep the point under the cursor in place.
      this.x += dx / this.scale - dx / next;
      this.y += dy / this.scale - dy / next;
      this.scale = next;
    }, { passive: false });
    window.addEventListener('keydown', (e) => {
      if (e.code in PAN_KEYS && !e.ctrlKey && !e.metaKey) this.held.add(e.code);
    });
    window.addEventListener('keyup', (e) => this.held.delete(e.code));
    // A key released while the window is away would otherwise stick.
    window.addEventListener('blur', () => this.held.clear());
  }

  onClick(listener: ClickListener) {
    this.clicks.push(listener);
  }

  onRightClick(listener: ClickListener) {
    this.rightClicks.push(listener);
  }

  /** A rectangle dragged with the left button; `done` when the button is released. */
  onBox(listener: BoxListener) {
    this.boxes.push(listener);
  }

  lookAt(x: number, y: number) {
    this.x = x;
    this.y = y;
  }

  /** Moves the world container to match the camera and returns what is visible. */
  apply(world: Container): Viewport {
    this.panByKeys();
    const width = this.canvas.clientWidth;
    const height = this.canvas.clientHeight;
    world.scale.set(this.scale);
    world.position.set(width / 2 - this.x * this.scale, height / 2 - this.y * this.scale);
    const halfW = width / 2 / this.scale;
    const halfH = height / 2 / this.scale;
    return { left: this.x - halfW, right: this.x + halfW, top: this.y - halfH, bottom: this.y + halfH, scale: this.scale };
  }

  private panByKeys() {
    const now = performance.now();
    const step = (KEY_PIXELS_PER_SECOND * Math.min(100, now - this.movedAt)) / 1000 / this.scale;
    this.movedAt = now;
    for (const key of this.held) {
      const [dx, dy] = PAN_KEYS[key];
      this.x += dx * step;
      this.y += dy * step;
    }
  }

  private toWorld(x: number, y: number): [number, number] {
    return [
      this.x + (x - this.canvas.clientWidth / 2) / this.scale,
      this.y + (y - this.canvas.clientHeight / 2) / this.scale,
    ];
  }

  private boxFrom(press: { x: number; y: number }, e: PointerEvent): Box {
    const [ax, ay] = this.toWorld(press.x, press.y);
    const [bx, by] = this.toWorld(e.offsetX, e.offsetY);
    return { left: Math.min(ax, bx), top: Math.min(ay, by), right: Math.max(ax, bx), bottom: Math.max(ay, by) };
  }

  private report(box: Box, done: boolean) {
    for (const listener of this.boxes) listener(box, done);
  }
}
