import { inject } from '@angular/core';
import { ActivatedRouteSnapshot, CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';
import { SnackbarService } from '../services/snackbar.service';
import { PermissionService } from '../../admin/core/services/permission.service';

/** Route ağacında en yakın tanımlı requiredPermission'ı bulur (child → parent). */
function findRequiredPermission(route: ActivatedRouteSnapshot): string | undefined {
  for (let r: ActivatedRouteSnapshot | null = route; r; r = r.parent) {
    const perm = r.data['requiredPermission'] as string | undefined;
    if (perm) return perm;
  }
  return undefined;
}

export const permissionAuthGuard: CanActivateFn = (route, state) => {
  const authService = inject(AuthService);
  const permissionService = inject(PermissionService);
  const snackbarService = inject(SnackbarService);
  const router = inject(Router);

  // 1. Auth + token geçerliliği
  if (!authService.isAuthenticated() || authService.isTokenExpired()) {
    if (authService.getToken()) {
      authService.logout();
    }
    return router.createUrlTree(['/auth/login'], {
      queryParams: { returnUrl: state.url },
    });
  }

  // 2. Gerekli izin (kendi route'undan veya atalarından)
  const requiredPermission = findRequiredPermission(route);
  if (!requiredPermission) return true;

  // 3. Yetki kontrolü
  if (permissionService.hasPermission(requiredPermission)) return true;

  // 4. Yetkisiz → dashboard'a yönlendir (zaten oradaysa döngü yapma)
  if (state.url !== '/admin/dashboard') {
    snackbarService.info('Bu alana erişim yetkiniz bulunmamaktadır!');
    return router.createUrlTree(['/admin/dashboard']);
  }

  return false;
};