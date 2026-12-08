import { AsyncPipe, DatePipe, NgFor, NgIf } from '@angular/common';
import { Component, inject } from '@angular/core';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './services/auth.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [AsyncPipe, DatePipe, NgFor, NgIf, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
})
export class App {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  readonly today = new Date();
  readonly currentUser$ = this.auth.auth$;
  readonly navigation = [
    { label: 'Overview', path: '/dashboard', icon: '⌂' },
    { label: 'Categories', path: '/categories', icon: '◇' },
    { label: 'Products', path: '/products', icon: '▧' },
    { label: 'Customers', path: '/customers', icon: '◎' },
    { label: 'Orders', path: '/orders', icon: '↗' },
  ];

  logout(): void {
    this.auth.logout();
    void this.router.navigate(['/login']);
  }
}
