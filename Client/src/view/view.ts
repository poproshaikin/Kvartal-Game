import type { Container } from 'pixi.js';

/** The visible part of the world, in meters. */
export interface Viewport {
  left: number;
  top: number;
  right: number;
  bottom: number;
  /** Screen pixels per meter. */
  scale: number;
}

export interface IView {
  readonly container: Container;
  update(viewport: Viewport): void;
}
