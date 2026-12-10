import { HttpClient } from '@angular/common/http';
import { HttpErrorResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { BehaviorSubject, Observable, catchError, map, of, switchMap, tap, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { getApiErrorMessage, handleApiError } from '../core/http/api-error';
import { Cart, CartItemRequest } from '../core/models/ecommerce.models';

@Injectable({ providedIn: 'root' })
export class CartService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiBaseUrl}/Cart`;
  private readonly cartState = new BehaviorSubject<Cart | null>(null);

  readonly cart$ = this.cartState.asObservable();
  readonly cartCount$ = this.cart$.pipe(
    map((cart) => cart?.items.reduce((count, item) => count + item.quantity, 0) ?? 0),
  );
  readonly cartTotal$ = this.cart$.pipe(map((cart) => cart?.total ?? 0));

  clearLocalCart(): void {
    this.cartState.next(null);
  }

  getCart(): Observable<Cart | null> {
    return this.http.get<Cart>(this.url).pipe(
      catchError((error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 404) return of(null);
        return throwError(() => new Error(getApiErrorMessage(error)));
      }),
      tap((cart) => this.cartState.next(cart)),
    );
  }

  addItem(productId: number, quantity: number): Observable<Cart> {
    if (!Number.isInteger(quantity) || quantity <= 0) {
      return throwError(() => new Error('Quantity must be a positive whole number.'));
    }
    return this.http
      .post<Cart>(`${this.url}/items/${productId}`, { quantity } satisfies CartItemRequest)
      .pipe(
        handleApiError(),
        tap((cart) => this.cartState.next(cart)),
      );
  }

  updateQuantity(cartItemId: number, quantity: number): Observable<Cart> {
    if (!Number.isInteger(quantity) || quantity <= 0) {
      return throwError(() => new Error('Quantity must be a positive whole number.'));
    }
    return this.http
      .put<Cart>(`${this.url}/items/${cartItemId}`, { quantity } satisfies CartItemRequest)
      .pipe(
        handleApiError(),
        tap((cart) => this.cartState.next(cart)),
      );
  }

  removeItem(cartItemId: number): Observable<Cart | null> {
    return this.http.delete<void>(`${this.url}/items/${cartItemId}`).pipe(
      handleApiError(),
      switchMap(() => this.getCart()),
    );
  }
}
