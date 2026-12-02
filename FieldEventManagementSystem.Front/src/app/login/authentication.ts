import { HttpClient } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment.development';
import { EmployeeType } from '../employee-type';

const sessionKey = 'session';

export interface LoginResponse {
  accessToken: string;
  expiresAt: string;
  employeeId: string;
  name: string;
  email: string;
  employeeType: EmployeeType;
}

export interface Session {
  accessToken: string;
  expiresAt: string;
  employeeId: string;
  name: string;
  email: string;
  employeeType: EmployeeType;
}

@Injectable({ providedIn: 'root' })
export class Authentication {
  private readonly http = inject(HttpClient);
  private readonly sessionState = signal<Session | null>(readSession());

  readonly session = this.sessionState.asReadonly();

  login(email: string, password: string): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}${environment.loginPath}`, {
      email,
      password,
    });
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http.put<void>(`${environment.apiUrl}/api/Authentication/Password`, {
      currentPassword,
      newPassword,
    });
  }

  establish(response: LoginResponse): void {
    const session: Session = {
      accessToken: response.accessToken,
      expiresAt: response.expiresAt,
      employeeId: response.employeeId,
      name: response.name,
      email: response.email,
      employeeType: response.employeeType,
    };
    sessionStorage.setItem(sessionKey, JSON.stringify(session));
    this.sessionState.set(session);
  }

  ensureValid(): boolean {
    const session = this.sessionState();
    if (!session) {
      return false;
    }

    if (isExpired(session.expiresAt)) {
      this.logout();
      return false;
    }

    return true;
  }

  logout(): void {
    sessionStorage.removeItem(sessionKey);
    this.sessionState.set(null);
  }
}

function isExpired(expiresAt: string | undefined): boolean {
  if (!expiresAt) {
    return false;
  }

  const expires = Date.parse(expiresAt);
  return Number.isNaN(expires) || expires <= Date.now();
}

function readSession(): Session | null {
  const raw = sessionStorage.getItem(sessionKey);
  if (!raw) {
    return null;
  }

  try {
    const session = JSON.parse(raw) as Session;
    if (session.employeeType !== EmployeeType.Manager && session.employeeType !== EmployeeType.FieldOperator) {
      return null;
    }

    if (!session.accessToken || isExpired(session.expiresAt)) {
      sessionStorage.removeItem(sessionKey);
      return null;
    }

    return session;
  } catch {
    return null;
  }
}
