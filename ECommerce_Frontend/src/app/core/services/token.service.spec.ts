import { TestBed } from '@angular/core/testing';
import { AuthResponse } from '../models/auth.models';
import { TokenService } from './token.service';

describe('TokenService', () => {
  let service: TokenService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({});
    service = TestBed.inject(TokenService);
  });

  it('stores, retrieves and removes an authentication response', () => {
    const response: AuthResponse = {
      token: 'jwt-token',
      userId: 1,
      name: 'Customer',
      email: 'customer@example.com',
      role: 'Customer',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
    };

    service.store(response);

    expect(service.getToken()).toBe('jwt-token');
    expect(service.get()?.role).toBe('Customer');
    service.remove();
    expect(service.get()).toBeNull();
  });

  it('removes expired tokens', () => {
    localStorage.setItem('ecommerce_auth', JSON.stringify({
      token: 'expired',
      expiresAt: new Date(Date.now() - 60000).toISOString(),
    }));

    expect(service.getToken()).toBeNull();
  });
});
