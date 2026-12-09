import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { ProductService } from './product.service';

describe('ProductService', () => {
  let service: ProductService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(ProductService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets products and a product by id', () => {
    service.getAll().subscribe((products) => expect(products).toHaveLength(1));
    const list = http.expectOne('/api/Products');
    expect(list.request.method).toBe('GET');
    list.flush([{ productId: 4, productName: 'Lamp', price: 18.5, stock: 7, categoryId: 2 }]);

    service.getById(4).subscribe((product) => expect(product.categoryId).toBe(2));
    const detail = http.expectOne('/api/Products/4');
    expect(detail.request.method).toBe('GET');
    detail.flush({ productId: 4, productName: 'Lamp', price: 18.5, stock: 7, categoryId: 2 });
  });

  it('searches with keyword, category, price, sorting, and page query parameters', () => {
    let result: unknown;
    service.search({
      keyword: ' lamp ',
      categoryId: 2,
      minPrice: 10,
      maxPrice: 25,
      sortBy: 'price',
      sortOrder: 'desc',
      pageNumber: 2,
      pageSize: 5,
    }).subscribe((response) => result = response);

    const request = http.expectOne((candidate) =>
      candidate.url === '/api/Products/search'
      && candidate.params.get('keyword') === 'lamp'
      && candidate.params.get('categoryId') === '2'
      && candidate.params.get('minPrice') === '10'
      && candidate.params.get('maxPrice') === '25'
      && candidate.params.get('sortBy') === 'price'
      && candidate.params.get('sortOrder') === 'desc'
      && candidate.params.get('pageNumber') === '2'
      && candidate.params.get('pageSize') === '5',
    );
    expect(request.request.method).toBe('GET');
    request.flush({
      products: [],
      totalCount: 0,
      pageNumber: 2,
      pageSize: 5,
      totalPages: 0,
    });

    expect(result).toEqual({
      products: [],
      totalCount: 0,
      pageNumber: 2,
      pageSize: 5,
      totalPages: 0,
    });
  });

  it('creates, updates and deletes a product using backend DTO fields', () => {
    const payload = { productName: 'Lamp', price: 18.5, stock: 7, categoryId: 2 };
    service.create(payload).subscribe((product) => expect(product.productId).toBe(4));
    const create = http.expectOne('/api/Products');
    expect(create.request.method).toBe('POST');
    expect(create.request.body).toEqual(payload);
    create.flush({ productId: 4, ...payload });

    service.update(4, { ...payload, stock: 5 }).subscribe((product) => expect(product.stock).toBe(5));
    const update = http.expectOne('/api/Products/4');
    expect(update.request.method).toBe('PUT');
    update.flush({ productId: 4, ...payload, stock: 5 });

    service.delete(4).subscribe();
    const remove = http.expectOne('/api/Products/4');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('reports an API connection failure clearly', () => {
    let receivedError: unknown;
    service.getAll().subscribe({ error: (error: unknown) => receivedError = error });

    http.expectOne('/api/Products').error(new ProgressEvent('error'));

    expect((receivedError as Error).message).toContain('Cannot reach the API');
  });

  it('surfaces a not-found response from the API', () => {
    let receivedError: unknown;
    service.getById(404).subscribe({ error: (error: unknown) => receivedError = error });

    http.expectOne('/api/Products/404').flush(
      { detail: 'Product not found.' },
      { status: 404, statusText: 'Not Found' },
    );

    expect((receivedError as Error).message).toBe('Product not found.');
  });
});
