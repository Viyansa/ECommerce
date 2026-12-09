import { TestBed } from '@angular/core/testing';
import { Product } from '../../core/models/ecommerce.models';
import { ProductCardComponent } from './product-card.component';

describe('ProductCardComponent', () => {
  const product: Product = {
    productId: 7,
    productName: 'Desk lamp',
    price: 24.5,
    stock: 3,
    categoryId: 2,
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({ imports: [ProductCardComponent] }).compileComponents();
  });

  it('renders the product and category passed from its parent', () => {
    const fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', product);
    fixture.componentRef.setInput('categoryName', 'Lighting');
    fixture.detectChanges();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Desk lamp');
    expect(element.textContent).toContain('Lighting');
    expect(element.textContent).toContain('$24.50');
  });

  it('emits the product id when details is clicked', () => {
    const fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', product);
    fixture.detectChanges();
    const emitted: number[] = [];
    fixture.componentInstance.viewDetails.subscribe((id) => emitted.push(id));

    (fixture.nativeElement as HTMLElement).querySelector('button')!.click();

    expect(emitted).toEqual([7]);
  });

  it('emits edit and remove events for its parent component', () => {
    const fixture = TestBed.createComponent(ProductCardComponent);
    fixture.componentRef.setInput('product', product);
    fixture.componentRef.setInput('adminActions', true);
    fixture.detectChanges();
    const edited: Product[] = [];
    const removed: number[] = [];
    fixture.componentInstance.edit.subscribe((value) => edited.push(value));
    fixture.componentInstance.remove.subscribe((id) => removed.push(id));
    const buttons = (fixture.nativeElement as HTMLElement).querySelectorAll('button');

    buttons[1].click();
    buttons[2].click();

    expect(edited).toEqual([product]);
    expect(removed).toEqual([7]);
  });
});
