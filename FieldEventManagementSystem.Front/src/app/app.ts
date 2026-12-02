import { Component, effect, inject } from '@angular/core';
import { EmployeeType } from './employee-type';
import { Authentication } from './login/authentication';
import { PresenceConnection } from './presence/presence';
import { Login } from './login/login';
import { FieldOperator } from './role/field-operator';
import { Manager } from './role/manager';

@Component({
  selector: 'app-root',
  imports: [Login, Manager, FieldOperator],
  templateUrl: './app.html',
  styleUrl: './app.css',
})
export class App {
  private readonly authentication = inject(Authentication);
  private readonly presence = inject(PresenceConnection);

  protected readonly session = this.authentication.session;
  protected readonly employeeType = EmployeeType;

  constructor() {
    effect(() => {
      const session = this.session();
      if (session) {
        void this.presence.start(session.accessToken);
      } else {
        void this.presence.stop();
      }
    });
  }
}
