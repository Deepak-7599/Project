import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  imports: [ReactiveFormsModule],
  standalone: true,
  template: `
    <section class="auth-page">
      <form class="auth-card" [formGroup]="form" (ngSubmit)="submit()">
        <span class="eyebrow">ADMINISTRATION</span>
        <h1>Create an Admin account</h1>
        <p class="intro">Only an authenticated Admin can create another administrator.</p>

        @if (errorMessage()) {
          <div class="form-error" role="alert">{{ errorMessage() }}</div>
        }
        @if (successMessage()) {
          <div class="form-success" role="status">{{ successMessage() }}</div>
        }

        <label class="form-field">
          Full name
          <input formControlName="fullName" autocomplete="name" maxlength="120" required />
          @if (form.controls.fullName.touched && form.controls.fullName.invalid) {
            <span class="field-error">Enter a name between 2 and 120 characters.</span>
          }
        </label>

        <label class="form-field">
          Email address
          <input type="email" formControlName="email" autocomplete="email" maxlength="320" required />
          @if (form.controls.email.touched && form.controls.email.invalid) {
            <span class="field-error">Enter a valid email address.</span>
          }
        </label>

        <label class="form-field">
          Temporary password
          <input type="password" formControlName="password" autocomplete="new-password" maxlength="128" required />
          @if (form.controls.password.touched && form.controls.password.invalid) {
            <span class="field-error">Use 12–128 characters with uppercase, lowercase, a number, and a symbol.</span>
          }
        </label>

        <button class="button submit-button" type="submit" [disabled]="form.invalid || submitting()">
          {{ submitting() ? 'Creating Admin…' : 'Create Admin' }} <span aria-hidden="true">→</span>
        </button>
      </form>
    </section>
  `,
  styles: `
    .auth-page { margin: 0 auto; max-width: 560px; padding: 42px 22px 90px; }
    .auth-card { background: white; border: 1px solid var(--color-line); padding: clamp(25px, 6vw, 46px); }
    h1 { font-family: var(--font-display); font-size: 38px; font-weight: 500; margin: 10px 0; }
    .intro { color: var(--color-muted); font-size: 13px; line-height: 1.7; margin: 0 0 24px; }
    .submit-button { gap: 26px; width: 100%; }
    .form-success { background: #edf5e9; color: var(--color-green); font-size: 13px; margin-bottom: 18px; padding: 12px; }
  `,
})
export class AdminRegisterPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly successMessage = signal('');
  protected readonly form = this.formBuilder.nonNullable.group({
    fullName: ['', [Validators.required, Validators.pattern(/\S/), Validators.minLength(2), Validators.maxLength(120)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(320)]],
    password: [
      '',
      [
        Validators.required,
        Validators.minLength(12),
        Validators.maxLength(128),
        Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\p{L}\p{N}]).+$/u),
      ],
    ],
  });

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set('');
    this.successMessage.set('');
    this.auth.registerAdmin({
      fullName: this.form.controls.fullName.value.trim(),
      email: this.form.controls.email.value.trim(),
      password: this.form.controls.password.value,
    }).subscribe({
      next: (user) => {
        this.submitting.set(false);
        this.successMessage.set(`Admin account created for ${user.email}.`);
        this.form.reset();
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(error.status === 409
          ? 'An account with this email already exists.'
          : error.status === 400
            ? 'Please review the details and password requirements.'
            : error.status === 403
              ? 'Your account is not permitted to create Admin users.'
              : 'Admin account creation is unavailable right now. Please try again.');
      },
    });
  }
}
