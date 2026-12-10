import { Routes } from '@angular/router';
import { adminGuard, customerGuard } from './core/guards/auth.guards';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
  {
    path: 'login',
    loadComponent: () =>
      import('./features/auth/login.component').then((module) => module.LoginComponent),
  },
  {
    path: 'register',
    loadComponent: () =>
      import('./features/auth/register.component').then((module) => module.RegisterComponent),
  },
  {
    path: 'dashboard',
    loadComponent: () =>
      import('./features/dashboard/dashboard-page.component').then(
        (module) => module.DashboardPageComponent,
      ),
  },
  {
    path: 'categories',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./features/categories/categories-page.component').then(
        (module) => module.CategoriesPageComponent,
      ),
  },
  {
    path: 'products',
    loadComponent: () =>
      import('./features/products/products-page.component').then(
        (module) => module.ProductsPageComponent,
      ),
  },
  {
    path: 'products/:id',
    loadComponent: () =>
      import('./features/products/product-detail-page.component').then(
        (module) => module.ProductDetailPageComponent,
      ),
  },
  {
    path: 'cart',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./features/cart/cart-page.component').then((module) => module.CartPageComponent),
  },
  {
    path: 'checkout',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./features/checkout/checkout-page.component').then(
        (module) => module.CheckoutPageComponent,
      ),
  },
  {
    path: 'order-confirmation/:id',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./features/orders/order-confirmation-page.component').then(
        (module) => module.OrderConfirmationPageComponent,
      ),
  },
  {
    path: 'my-orders',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./features/orders/customer-order-history-page.component').then(
        (module) => module.CustomerOrderHistoryPageComponent,
      ),
  },
  {
    path: 'my-orders/:id',
    canActivate: [customerGuard],
    loadComponent: () =>
      import('./features/orders/customer-order-details-page.component').then(
        (module) => module.CustomerOrderDetailsPageComponent,
      ),
  },
  {
    path: 'customers',
    loadComponent: () =>
      import('./features/customers/customers-page.component').then(
        (module) => module.CustomersPageComponent,
      ),
  },
  {
    path: 'orders',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./features/orders/orders-page.component').then(
        (module) => module.OrdersPageComponent,
      ),
  },
  { path: '**', redirectTo: 'dashboard' },
];
