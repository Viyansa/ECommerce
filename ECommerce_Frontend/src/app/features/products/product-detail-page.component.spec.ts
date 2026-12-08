import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CategoryService } from '../../services/category.service';
import { ProductService } from '../../services/product.service';
import { ProductDetailPageComponent } from './product-detail-page.component';

describe('ProductDetailPageComponent', () => {
  const product = {
    productId: 4,
    productName: 'Desk lamp',
    price: 24.5,
    stock: 3,
    categoryId: 2,
  };
  const productsApi = {
    getById: vi.fn().mockReturnValue(of(product)),
  };
  const categoriesApi = {
    getAll: vi.fn().mockReturnValue(of([{ categoryId: 2, categoryName: 'Lighting' }])),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [ProductDetailPageComponent],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: '4' })) },
        },
        { provide: ProductService, useValue: productsApi },
        { provide: CategoryService, useValue: categoriesApi },
      ],
    }).compileComponents();
  });

  it('loads product details and displays price, stock, and category', () => {
    const fixture = TestBed.createComponent(ProductDetailPageComponent);
    fixture.detectChanges();

    const content = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(productsApi.getById).toHaveBeenCalledWith(4);
    expect(categoriesApi.getAll).toHaveBeenCalledOnce();
    expect(content).toContain('Desk lamp');
    expect(content).toContain('$24.50');
    expect(content).toContain('3');
    expect(content).toContain('Lighting');
  });

  it('shows an error when the product request fails', () => {
    productsApi.getById.mockReturnValueOnce(throwError(() => new Error('Product unavailable')));
    const fixture = TestBed.createComponent(ProductDetailPageComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.errorMessage).toBe('Product unavailable');
  });
});
