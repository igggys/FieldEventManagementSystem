import { Injectable, signal } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@microsoft/signalr';
import { Subject } from 'rxjs';
import { environment } from '../../environments/environment.development';
import { EmployeePresence } from '../panel/employee-presence';

export interface PresenceUpdate {
  employeeId: string;
  presence: EmployeePresence;
}

export interface DeskChanged {
  kind: string;
  eventId: string | null;
}

@Injectable({ providedIn: 'root' })
export class PresenceConnection {
  readonly changed = new Subject<PresenceUpdate>();
  readonly deskChanged = new Subject<DeskChanged>();
  readonly connected = signal(false);

  private connection: HubConnection | null = null;
  private activeToken: string | null = null;
  private pending: Promise<void> = Promise.resolve();

  start(token: string): Promise<void> {
    this.activeToken = token;
    this.pending = this.pending.then(() => this.connect(token));
    return this.pending;
  }

  stop(): Promise<void> {
    this.activeToken = null;
    this.pending = this.pending.then(() => this.disconnect());
    return this.pending;
  }

  private async connect(token: string): Promise<void> {
    if (this.connection || this.activeToken !== token) {
      return;
    }

    const connection = new HubConnectionBuilder()
      .withUrl(`${environment.apiUrl}${environment.presenceHubPath}`, {
        accessTokenFactory: () => this.activeToken ?? token,
        withCredentials: false,
      })
      .withAutomaticReconnect()
      .build();
    connection.on('PresenceChanged', (update: PresenceUpdate) => this.changed.next(update));
    connection.on('DeskChanged', (update: DeskChanged) => this.deskChanged.next(update));
    connection.onreconnecting(() => this.connected.set(false));
    connection.onreconnected(() => this.connected.set(true));
    connection.onclose(() => this.connected.set(false));
    this.connection = connection;

    try {
      await connection.start();
      this.connected.set(true);
    } catch {
      this.connected.set(false);
      if (this.connection === connection) {
        this.connection = null;
      }
      return;
    }

    if (this.activeToken !== token && this.connection === connection) {
      await this.disconnect();
    }
  }

  private async disconnect(): Promise<void> {
    const connection = this.connection;
    this.connection = null;
    this.connected.set(false);
    if (!connection) {
      return;
    }

    if (connection.state === HubConnectionState.Connected) {
      try {
        await connection.invoke('Leave');
      } catch {
        // The socket can already be closed.
      }
    }

    try {
      await connection.stop();
    } catch {
      // The socket can already be stopped.
    }
  }
}
