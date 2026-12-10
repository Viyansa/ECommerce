import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { FormsModule } from '@angular/forms';
import { OrderDetails } from '../../core/models/ecommerce.models';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-customer-order-details-page',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, DatePipe, FormsModule, RouterLink],
  templateUrl: './customer-order-details-page.component.html',
  styleUrl: './order-workflow.component.css',
})
export class CustomerOrderDetailsPageComponent implements OnInit {
  private readonly ordersApi = inject(OrderService);
  private readonly route = inject(ActivatedRoute);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  order: OrderDetails | null = null;
  loading = true;
  saving = false;
  paymentMethod = 'Card';
  errorMessage = '';
  successMessage = '';
  paymentMessage = '';

  get canCancel(): boolean {
    return !!this.order && ['Pending', 'PaymentFailed', 'Paid'].includes(this.order.orderStatus);
  }

  get canPay(): boolean {
    return !!this.order && ['Pending', 'PaymentFailed'].includes(this.order.orderStatus);
  }

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!Number.isSafeInteger(id) || id < 1) {
      this.errorMessage = 'Order not found.';
      this.loading = false;
      return;
    }
    this.loadOrder(id);
  }

  cancelOrder(): void {
    if (!this.order || !this.canCancel || this.saving) return;
    this.saving = true;
    this.errorMessage = '';
    this.successMessage = '';
    this.ordersApi
      .cancelCustomerOrder(this.order.orderId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.successMessage = 'Order cancelled. Inventory has been restored.';
          this.saving = false;
          this.loadOrder(this.order!.orderId, true);
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.saving = false;
        },
      });
  }

  retryPayment(): void {
    if (!this.order || !this.canPay || this.saving) return;
    const orderId = this.order.orderId;
    this.saving = true;
    this.errorMessage = '';
    this.paymentMessage = '';
    this.ordersApi
      .processPayment(orderId, {
        paymentMethod: this.paymentMethod,
        amount: this.order.totalAmount,
      })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (payment) => {
          this.paymentMessage =
            payment.paymentStatus === 'Succeeded'
              ? 'Simulated payment completed successfully.'
              : 'The simulated payment failed. You can try another method.';
          this.saving = false;
          this.changeDetector.markForCheck();
          this.loadOrder(orderId, true);
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.saving = false;
          this.changeDetector.markForCheck();
        },
      });
  }

  private loadOrder(id: number, preserveMessage = false): void {
    this.loading = true;
    this.errorMessage = '';
    if (!preserveMessage) this.successMessage = '';
    this.ordersApi
      .getHistoryOrder(id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (order) => {
          this.order = order;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
        error: (error: Error) => {
          this.order = null;
          this.errorMessage = error.message;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
      });
  }
}
