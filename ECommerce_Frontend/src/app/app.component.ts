import { AsyncPipe, DatePipe, NgFor, NgIf } from '@angular/common';
import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { CartService } from './services/cart.service';
import { AuthService } from './services/auth.service';

interface NavigationItem {
  label: string;
  path: string;
  icon: string;
  role?: 'Admin';
}

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [AsyncPipe, DatePipe, NgFor, NgIf, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
})
export class App {
  private readonly auth = inject(AuthService);
  private readonly cart = inject(CartService);
  private readonly router = inject(Router);
  readonly today = new Date();
  readonly currentUser$ = this.auth.auth$;
  readonly cartCount$ = this.cart.cartCount$;
  readonly navigation: NavigationItem[] = [
    { label: 'Overview', path: '/dashboard', icon: '⌂' },
    { label: 'Categories', path: '/categories', icon: '◇' },
    { label: 'Products', path: '/products', icon: '▧' },
    { label: 'Customers', path: '/customers', icon: '◎' },
    { label: 'Orders', path: '/orders', icon: '↗', role: 'Admin' },
  ];

  logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
