import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { CustomerAuthService } from '../services/customers/customer-auth.service';
/**
 * Giriş yapmış kullanıcıyı login/register sayfalarından uzak tutar.
 * - Admin/personel girişliyse → /admin/dashboard
 * - Müşteri girişliyse → /
 * - Kimse girişli değilse → login sayfası gösterilir
 */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const customerAuth = inject(CustomerAuthService);
  const router = inject(Router);

  if (auth.isAuthenticated()) {
    return router.createUrlTree(['/admin/dashboard']);
  }

  if (customerAuth.isAuthenticated()) {
    return router.createUrlTree(['/']);
  }

  return true;
};
