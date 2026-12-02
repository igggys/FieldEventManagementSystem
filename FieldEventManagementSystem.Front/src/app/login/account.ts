import { Component, inject, signal } from '@angular/core';
import { Authentication } from './authentication';

@Component({
  selector: 'app-account',
  templateUrl: './account.html',
  styleUrl: './account.css',
})
export class Account {
  private readonly authentication = inject(Authentication);

  protected readonly currentPassword = signal('');
  protected readonly newPassword = signal('');
  protected readonly confirmPassword = signal('');
  protected readonly submitting = signal(false);
  protected readonly message = signal<string | null>(null);
  protected readonly failed = signal(false);

  protected onField(field: 'current' | 'next' | 'confirm', event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    if (field === 'current') {
      this.currentPassword.set(value);
    } else if (field === 'next') {
      this.newPassword.set(value);
    } else {
      this.confirmPassword.set(value);
    }
  }

  protected submit(event: SubmitEvent): void {
    event.preventDefault();
    this.message.set(null);
    this.failed.set(false);
    const current = this.currentPassword();
    const next = this.newPassword();
    if (!current || !next) {
      this.failed.set(true);
      this.message.set('יש למלא סיסמה נוכחית וחדשה');
      return;
    }

    if (next !== this.confirmPassword()) {
      this.failed.set(true);
      this.message.set('הסיסמה החדשה אינה תואמת לאישור');
      return;
    }

    this.submitting.set(true);
    this.authentication.changePassword(current, next).subscribe({
      next: () => {
        this.submitting.set(false);
        this.failed.set(false);
        this.message.set('הסיסמה עודכנה');
        this.currentPassword.set('');
        this.newPassword.set('');
        this.confirmPassword.set('');
      },
      error: () => {
        this.submitting.set(false);
        this.failed.set(true);
        this.message.set('לא ניתן לעדכן את הסיסמה');
      },
    });
  }
}
