import { CommonModule } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  FormBuilder,
  FormControl,
  FormGroup,
  ReactiveFormsModule,
  Validators,
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { catchError, map, of, switchMap } from 'rxjs';
import { Cart, CartItem } from '../../core/models/ecommerce.models';
import { CartService } from '../../services/cart.service';
import { OrderService } from '../../services/order.service';
import {
  nonEmptyTextValidator,
  phoneNumberValidator,
  postalCodeValidator,
} from './delivery-address.validators';

type CheckoutItemControls = {
  productId: FormControl<number>;
  productName: FormControl<string>;
  quantity: FormControl<number>;
  unitPrice: FormControl<number>;
};

@Component({
  selector: 'app-checkout-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './checkout-page.component.html',
  styleUrl: '../orders/order-workflow.component.css',
})
export class CheckoutPageComponent implements OnInit {
  private readonly cartApi = inject(CartService);
  private readonly ordersApi = inject(OrderService);
  private readonly formBuilder = inject(FormBuilder).nonNullable;
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly form = this.formBuilder.group({
    fullName: [
      '',
      [
        Validators.required,
        nonEmptyTextValidator,
        Validators.minLength(2),
        Validators.maxLength(120),
      ],
    ],
    phoneNumber: [
      '',
      [Validators.required, Validators.pattern(/^\+?[1-9]\d{9,14}$/), phoneNumberValidator],
    ],
    address: [
      '',
      [
        Validators.required,
        nonEmptyTextValidator,
        Validators.minLength(5),
        Validators.maxLength(200),
      ],
    ],
    city: [
      '',
      [
        Validators.required,
        nonEmptyTextValidator,
        Validators.minLength(2),
        Validators.maxLength(50),
      ],
    ],
    state: [
      '',
      [
        Validators.required,
        nonEmptyTextValidator,
        Validators.minLength(2),
        Validators.maxLength(50),
      ],
    ],
    postalCode: [
      '',
      [
        Validators.required,
        nonEmptyTextValidator,
        Validators.minLength(4),
        Validators.maxLength(10),
        Validators.pattern(/^[A-Za-z0-9][A-Za-z0-9 -]{2,9}$/),
        postalCodeValidator,
      ],
    ],
    paymentMethod: ['Card', Validators.required],
    items: this.formBuilder.array<FormGroup<CheckoutItemControls>>([]),
  });

  cart: Cart | null = null;
  loading = true;
  submitting = false;
  errorMessage = '';

  get orderItems(): FormGroup<CheckoutItemControls>[] {
    return this.form.controls.items.controls;
  }

  get totalAmount(): number {
    return Number(
      this.orderItems
        .reduce(
          (total, item) => total + item.controls.unitPrice.value * item.controls.quantity.value,
          0,
        )
        .toFixed(2),
    );
  }

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    this.loading = true;
    this.errorMessage = '';
    this.cartApi
      .getCart()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (cart) => {
          this.setCart(cart);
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

  placeOrder(): void {
    if (this.submitting) return;
    this.errorMessage = '';
    if (!this.cart?.items.length) {
      this.errorMessage = 'Your cart is empty. Add items before checking out.';
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    const deliveryAddress = [
      `Name: ${value.fullName.trim()}`,
      `Phone: ${value.phoneNumber.trim()}`,
      value.address.trim(),
      `${value.city.trim()}, ${value.state.trim()} ${value.postalCode.trim()}`,
    ].join('\n');

    this.submitting = true;
    this.ordersApi
      .checkout({ deliveryAddress })
      .pipe(
        switchMap((order) => {
          this.cartApi.clearLocalCart();
          return this.ordersApi
            .processPayment(order.orderId, {
              paymentMethod: value.paymentMethod,
              amount: order.totalAmount,
            })
            .pipe(
              map((payment) => ({
                order,
                paymentMessage:
                  payment.paymentStatus === 'Failed'
                    ? 'The order was placed, but the simulated payment failed. You can retry from the confirmation page.'
                    : '',
              })),
              catchError((error: Error) =>
                of({
                  order,
                  paymentMessage: `The order was placed, but payment could not be completed: ${error.message}`,
                }),
              ),
            );
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: (result) => {
          this.submitting = false;
          void this.router.navigate(['/order-confirmation', result.order.orderId], {
            state: { paymentMessage: result.paymentMessage },
          });
          this.changeDetector.markForCheck();
        },
        error: (error: Error | HttpErrorResponse) => {
          this.errorMessage = error.message;
          this.submitting = false;
          this.changeDetector.markForCheck();
        },
      });
  }

  private setCart(cart: Cart | null): void {
    this.cart = cart;
    this.form.setControl(
      'items',
      this.formBuilder.array((cart?.items ?? []).map((item) => this.createItemForm(item))),
    );
  }

  private createItemForm(item: CartItem): FormGroup<CheckoutItemControls> {
    return this.formBuilder.group({
      productId: this.formBuilder.control(item.productId),
      productName: this.formBuilder.control(item.productName),
      quantity: this.formBuilder.control(item.quantity, [Validators.required, Validators.min(1)]),
      unitPrice: this.formBuilder.control(item.unitPrice, [
        Validators.required,
        Validators.min(0.01),
      ]),
    });
  }
}
