import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { of, Subject } from 'rxjs';
import { OrderDetails } from '../../core/models/ecommerce.models';
import { OrderService } from '../../services/order.service';
import { CustomerOrderDetailsPageComponent } from './customer-order-details-page.component';

describe('CustomerOrderDetailsPageComponent', () => {
  let fixture: ComponentFixture<CustomerOrderDetailsPageComponent>;
  let orderResponse: Subject<OrderDetails>;

  const order: OrderDetails = {
    orderId: 31,
    orderDate: '2026-12-10T10:00:00Z',
    totalAmount: 25,
    orderStatus: 'Paid',
    deliveryAddress: 'Name: Casey\n18 Main Street',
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
    getHistoryOrder: vi.fn(),
    cancelCustomerOrder: vi.fn(),
    processPayment: vi.fn(),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    orderResponse = new Subject<OrderDetails>();
    orderService.getHistoryOrder
      .mockReturnValueOnce(orderResponse)
      .mockReturnValue(of({ ...order, orderStatus: 'Cancelled' }));
    orderService.cancelCustomerOrder.mockReturnValue(of({ ...order, orderStatus: 'Cancelled' }));
    orderService.processPayment.mockReturnValue(
      of({
        paymentId: 52,
        orderId: 31,
        paymentMethod: 'Card',
        amount: 25,
        paymentStatus: 'Succeeded',
      }),
    );
    await TestBed.configureTestingModule({
      imports: [CustomerOrderDetailsPageComponent],
      providers: [
        { provide: OrderService, useValue: orderService },
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { paramMap: { get: () => '31' } } },
        },
      ],
    }).compileComponents();
    fixture = TestBed.createComponent(CustomerOrderDetailsPageComponent);
  });

  it('displays the historical item price, payment, total, and delivery address', () => {
    fixture.detectChanges();
    orderResponse.next(order);
    fixture.detectChanges();

    const content = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(content).toContain('Lamp');
    expect(content).toContain('$12.50');
    expect(content).toContain('$25.00');
    expect(content).toContain('Succeeded');
    expect(content).toContain('18 Main Street');
    expect(fixture.componentInstance.canCancel).toBe(true);
  });

  it('cancels eligible orders and reloads the order from the API', () => {
    fixture.detectChanges();
    orderResponse.next(order);
    fixture.detectChanges();

    fixture.componentInstance.cancelOrder();

    expect(orderService.cancelCustomerOrder).toHaveBeenCalledWith(31);
    expect(orderService.getHistoryOrder).toHaveBeenCalledTimes(2);
    expect(fixture.componentInstance.order?.orderStatus).toBe('Cancelled');
    expect(fixture.componentInstance.canCancel).toBe(false);
    expect(fixture.componentInstance.successMessage).toContain('Inventory has been restored');
  });

  it('does not request cancellation for an ineligible order', () => {
    fixture.detectChanges();
    orderResponse.next({ ...order, orderStatus: 'Shipped' });
    fixture.detectChanges();

    fixture.componentInstance.cancelOrder();

    expect(fixture.componentInstance.canCancel).toBe(false);
    expect(orderService.cancelCustomerOrder).not.toHaveBeenCalled();
  });
});
