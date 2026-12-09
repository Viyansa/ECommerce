import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Cart } from '../core/models/ecommerce.models';
import { CartService } from './cart.service';

describe('CartService', () => {
  let service: CartService;
  let http: HttpTestingController;

  const cart: Cart = {
    cartId: 5,
    createdAt: '2026-12-09T10:00:00Z',
    updatedAt: '2026-12-09T10:00:00Z',
    items: [{
      cartItemId: 9,
      productId: 3,
      productName: 'Lamp',
      unitPrice: 12.5,
      quantity: 2,
      subtotal: 25,
    }],
    total: 25,
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CartService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('retrieves a cart and updates shared cart state, count, and total', () => {
    let sharedCart: Cart | null = null;
    let count = 0;
    let total = 0;
    service.cart$.subscribe((value) => sharedCart = value);
    service.cartCount$.subscribe((value) => count = value);
    service.cartTotal$.subscribe((value) => total = value);

    service.getCart().subscribe();
    const request = http.expectOne('/api/Cart');
    expect(request.request.method).toBe('GET');
    request.flush(cart);

    expect(sharedCart).toEqual(cart);
    expect(count).toBe(2);
    expect(total).toBe(25);
  });

  it('adds an item and stores the server-calculated cart', () => {
    let sharedCart: Cart | null = null;
    service.cart$.subscribe((value) => sharedCart = value);
    service.addItem(3, 2).subscribe();
    const request = http.expectOne('/api/Cart/items/3');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ quantity: 2 });
    request.flush(cart);

    expect(sharedCart).toEqual(cart);
  });

  it('updates item quantity using the server cart response', () => {
    service.updateQuantity(9, 3).subscribe();
    const request = http.expectOne('/api/Cart/items/9');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ quantity: 3 });
    request.flush({ ...cart, total: 37.5, items: [{ ...cart.items[0], quantity: 3, subtotal: 37.5 }] });
  });

  it('removes an item then refreshes the canonical cart', () => {
    service.removeItem(9).subscribe((result) => expect(result?.items).toEqual([]));
    const remove = http.expectOne('/api/Cart/items/9');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null);

    const refresh = http.expectOne('/api/Cart');
    refresh.flush({ ...cart, items: [], total: 0 });
  });

  it('rejects invalid quantities without sending requests', () => {
    let error = '';
    service.addItem(3, 0).subscribe({ error: (value: Error) => error = value.message });

    expect(error).toBe('Quantity must be a positive whole number.');
    http.expectNone('/api/Cart/items/3');
  });

  it('surfaces cart API errors', () => {
    let error = '';
    service.getCart().subscribe({ error: (value: Error) => error = value.message });
    http.expectOne('/api/Cart').flush(
      { detail: 'Cart unavailable.' },
      { status: 503, statusText: 'Unavailable' },
    );

    expect(error).toBe('Cart unavailable.');
  });

  it('treats a missing cart as an empty cart', () => {
    let result: Cart | null | undefined;
    service.getCart().subscribe((value) => result = value);
    http.expectOne('/api/Cart').flush(null, { status: 404, statusText: 'Not Found' });

    expect(result).toBeNull();
  });
});
