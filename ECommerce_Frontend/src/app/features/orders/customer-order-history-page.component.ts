import { CommonModule, DatePipe, CurrencyPipe } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { OrderDetails } from '../../core/models/ecommerce.models';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-customer-order-history-page',
  standalone: true,
  imports: [CommonModule, DatePipe, CurrencyPipe, RouterLink],
  templateUrl: './customer-order-history-page.component.html',
  styleUrl: './order-workflow.component.css',
})
export class CustomerOrderHistoryPageComponent implements OnInit {
  private readonly ordersApi = inject(OrderService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  orders: OrderDetails[] = [];
  loading = true;
  errorMessage = '';

  ngOnInit(): void {
    this.ordersApi
      .getHistory()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (orders) => {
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

  paymentStatus(order: OrderDetails): string {
    return order.payments.at(-1)?.paymentStatus ?? 'Not paid';
  }
}
