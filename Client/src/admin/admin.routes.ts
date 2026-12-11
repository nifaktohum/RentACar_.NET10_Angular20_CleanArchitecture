import { Routes } from "@angular/router";
import { AdminLayoutComponent } from "./layouts/admin-layout/admin-layout.component";
import { permissionAuthGuard } from "../core/guards/permissionAuthGuard.guard";
import { adminAuthGuard } from "../core/guards/admin-auth.guard"; // ← Ekle

export const ADMIN_ROUTES: Routes = [
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
  {
    path: '',
    component: AdminLayoutComponent,
    canActivate: [adminAuthGuard], 
    children: [
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' },

      {
        path: 'dashboard',
        loadComponent: () => import('./features/dashboard/dashboard.component').then(m => m.DashboardComponent)
      },
      {
        path: 'branches',
        loadChildren: () => import('./features/branches/branches.routes').then(m => m.BRANCH_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Branches.Read' }
      },
      {
        path: 'roles',
        loadChildren: () => import('./features/roles/roles.routes').then(m => m.ROLES_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Roles.Read' }
      },
      {
        path: 'users',
        loadChildren: () => import('./features/users/users.routes').then(m => m.USERS_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Users.Read' }
      },
      {
        path: 'categories',
        loadChildren: () => import('./features/categories/categories.routes').then(m => m.CATEGORIES_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Categories.Read' }
      },
      {
        path: 'protection-packages',
        loadChildren: () => import('./features/protection-packages/protection-packages.routes').then(m => m.PROTECTION_PACKAGE_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'ProtectionPackage.Read' }
      },
      {
        path: 'extras',
        loadChildren: () => import('./features/extras/extras.routes').then(m => m.EXTRA_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Extras.Read' }  
      },
      {
        path: 'vehicles',
        loadChildren: () => import('./features/vehicles/vehicle.routes').then(m => m.VEHICLE_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Vehicles.Read' } 
      },
      {
        path: 'customers',
        loadChildren: () => import('./features/customers/customers.routes').then(m => m.CUSTOMER_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Customers.Read' }
      },
      {
        path: 'reservations',
        loadChildren: () => import('./features/reservations/reservation.routes').then(m => m.RESERVATION_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Reservations.Read' }
      },
      {
        path: 'rentals',
        loadChildren: () => import('./features/rentals/rental.routes').then(m => m.RENTAL_ROUTES),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Rentals.Read' }
      },
      // ✅ YENİ: Ekspertiz (Teslimat/İade) Sayfası
      {
        path: 'inspections/:id/:mode',
        loadComponent: () => import('./features/inspection-form/inspection-form.component').then(m => m.InspectionFormComponent),
        canActivate: [permissionAuthGuard],
        data: { requiredPermission: 'Inspections.Create' } // veya Read/Update
      },
    ]
  },
];