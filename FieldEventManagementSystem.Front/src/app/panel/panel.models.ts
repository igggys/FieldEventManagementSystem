import { EmployeePresence } from './employee-presence';
import { EventPriority } from './event-priority';
import { EventStatus } from './event-status';

export interface PanelEvent {
  eventId: string;
  title: string;
  description: string;
  address: string;
  priority: EventPriority;
  status: EventStatus;
  assignedEmployeeId: string | null;
  assignedEmployeeName: string | null;
  latitude: number | null;
  longitude: number | null;
}

export interface PanelOperator {
  employeeId: string;
  name: string;
  presence: EmployeePresence;
}

export interface PanelHistoryEntry {
  id: string;
  eventId: string;
  statusBefore: EventStatus;
  statusAfter: EventStatus;
  comment: string | null;
  employeeName: string | null;
  createdAt: string;
}

export interface PanelNotice {
  id: string;
  text: string;
}

export interface PanelClaim {
  id: string;
  eventId: string;
  eventTitle: string;
  employeeId: string;
  employeeName: string;
  status: number;
  createdAt: string;
}
