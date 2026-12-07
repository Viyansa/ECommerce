import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { CategoryService } from './category.service';

describe('CategoryService', () => {
  let service: CategoryService;
  let http: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(CategoryService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('gets the category collection', () => {
    service.getAll().subscribe((categories) => expect(categories).toEqual([{ categoryId: 1, categoryName: 'Books' }]));

    const request = http.expectOne('/api/Categories');
    expect(request.request.method).toBe('GET');
    request.flush([{ categoryId: 1, categoryName: 'Books' }]);
  });

  it('gets one category by id', () => {
    service.getById(1).subscribe((category) => expect(category.categoryName).toBe('Books'));

    const request = http.expectOne('/api/Categories/1');
    expect(request.request.method).toBe('GET');
    request.flush({ categoryId: 1, categoryName: 'Books' });
  });

  it('creates a category', () => {
    service.create({ categoryName: 'Books' }).subscribe((category) => expect(category.categoryId).toBe(1));

    const request = http.expectOne('/api/Categories');
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({ categoryName: 'Books' });
    request.flush({ categoryId: 1, categoryName: 'Books' });
  });

  it('updates and deletes a category', () => {
    service.update(1, { categoryName: 'Reading' }).subscribe((category) => expect(category.categoryName).toBe('Reading'));
    const update = http.expectOne('/api/Categories/1');
    expect(update.request.method).toBe('PUT');
    update.flush({ categoryId: 1, categoryName: 'Reading' });

    service.delete(1).subscribe();
    const remove = http.expectOne('/api/Categories/1');
    expect(remove.request.method).toBe('DELETE');
    remove.flush(null, { status: 204, statusText: 'No Content' });
  });

  it('converts an API conflict response to a useful error', () => {
    let receivedError: unknown;
    service.create({ categoryName: 'Books' }).subscribe({ error: (error: unknown) => receivedError = error });

    http.expectOne('/api/Categories').flush(
      { detail: 'Category already exists.' },
      { status: 409, statusText: 'Conflict' },
    );

    expect(receivedError).toBeInstanceOf(Error);
    expect((receivedError as Error).message).toBe('Category already exists.');
  });
});
