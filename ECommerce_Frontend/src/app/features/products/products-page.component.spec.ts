import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CategoryService } from '../../services/category.service';
import { ProductService } from '../../services/product.service';
import { ProductsPageComponent } from './products-page.component';

describe('ProductsPageComponent', () => {
  const product = {
    productId: 4,
    productName: 'Desk lamp',
    price: 24.5,
    stock: 3,
    categoryId: 2,
  };
  const searchResponse = {
    products: [product],
    totalCount: 1,
    pageNumber: 1,
    pageSize: 12,
    totalPages: 1,
  };
  const productsApi = {
    search: vi.fn().mockReturnValue(of(searchResponse)),
    create: vi.fn().mockReturnValue(of(product)),
    update: vi.fn().mockReturnValue(of(product)),
    delete: vi.fn().mockReturnValue(of(void 0)),
  };
  const categoriesApi = {
    getAll: vi.fn().mockReturnValue(of([{ categoryId: 2, categoryName: 'Lighting' }])),
  };
  const auth = { hasRole: vi.fn().mockReturnValue(true) };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [ProductsPageComponent],
      providers: [
        { provide: ProductService, useValue: productsApi },
        { provide: CategoryService, useValue: categoriesApi },
        { provide: AuthService, useValue: auth },
        provideRouter([]),
      ],
    }).compileComponents();
  });

  it('loads catalogue products and categories and renders a product card', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(productsApi.search).toHaveBeenCalledOnce();
    expect(productsApi.search).toHaveBeenCalledWith({
      keyword: undefined,
      categoryId: undefined,
      minPrice: undefined,
      maxPrice: undefined,
      sortBy: 'name',
      sortOrder: 'asc',
      pageNumber: 1,
      pageSize: 12,
    });
    expect(categoriesApi.getAll).toHaveBeenCalledOnce();
    expect(element.textContent).toContain('Desk lamp');
    expect(element.textContent).toContain('Lighting');
  });

  it('opens the product form from the add button', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();
    const addButton = (fixture.nativeElement as HTMLElement).querySelector<HTMLButtonElement>('.page-heading button')!;

    addButton.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.showForm).toBe(true);
    expect((fixture.nativeElement as HTMLElement).querySelector('#productName')).not.toBeNull();
  });

  it('receives the edit event from a product card', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();
    const editButton = (fixture.nativeElement as HTMLElement)
      .querySelector<HTMLButtonElement>('.product-card__actions button:nth-child(2)')!;

    editButton.click();
    fixture.detectChanges();

    expect(fixture.componentInstance.editingId).toBe(product.productId);
    expect(fixture.componentInstance.form.controls.productName.value).toBe('Desk lamp');
  });

  it('prevents a product with an invalid price from being submitted', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.startCreate();
    fixture.componentInstance.form.setValue({
      productName: 'Desk lamp',
      price: 0,
      stock: 1,
      categoryId: 2,
    });

    fixture.componentInstance.save();

    expect(productsApi.create).not.toHaveBeenCalled();
  });

  it('creates a valid product and shows confirmation', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.startCreate();
    fixture.componentInstance.form.setValue({
      productName: 'Desk lamp',
      price: 24.5,
      stock: 3,
      categoryId: 2,
    });

    fixture.componentInstance.save();

    expect(productsApi.create).toHaveBeenCalledWith({
      productName: 'Desk lamp',
      price: 24.5,
      stock: 3,
      categoryId: 2,
    });
    expect(fixture.componentInstance.successMessage).toBe('Product added.');
  });

  it('submits product edits and displays API errors', () => {
    productsApi.update.mockReturnValueOnce(throwError(() => new Error('Update rejected')));
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.edit(product);
    fixture.componentInstance.form.controls.stock.setValue(6);

    fixture.componentInstance.save();

    expect(productsApi.update).toHaveBeenCalledWith(4, {
      productName: 'Desk lamp',
      price: 24.5,
      stock: 6,
      categoryId: 2,
    });
    expect(fixture.componentInstance.errorMessage).toBe('Update rejected');
  });

  it('sends category, price, sorting, and pagination filters to the search API', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.searchForm.patchValue({
      keyword: ' lamp ',
      categoryId: 2,
      minPrice: 10,
      maxPrice: 40,
      sortBy: 'price',
      sortOrder: 'desc',
      pageNumber: 2,
      pageSize: 5,
    });

    expect(productsApi.search).toHaveBeenLastCalledWith({
      keyword: 'lamp',
      categoryId: 2,
      minPrice: 10,
      maxPrice: 40,
      sortBy: 'price',
      sortOrder: 'desc',
      pageNumber: 2,
      pageSize: 5,
    });
  });

  it('shows an empty state when there are no matching products', () => {
    productsApi.search.mockReturnValueOnce(of({
      products: [],
      totalCount: 0,
      pageNumber: 1,
      pageSize: 12,
      totalPages: 0,
    }));
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No products found');
  });

  it('shows API search errors', () => {
    productsApi.search.mockReturnValueOnce(throwError(() => new Error('Search failed')));
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Search failed');
  });

  it('shows category API errors instead of silently hiding a failed category filter', () => {
    categoriesApi.getAll.mockReturnValueOnce(throwError(() => new Error('Categories unavailable')));
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Categories unavailable');
  });
});
