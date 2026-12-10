import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { authInterceptor } from '../core/http/auth.interceptor';
import { CartService } from './cart.service';
import { OrderService } from './order.service';
import { ProductService } from './product.service';
import { TokenService } from '../core/services/token.service';

describe('Catalogue and cart HTTP integration', () => {
  let http: HttpTestingController;
  let products: ProductService;
  let cart: CartService;
  let orders: OrderService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    http = TestBed.inject(HttpTestingController);
    products = TestBed.inject(ProductService);
    cart = TestBed.inject(CartService);
    orders = TestBed.inject(OrderService);
    TestBed.inject(TokenService).store({
      token: 'customer-jwt',
      userId: 7,
      name: 'Customer',
      email: 'customer@example.com',
      role: 'Customer',
      expiresAt: new Date(Date.now() + 60_000).toISOString(),
    });
  });

  afterEach(() => {
    http.verify();
    localStorage.clear();
  });

  it('sends real catalogue queries and authenticated cart mutations through the shared HTTP client', () => {
    let sharedTotal = 0;
    cart.cartTotal$.subscribe((total) => (sharedTotal = total));

    products
      .search({
        keyword: 'lamp',
        categoryId: 2,
        minPrice: 10,
        maxPrice: 40,
        sortBy: 'price',
        sortOrder: 'asc',
        pageNumber: 1,
        pageSize: 10,
      })
      .subscribe();
    const search = http.expectOne(
      (request) =>
        request.url === '/api/Products/search' &&
        request.params.get('keyword') === 'lamp' &&
        request.params.get('categoryId') === '2' &&
        request.params.get('minPrice') === '10' &&
        request.params.get('maxPrice') === '40' &&
        request.params.get('sortBy') === 'price' &&
        request.params.get('sortOrder') === 'asc',
    );
    expect(search.request.headers.get('Authorization')).toBe('Bearer customer-jwt');
    search.flush({
      products: [],
      totalCount: 0,
      pageNumber: 1,
      pageSize: 10,
      totalPages: 0,
    });

    cart.addItem(12, 2).subscribe();
    const add = http.expectOne('/api/Cart/items/12');
    expect(add.request.method).toBe('POST');
    expect(add.request.headers.get('Authorization')).toBe('Bearer customer-jwt');
    add.flush({
      cartId: 3,
      createdAt: '2026-12-09T10:00:00Z',
      updatedAt: '2026-12-09T10:00:00Z',
      items: [
        {
          cartItemId: 4,
          productId: 12,
          productName: 'Lamp',
          unitPrice: 15,
          quantity: 2,
          subtotal: 30,
        },
      ],
      total: 30,
    });

    expect(sharedTotal).toBe(30);
  });

  it('sends customer checkout requests with the existing authentication token', () => {
    let orderId = 0;
    orders.checkout({ deliveryAddress: '18 Main Street' }).subscribe((order) => {
      orderId = order.orderId;
    });

    const checkout = http.expectOne('/api/Orders/checkout');
    expect(checkout.request.method).toBe('POST');
    expect(checkout.request.headers.get('Authorization')).toBe('Bearer customer-jwt');
    expect(checkout.request.body).toEqual({ deliveryAddress: '18 Main Street' });
    checkout.flush({
      orderId: 31,
      orderDate: '2026-12-10T10:00:00Z',
      totalAmount: 25,
      orderStatus: 'Pending',
      deliveryAddress: '18 Main Street',
      items: [],
      payments: [],
    });

    expect(orderId).toBe(31);
  });
});
