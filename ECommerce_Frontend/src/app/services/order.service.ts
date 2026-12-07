import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handleApiError } from '../core/http/api-error';
import {
  Order,
  OrderItem,
  OrderItemRequest,
  OrderRequest,
} from '../core/models/ecommerce.models';

@Injectable({ providedIn: 'root' })
export class OrderService {
  private readonly http = inject(HttpClient);
  private readonly ordersUrl = `${environment.apiBaseUrl}/Orders`;
  private readonly itemsUrl = `${environment.apiBaseUrl}/OrderItems`;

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
