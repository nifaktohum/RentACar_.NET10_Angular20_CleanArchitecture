import { Routes } from '@angular/router';
import { guestGuard } from '../../core/guards/guest.guard';

export const CUSTOMER_AUTH_ROUTES: Routes = [
  {
    path: '',
    redirectTo: 'customer-login',
    pathMatch: 'full',
  },
  {
    path: 'customer-login',
    title: 'Müşteri Girişi',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./login/login.component').then(m => m.LoginComponent),
  },
  {
    path: 'register-individual',
    title: 'Bireysel Kayıt',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./register-individual/register-individual.component').then(
        m => m.RegisterIndividualComponent
      ),
  },
  {
    path: 'register-corporate',
    title: 'Kurumsal Kayıt',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./register-corporate/register-corporate.component').then(
        m => m.RegisterCorporateComponent
      ),
  },
  {
    path: 'forgot-password',
    title: 'Şifremi Unuttum',
    canActivate: [guestGuard],
    loadComponent: () =>
      import('./forgot-password/forgot-password.component').then(
        m => m.ForgotPasswordComponent
      ),
  },
  {
    path: '**',
    redirectTo: 'customer-login',
  },
];