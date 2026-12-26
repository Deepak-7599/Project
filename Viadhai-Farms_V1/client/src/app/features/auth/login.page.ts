import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth/auth.service';

@Component({
  imports: [ReactiveFormsModule, RouterLink],
  standalone: true,
  template: `
    <section class="auth-page">
      <a class="back-link" routerLink="/">← Back to home</a>
      <form class="auth-card" [formGroup]="form" (ngSubmit)="submit()">
        <span class="eyebrow">BUYER ACCESS</span>
        <h1>Welcome back</h1>
        <p class="intro">Sign in to explore our harvest and connect with Viadhai Farms.</p>

        @if (errorMessage()) {
          <div class="form-error" role="alert">{{ errorMessage() }}</div>
        }

        <label class="form-field">
          Email address
          <input type="email" formControlName="email" autocomplete="email" required />
          @if (form.controls.email.touched && form.controls.email.invalid) {
            <span class="field-error">Enter a valid email address.</span>
          }
        </label>

        <label class="form-field">
          Password
          <input type="password" formControlName="password" autocomplete="current-password" required />
          @if (form.controls.password.touched && form.controls.password.invalid) {
            <span class="field-error">Enter your password.</span>
          }
        </label>

        <button class="button submit-button" type="submit" [disabled]="form.invalid || submitting()">
          {{ submitting() ? 'Signing in…' : 'Sign in' }} <span aria-hidden="true">→</span>
        </button>
        <p class="switch-link">New to Viadhai Farms? <a routerLink="/register">Create an account</a></p>
      </form>
    </section>
  `,
  styles: `
    .auth-page { margin: 0 auto; max-width: 560px; padding: 42px 22px 90px; }
    .back-link { color: var(--color-muted); display: inline-block; font-size: 13px; margin-bottom: 18px; text-decoration: none; }
    .auth-card { background: white; border: 1px solid var(--color-line); padding: clamp(25px, 6vw, 46px); }
    h1 { font-family: var(--font-display); font-size: 38px; font-weight: 500; margin: 10px 0; }
    .intro, .switch-link { color: var(--color-muted); font-size: 13px; line-height: 1.7; }
    .intro { margin: 0 0 24px; }
    .submit-button { gap: 26px; width: 100%; }
    .switch-link { margin: 20px 0 0; text-align: center; }
    .switch-link a { color: var(--color-gold-dark); font-weight: 600; }
  `,
})
export class LoginPage {
  private readonly formBuilder = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);

  protected readonly submitting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly form = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(320)]],
    password: ['', [Validators.required, Validators.maxLength(128)]],
  });

  protected submit(): void {
    if (this.form.invalid || this.submitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set('');
    this.auth.login(this.form.getRawValue()).subscribe({
      next: (response) => {
        this.submitting.set(false);
        const requestedUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        const safeUrl = requestedUrl?.startsWith('/') && !requestedUrl.startsWith('//')
          ? requestedUrl
          : response.user.role === 'Admin' ? '/admin/products' : '/products';
        void this.router.navigateByUrl(safeUrl);
      },
      error: (error: HttpErrorResponse) => {
        this.submitting.set(false);
        this.errorMessage.set(error.status === 401
          ? 'The email or password is incorrect.'
          : 'Sign-in is unavailable right now. Please try again.');
      },
    });
  }
}
