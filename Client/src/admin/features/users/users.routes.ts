import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const USERS_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./users.component').then(m => m.UsersComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Users.Read' }
  },
];