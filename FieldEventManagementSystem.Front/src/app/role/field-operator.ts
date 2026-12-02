import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime } from 'rxjs';
import { Authentication } from '../login/authentication';
import { EventHistory } from '../panel/event-history';
import { EventList } from '../panel/event-list';
import { EventStatus } from '../panel/event-status';
import { Notices } from '../panel/notices';
import { PanelEvent, PanelHistoryEntry, PanelNotice } from '../panel/panel.models';
import { Panels } from '../panel/panels';
import { PresenceConnection } from '../presence/presence';
import { ClaimRequest } from './claim-request';
import { OperatorComment } from './operator-comment';
import { StatusUpdate } from './status-update';
import { Workspace, WorkspaceItem } from './workspace';

@Component({
  selector: 'app-field-operator',
  imports: [Workspace, Notices, EventList, StatusUpdate, OperatorComment, ClaimRequest, EventHistory],
  templateUrl: './field-operator.html',
  styleUrl: './role.css',
})
export class FieldOperator {
  private readonly authentication = inject(Authentication);
  private readonly panels = inject(Panels);
  private readonly presence = inject(PresenceConnection);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly menu: readonly WorkspaceItem[] = [
    { id: 'events', label: 'האירועים שלי' },
    { id: 'status', label: 'עדכון סטטוס' },
    { id: 'comment', label: 'הערה למוקד' },
    { id: 'claim', label: 'בקשה לאירוע' },
    { id: 'history', label: 'היסטוריה' },
    { id: 'notices', label: 'הודעות' },
  ];

  protected readonly name = this.authentication.session()?.name ?? '';
  protected readonly section = signal('events');
  protected readonly events = signal<readonly PanelEvent[]>([]);
  protected readonly freeEvents = signal<readonly PanelEvent[]>([]);
  private readonly history = signal<readonly PanelHistoryEntry[]>([]);
  protected readonly notices = signal<readonly PanelNotice[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly selectedEventId = signal<string | null>(null);

  protected readonly selectedEvent = computed(
    () => this.events().find((event) => event.eventId === this.selectedEventId()) ?? null,
  );

  protected readonly selectedHistory = computed(() => {
    const eventId = this.selectedEventId();
    return eventId == null ? [] : this.history().filter((entry) => entry.eventId === eventId);
  });

  constructor() {
    this.reload();
    this.presence.deskChanged.pipe(debounceTime(250), takeUntilDestroyed(this.destroyRef)).subscribe(() => this.reload());
  }

  protected logout(): void {
    this.authentication.logout();
  }

  protected openSection(sectionId: string): void {
    this.section.set(sectionId);
  }


  protected selectEvent(eventId: string): void {
    this.selectedEventId.set(eventId);
  }

  protected changeStatus(status: EventStatus): void {
    const current = this.selectedEvent();
    if (!current) {
      return;
    }

    this.run(this.panels.changeStatus(current.eventId, status));
  }

  protected sendComment(comment: string): void {
    const current = this.selectedEvent();
    if (!current) {
      return;
    }

    this.run(this.panels.comment(current.eventId, comment));
  }

  protected claim(eventId: string): void {
    this.run(this.panels.claim(eventId));
  }

  private run(action: ReturnType<Panels['claim']>): void {
    action.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.reload(),
      error: () => this.loadError.set('הפעולה נכשלה'),
    });
  }

  private reload(): void {
    this.panels
      .fieldOperator()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (panel) => {
          this.loadError.set(null);
          this.events.set(panel.events);
          this.freeEvents.set(panel.freeEvents);
          this.history.set(panel.history);
          this.notices.set(panel.notices);
        },
        error: () => {
          this.loadError.set('טעינת הנתונים נכשלה');
        },
      });
  }
}
