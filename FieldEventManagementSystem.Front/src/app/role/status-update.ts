import { Component, computed, input, output } from '@angular/core';
import { EventStatus } from '../panel/event-status';
import { statusLabel } from '../panel/panel-labels';

const operatorMoves: Partial<Record<EventStatus, readonly EventStatus[]>> = {
  [EventStatus.Assigned]: [EventStatus.InProgress],
  [EventStatus.InProgress]: [EventStatus.AwaitingInfo],
  [EventStatus.AwaitingInfo]: [EventStatus.InProgress],
};

@Component({
  selector: 'app-status-update',
  templateUrl: './status-update.html',
  styleUrl: '../panel/panel.css',
})
export class StatusUpdate {
  readonly status = input<EventStatus | null>(null);
  readonly eventTitle = input<string | null>(null);
  readonly changeStatus = output<EventStatus>();

  protected readonly moves = computed(() => {
    const status = this.status();
    return status == null ? [] : (operatorMoves[status] ?? []);
  });

  protected readonly statusLabel = statusLabel;
}
