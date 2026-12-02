import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Authentication } from './authentication';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule],
  templateUrl: './login.html',
  styleUrl: './login.css',
})
export class Login {
  private readonly authentication = inject(Authentication);

  protected readonly passwordVisible = signal(false);
  protected readonly submitting = signal(false);
  protected readonly failed = signal(false);

  protected readonly form = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
    password: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required],
    }),
  });

  protected submit(): void {
    this.failed.set(false);
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    const email = this.form.controls.email.value;
    const password = this.form.controls.password.value;
    this.authentication.login(email, password).subscribe({
      next: (response) => {
        this.authentication.establish(response);
        this.submitting.set(false);
      },
      error: () => {
        this.authentication.logout();
        this.failed.set(true);
        this.submitting.set(false);
      },
    });
  }

  protected togglePassword(): void {
    this.passwordVisible.update((visible) => !visible);
  }
}
