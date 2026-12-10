/** FPS and the longest frame over the last second: stutters matter more than the average. */
export class FrameStats {
  private frames = 0;
  private worst = 0;
  private elapsed = 0;

  constructor(private readonly element: HTMLElement) {}

  frame(ms: number, people: number) {
    this.frames++;
    this.elapsed += ms;
    this.worst = Math.max(this.worst, ms);
    if (this.elapsed < 1000) return;
    this.element.textContent =
      `fps ${Math.round((this.frames * 1000) / this.elapsed)}\nworst frame ${this.worst.toFixed(0)} ms\npeople ${people}`;
    this.frames = this.elapsed = this.worst = 0;
  }
}
