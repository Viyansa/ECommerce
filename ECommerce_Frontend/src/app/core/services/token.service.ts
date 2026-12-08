import { Injectable } from '@angular/core';
import { AuthResponse } from '../models/auth.models';

@Injectable({ providedIn: 'root' })
export class TokenService {
  private readonly storageKey = 'ecommerce_auth';

  store(response: AuthResponse): void {
    localStorage.setItem(this.storageKey, JSON.stringify(response));
  }

  get(): AuthResponse | null {
    const value = localStorage.getItem(this.storageKey);
    if (!value) {
      return null;
    }

    try {
      const response = JSON.parse(value) as AuthResponse;
      if (!response.token || this.isExpired(response.expiresAt)) {
        this.remove();
        return null;
      }
      return response;
    } catch {
      this.remove();
      return null;
    }
  }

  getToken(): string | null {
    return this.get()?.token ?? null;
  }

  remove(): void {
    localStorage.removeItem(this.storageKey);
  }

  private isExpired(expiresAt: string): boolean {
    const expires = Date.parse(expiresAt);
    return Number.isNaN(expires) || expires <= Date.now();
  }
}
