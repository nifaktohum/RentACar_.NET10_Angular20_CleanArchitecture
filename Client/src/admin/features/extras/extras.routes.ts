import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const EXTRA_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./extras.component').then(m => m.ExtrasComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Extras.Read' } // Eğer backend'de Extras.Read yoksa ProtectionPackage.Read yap
  },
  {
    path: 'extra-selector',
    loadComponent: () => import('./extra-selector/extra-selector.component').then(m => m.ExtraSelectorComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Extras.Read' }
  },
];