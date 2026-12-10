import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { CartPageComponent } from './cart-page.component';

describe('CartPageComponent', () => {
  let http: HttpTestingController;

  const cart = {
    cartId: 5,
    createdAt: '2026-12-09T10:00:00Z',
    updatedAt: '2026-12-09T10:00:00Z',
    items: [
      {
        cartItemId: 9,
        productId: 3,
        productName: 'Lamp',
        unitPrice: 12.5,
        quantity: 2,
        subtotal: 25,
      },
    ],
    total: 25,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CartPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function createLoadedFixture() {
    const fixture = TestBed.createComponent(CartPageComponent);
    fixture.detectChanges();
    http.expectOne('/api/Cart').flush(cart);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  it('displays cart products, quantities, subtotals, and total', async () => {
    const fixture = await createLoadedFixture();
    const content = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(content).toContain('Lamp');
    expect(content).toContain('2');
    expect(content).toContain('$25.00');
    expect(content).toContain('Cart total');
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('a[href="/checkout"]'),
    ).not.toBeNull();
  });

  it('updates quantities from the cart controls', async () => {
    const fixture = await createLoadedFixture();
    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('[aria-label="Increase Lamp quantity"]')!
      .click();
    fixture.detectChanges();

    const request = http.expectOne('/api/Cart/items/9');
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ quantity: 3 });
    request.flush({
      ...cart,
      total: 37.5,
      items: [{ ...cart.items[0], quantity: 3, subtotal: 37.5 }],
    });
    await fixture.whenStable();
    fixture.detectChanges();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('$37.50');
  });

  it('prevents quantities from being decreased below one', async () => {
    const fixture = await createLoadedFixture();
    fixture.componentInstance.changeQuantity({ ...cart.items[0], quantity: 1 }, -1);

    http.expectNone('/api/Cart/items/9');
  });

  it('removes an item and refreshes the cart', async () => {
    const fixture = await createLoadedFixture();
    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.text-button--danger')!
      .click();

    http.expectOne('/api/Cart/items/9').flush(null);
    http.expectOne('/api/Cart').flush({ ...cart, items: [], total: 0 });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Your cart is empty');
  });

  it('shows an empty-cart state when the customer has no cart yet', async () => {
    const fixture = TestBed.createComponent(CartPageComponent);
    fixture.detectChanges();
    http.expectOne('/api/Cart').flush(null, { status: 404, statusText: 'Not Found' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Your cart is empty');
  });

  it('displays API errors from cart operations', async () => {
    const fixture = await createLoadedFixture();
    (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('[aria-label="Increase Lamp quantity"]')!
      .click();
    http
      .expectOne('/api/Cart/items/9')
      .flush({ detail: 'Stock is insufficient.' }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Stock is insufficient.');
  });
});
