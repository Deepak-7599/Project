import { Routes } from '@angular/router';
import { guestOnlyGuard, roleGuard } from './core/auth/auth.guards';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () => import('./features/home/home.page').then((module) => module.HomePage),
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
    loadComponent: () => import('./features/auth/login.page').then((module) => module.LoginPage),
  },
  {
    path: 'products',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: () =>
      import('./features/products/products.page').then((module) => module.ProductsPage),
  },
  {
    path: 'products/:id',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: () =>
      import('./features/products/product-detail.page').then((module) => module.ProductDetailPage),
  },
  {
    path: 'about',
    canActivate: [roleGuard(['Customer', 'Admin'])],
    loadComponent: () => import('./features/about/about.page').then((module) => module.AboutPage),
  },
  {
    path: 'enquiries/new',
    redirectTo: 'products',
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
    loadComponent: () =>
      import('./features/admin/about.page').then((module) => module.ManageAboutPage),
  },
  {
    path: 'admin/customers',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () =>
      import('./features/admin/customers.page').then((module) => module.AdminCustomersPage),
  },
  {
    path: 'admin/customers/:id/enquiries',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () =>
      import('./features/admin/customer-enquiries.page').then(
        (module) => module.AdminCustomerEnquiriesPage,
      ),
  },
  {
    path: 'admin/enquiries',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () =>
      import('./features/admin/enquiries.page').then((module) => module.AdminEnquiriesPage),
  },
  {
    path: 'admin/accounts/new',
    canActivate: [roleGuard(['Admin'])],
    loadComponent: () =>
      import('./features/auth/admin-register.page').then((module) => module.AdminRegisterPage),
  },
  { path: '**', redirectTo: '' },
];
