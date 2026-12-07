import { DatePipe, NgFor } from '@angular/common';
import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [DatePipe, NgFor, RouterLink, RouterLinkActive, RouterOutlet],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
})
export class App {
  readonly today = new Date();
  readonly navigation = [
    { label: 'Overview', path: '/dashboard', icon: '⌂' },
    { label: 'Categories', path: '/categories', icon: '◇' },
    { label: 'Products', path: '/products', icon: '▧' },
    { label: 'Customers', path: '/customers', icon: '◎' },
    { label: 'Orders', path: '/orders', icon: '↗' },
  ];
}
