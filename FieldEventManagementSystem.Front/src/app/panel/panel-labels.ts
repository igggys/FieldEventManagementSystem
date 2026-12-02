import { EmployeePresence } from './employee-presence';
import { EventPriority } from './event-priority';
import { EventStatus } from './event-status';

export function statusLabel(status: EventStatus): string {
  switch (status) {
    case EventStatus.Received:
      return 'התקבל';
    case EventStatus.Assigned:
      return 'שויך';
    case EventStatus.InProgress:
      return 'בטיפול';
    case EventStatus.AwaitingInfo:
      return 'ממתין למידע';
    case EventStatus.Closed:
      return 'סגור';
    case EventStatus.Cancelled:
      return 'בוטל';
  }
}

export function priorityLabel(priority: EventPriority): string {
  switch (priority) {
    case EventPriority.Low:
      return 'נמוכה';
    case EventPriority.Normal:
      return 'רגילה';
    case EventPriority.High:
      return 'גבוהה';
  }
}

export function presenceLabel(presence: EmployeePresence): string {
  return presence === EmployeePresence.Online ? 'מחובר' : 'לא מחובר';
}
