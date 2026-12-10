import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { Subject } from 'rxjs';
import { OrderDetails } from '../../core/models/ecommerce.models';
import { OrderService } from '../../services/order.service';
import { CustomerOrderHistoryPageComponent } from './customer-order-history-page.component';

describe('CustomerOrderHistoryPageComponent', () => {
  let fixture: ComponentFixture<CustomerOrderHistoryPageComponent>;
  let orders: Subject<OrderDetails[]>;
  const order: OrderDetails = {
    orderId: 31,
    orderDate: '2026-12-10T10:00:00Z',
    totalAmount: 25,
    orderStatus: 'Paid',
    deliveryAddress: '18 Main Street',
    items: [
      {
        orderItemId: 41,
        productId: 3,
        productName: 'Lamp',
        quantity: 2,
        unitPrice: 12.5,
        subtotal: 25,
      },
    ],
    payments: [
      {
        paymentId: 51,
        orderId: 31,
        paymentMethod: 'Card',
        amount: 25,
        paymentStatus: 'Succeeded',
      },
    ],
  };
  const orderService = {
    getHistory: vi.fn(),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    orders = new Subject<OrderDetails[]>();
    orderService.getHistory.mockReturnValue(orders);
    await TestBed.configureTestingModule({
      imports: [CustomerOrderHistoryPageComponent],
      providers: [{ provide: OrderService, useValue: orderService }, provideRouter([])],
    }).compileComponents();
    fixture = TestBed.createComponent(CustomerOrderHistoryPageComponent);
  });

  it('loads real orders with totals, payment status, and detail navigation', () => {
    fixture.detectChanges();
    orders.next([order]);
    fixture.detectChanges();

    const content = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(orderService.getHistory).toHaveBeenCalledOnce();
    expect(content).toContain('Order #31');
    expect(content).toContain('$25.00');
    expect(content).toContain('Succeeded');
    expect(
      (fixture.nativeElement as HTMLElement).querySelector('a[href="/my-orders/31"]'),
    ).not.toBeNull();
  });

  it('shows an empty state when the customer has no orders', () => {
    fixture.detectChanges();
    orders.next([]);
    fixture.detectChanges();

    expect((fixture.nativeElement as HTMLElement).textContent).toContain('No orders yet');
  });
});
