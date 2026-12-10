import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handleApiError } from '../core/http/api-error';
import {
  Order,
  OrderDetails,
  OrderItem,
  OrderItemRequest,
  OrderRequest,
  CheckoutRequest,
  Payment,
  PaymentRequest,
} from '../core/models/ecommerce.models';

@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly ordersUrl = `${environment.apiBaseUrl}/Orders`;
  private readonly itemsUrl = `${environment.apiBaseUrl}/OrderItems`;
  private readonly customerOrdersUrl = `${this.ordersUrl}/history`;

  checkout(request: CheckoutRequest): Observable<OrderDetails> {
    return this.http
      .post<OrderDetails>(`${this.ordersUrl}/checkout`, request)
      .pipe(handleApiError());
  }

  getHistory(): Observable<OrderDetails[]> {
    return this.http.get<OrderDetails[]>(this.customerOrdersUrl).pipe(handleApiError());
  }

  getHistoryOrder(id: number): Observable<OrderDetails> {
    return this.http.get<OrderDetails>(`${this.customerOrdersUrl}/${id}`).pipe(handleApiError());
  }

  processPayment(id: number, request: PaymentRequest): Observable<Payment> {
    return this.http
      .post<Payment>(`${this.customerOrdersUrl}/${id}/payments`, request)
      .pipe(handleApiError());
  }

  cancelCustomerOrder(id: number): Observable<OrderDetails> {
    return this.http
      .post<OrderDetails>(`${this.customerOrdersUrl}/${id}/cancel`, {})
      .pipe(handleApiError());
  }

  getAll(): Observable<Order[]> {
    return this.http.get<Order[]>(this.ordersUrl).pipe(handleApiError());
  }

  getById(id: number): Observable<Order> {
    return this.http.get<Order>(`${this.ordersUrl}/${id}`).pipe(handleApiError());
  }

  create(request: OrderRequest): Observable<Order> {
    return this.http.post<Order>(this.ordersUrl, request).pipe(handleApiError());
  }

  update(id: number, request: OrderRequest): Observable<Order> {
    return this.http.put<Order>(`${this.ordersUrl}/${id}`, request).pipe(handleApiError());
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.ordersUrl}/${id}`).pipe(handleApiError());
  }

  getItems(): Observable<OrderItem[]> {
    return this.http.get<OrderItem[]>(this.itemsUrl).pipe(handleApiError());
  }

  createItem(request: OrderItemRequest): Observable<OrderItem> {
    return this.http.post<OrderItem>(this.itemsUrl, request).pipe(handleApiError());
  }

  updateItem(id: number, request: OrderItemRequest): Observable<OrderItem> {
    return this.http.put<OrderItem>(`${this.itemsUrl}/${id}`, request).pipe(handleApiError());
  }

  deleteItem(id: number): Observable<void> {
    return this.http.delete<void>(`${this.itemsUrl}/${id}`).pipe(handleApiError());
  }
}
