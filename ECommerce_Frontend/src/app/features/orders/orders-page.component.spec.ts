import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { CustomerService } from '../../services/customer.service';
import { OrderService } from '../../services/order.service';
import { ProductService } from '../../services/product.service';
import { OrdersPageComponent } from './orders-page.component';

describe('OrdersPageComponent', () => {
  const order = { orderId: 8, orderDate: '2026-12-01T10:00:00Z', customerId: 3 };
  const customer = { customerId: 3, customerName: 'Casey', email: 'casey@example.com' };
  const product = { productId: 4, productName: 'Lamp', price: 18.5, stock: 7, categoryId: 2 };
  const orderService = {
    getAll: vi.fn().mockReturnValue(of([order])),
    getItems: vi.fn().mockReturnValue(of([])),
    create: vi.fn().mockReturnValue(of(order)),
    update: vi.fn().mockReturnValue(of(order)),
    delete: vi.fn().mockReturnValue(of(void 0)),
    createItem: vi.fn().mockReturnValue(of({ orderItemId: 9, orderId: 8, productId: 4, quantity: 2, unitPrice: 18.5 })),
    updateItem: vi.fn().mockReturnValue(of({ orderItemId: 9, orderId: 8, productId: 4, quantity: 2, unitPrice: 18.5 })),
    deleteItem: vi.fn().mockReturnValue(of(void 0)),
  };
  const customerService = { getAll: vi.fn().mockReturnValue(of([customer])) };
  const productService = { getAll: vi.fn().mockReturnValue(of([product])) };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [OrdersPageComponent],
      providers: [
        { provide: OrderService, useValue: orderService },
        { provide: CustomerService, useValue: customerService },
        { provide: ProductService, useValue: productService },
        provideRouter([]),
      ],
    }).compileComponents();
  });

  it('loads orders and their related customer and product data', () => {
    const fixture = TestBed.createComponent(OrdersPageComponent);
    fixture.detectChanges();

    expect(orderService.getAll).toHaveBeenCalledOnce();
    expect(customerService.getAll).toHaveBeenCalledOnce();
    expect(productService.getAll).toHaveBeenCalledOnce();
    expect(fixture.componentInstance.customerName(3)).toBe('Casey');
  });

  it('creates an order for a selected customer', () => {
    const fixture = TestBed.createComponent(OrdersPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.orderForm.setValue({
      orderDate: '2026-12-01T10:00',
      customerId: 3,
    });

    fixture.componentInstance.saveOrder();

    expect(orderService.create).toHaveBeenCalledWith({
      orderDate: new Date('2026-12-01T10:00').toISOString(),
      customerId: 3,
    });
  });

  it('adds product quantity and unit price to the selected order', () => {
    const fixture = TestBed.createComponent(OrdersPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.selectedOrderId = 8;
    fixture.componentInstance.itemForm.setValue({ productId: 4, quantity: 2, unitPrice: 18.5 });

    fixture.componentInstance.addItem();

    expect(orderService.createItem).toHaveBeenCalledWith({
      orderId: 8,
      productId: 4,
      quantity: 2,
      unitPrice: 18.5,
    });
  });

  it('updates an existing order item', () => {
    const fixture = TestBed.createComponent(OrdersPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.selectedOrderId = 8;
    fixture.componentInstance.editingItemId = 9;
    fixture.componentInstance.itemForm.setValue({ productId: 4, quantity: 3, unitPrice: 20 });

    fixture.componentInstance.addItem();

    expect(orderService.updateItem).toHaveBeenCalledWith(9, {
      orderId: 8,
      productId: 4,
      quantity: 3,
      unitPrice: 20,
    });
  });
});
