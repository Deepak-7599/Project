import { Routes } from '@angular/router';
import { guestOnlyGuard, roleGuard } from './core/auth/auth.guards';

const rolePlaceholder = () =>
  import('./features/shared/feature-placeholder.page').then(
    (module) => module.FeaturePlaceholderPage,
  );

export const routes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./features/home/home.page').then((module) => module.HomePage),
  },
  {
    path: 'register',
    canActivate: [guestOnlyGuard],
    loadComponent: () =>
      import('./features/auth/register.page').then((module) => module.RegisterPage),
  },
  {
    path: 'login',
    canActivate: [guestOnlyGuard],
    loadComponent: () =>
      import('./features/auth/login.page').then((module) => module.LoginPage),
  },
  {
    path: 'products',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'Products' },
  },
  {
    path: 'products/:id',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'Product details' },
  },
  {
    path: 'about',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'About Us' },
  },
  {
    path: 'enquiries/new',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'Product enquiry' },
  },
  {
    path: 'admin/products',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () =>
      import('./features/admin/products.page').then((module) => module.ManageProductsPage),
  },
  {
    path: 'admin/about',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'Manage About Us content' },
  },
  {
    path: 'admin/customers',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'Customers' },
  },
  {
    path: 'admin/enquiries',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: rolePlaceholder,
    data: { title: 'Enquiries' },
  },
  {
    path: 'admin/accounts/new',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () =>
      import('./features/auth/admin-register.page').then((module) => module.AdminRegisterPage),
  },
  { path: '**', redirectTo: '' },
];
