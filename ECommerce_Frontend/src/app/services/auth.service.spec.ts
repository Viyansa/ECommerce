import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { AuthService } from './auth.service';
import { TokenService } from '../core/services/token.service';

describe('AuthService', () => {
  let service: AuthService;
  let http: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    http = TestBed.inject(HttpTestingController);
  });

  afterEach(() => http.verify());

  it('registers a customer', () => {
    service.register({
      name: 'Casey',
      email: 'casey@example.com',
      password: 'Customer@123',
    }).subscribe();

    const request = http.expectOne('/api/Auth/register');
    expect(request.request.method).toBe('POST');
    request.flush({
      token: 'token',
      userId: 1,
      name: 'Casey',
      email: 'casey@example.com',
      role: 'Customer',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
    });
  });

  it('stores login state and logout removes it', () => {
    service.login({ email: 'admin@example.com', password: 'Admin@123' }).subscribe();
    const request = http.expectOne('/api/Auth/login');
    request.flush({
      token: 'admin-token',
      userId: 1,
      name: 'Admin',
      email: 'admin@example.com',
      role: 'Admin',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
    });

    expect(service.isAuthenticated()).toBe(true);
    expect(service.hasRole('Admin')).toBe(true);
    service.logout();
    expect(service.isAuthenticated()).toBe(false);
  });
});
