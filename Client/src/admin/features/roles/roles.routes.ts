import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const ROLES_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./roles.component').then(m => m.RolesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Roles.Read' }
  },
];