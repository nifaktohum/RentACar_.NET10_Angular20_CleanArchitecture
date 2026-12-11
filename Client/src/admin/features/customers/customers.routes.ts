import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const CUSTOMER_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./customers.component').then(m => m.CustomersComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Customers.Read' }
  },
  {
    path: 'detail/:id',
    loadComponent: () => import('./customer-detail/customer-detail.component').then(m => m.CustomerDetailComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Customers.Read' }
  },
  {
    path: 'blacklist',
    loadComponent: () => import('./black-list/blacklist.component').then(m => m.BlacklistComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Customers.Blacklist' } 
  },
  {
    path: 'blacklist/:id',
    loadComponent: () => import('./black-list/blacklist.component').then(m => m.BlacklistComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Customers.Blacklist' }
  }
];