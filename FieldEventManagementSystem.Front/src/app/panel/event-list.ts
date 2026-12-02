import { Component, input, output } from '@angular/core';
import { priorityLabel, statusLabel } from './panel-labels';
import { PanelEvent } from './panel.models';

@Component({
  selector: 'app-event-list',
  templateUrl: './event-list.html',
  styleUrl: './panel.css',
})
export class EventList {
  readonly heading = input('אירועים');
  readonly headingId = input('event-list-title');
  readonly emptyText = input('אין אירועים');
  readonly events = input<readonly PanelEvent[]>([]);
  readonly selectedEventId = input<string | null>(null);
  readonly selectEvent = output<string>();

  protected readonly statusLabel = statusLabel;
  protected readonly priorityLabel = priorityLabel;
}
