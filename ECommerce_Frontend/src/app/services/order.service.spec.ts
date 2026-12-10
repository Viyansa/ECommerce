import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { OrderService } from './order.service';

describe('OrderService', () => {
  let service: OrderService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(OrderService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets orders and creates, updates and deletes orders', () => {
    const order = { orderId: 8, orderDate: '2026-12-01T10:00:00Z', customerId: 3 };
    service.getAll().subscribe((orders) => expect(orders).toEqual([order]));
    const list = http.expectOne('/api/Orders');
    expect(list.request.method).toBe('GET');
    list.flush([order]);

    service.getById(8).subscribe((result) => expect(result.orderId).toBe(8));
    const detail = http.expectOne('/api/Orders/8');
    expect(detail.request.method).toBe('GET');
    detail.flush(order);

    const payload = { orderDate: order.orderDate, customerId: 3 };
    service.create(payload).subscribe((result) => expect(result.orderId).toBe(8));
    const create = http.expectOne('/api/Orders');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(payload);
    create.flush(order);

    service.update(8, payload).subscribe((result) => expect(result.customerId).toBe(3));
    const update = http.expectOne('/api/Orders/8');
    expect(update.request.method).toBe('PUT');
    update.flush(order);

    service.delete(8).subscribe();
    const remove = http.expectOne('/api/Orders/8');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('manages order items using the existing OrderItems route', () => {
    const payload = { orderId: 8, productId: 4, quantity: 2, unitPrice: 15 };
    const response = { orderItemId: 9, ...payload };
    service.getItems().subscribe((items) => expect(items).toEqual([response]));
    const list = http.expectOne('/api/OrderItems');
    expect(list.request.method).toBe('GET');
    list.flush([response]);

    service.createItem(payload).subscribe((item) => expect(item.orderItemId).toBe(9));
    const create = http.expectOne('/api/OrderItems');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(payload);
    create.flush(response);

    service
      .updateItem(9, { ...payload, quantity: 3 })
      .subscribe((item) => expect(item.quantity).toBe(3));
    const update = http.expectOne('/api/OrderItems/9');
    expect(update.request.method).toBe('PUT');
    update.flush({ ...response, quantity: 3 });

    service.deleteItem(9).subscribe();
    const remove = http.expectOne('/api/OrderItems/9');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('creates checkout orders, loads customer history and details, processes payment, and cancels', () => {
    const checkoutRequest = { deliveryAddress: 'Name: Casey\n1 Main Street' };
    const order = {
      orderId: 31,
      orderDate: '2026-12-10T10:00:00Z',
      totalAmount: 25,
      orderStatus: 'Pending',
      deliveryAddress: checkoutRequest.deliveryAddress,
      items: [
        {
          orderItemId: 41,
          productId: 3,
          productName: 'Lamp',
          quantity: 2,
          unitPrice: 12.5,
          subtotal: 25,
        },
      ],
      payments: [],
    };

    service.checkout(checkoutRequest).subscribe((result) => expect(result).toEqual(order));
    const checkout = http.expectOne('/api/Orders/checkout');
    expect(checkout.request.method).toBe('POST');
    expect(checkout.request.body).toEqual(checkoutRequest);
    checkout.flush(order);

    service.getHistory().subscribe((result) => expect(result).toEqual([order]));
    const history = http.expectOne('/api/Orders/history');
    expect(history.request.method).toBe('GET');
    history.flush([order]);

    service.getHistoryOrder(31).subscribe((result) => expect(result.orderId).toBe(31));
    const details = http.expectOne('/api/Orders/history/31');
    expect(details.request.method).toBe('GET');
    details.flush(order);

    const payment = {
      paymentId: 51,
      orderId: 31,
      paymentMethod: 'Card',
      amount: 25,
      paymentStatus: 'Succeeded',
    };
    service.processPayment(31, { paymentMethod: 'Card', amount: 25 }).subscribe((result) => {
      expect(result).toEqual(payment);
    });
    const processPayment = http.expectOne('/api/Orders/history/31/payments');
    expect(processPayment.request.method).toBe('POST');
    expect(processPayment.request.body).toEqual({ paymentMethod: 'Card', amount: 25 });
    processPayment.flush(payment);

    service
      .cancelCustomerOrder(31)
      .subscribe((result) => expect(result.orderStatus).toBe('Cancelled'));
    const cancel = http.expectOne('/api/Orders/history/31/cancel');
    expect(cancel.request.method).toBe('POST');
    expect(cancel.request.body).toEqual({});
    cancel.flush({ ...order, orderStatus: 'Cancelled' });
  });

  it('surfaces checkout API errors for invalid checkout requests', () => {
    let message = '';
    service.checkout({ deliveryAddress: '' }).subscribe({
      error: (error: Error) => (message = error.message),
    });
    http
      .expectOne('/api/Orders/checkout')
      .flush(
        { detail: 'Delivery address is required.' },
        { status: 400, statusText: 'Bad Request' },
      );

    expect(message).toBe('Delivery address is required.');
  });
});
