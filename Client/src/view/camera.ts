import type { Container } from 'pixi.js';
import type { Viewport } from './view';

const MIN_SCALE = 0.03;
const MAX_SCALE = 20;

/** Drag to pan, wheel to zoom towards the cursor. */
export class Camera {
  private x = 0;
  private y = 0;
  private scale = 1;

  constructor(private readonly canvas: HTMLCanvasElement) {
    canvas.addEventListener('pointerdown', (e) => canvas.setPointerCapture(e.pointerId));
    canvas.addEventListener('pointermove', (e) => {
      if (!canvas.hasPointerCapture(e.pointerId)) return;
      this.x -= e.movementX / this.scale;
      this.y -= e.movementY / this.scale;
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
  }

  /** A press and release without dragging, in world meters. */
  onClick(listener: (x: number, y: number, scale: number) => void) {
    let downX = 0;
    let downY = 0;
    this.canvas.addEventListener('pointerdown', (e) => {
      downX = e.offsetX;
      downY = e.offsetY;
    });
    this.canvas.addEventListener('pointerup', (e) => {
      if (Math.hypot(e.offsetX - downX, e.offsetY - downY) > 4) return;
      listener(
        this.x + (e.offsetX - this.canvas.clientWidth / 2) / this.scale,
        this.y + (e.offsetY - this.canvas.clientHeight / 2) / this.scale,
        this.scale,
      );
    });
  }

  lookAt(x: number, y: number) {
    this.x = x;
    this.y = y;
  }

  /** Moves the world container to match the camera and returns what is visible. */
  apply(world: Container): Viewport {
    const width = this.canvas.clientWidth;
    const height = this.canvas.clientHeight;
    world.scale.set(this.scale);
    world.position.set(width / 2 - this.x * this.scale, height / 2 - this.y * this.scale);
    const halfW = width / 2 / this.scale;
    const halfH = height / 2 / this.scale;
    return { left: this.x - halfW, right: this.x + halfW, top: this.y - halfH, bottom: this.y + halfH, scale: this.scale };
  }
}
