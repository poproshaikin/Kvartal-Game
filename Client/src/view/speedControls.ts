import type { ICommandSender, ISnapshotSource } from '../net/snapshot';

const SPEEDS = [
  { speed: 0, label: '❚❚' },
  { speed: 1, label: '1×' },
  { speed: 3, label: '3×' },
  { speed: 10, label: '10×' },
  { speed: 30, label: '30×' },
];

/** Buttons and keys: space pauses, 1–4 pick a speed. The highlight shows what the server says. */
export class SpeedControls {
  private current = 1;
  private beforePause = 1;

  constructor(element: HTMLElement, source: ISnapshotSource, sender: ICommandSender) {
    const set = (speed: number) => sender.send({ type: 'setSpeed', speed });
    const buttons = SPEEDS.map(({ speed, label }) => {
      const button = document.createElement('button');
      button.textContent = label;
      // Without this a focused button would also react to space.
      button.addEventListener('mousedown', (e) => e.preventDefault());
      button.addEventListener('click', () => set(speed));
      element.appendChild(button);
      return { speed, button };
    });

    window.addEventListener('keydown', (e) => {
      if (e.code === 'Space') {
        e.preventDefault();
        set(this.current === 0 ? this.beforePause : 0);
      }
      const key = ['Digit1', 'Digit2', 'Digit3', 'Digit4'].indexOf(e.code);
      if (key >= 0) set(SPEEDS[key + 1].speed);
    });

    source.subscribe((snapshot) => {
      this.current = snapshot.speed;
      if (this.current > 0) this.beforePause = this.current;
      for (const b of buttons) b.button.classList.toggle('active', b.speed === this.current);
    });
  }
}
