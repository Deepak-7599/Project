import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { AbstractControl, FormBuilder, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

function passwordsMatch(control: AbstractControl): ValidationErrors | null {
  return control.get('password')?.value === control.get('confirmPassword')?.value
    ? null
    : { passwordsMismatch: true };
}

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  standalone: true,
  template: `
    <section class="auth-page">
      <a class="back-link" routerLink="/">← Back to home</a>
      <form class="auth-card" [formGroup]="form" (ngSubmit)="submit()">
        <span class="eyebrow">JOIN OUR BUYER NETWORK</span>
        <h1>Create your account</h1>
        <p class="intro">Set up your buyer profile to explore products and send enquiries.</p>

        @if (errorMessage()) {
          <div class="form-error" role="alert">{{ errorMessage() }}</div>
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

        <div class="field-row">
          <label class="form-field">
            Company
            <input formControlName="companyName" autocomplete="organization" maxlength="200" required />
            @if (form.controls.companyName.touched && form.controls.companyName.invalid) {
              <span class="field-error">Enter your company name (up to 200 characters).</span>
            }
          </label>
          <label class="form-field">
            Country
            <input formControlName="country" autocomplete="country-name" maxlength="100" required />
            @if (form.controls.country.touched && form.controls.country.invalid) {
              <span class="field-error">Enter your country.</span>
            }
          </label>
        </div>

        <label class="form-field">
          Mobile with country code
          <input type="tel" formControlName="mobile" autocomplete="tel" maxlength="16" placeholder="+14155552671" required />
          @if (form.controls.mobile.touched && form.controls.mobile.invalid) {
            <span class="field-error">Enter an international number with + and 8 to 15 digits.</span>
          }
        </label>

        <label class="form-field">
          Password
          <input type="password" formControlName="password" autocomplete="new-password" maxlength="128" required />
          @if (form.controls.password.touched && form.controls.password.invalid) {
            <span class="field-error">Use 12–128 characters with uppercase, lowercase, a number, and a symbol.</span>
          }
        </label>

        <label class="form-field">
          Confirm password
          <input type="password" formControlName="confirmPassword" autocomplete="new-password" required />
          @if (form.controls.confirmPassword.touched && form.hasError('passwordsMismatch')) {
            <span class="field-error">Passwords do not match.</span>
          }
        </label>

        <label class="consent-field">
          <input type="checkbox" formControlName="marketingConsent" />
          <span>I agree to receive product and export updates from Viadhai Farms. This is optional.</span>
        </label>

        <button class="button submit-button" type="submit" [disabled]="form.invalid || submitting()">
          {{ submitting() ? 'Creating account…' : 'Create account' }} <span aria-hidden="true">→</span>
        </button>
        <p class="switch-link">Already registered? <a routerLink="/login">Sign in</a></p>
      </form>
    </section>
  `,
  styles: `
    .auth-page { margin: 0 auto; max-width: 660px; padding: 42px 22px 90px; }
    .back-link { color: var(--color-muted); display: inline-block; font-size: 13px; margin-bottom: 18px; text-decoration: none; }
    .auth-card { background: white; border: 1px solid var(--color-line); padding: clamp(25px, 6vw, 46px); }
    h1 { font-family: var(--font-display); font-size: 38px; font-weight: 500; margin: 10px 0; }
    .intro, .switch-link { color: var(--color-muted); font-size: 13px; line-height: 1.7; }
    .intro { margin: 0 0 24px; }
    .field-row { display: grid; gap: 14px; grid-template-columns: 1fr 1fr; }
    .consent-field { align-items: flex-start; color: var(--color-muted); display: flex; font-size: 13px; gap: 10px; line-height: 1.6; margin: 18px 0; }
    .consent-field input { accent-color: var(--color-green); flex: 0 0 auto; margin-top: 3px; }
    .submit-button { gap: 26px; width: 100%; }
    .switch-link { margin: 20px 0 0; text-align: center; }
    .switch-link a { color: var(--color-gold-dark); font-weight: 600; }
    @media (max-width: 520px) { .field-row { grid-template-columns: 1fr; gap: 0; } }
  `,
})
export class RegisterPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly form = this.formBuilder.nonNullable.group(
    {
      fullName: ['', [Validators.required, Validators.pattern(/\S/), Validators.minLength(2), Validators.maxLength(120)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(320)]],
      companyName: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(200)]],
      country: ['', [Validators.required, Validators.pattern(/\S/), Validators.maxLength(100)]],
      mobile: ['', [Validators.required, Validators.pattern(/^\+[1-9]\d{7,14}$/)]],
      marketingConsent: [false],
      password: [
        '',
        [
          Validators.required,
          Validators.minLength(12),
          Validators.maxLength(128),
          Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\p{L}\p{N}]).+$/u),
        ],
      ],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: passwordsMatch },
  );

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const { confirmPassword: _confirmPassword, ...request } = this.form.getRawValue();
    this.submitting.set(true);
    this.errorMessage.set('');
    this.auth.register({
      ...request,
      fullName: request.fullName.trim(),
      email: request.email.trim(),
      companyName: request.companyName.trim(),
      country: request.country.trim(),
      mobile: request.mobile.trim(),
    }).subscribe({
      next: () => {
        this.submitting.set(false);
        void this.router.navigateByUrl('/products');
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(error.status === 409
          ? 'An account with this email already exists. Sign in instead.'
          : error.status === 400
            ? 'Please review your details and password requirements.'
            : 'Registration is unavailable right now. Please try again.');
      },
    });
  }
}
