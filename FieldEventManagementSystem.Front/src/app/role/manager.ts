import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { debounceTime } from 'rxjs';
import { EmployeeType } from '../employee-type';
import { Account } from '../login/account';
import { Authentication } from '../login/authentication';
import { DeepLink } from '../login/deep-link';
import { EmployeePresence } from '../panel/employee-presence';
import { EventPriority } from '../panel/event-priority';
import { EventStatus } from '../panel/event-status';
import { mapsUrl } from '../panel/maps';
import { presenceLabel, priorityLabel, statusLabel } from '../panel/panel-labels';
import { PanelClaim, PanelEvent, PanelHistoryEntry, PanelNotice, PanelOperator } from '../panel/panel.models';
import { EmployeeAdmin, OperatorDetails, Panels } from '../panel/panels';
import { PresenceConnection } from '../presence/presence';

type DeskView = 'board' | 'events' | 'operators' | 'notices' | 'staff' | 'account';
type DeskFilter = 'all' | 'new' | 'assigned' | 'progress' | 'waiting' | 'high';

@Component({
  selector: 'app-manager',
  imports: [NgTemplateOutlet, Account],
  templateUrl: './manager.html',
  styleUrl: './manager.css',
})
export class Manager {
  private readonly authentication = inject(Authentication);
  private readonly panels = inject(Panels);
  private readonly presence = inject(PresenceConnection);
  private readonly deepLink = inject(DeepLink);
  private readonly destroyRef = inject(DestroyRef);
  private readonly presenceUpdates = new Map<string, EmployeePresence>();

  protected readonly name = this.authentication.session()?.name ?? '';
  protected readonly connected = this.presence.connected;
  protected readonly view = signal<DeskView>('board');
  protected readonly filter = signal<DeskFilter>('all');
  protected readonly query = signal('');
  protected readonly noticesOpen = signal(false);
  protected readonly toastDismissed = signal(false);
  protected readonly operators = signal<readonly PanelOperator[]>([]);
  protected readonly operatorDetails = signal<readonly OperatorDetails[]>([]);
  protected readonly events = signal<readonly PanelEvent[]>([]);
  private readonly history = signal<readonly PanelHistoryEntry[]>([]);
  protected readonly notices = signal<readonly PanelNotice[]>([]);
  protected readonly claims = signal<readonly PanelClaim[]>([]);
  protected readonly employees = signal<readonly EmployeeAdmin[]>([]);
  protected readonly staffId = signal<string | null>(null);
  protected readonly staffName = signal('');
  protected readonly staffEmail = signal('');
  protected readonly staffPhone = signal('');
  protected readonly staffType = signal(EmployeeType.FieldOperator);
  protected readonly staffPassword = signal('');
  protected readonly staffActive = signal(true);
  protected readonly staffError = signal<string | null>(null);
  protected readonly loadError = signal<string | null>(null);
  protected readonly employeeType = EmployeeType;
  protected readonly selectedEventId = signal<string | null>(null);
  protected readonly statusLabel = statusLabel;
  protected readonly priorityLabel = priorityLabel;
  protected readonly presenceLabel = presenceLabel;
  protected readonly online = EmployeePresence.Online;

  protected readonly counts = computed(() => {
    const events = this.events();
    return {
      all: events.length,
      received: events.filter((event) => event.status === EventStatus.Received).length,
      assigned: events.filter((event) => event.status === EventStatus.Assigned).length,
      progress: events.filter((event) => event.status === EventStatus.InProgress).length,
      waiting: events.filter((event) => event.status === EventStatus.AwaitingInfo).length,
      high: events.filter((event) => event.priority === EventPriority.High).length,
    };
  });

  protected readonly onlineCount = computed(
    () => this.operators().filter((operator) => operator.presence === EmployeePresence.Online).length,
  );

  protected readonly visibleEvents = computed(() => {
    const query = this.query().trim().toLowerCase();
    return this.events().filter((event) => {
      if (!this.matchesFilter(event)) {
        return false;
      }

      if (query === '') {
        return true;
      }

      const text = `${event.title} ${event.description} ${event.address} ${event.assignedEmployeeName ?? ''}`.toLowerCase();
      return text.includes(query);
    });
  });

  protected readonly selectedEvent = computed(
    () => this.events().find((event) => event.eventId === this.selectedEventId()) ?? null,
  );

  protected readonly priorityValue = computed(() => String(this.selectedEvent()?.priority ?? EventPriority.Normal));

  protected readonly selectedHistory = computed(() => {
    const eventId = this.selectedEventId();
    if (eventId == null) {
      return [];
    }

    return this.history()
      .filter((entry) => entry.eventId === eventId)
      .slice()
      .sort((left, right) => right.createdAt.localeCompare(left.createdAt));
  });

  protected readonly latestNotice = computed(() => this.notices()[0] ?? null);

  constructor() {
    effect(() => {
      const events = this.events();
      const target = this.deepLink.eventId();
      const linked = target == null
        ? undefined
        : events.find((event) => event.eventId.toLowerCase() === target);
      if (linked) {
        this.selectedEventId.set(linked.eventId);
        this.view.set('board');
        this.filter.set('all');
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
    this.reloadStaff();

    this.presence.changed.pipe(takeUntilDestroyed(this.destroyRef)).subscribe((update) => {
      this.presenceUpdates.set(update.employeeId.toLowerCase(), update.presence);
      this.operators.update((operators) => operators.map((operator) => this.withLatestPresence(operator)));
      this.operatorDetails.update((operators) => operators.map((operator) => this.withLatestPresence(operator)));
    });

    this.presence.deskChanged.pipe(debounceTime(250), takeUntilDestroyed(this.destroyRef)).subscribe((update) => {
      this.reload();
      if (update.kind === 'staff') {
        this.reloadStaff();
      }
    });
  }

  protected openView(view: DeskView): void {
    this.view.set(view);
    this.noticesOpen.set(false);
  }

  protected setFilter(filter: DeskFilter): void {
    this.filter.set(filter);
  }

  protected chooseFilter(filter: DeskFilter): void {
    this.setFilter(filter);
    this.view.set('board');
  }

  protected onQuery(event: Event): void {
    this.query.set((event.target as HTMLInputElement).value);
  }

  protected toggleNotices(): void {
    this.noticesOpen.update((open) => !open);
  }

  protected dismissToast(): void {
    this.toastDismissed.set(true);
  }

  protected logout(): void {
    this.authentication.logout();
  }

  protected selectEvent(eventId: string): void {
    this.selectedEventId.set(eventId);
  }

  protected giveTo(employeeId: string): void {
    const event = this.selectedEvent();
    if (!event || event.assignedEmployeeId === employeeId) {
      return;
    }

    if (event.status === EventStatus.Received) {
      this.assign({ eventId: event.eventId, employeeId });
      return;
    }

    this.transfer({ eventId: event.eventId, employeeId });
  }

  protected onPriority(event: Event): void {
    const current = this.selectedEvent();
    if (!current) {
      return;
    }

    this.changePriority({
      eventId: current.eventId,
      priority: this.parsePriority((event.target as HTMLSelectElement).value),
    });
  }

  protected closeSelected(): void {
    const event = this.selectedEvent();
    if (event) {
      this.closeEvent(event.eventId);
    }
  }

  protected cancelSelected(): void {
    const event = this.selectedEvent();
    if (event) {
      this.cancelEvent(event.eventId);
    }
  }

  protected focusAssign(): void {
    document.getElementById('assignees')?.scrollIntoView({ block: 'nearest' });
  }

  protected assignedCount(employeeId: string): number {
    return this.events().filter((event) => event.assignedEmployeeId === employeeId).length;
  }

  protected eventsFor(employeeId: string): readonly PanelEvent[] {
    return this.events().filter((event) => event.assignedEmployeeId === employeeId);
  }

  protected mapsUrl(event: PanelEvent): string | null {
    return mapsUrl(event.latitude, event.longitude);
  }

  protected operatorEmail(employeeId: string): string | null {
    return this.operatorDetails().find((item) => item.employeeId === employeeId)?.email ?? null;
  }

  protected roleLabel(type: EmployeeType): string {
    return type === EmployeeType.Manager ? 'מנהל' : 'מפעיל שטח';
  }

  protected editStaff(employee: EmployeeAdmin): void {
    this.staffId.set(employee.id);
    this.staffName.set(employee.name);
    this.staffEmail.set(employee.email);
    this.staffPhone.set(employee.phoneNumber);
    this.staffType.set(employee.employeeType);
    this.staffPassword.set('');
    this.staffActive.set(employee.isActive);
    this.staffError.set(null);
    this.view.set('staff');
  }

  protected startStaff(): void {
    this.staffId.set(null);
    this.staffName.set('');
    this.staffEmail.set('');
    this.staffPhone.set('');
    this.staffType.set(EmployeeType.FieldOperator);
    this.staffPassword.set('');
    this.staffActive.set(true);
    this.staffError.set(null);
  }

  protected onStaffField(field: 'name' | 'email' | 'phone' | 'password', event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    if (field === 'name') {
      this.staffName.set(value);
    } else if (field === 'email') {
      this.staffEmail.set(value);
    } else if (field === 'phone') {
      this.staffPhone.set(value);
    } else {
      this.staffPassword.set(value);
    }
  }

  protected onStaffType(event: Event): void {
    this.staffType.set(Number((event.target as HTMLSelectElement).value) === EmployeeType.Manager
      ? EmployeeType.Manager
      : EmployeeType.FieldOperator);
  }

  protected onStaffActive(event: Event): void {
    this.staffActive.set((event.target as HTMLInputElement).checked);
  }

  protected saveStaff(): void {
    const body = {
      name: this.staffName().trim(),
      email: this.staffEmail().trim(),
      phoneNumber: this.staffPhone().trim(),
      employeeType: this.staffType(),
    };
    const id = this.staffId();
    if (id == null) {
      const password = this.staffPassword();
      if (!password) {
        this.staffError.set('יש להזין סיסמה');
        return;
      }

      this.panels
        .createEmployee({ ...body, password })
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          next: () => {
            this.staffError.set(null);
            this.startStaff();
            this.reload();
            this.reloadStaff();
          },
          error: () => this.staffError.set('שמירת העובד נכשלה'),
        });
      return;
    }

    this.panels
      .updateEmployee(id, { ...body, isActive: this.staffActive() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          const password = this.staffPassword();
          if (password) {
            this.panels
              .setEmployeePassword(id, password)
              .pipe(takeUntilDestroyed(this.destroyRef))
              .subscribe({
                next: () => this.afterStaffSaved(),
                error: () => this.staffError.set('עדכון הסיסמה נכשל'),
              });
            return;
          }

          this.afterStaffSaved();
        },
        error: () => this.staffError.set('שמירת העובד נכשלה'),
      });
  }

  protected deactivateStaff(employee: EmployeeAdmin): void {
    this.panels
      .updateEmployee(employee.id, {
        name: employee.name,
        email: employee.email,
        phoneNumber: employee.phoneNumber,
        employeeType: employee.employeeType,
        isActive: false,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.reload();
          this.reloadStaff();
        },
        error: () => this.staffError.set('לא ניתן לבטל את העובד האחרון עם הרשאת מנהל'),
      });
  }

  private afterStaffSaved(): void {
    this.staffError.set(null);
    this.startStaff();
    this.reload();
    this.reloadStaff();
  }

  private reloadStaff(): void {
    this.panels
      .employees()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (employees) => this.employees.set(employees),
        error: () => this.staffError.set('טעינת העובדים נכשלה'),
      });
  }

  protected shortId(eventId: string): string {
    return `#${eventId.replace(/-/g, '').slice(-4).toUpperCase()}`;
  }

  protected initials(name: string): string {
    return name
      .trim()
      .split(/\s+/)
      .slice(0, 2)
      .map((part) => part.charAt(0))
      .join('')
      .toUpperCase();
  }

  protected priorityClass(priority: EventPriority): string {
    if (priority === EventPriority.High) {
      return 'high';
    }

    return priority === EventPriority.Low ? 'low' : 'normal';
  }

  protected statusClass(status: EventStatus): string {
    switch (status) {
      case EventStatus.Received:
        return 'received';
      case EventStatus.Assigned:
        return 'assigned';
      case EventStatus.InProgress:
        return 'progress';
      case EventStatus.AwaitingInfo:
        return 'waiting';
      default:
        return 'low';
    }
  }

  protected formatTime(value: string): string {
    const date = new Date(value);
    if (Number.isNaN(date.getTime())) {
      return '';
    }

    return new Intl.DateTimeFormat('he-IL', {
      day: '2-digit',
      month: '2-digit',
      hour: '2-digit',
      minute: '2-digit',
    }).format(date);
  }

  private matchesFilter(event: PanelEvent): boolean {
    switch (this.filter()) {
      case 'new':
        return event.status === EventStatus.Received;
      case 'assigned':
        return event.status === EventStatus.Assigned;
      case 'progress':
        return event.status === EventStatus.InProgress;
      case 'waiting':
        return event.status === EventStatus.AwaitingInfo;
      case 'high':
        return event.priority === EventPriority.High;
      default:
        return true;
    }
  }

  private withLatestPresence<T extends { employeeId: string; presence: EmployeePresence }>(operator: T): T {
    const presence = this.presenceUpdates.get(operator.employeeId.toLowerCase());
    return presence == null ? operator : { ...operator, presence };
  }

  protected acceptClaim(claimId: string): void {
    this.run(this.panels.acceptClaim(claimId));
  }

  protected rejectClaim(claimId: string): void {
    this.run(this.panels.rejectClaim(claimId));
  }

  private assign(action: { eventId: string; employeeId: string }): void {
    this.run(this.panels.assign(action.eventId, action.employeeId));
  }

  private transfer(action: { eventId: string; employeeId: string }): void {
    this.run(this.panels.transfer(action.eventId, action.employeeId));
  }

  private changePriority(action: { eventId: string; priority: EventPriority }): void {
    this.run(this.panels.changePriority(action.eventId, action.priority));
  }

  private closeEvent(eventId: string): void {
    this.run(this.panels.close(eventId));
  }

  private cancelEvent(eventId: string): void {
    this.run(this.panels.cancel(eventId));
  }

  private run(action: ReturnType<Panels['assign']>): void {
    action.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => this.reload(),
      error: () => this.loadError.set('הפעולה נכשלה'),
    });
  }

  private reload(): void {
    this.panels
      .manager()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (panel) => {
          this.loadError.set(null);
          this.operators.set(panel.operators.map((operator) => this.withLatestPresence(operator)));
          this.events.set(panel.events);
          this.history.set(panel.history);
          this.notices.set(panel.notices);
          this.claims.set(panel.claims ?? []);
          this.toastDismissed.set(false);
          this.reloadOperators();
        },
        error: () => {
          this.loadError.set('טעינת הנתונים נכשלה');
        },
      });
  }

  private reloadOperators(): void {
    this.panels
      .operators()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (operators) => this.operatorDetails.set(operators.map((operator) => this.withLatestPresence(operator))),
      });
  }

  private parsePriority(value: string): EventPriority {
    const priority = Number(value);
    if (priority === EventPriority.Low || priority === EventPriority.High) {
      return priority;
    }

    return EventPriority.Normal;
  }
}
