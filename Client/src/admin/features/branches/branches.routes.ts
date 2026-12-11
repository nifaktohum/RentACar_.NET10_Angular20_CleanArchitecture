import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const BRANCH_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./branches.component').then(m => m.BranchesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Branches.Read' }
  },
  {
    path: 'branch-create',
    loadComponent: () => import('./branch-create/branch-create.component').then(m => m.BranchCreateComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Branches.Create' }
  },
  {
    path: 'branch-edit/:id',
    loadComponent: () => import('./branch-create/branch-create.component').then(m => m.BranchCreateComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Branches.Update' }
  }
];