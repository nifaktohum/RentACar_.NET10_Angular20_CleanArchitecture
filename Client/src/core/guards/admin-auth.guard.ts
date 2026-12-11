import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

export const adminAuthGuard: CanActivateFn = (_route, state) => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (authService.isAuthenticated() && !authService.isTokenExpired()) {
    return true;
  }

  if (authService.getToken()) {
    authService.logout();  // expired token'ı temizle
  }

  // Giriş sonrası kullanıcıyı kaldığı yere geri götür
  return router.createUrlTree(['/auth/login'], {
    queryParams: { returnUrl: state.url },
  });
};