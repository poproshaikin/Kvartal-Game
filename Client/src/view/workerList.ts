import { uk } from '../i18n/uk';
import type { ISnapshotSource } from '../net/snapshot';

/** What every worker is doing, or why not. */
export class WorkerList {
  constructor(element: HTMLElement, source: ISnapshotSource) {
    source.subscribe((snapshot) => {
      element.textContent = snapshot.workers
        .map((w, i) => {
          const doing = w.idle ? uk.idle[w.idle] ?? w.idle : w.cargo > 0 ? `${uk.carries} ${Math.round(w.cargo)}` : uk.walking;
          return `${uk.worker} ${i + 1}: ${doing}`;
        })
        .join('\n');
    });
  }
}
