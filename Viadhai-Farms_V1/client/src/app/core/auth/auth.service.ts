import { inject, Injectable, signal } from '@angular/core';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { catchError, map, Observable, of, tap, throwError } from 'rxjs';
import {
  AuthResponse,
  AuthUser,
  LoginRequest,
  RegisterAdminRequest,
  RegisterRequest,
} from './auth.models';

export const apiBaseUrl = 'http://localhost:5050/api';
const tokenStorageKey = 'viadhai.access-token';
const userStorageKey = 'viadhai.auth-user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly storedUser = signal<AuthUser | null>(this.restoreUser());
  private verified = false;

  get activeUser(): AuthUser | null {
    return this.token ? this.storedUser() : null;
  }

  get token(): string | null {
    const token = sessionStorage.getItem(tokenStorageKey);
    if (!token || this.isExpired(token)) {
      sessionStorage.removeItem(tokenStorageKey);
      sessionStorage.removeItem(userStorageKey);
      return null;
    }
    return token;
  }

  resolveUser(): Observable<AuthUser | null> {
    const token = this.token;
    if (!token) {
      return of(null);
    }

    if (this.verified && this.storedUser()) {
      return of(this.storedUser());
    }

    return this.http.get<AuthUser>(`${apiBaseUrl}/auth/me`).pipe(
      tap((user) => {
        this.storedUser.set(user);
        sessionStorage.setItem(userStorageKey, JSON.stringify(user));
        this.verified = true;
      }),
      map((user) => user),
      catchError((error: HttpErrorResponse) => {
        if (error.status === 401 || error.status === 403) {
          this.clearSession();
          return of(null);
        }
        return throwError(() => error);
      }),
    );
  }

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${apiBaseUrl}/auth/register`, request)
      .pipe(tap((response) => this.accept(response)));
  }

  registerAdmin(request: RegisterAdminRequest): Observable<AuthUser> {
    return this.http.post<AuthUser>(`${apiBaseUrl}/auth/admins`, request);
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<AuthResponse>(`${apiBaseUrl}/auth/login`, request)
      .pipe(tap((response) => this.accept(response)));
  }

  logout(): void {
    this.clearSession();
  }

  private accept(response: AuthResponse): void {
    sessionStorage.setItem(tokenStorageKey, response.accessToken);
    sessionStorage.setItem(userStorageKey, JSON.stringify(response.user));
    this.storedUser.set(response.user);
    this.verified = true;
  }

  private clearSession(): void {
    sessionStorage.removeItem(tokenStorageKey);
    sessionStorage.removeItem(userStorageKey);
    this.storedUser.set(null);
    this.verified = false;
  }

  private restoreUser(): AuthUser | null {
    const stored = sessionStorage.getItem(userStorageKey);
    if (!stored) {
      return null;
    }

    try {
      return JSON.parse(stored) as AuthUser;
    } catch {
      sessionStorage.removeItem(userStorageKey);
      return null;
    }
  }

  private isExpired(token: string): boolean {
    try {
      const payload = token.split('.')[1];
      if (!payload) {
        return true;
      }
      const base64 = payload.replace(/-/g, '+').replace(/_/g, '/');
      const decoded = JSON.parse(atob(base64)) as { exp?: number };
      return typeof decoded.exp !== 'number' || decoded.exp * 1000 <= Date.now();
    } catch {
      return true;
    }
  }
}
