import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment.development';
import { EventPriority } from './event-priority';
import { EventStatus } from './event-status';
import { EmployeeType } from '../employee-type';
import { PanelClaim, PanelEvent, PanelHistoryEntry, PanelNotice, PanelOperator } from './panel.models';

export interface ManagerPanel {
  operators: readonly PanelOperator[];
  events: readonly PanelEvent[];
  history: readonly PanelHistoryEntry[];
  notices: readonly PanelNotice[];
  claims: readonly PanelClaim[];
}

export interface FieldOperatorPanel {
  events: readonly PanelEvent[];
  freeEvents: readonly PanelEvent[];
  history: readonly PanelHistoryEntry[];
  notices: readonly PanelNotice[];
}

export interface OperatorDetails {
  employeeId: string;
  name: string;
  email: string;
  presence: PanelOperator['presence'];
  assignedEvents: readonly PanelEvent[];
}

export interface EmployeeAdmin {
  id: string;
  name: string;
  email: string;
  phoneNumber: string;
  employeeType: EmployeeType;
  employeeStatus: PanelOperator['presence'];
  isActive: boolean;
  createdAt: string;
}

export interface EmployeeWrite {
  name: string;
  email: string;
  phoneNumber: string;
  employeeType: EmployeeType;
  password?: string;
  isActive?: boolean;
}

@Injectable({ providedIn: 'root' })
export class Panels {
  private readonly http = inject(HttpClient);
  private readonly api = environment.apiUrl;

  manager(): Observable<ManagerPanel> {
    return this.http.get<ManagerPanel>(`${this.api}${environment.managerPanelPath}`);
  }

  fieldOperator(): Observable<FieldOperatorPanel> {
    return this.http.get<FieldOperatorPanel>(`${this.api}${environment.fieldOperatorPanelPath}`);
  }

  operators(): Observable<readonly OperatorDetails[]> {
    return this.http.get<readonly OperatorDetails[]>(`${this.api}/api/Operators`);
  }

  assign(eventId: string, employeeId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Events/${eventId}/assign`, { employeeId });
  }

  transfer(eventId: string, employeeId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Events/${eventId}/transfer`, { employeeId });
  }

  changePriority(eventId: string, priority: EventPriority): Observable<void> {
    return this.http.put<void>(`${this.api}/api/Events/${eventId}/priority`, { priority });
  }

  close(eventId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Events/${eventId}/close`, {});
  }

  cancel(eventId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Events/${eventId}/cancel`, {});
  }

  changeStatus(eventId: string, status: EventStatus): Observable<void> {
    return this.http.put<void>(`${this.api}/api/Events/${eventId}/status`, { status });
  }

  comment(eventId: string, comment: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Events/${eventId}/comments`, { comment });
  }

  claim(eventId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Events/${eventId}/claims`, {});
  }

  acceptClaim(claimId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Claims/${claimId}/accept`, {});
  }

  rejectClaim(claimId: string): Observable<void> {
    return this.http.post<void>(`${this.api}/api/Claims/${claimId}/reject`, {});
  }

  employees(): Observable<readonly EmployeeAdmin[]> {
    return this.http.get<readonly EmployeeAdmin[]>(`${this.api}/api/Employees`);
  }

  createEmployee(body: EmployeeWrite): Observable<EmployeeAdmin> {
    return this.http.post<EmployeeAdmin>(`${this.api}/api/Employees`, body);
  }

  updateEmployee(employeeId: string, body: EmployeeWrite): Observable<EmployeeAdmin> {
    return this.http.put<EmployeeAdmin>(`${this.api}/api/Employees/${employeeId}`, body);
  }

  setEmployeePassword(employeeId: string, password: string): Observable<void> {
    return this.http.put<void>(`${this.api}/api/Employees/${employeeId}/password`, { password });
  }
}
