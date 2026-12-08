import { Routes } from '@angular/router';
import { adminGuard, authGuard } from './core/guards/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'login',
    loadComponent: () => import('./features/auth/login.component').then((module) => module.LoginComponent),
  },
  {
    path: 'register',
    loadComponent: () => import('./features/auth/register.component').then((module) => module.RegisterComponent),
  },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./features/dashboard/dashboard-page.component').then((module) => module.DashboardPageComponent),
  },
  {
    path: 'categories',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./features/categories/categories-page.component').then((module) => module.CategoriesPageComponent),
  },
  {
    path: 'products',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./features/products/products-page.component').then((module) => module.ProductsPageComponent),
  },
  {
    path: 'products/:id',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./features/products/product-detail-page.component').then((module) => module.ProductDetailPageComponent),
  },
  {
    path: 'customers',
    loadComponent: () =>
      import('./features/customers/customers-page.component').then((module) => module.CustomersPageComponent),
  },
  {
    path: 'orders',
    loadComponent: () =>
      import('./features/orders/orders-page.component').then((module) => module.OrdersPageComponent),
  },
  { path: '**', redirectTo: 'dashboard' },
];
