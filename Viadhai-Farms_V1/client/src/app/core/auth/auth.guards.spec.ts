import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  CanActivateFn,
  provideRouter,
  Router,
  RouterStateSnapshot,
  UrlTree,
} from '@angular/router';
import { firstValueFrom, Observable, of } from 'rxjs';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { routes } from '../../app.routes';
import { AuthService } from './auth.service';
import { AuthUser, UserRole } from './auth.models';

const guestOnlyRoutes = routes.filter((route) => ['register', 'login'].includes(route.path ?? ''));
const customerRoutes = routes.filter((route) =>
  ['products', 'products/:id', 'about'].includes(route.path ?? ''),
);
const adminRoutes = routes.filter((route) => route.path?.startsWith('admin/'));

describe('application route guards', () => {
  const auth = {
    resolveUser: vi.fn<() => Observable<AuthUser | null>>(),
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), { provide: AuthService, useValue: auth }],
    });
  });

  afterEach(() => {
    TestBed.resetTestingModule();
  });

  it('allows guests only on registration and login routes', async () => {
    expect(guestOnlyRoutes).toHaveLength(2);
    for (const route of guestOnlyRoutes) {
      expect(await evaluateGuard(route, null)).toBe(true);

      for (const role of ['Customer', 'Admin'] as const) {
        const result = await evaluateGuard(route, userFor(role));
        expect(result).toBeInstanceOf(UrlTree);
        expect(TestBed.inject(Router).serializeUrl(result as UrlTree)).toBe('/');
      }
    }
  });

  it('allows Customers and Admins on all customer routes and redirects Guests to login', async () => {
    expect(customerRoutes).toHaveLength(3);
    for (const route of customerRoutes) {
      for (const role of ['Customer', 'Admin'] as const) {
        expect(await evaluateGuard(route, userFor(role))).toBe(true);
      }

      const result = await evaluateGuard(route, null);
      expect(result).toBeInstanceOf(UrlTree);
      const redirect = TestBed.inject(Router).serializeUrl(result as UrlTree);
      expect(redirect).toContain('/login');
      expect(redirect).toContain('returnUrl=');
    }
  });

  it('allows only Admins on all Admin routes', async () => {
    expect(adminRoutes).toHaveLength(6);
    for (const route of adminRoutes) {
      expect(await evaluateGuard(route, userFor('Admin'))).toBe(true);

      const customerRedirect = await evaluateGuard(route, userFor('Customer'));
      expect(customerRedirect).toBeInstanceOf(UrlTree);
      expect(TestBed.inject(Router).serializeUrl(customerRedirect as UrlTree)).toBe('/');

      const guestRedirect = await evaluateGuard(route, null);
      expect(guestRedirect).toBeInstanceOf(UrlTree);
      expect(TestBed.inject(Router).serializeUrl(guestRedirect as UrlTree)).toContain('/login');
    }
  });

  it('keeps Home unguarded and sends the enquiry shortcut through the guarded products route', () => {
    expect(routes.find((route) => route.path === '')?.canActivate).toBeUndefined();
    expect(routes.find((route) => route.path === 'enquiries/new')?.redirectTo).toBe('products');
    expect(routes.find((route) => route.path === '**')?.redirectTo).toBe('');
  });

  async function evaluateGuard(
    route: (typeof routes)[number],
    user: AuthUser | null,
  ): Promise<boolean | UrlTree> {
    const guard = route.canActivate?.find(
      (candidate): candidate is CanActivateFn => typeof candidate === 'function',
    );
    if (!guard) {
      throw new Error(`Route ${route.path} has no guard.`);
    }

    auth.resolveUser.mockReturnValue(of(user));
    const url = route.path ? `/${route.path.replace(':id', '1')}` : '/';
    const result = TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, { url } as RouterStateSnapshot),
    );
    return await firstValueFrom(result as Observable<boolean | UrlTree>);
  }
});

function userFor(role: UserRole): AuthUser {
  return {
    id: 1,
    fullName: 'Test User',
    email: 'test@example.test',
    role,
    companyName: null,
    country: null,
    mobile: null,
  };
}
