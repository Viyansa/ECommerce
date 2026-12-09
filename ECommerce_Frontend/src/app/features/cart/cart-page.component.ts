import { AsyncPipe, CurrencyPipe, NgFor, NgIf } from '@angular/common';
import { Component, DestroyRef, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { RouterLink } from '@angular/router';
import { Observable, catchError, combineLatest, map, of, shareReplay, startWith } from 'rxjs';
import { Cart, CartItem } from '../../core/models/ecommerce.models';
import { CartService } from '../../services/cart.service';

@Component({
  selector: 'app-cart-page',
  standalone: true,
  imports: [AsyncPipe, CurrencyPipe, NgFor, NgIf, RouterLink],
  templateUrl: './cart-page.component.html',
  styleUrl: './cart-page.component.css',
})
export class CartPageComponent {
  private readonly cartApi = inject(CartService);
  private readonly destroyRef = inject(DestroyRef);

  readonly state$ = combineLatest([
    this.cartApi.cart$,
    this.cartApi.getCart().pipe(
      map(() => ({ loading: false, error: '' })),
      catchError((error: Error) => of({ loading: false, error: error.message })),
      startWith({ loading: true, error: '' }),
      shareReplay({ bufferSize: 1, refCount: true }),
    ),
  ]).pipe(map(([cart, state]) => ({ cart, ...state })));

  saving = false;
  errorMessage = '';

  changeQuantity(item: CartItem, delta: number): void {
    const quantity = item.quantity + delta;
    if (!Number.isInteger(quantity) || quantity <= 0) return;
    this.mutate(this.cartApi.updateQuantity(item.cartItemId, quantity));
  }

  remove(item: CartItem): void {
    this.mutate(this.cartApi.removeItem(item.cartItemId));
  }

  private mutate(operation: Observable<Cart | null>): void {
    if (this.saving) return;
    this.errorMessage = '';
    this.saving = true;
    operation.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.saving = false;
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
      },
    });
  }
}
