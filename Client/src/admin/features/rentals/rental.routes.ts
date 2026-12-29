import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const RENTAL_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./rentals.component').then(m => m.RentalsComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Rentals.Read' }
  },
  {
    path: 'active',
    loadComponent: () => import('./rentals-active/rentals-active.component').then(m => m.RentalsActiveComponent)
  },
  {
    path: 'create',
    loadComponent: () => import('./rental-form/rental-form.component').then(m => m.RentalFormComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Rentals.Create' }
  },
  {
    path: 'detail/:id',
    loadComponent: () => import('./rental-detail/rental-detail.component').then(m => m.RentalDetailComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Rentals.Read' }
  }
];