import { Component, computed, effect, input, output, signal } from '@angular/core';
import { EventPriority } from '../panel/event-priority';
import { EventStatus, isTerminal } from '../panel/event-status';
import { presenceLabel, priorityLabel, statusLabel } from '../panel/panel-labels';
import { PanelEvent, PanelOperator } from '../panel/panel.models';

@Component({
  selector: 'app-dispatcher-actions',
  templateUrl: './dispatcher-actions.html',
  styleUrl: '../panel/panel.css',
})
export class DispatcherActions {
  readonly event = input<PanelEvent | null>(null);
  readonly operators = input<readonly PanelOperator[]>([]);

  readonly assign = output<{ eventId: string; employeeId: string }>();
  readonly transfer = output<{ eventId: string; employeeId: string }>();
  readonly changePriority = output<{ eventId: string; priority: EventPriority }>();
  readonly close = output<string>();
  readonly cancel = output<string>();

  protected readonly assignTo = signal('');
  protected readonly transferTo = signal('');
  protected readonly priority = signal(String(EventPriority.Normal));
  protected readonly statusLabel = statusLabel;
  protected readonly priorityLabel = priorityLabel;
  protected readonly presenceLabel = presenceLabel;

  protected readonly canAssign = computed(() => this.event()?.status === EventStatus.Received);
  protected readonly canChange = computed(() => {
    const event = this.event();
    return !!event && !isTerminal(event.status);
  });
  protected readonly transferTargets = computed(() => {
    const assignedId = this.event()?.assignedEmployeeId;
    return this.operators().filter((operator) => operator.employeeId !== assignedId);
  });

  constructor() {
    effect(() => {
      const event = this.event();
      this.assignTo.set('');
      this.transferTo.set('');
      this.priority.set(String(event?.priority ?? EventPriority.Normal));
    });
  }

  protected onAssignTo(event: Event): void {
    this.assignTo.set(this.selectedValue(event));
  }

  protected onTransferTo(event: Event): void {
    this.transferTo.set(this.selectedValue(event));
  }

  protected onPriority(event: Event): void {
    this.priority.set(this.selectedValue(event));
  }

  protected submitAssign(event: SubmitEvent): void {
    event.preventDefault();
    const current = this.event();
    if (!current || this.assignTo() === '') {
      return;
    }

    this.assign.emit({ eventId: current.eventId, employeeId: this.assignTo() });
  }

  protected submitTransfer(event: SubmitEvent): void {
    event.preventDefault();
    const current = this.event();
    if (!current || this.transferTo() === '') {
      return;
    }

    this.transfer.emit({ eventId: current.eventId, employeeId: this.transferTo() });
  }

  protected submitPriority(event: SubmitEvent): void {
    event.preventDefault();
    const current = this.event();
    if (!current) {
      return;
    }

    this.changePriority.emit({ eventId: current.eventId, priority: this.parsePriority(this.priority()) });
  }

  protected closeEvent(): void {
    const current = this.event();
    if (current) {
      this.close.emit(current.eventId);
    }
  }

  protected cancelEvent(): void {
    const current = this.event();
    if (current) {
      this.cancel.emit(current.eventId);
    }
  }

  private selectedValue(event: Event): string {
    return (event.target as HTMLSelectElement).value;
  }

  private parsePriority(value: string): EventPriority {
    const priority = Number(value);
    if (priority === EventPriority.Low || priority === EventPriority.High) {
      return priority;
    }

    return EventPriority.Normal;
  }
}
