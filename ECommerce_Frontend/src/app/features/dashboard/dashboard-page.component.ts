import { CommonModule, DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { forkJoin } from 'rxjs';
import { Category, Customer, Order, Product } from '../../core/models/ecommerce.models';
import { CategoryService } from '../../services/category.service';
import { CustomerService } from '../../services/customer.service';
import { OrderService } from '../../services/order.service';
import { ProductService } from '../../services/product.service';

@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [CommonModule, DatePipe, RouterLink],
  templateUrl: './dashboard-page.component.html',
})
export class DashboardPageComponent implements OnInit {
  private readonly categoriesApi = inject(CategoryService);
  private readonly productsApi = inject(ProductService);
  private readonly customersApi = inject(CustomerService);
  private readonly ordersApi = inject(OrderService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  categories: Category[] = [];
  products: Product[] = [];
  customers: Customer[] = [];
  orders: Order[] = [];
  loading = false;
  errorMessage = '';

  get lowStockCount(): number {
    return this.products.filter((product) => product.stock < 5).length;
  }

  get recentOrders(): Order[] {
    return [...this.orders]
      .sort((left, right) => new Date(right.orderDate).getTime() - new Date(left.orderDate).getTime())
      .slice(0, 5);
  }

  ngOnInit(): void {
    this.loading = true;
    forkJoin({
      categories: this.categoriesApi.getAll(),
      products: this.productsApi.getAll(),
      customers: this.customersApi.getAll(),
      orders: this.ordersApi.getAll(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ categories, products, customers, orders }) => {
          this.categories = categories;
          this.products = products;
          this.customers = customers;
          this.orders = orders;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
      });
  }

  customerName(customerId: number): string {
    return this.customers.find((customer) => customer.customerId === customerId)?.customerName
      ?? 'Unknown customer';
  }
}
