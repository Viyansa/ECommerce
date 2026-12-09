import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handleApiError } from '../core/http/api-error';
import {
  Product,
  ProductRequest,
  ProductSearchRequest,
  ProductSearchResponse,
} from '../core/models/ecommerce.models';

@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiBaseUrl}/Products`;

  getAll(): Observable<Product[]> {
    return this.http.get<Product[]>(this.url).pipe(handleApiError());
  }

  getById(id: number): Observable<Product> {
    return this.http.get<Product>(`${this.url}/${id}`).pipe(handleApiError());
  }

  search(request: ProductSearchRequest): Observable<ProductSearchResponse> {
    let params = new HttpParams()
      .set('sortBy', request.sortBy)
      .set('sortOrder', request.sortOrder)
      .set('pageNumber', request.pageNumber)
      .set('pageSize', request.pageSize);
    if (request.keyword?.trim()) params = params.set('keyword', request.keyword.trim());
    if (request.categoryId !== undefined) params = params.set('categoryId', request.categoryId);
    if (request.minPrice !== undefined) params = params.set('minPrice', request.minPrice);
    if (request.maxPrice !== undefined) params = params.set('maxPrice', request.maxPrice);

    return this.http
      .get<ProductSearchResponse>(`${this.url}/search`, { params })
      .pipe(handleApiError());
  }

  create(request: ProductRequest): Observable<Product> {
    return this.http.post<Product>(this.url, request).pipe(handleApiError());
  }

  update(id: number, request: ProductRequest): Observable<Product> {
    return this.http.put<Product>(`${this.url}/${id}`, request).pipe(handleApiError());
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`).pipe(handleApiError());
  }
}
