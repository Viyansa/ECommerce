import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CustomerService } from './customer.service';

describe('CustomerService', () => {
  let service: CustomerService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CustomerService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets customers and a customer by id', () => {
    service.getAll().subscribe((customers) => expect(customers).toHaveLength(1));
    const list = http.expectOne('/api/Customers');
    expect(list.request.method).toBe('GET');
    list.flush([{ customerId: 3, customerName: 'Casey', email: 'casey@example.com' }]);

    service.getById(3).subscribe((customer) => expect(customer.email).toBe('casey@example.com'));
    const detail = http.expectOne('/api/Customers/3');
    expect(detail.request.method).toBe('GET');
    detail.flush({ customerId: 3, customerName: 'Casey', email: 'casey@example.com' });
  });

  it('creates, updates and deletes a customer', () => {
    const payload = { customerName: 'Casey', email: 'casey@example.com' };
    service.create(payload).subscribe((customer) => expect(customer.customerId).toBe(3));
    const create = http.expectOne('/api/Customers');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(payload);
    create.flush({ customerId: 3, ...payload });

    service.update(3, { ...payload, customerName: 'Casey Updated' })
      .subscribe((customer) => expect(customer.customerName).toBe('Casey Updated'));
    const update = http.expectOne('/api/Customers/3');
    expect(update.request.method).toBe('PUT');
    update.flush({ customerId: 3, ...payload, customerName: 'Casey Updated' });

    service.delete(3).subscribe();
    const remove = http.expectOne('/api/Customers/3');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });
});
