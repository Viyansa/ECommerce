import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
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
  const productsApi = {
    getAll: vi.fn().mockReturnValue(of([product])),
    create: vi.fn().mockReturnValue(of(product)),
    update: vi.fn().mockReturnValue(of(product)),
    delete: vi.fn().mockReturnValue(of(void 0)),
  };
  const categoriesApi = {
    getAll: vi.fn().mockReturnValue(of([{ categoryId: 2, categoryName: 'Lighting' }])),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [ProductsPageComponent],
      providers: [
        { provide: ProductService, useValue: productsApi },
        { provide: CategoryService, useValue: categoriesApi },
        provideRouter([]),
      ],
    }).compileComponents();
  });

  it('loads products and categories and renders a product card', () => {
    const fixture = TestBed.createComponent(ProductsPageComponent);
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(productsApi.getAll).toHaveBeenCalledOnce();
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
});
