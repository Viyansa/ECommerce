import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { Router, provideRouter } from '@angular/router';
import { Cart } from '../../core/models/ecommerce.models';
import { CartService } from '../../services/cart.service';
import { CheckoutPageComponent } from './checkout-page.component';

describe('CheckoutPageComponent', () => {
  let http: HttpTestingController;

  const cart: Cart = {
    cartId: 5,
    createdAt: '2026-12-10T10:00:00Z',
    updatedAt: '2026-12-10T10:00:00Z',
    items: [
      {
        cartItemId: 11,
        productId: 3,
        productName: 'Lamp',
        unitPrice: 12.5,
        quantity: 2,
        subtotal: 25,
      },
      {
        cartItemId: 12,
        productId: 4,
        productName: 'Book',
        unitPrice: 5,
        quantity: 1,
        subtotal: 5,
      },
    ],
    total: 30,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [CheckoutPageComponent],
      providers: [provideHttpClient(), provideHttpClientTesting(), provideRouter([])],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  async function createLoadedFixture(cartResponse: Cart | null = cart) {
    const fixture = TestBed.createComponent(CheckoutPageComponent);
    fixture.detectChanges();
    http.expectOne('/api/Cart').flush(cartResponse);
    await fixture.whenStable();
    fixture.detectChanges();
    return fixture;
  }

  function setValidAddress(fixture: ComponentFixture<CheckoutPageComponent>): void {
    fixture.componentInstance.form.patchValue({
      fullName: 'Casey Customer',
      phoneNumber: '+14155552671',
      address: '18 Main Street',
      city: 'San Francisco',
      state: 'California',
      postalCode: '94105',
      paymentMethod: 'Card',
    });
  }

  it('creates and loads checkout form and displays products with calculated subtotals and total', async () => {
    const fixture = await createLoadedFixture();
    const component = fixture.componentInstance;
    const content = (fixture.nativeElement as HTMLElement).textContent ?? '';

    expect(component.form).toBeTruthy();
    expect(component.form.controls.items.length).toBe(2);
    expect(component.totalAmount).toBe(30);
    expect(content).toContain('Lamp');
    expect(content).toContain('Book');
    expect(content).toContain('$25.00');
    expect(content).toContain('$30.00');
  });

  it('validates required address fields, phone numbers, and postal codes', async () => {
    const fixture = await createLoadedFixture();
    const form = fixture.componentInstance.form;

    expect(form.invalid).toBe(true);
    setValidAddress(fixture);
    expect(form.valid).toBe(true);

    form.controls.phoneNumber.setValue('not-a-phone');
    expect(form.controls.phoneNumber.invalid).toBe(true);
    form.controls.phoneNumber.setValue('+14155552671');
    form.controls.postalCode.setValue('1!');
    expect(form.controls.postalCode.invalid).toBe(true);
    form.controls.address.setValue('     ');
    expect(form.controls.address.invalid).toBe(true);
  });

  it('enforces minimum and maximum lengths', async () => {
    const fixture = await createLoadedFixture();
    const controls = fixture.componentInstance.form.controls;

    controls.fullName.setValue('A');
    expect(controls.fullName.errors?.['minlength']).toBeTruthy();
    controls.fullName.setValue('C'.repeat(121));
    expect(controls.fullName.errors?.['maxlength']).toBeTruthy();
    controls.address.setValue('Road');
    expect(controls.address.errors?.['minlength']).toBeTruthy();
    controls.address.setValue('R'.repeat(201));
    expect(controls.address.errors?.['maxlength']).toBeTruthy();
  });

  it('does not submit an invalid form', async () => {
    const fixture = await createLoadedFixture();
    fixture.componentInstance.placeOrder();

    expect(fixture.componentInstance.form.touched).toBe(true);
    http.expectNone('/api/Orders/checkout');
  });

  it('does not allow checkout when the cart is empty', async () => {
    const fixture = await createLoadedFixture(null);
    fixture.componentInstance.placeOrder();

    expect(fixture.componentInstance.errorMessage).toContain('cart is empty');
    http.expectNone('/api/Orders/checkout');
  });

  it('displays cart loading errors and provides a retry action', async () => {
    const fixture = TestBed.createComponent(CheckoutPageComponent);
    fixture.detectChanges();
    http
      .expectOne('/api/Cart')
      .flush({ detail: 'Cart service unavailable.' }, { status: 503, statusText: 'Unavailable' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain(
      'Cart service unavailable.',
    );
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Try again');
  });

  it('creates the order, clears local cart after creation, then simulates payment', async () => {
    const fixture = await createLoadedFixture();
    const component = fixture.componentInstance;
    const cartApi = TestBed.inject(CartService);
    const navigate = vi.spyOn(TestBed.inject(Router), 'navigate').mockResolvedValue(true);
    let sharedCart: Cart | null = cart;
    cartApi.cart$.subscribe((value) => (sharedCart = value));
    setValidAddress(fixture);
    component.placeOrder();

    const checkout = http.expectOne('/api/Orders/checkout');
    expect(checkout.request.method).toBe('POST');
    expect(checkout.request.body.deliveryAddress).toContain('Name: Casey Customer');
    expect(checkout.request.body.deliveryAddress).toContain('Phone: +14155552671');
    expect(checkout.request.body.deliveryAddress).toContain('San Francisco, California 94105');
    const order = {
      orderId: 31,
      orderDate: '2026-12-10T10:00:00Z',
      totalAmount: 30,
      orderStatus: 'Pending',
      deliveryAddress: checkout.request.body.deliveryAddress,
      items: [],
      payments: [],
    };
    checkout.flush(order);
    expect(sharedCart).toBeNull();

    const payment = http.expectOne('/api/Orders/history/31/payments');
    expect(payment.request.body).toEqual({ paymentMethod: 'Card', amount: 30 });
    payment.flush({
      paymentId: 51,
      orderId: 31,
      paymentMethod: 'Card',
      amount: 30,
      paymentStatus: 'Succeeded',
    });
    await fixture.whenStable();

    expect(navigate).toHaveBeenCalledWith(['/order-confirmation', 31], {
      state: { paymentMessage: '' },
    });
  });

  it('keeps the cart and displays the checkout API error when order creation fails', async () => {
    const fixture = await createLoadedFixture();
    setValidAddress(fixture);
    fixture.componentInstance.placeOrder();
    http
      .expectOne('/api/Orders/checkout')
      .flush({ detail: 'Insufficient stock.' }, { status: 400, statusText: 'Bad Request' });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.componentInstance.errorMessage).toBe('Insufficient stock.');
    let cartValue: Cart | null = null;
    TestBed.inject(CartService).cart$.subscribe((value) => (cartValue = value));
    expect(cartValue).toEqual(cart);
  });
});
