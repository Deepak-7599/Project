import { CanActivateFn, Router } from '@angular/router';
import { inject } from '@angular/core';
import { map } from 'rxjs';
import { AuthService } from './auth.service';
import { UserRole } from './auth.models';

export const guestOnlyGuard: CanActivateFn = () => {
  const router = inject(Router);
  return inject(AuthService)
    .resolveUser()
    .pipe(map((user) => (user ? router.parseUrl('/') : true)));
};

export function roleGuard(allowedRoles: readonly UserRole[]): CanActivateFn {
  return (_route, state) => {
    const router = inject(Router);
    return inject(AuthService)
      .resolveUser()
      .pipe(map((user) => {
        if (!user) {
          return router.createUrlTree(['/login'], { queryParams: { returnUrl: state.url } });
        }

        return user.role === 'Admin' || allowedRoles.includes(user.role)
          ? true
          : router.parseUrl('/');
      }));
  };
}
