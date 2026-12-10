import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { OrderDetails } from '../../core/models/ecommerce.models';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-order-confirmation-page',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe, FormsModule, RouterLink],
  templateUrl: './order-confirmation-page.component.html',
  styleUrl: './order-workflow.component.css',
})
export class OrderConfirmationPageComponent implements OnInit {
  private readonly ordersApi = inject(OrderService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  order: OrderDetails | null = null;
  loading = true;
  paying = false;
  errorMessage = '';
  paymentMessage = '';
  paymentMethod = 'Card';

  get canPay(): boolean {
    return !!this.order && ['Pending', 'PaymentFailed'].includes(this.order.orderStatus);
  }

  ngOnInit(): void {
    const navigationState = this.router.getCurrentNavigation()?.extras.state;
    const paymentMessage = navigationState?.['paymentMessage'];
    if (typeof paymentMessage === 'string') this.paymentMessage = paymentMessage;

    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isSafeInteger(id) || id < 1) {
      this.errorMessage = 'Order not found.';
      this.loading = false;
      return;
    }
    this.loadOrder(id);
  }

  retryPayment(): void {
    if (!this.order || !this.canPay || this.paying) return;
    this.paying = true;
    this.errorMessage = '';
    this.ordersApi
      .processPayment(this.order.orderId, {
        paymentMethod: this.paymentMethod,
        amount: this.order.totalAmount,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (payment) => {
          this.paying = false;
          this.paymentMessage =
            payment.paymentStatus === 'Succeeded'
              ? 'Simulated payment completed successfully.'
              : 'The simulated payment failed. You can retry with another method.';
          this.loadOrder(this.order!.orderId);
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.paying = false;
        },
      });
  }

  private loadOrder(id: number): void {
    this.loading = true;
    this.errorMessage = '';
    this.ordersApi
      .getHistoryOrder(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (order) => {
          this.order = order;
          this.paymentMethod = order.payments.at(-1)?.paymentMethod ?? 'Card';
          this.loading = false;
        },
        error: (error: Error) => {
          this.order = null;
          this.errorMessage = error.message;
          this.loading = false;
        },
      });
  }
}
