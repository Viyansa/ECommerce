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

    service.updateItem(9, { ...payload, quantity: 3 }).subscribe((item) => expect(item.quantity).toBe(3));
    const update = http.expectOne('/api/OrderItems/9');
    expect(update.request.method).toBe('PUT');
    update.flush({ ...response, quantity: 3 });

    service.deleteItem(9).subscribe();
    const remove = http.expectOne('/api/OrderItems/9');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });
});
