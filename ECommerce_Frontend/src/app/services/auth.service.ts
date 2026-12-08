import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable, BehaviorSubject, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { handleApiError } from '../core/http/api-error';
import { AuthResponse, LoginRequest, RegisterRequest } from '../core/models/auth.models';
import { TokenService } from '../core/services/token.service';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly tokens = inject(TokenService);
  private readonly url = `${environment.apiBaseUrl}/Auth`;
  private readonly authState = new BehaviorSubject<AuthResponse | null>(this.tokens.get());

  readonly auth$ = this.authState.asObservable();

  register(request: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.url}/register`, request).pipe(handleApiError());
  }

  login(request: LoginRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>(`${this.url}/login`, request).pipe(
      tap((response) => {
        this.tokens.store(response);
        this.authState.next(response);
      }),
      handleApiError(),
    );
  }

  logout(): void {
    this.tokens.remove();
    this.authState.next(null);
  }

  isAuthenticated(): boolean {
    return this.tokens.get() !== null;
  }

  getRole(): 'Admin' | 'Customer' | null {
    return this.tokens.get()?.role ?? null;
  }

  hasRole(role: 'Admin' | 'Customer'): boolean {
    return this.getRole() === role;
  }
}
