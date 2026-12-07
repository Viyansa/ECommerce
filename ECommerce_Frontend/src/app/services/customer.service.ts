import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handleApiError } from '../core/http/api-error';
import { Customer, CustomerRequest } from '../core/models/ecommerce.models';

@Injectable({ providedIn: 'root' })
export class CustomerService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiBaseUrl}/Customers`;

  getAll(): Observable<Customer[]> {
    return this.http.get<Customer[]>(this.url).pipe(handleApiError());
  }

  getById(id: number): Observable<Customer> {
    return this.http.get<Customer>(`${this.url}/${id}`).pipe(handleApiError());
  }

  create(request: CustomerRequest): Observable<Customer> {
    return this.http.post<Customer>(this.url, request).pipe(handleApiError());
  }

  update(id: number, request: CustomerRequest): Observable<Customer> {
    return this.http.put<Customer>(`${this.url}/${id}`, request).pipe(handleApiError());
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`).pipe(handleApiError());
  }
}
