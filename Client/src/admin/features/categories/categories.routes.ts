import { Route } from "@angular/router";
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const CATEGORIES_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./categories.component').then(m => m.CategoriesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Categories.Read' }
  },
  {
    path: 'category-create',
    loadComponent: () => import('./categories.component').then(m => m.CategoriesComponent),
    canActivate: [permissionAuthGuard],
    data: {
      mode: 'page',
      requiredPermission: 'Categories.Create'  
    }
  }
];