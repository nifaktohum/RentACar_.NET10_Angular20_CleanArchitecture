import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const PROTECTION_PACKAGE_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./protection-packages.component').then(m => m.ProtectionPackagesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'ProtectionPackage.Read' }
  },
  {
    path: 'benefits',
    loadComponent: () => import('./protection-benefits/protection-benefits.component').then(m => m.ProtectionBenefitsComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'ProtectionBenefit.Read' } // Backend'deki query'ye göre
  },
  {
    path: 'benefit-categories',
    loadComponent: () => import('./protection-benefits/benefit-categories/benefit-categories.component').then(m => m.BenefitCategoriesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'BenefitCategory.Read' }
  }
];