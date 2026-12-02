import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime } from 'rxjs';
import { Account } from '../login/account';
import { Authentication } from '../login/authentication';
import { DeepLink } from '../login/deep-link';
import { EventHistory } from '../panel/event-history';
import { EventList } from '../panel/event-list';
import { EventStatus } from '../panel/event-status';
import { mapsUrl } from '../panel/maps';
import { Notices } from '../panel/notices';
import { priorityLabel, statusLabel } from '../panel/panel-labels';
import { PanelEvent, PanelHistoryEntry, PanelNotice } from '../panel/panel.models';
import { Panels } from '../panel/panels';
import { PresenceConnection } from '../presence/presence';
import { ClaimRequest } from './claim-request';
import { OperatorComment } from './operator-comment';
import { StatusUpdate } from './status-update';
import { Workspace, WorkspaceItem } from './workspace';

@Component({
  selector: 'app-field-operator',
  imports: [Workspace, Notices, EventList, StatusUpdate, OperatorComment, ClaimRequest, EventHistory, Account],
  templateUrl: './field-operator.html',
  styleUrl: './role.css',
})
export class FieldOperator {
  private readonly authentication = inject(Authentication);
  private readonly panels = inject(Panels);
  private readonly presence = inject(PresenceConnection);
  private readonly deepLink = inject(DeepLink);
  private readonly destroyRef = inject(DestroyRef);

  protected readonly menu: readonly WorkspaceItem[] = [
    { id: 'events', label: 'האירועים שלי' },
    { id: 'status', label: 'עדכון סטטוס' },
    { id: 'comment', label: 'הערה למוקד' },
    { id: 'claim', label: 'בקשה לאירוע' },
    { id: 'history', label: 'היסטוריה' },
    { id: 'notices', label: 'הודעות' },
    { id: 'account', label: 'חשבון' },
  ];

  protected readonly name = this.authentication.session()?.name ?? '';
  protected readonly connected = this.presence.connected;
  protected readonly section = signal('events');
  protected readonly events = signal<readonly PanelEvent[]>([]);
  protected readonly freeEvents = signal<readonly PanelEvent[]>([]);
  private readonly history = signal<readonly PanelHistoryEntry[]>([]);
  protected readonly notices = signal<readonly PanelNotice[]>([]);
  protected readonly loadError = signal<string | null>(null);
  protected readonly selectedEventId = signal<string | null>(null);
  protected readonly statusLabel = statusLabel;
  protected readonly priorityLabel = priorityLabel;
  protected readonly mapsUrl = mapsUrl;

  protected readonly selectedEvent = computed(
    () => this.events().find((event) => event.eventId === this.selectedEventId()) ?? null,
  );

  protected readonly selectedHistory = computed(() => {
    const eventId = this.selectedEventId();
    return eventId == null ? [] : this.history().filter((entry) => entry.eventId === eventId);
  });

  constructor() {
    effect(() => {
      const events = this.events();
      const target = this.deepLink.eventId();
      const linked = target == null
        ? undefined
        : events.find((event) => event.eventId.toLowerCase() === target);
      if (linked) {
        this.selectedEventId.set(linked.eventId);
        this.section.set('events');
        this.deepLink.clear();
        return;
      }

      const selected = this.selectedEventId();
      if (selected != null && events.some((event) => event.eventId === selected)) {
        return;
      }

      if (target != null && events.length === 0) {
        return;
      }

      this.selectedEventId.set(events[0]?.eventId ?? null);
    });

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
