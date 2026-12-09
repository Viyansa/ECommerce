import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { CartService } from '../../services/cart.service';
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
  const cartApi = {
    addItem: vi.fn().mockReturnValue(of({ cartId: 1, items: [], total: 0 })),
  };
  const auth = { hasRole: vi.fn().mockReturnValue(false) };

  beforeEach(async () => {
    vi.clearAllMocks();
    auth.hasRole.mockReturnValue(false);
    cartApi.addItem.mockReturnValue(of({ cartId: 1, items: [], total: 0 }));
    await TestBed.configureTestingModule({
      imports: [ProductDetailPageComponent],
      providers: [
        {
          provide: ActivatedRoute,
          useValue: { paramMap: of(convertToParamMap({ id: '4' })) },
        },
        { provide: ProductService, useValue: productsApi },
        { provide: CategoryService, useValue: categoriesApi },
        { provide: CartService, useValue: cartApi },
        { provide: AuthService, useValue: auth },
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

  it('lets an authenticated customer add a valid quantity to their cart', () => {
    auth.hasRole.mockReturnValue(true);
    const fixture = TestBed.createComponent(ProductDetailPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.quantityForm.controls.quantity.setValue(2);

    fixture.componentInstance.addToCart();

    expect(cartApi.addItem).toHaveBeenCalledWith(4, 2);
    expect(fixture.componentInstance.cartMessage).toBe('Added to your cart.');
  });

  it('rejects quantities exceeding the available stock', () => {
    auth.hasRole.mockReturnValue(true);
    const fixture = TestBed.createComponent(ProductDetailPageComponent);
    fixture.detectChanges();
    expect(fixture.componentInstance.isCustomer).toBe(true);
    expect(fixture.componentInstance.product).toEqual(product);
    fixture.componentInstance.quantityForm.controls.quantity.setValue(4);
    expect(fixture.componentInstance.quantityForm.controls.quantity.value).toBe(4);

    fixture.componentInstance.addToCart();

    expect(cartApi.addItem).not.toHaveBeenCalled();
    expect(fixture.componentInstance.errorMessage).toContain('exceeds available stock');
  });
});
