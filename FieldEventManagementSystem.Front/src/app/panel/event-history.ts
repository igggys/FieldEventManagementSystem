import { ChangeDetectorRef, Component, DestroyRef, effect, inject, input } from '@angular/core';
import { statusLabel } from './panel-labels';
import { PanelHistoryEntry } from './panel.models';

@Component({
  selector: 'app-event-history',
  templateUrl: './event-history.html',
  styleUrl: './panel.css',
})
export class EventHistory {
  private readonly changeDetector = inject(ChangeDetectorRef);
  private readonly destroyRef = inject(DestroyRef);

  readonly entries = input<readonly PanelHistoryEntry[]>([]);

  constructor() {
    let alive = true;
    this.destroyRef.onDestroy(() => {
      alive = false;
    });
    effect(() => {
      this.entries();
      queueMicrotask(() => {
        if (alive) {
          this.changeDetector.detectChanges();
        }
      });
    });
  }

  protected readonly statusLabel = statusLabel;

  protected format(value: string): string {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return value;
    }

    return new Intl.DateTimeFormat('he-IL', { dateStyle: 'short', timeStyle: 'short' }).format(date);
  }
}
