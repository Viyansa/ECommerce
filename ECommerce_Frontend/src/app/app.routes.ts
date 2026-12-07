import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./features/dashboard/dashboard-page.component').then((module) => module.DashboardPageComponent),
  },
  {
    path: 'categories',
    loadComponent: () =>
      import('./features/categories/categories-page.component').then((module) => module.CategoriesPageComponent),
  },
  {
    path: 'products',
    loadComponent: () =>
      import('./features/products/products-page.component').then((module) => module.ProductsPageComponent),
  },
  {
    path: 'products/:id',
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
