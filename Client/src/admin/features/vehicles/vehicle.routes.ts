import { Route } from '@angular/router';
import { permissionAuthGuard } from '../../../core/guards/permissionAuthGuard.guard';

export const VEHICLE_ROUTES: Route[] = [
  {
    path: '',
    loadComponent: () => import('./vehicles.component').then(m => m.VehiclesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Vehicle.Read' }
  },
  {
    path: 'create-vehicle',
    loadComponent: () => import('./vehicle-form/vehicle-form.component').then(m => m.VehicleFormComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Vehicle.Create' }
  },
  {
    path: 'edit-vehicle/:id',
    loadComponent: () => import('./vehicle-form/vehicle-form.component').then(m => m.VehicleFormComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Vehicle.Update' }
  },
  {
    path: 'detail-vehicle/:id',
    loadComponent: () => import('./vehicle-detail/vehicle-detail.component').then(m => m.VehicleDetailComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'Vehicle.Read' }
  },
  {
    path: 'vehicle-types',
    loadComponent: () => import('./vehicle-types/vehicle-types.component').then(m => m.VehicleTypesComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'VehicleType.Read' }  // backend'deki gerçek koda göre
  },
  {
    path: 'vehicle-models',
    loadComponent: () => import('./vehicle-models/vehicle-models.component').then(m => m.VehicleModelsComponent),
    canActivate: [permissionAuthGuard],
    data: { requiredPermission: 'VehicleModel.Read' }  // backend'deki gerçek koda göre
  }
];