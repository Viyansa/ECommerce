import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import { handleApiError } from '../core/http/api-error';
import { Category, CategoryRequest } from '../core/models/ecommerce.models';

@Injectable({ providedIn: 'root' })
export class CategoryService {
  private readonly http = inject(HttpClient);
  private readonly url = `${environment.apiBaseUrl}/Categories`;

  getAll(): Observable<Category[]> {
    return this.http.get<Category[]>(this.url).pipe(handleApiError());
  }

  getById(id: number): Observable<Category> {
    return this.http.get<Category>(`${this.url}/${id}`).pipe(handleApiError());
  }

  create(request: CategoryRequest): Observable<Category> {
    return this.http.post<Category>(this.url, request).pipe(handleApiError());
  }

  update(id: number, request: CategoryRequest): Observable<Category> {
    return this.http.put<Category>(`${this.url}/${id}`, request).pipe(handleApiError());
  }

  delete(id: number): Observable<void> {
    return this.http.delete<void>(`${this.url}/${id}`).pipe(handleApiError());
  }
}
