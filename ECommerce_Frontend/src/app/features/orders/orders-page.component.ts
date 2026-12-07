import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import {
  Customer,
  Order,
  OrderItem,
  OrderItemRequest,
  OrderRequest,
  Product,
} from '../../core/models/ecommerce.models';
import { CustomerService } from '../../services/customer.service';
import { OrderService } from '../../services/order.service';
import { ProductService } from '../../services/product.service';

@Component({
  selector: 'app-orders-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './orders-page.component.html',
})
export class OrdersPageComponent implements OnInit {
  private readonly ordersApi = inject(OrderService);
  private readonly customersApi = inject(CustomerService);
  private readonly productsApi = inject(ProductService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly orderForm = this.formBuilder.nonNullable.group({
    orderDate: [this.localDateTime(), Validators.required],
    customerId: [0, [Validators.required, Validators.min(1)]],
  });

  readonly itemForm = this.formBuilder.nonNullable.group({
    productId: [0, [Validators.required, Validators.min(1)]],
    quantity: [1, [Validators.required, Validators.min(1)]],
    unitPrice: [0, [Validators.required, Validators.min(0.01)]],
  });

  orders: Order[] = [];
  customers: Customer[] = [];
  products: Product[] = [];
  items: OrderItem[] = [];
  selectedOrderId: number | null = null;
  editingOrderId: number | null = null;
  editingItemId: number | null = null;
  searchTerm = '';
  showOrderForm = false;
  loading = false;
  saving = false;
  errorMessage = '';
  successMessage = '';

  get selectedOrder(): Order | undefined {
    return this.orders.find((order) => order.orderId === this.selectedOrderId);
  }

  get selectedItems(): OrderItem[] {
    return this.items.filter((item) => item.orderId === this.selectedOrderId);
  }

  get filteredOrders(): Order[] {
    const search = this.searchTerm.trim().toLocaleLowerCase();
    return this.orders.filter((order) =>
      this.customerName(order.customerId).toLocaleLowerCase().includes(search)
      || String(order.orderId).includes(search),
    );
  }

  ngOnInit(): void {
    this.loadData();
    this.itemForm.controls.productId.valueChanges
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((productId) => this.selectProduct(productId));
  }

  loadData(): void {
    this.loading = true;
    this.errorMessage = '';
    forkJoin({
      orders: this.ordersApi.getAll(),
      items: this.ordersApi.getItems(),
      customers: this.customersApi.getAll(),
      products: this.productsApi.getAll(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ orders, items, customers, products }) => {
          this.orders = orders;
          this.items = items;
          this.customers = customers;
          this.products = products;
          if (this.selectedOrderId !== null && !orders.some((order) => order.orderId === this.selectedOrderId)) {
            this.selectedOrderId = null;
          }
          this.loading = false;
          this.changeDetector.markForCheck();
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
      });
  }

  customerName(customerId: number): string {
    return this.customers.find((customer) => customer.customerId === customerId)?.customerName
      ?? 'Unknown customer';
  }

  customerEmail(customerId: number): string {
    return this.customers.find((customer) => customer.customerId === customerId)?.email ?? '';
  }

  productName(productId: number): string {
    return this.products.find((product) => product.productId === productId)?.productName
      ?? 'Unknown product';
  }

  startCreateOrder(): void {
    this.editingOrderId = null;
    this.orderForm.reset({ orderDate: this.localDateTime(), customerId: 0 });
    this.showOrderForm = true;
    this.successMessage = '';
  }

  editOrder(order: Order): void {
    this.editingOrderId = order.orderId;
    this.orderForm.setValue({
      orderDate: this.toLocalDateTime(order.orderDate),
      customerId: order.customerId,
    });
    this.showOrderForm = true;
    this.successMessage = '';
  }

  cancelOrderForm(): void {
    this.editingOrderId = null;
    this.showOrderForm = false;
  }

  saveOrder(): void {
    this.errorMessage = '';
    this.successMessage = '';
    if (this.orderForm.invalid) {
      this.orderForm.markAllAsTouched();
      return;
    }

    const value = this.orderForm.getRawValue();
    const request: OrderRequest = {
      orderDate: new Date(value.orderDate).toISOString(),
      customerId: value.customerId,
    };
    const isNew = this.editingOrderId === null;
    const editingId = this.editingOrderId;
    const operation = editingId === null
      ? this.ordersApi.create(request)
      : this.ordersApi.update(editingId, request);
    this.saving = true;
    operation.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (order) => {
        this.successMessage = isNew ? 'Order created.' : 'Order updated.';
        this.selectedOrderId = order.orderId;
        this.saving = false;
        this.cancelOrderForm();
        this.changeDetector.markForCheck();
        this.loadData();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
        this.changeDetector.markForCheck();
      },
    });
  }

  selectOrder(order: Order): void {
    this.selectedOrderId = order.orderId;
    this.cancelItemEdit();
    this.successMessage = '';
    this.errorMessage = '';
  }

  editItem(item: OrderItem): void {
    this.editingItemId = item.orderItemId;
    this.itemForm.setValue({
      productId: item.productId,
      quantity: item.quantity,
      unitPrice: item.unitPrice,
    }, { emitEvent: false });
  }

  cancelItemEdit(): void {
    this.editingItemId = null;
    this.itemForm.reset({ productId: 0, quantity: 1, unitPrice: 0 });
  }

  selectProduct(productId: number): void {
    const product = this.products.find((item) => item.productId === productId);
    if (product) {
      this.itemForm.controls.unitPrice.setValue(product.price);
    }
  }

  addItem(): void {
    this.errorMessage = '';
    this.successMessage = '';
    if (this.selectedOrderId === null || this.itemForm.invalid) {
      this.itemForm.markAllAsTouched();
      return;
    }

    const value = this.itemForm.getRawValue();
    const request: OrderItemRequest = {
      orderId: this.selectedOrderId,
      productId: value.productId,
      quantity: value.quantity,
      unitPrice: value.unitPrice,
    };
    const editingItemId = this.editingItemId;
    const operation = editingItemId === null
      ? this.ordersApi.createItem(request)
      : this.ordersApi.updateItem(editingItemId, request);
    this.saving = true;
    operation.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = editingItemId === null ? 'Product added to the order.' : 'Order item updated.';
        this.saving = false;
        this.cancelItemEdit();
        this.changeDetector.markForCheck();
        this.loadData();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
        this.changeDetector.markForCheck();
      },
    });
  }

  removeItem(item: OrderItem): void {
    if (!window.confirm(`Remove ${this.productName(item.productId)} from this order?`)) {
      return;
    }
    this.ordersApi.deleteItem(item.orderItemId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = 'Order item removed.';
        this.changeDetector.markForCheck();
        this.loadData();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.changeDetector.markForCheck();
      },
    });
  }

  removeOrder(order: Order): void {
    if (!window.confirm(`Delete order #${order.orderId} and its items?`)) {
      return;
    }
    this.ordersApi.delete(order.orderId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = 'Order deleted.';
        this.changeDetector.markForCheck();
        this.loadData();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.changeDetector.markForCheck();
      },
    });
  }

  private localDateTime(): string {
    const now = new Date();
    const offset = now.getTimezoneOffset() * 60_000;
    return new Date(now.getTime() - offset).toISOString().slice(0, 16);
  }

  private toLocalDateTime(value: string): string {
    const date = new Date(value);
    const offset = date.getTimezoneOffset() * 60_000;
    return new Date(date.getTime() - offset).toISOString().slice(0, 16);
  }
}
