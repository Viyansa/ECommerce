import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuthResponse } from '../models/auth.models';
import { TokenService } from '../services/token.service';
import { authInterceptor } from './auth.interceptor';

describe('authInterceptor', () => {
  let http: HttpClient;
  let httpTesting: HttpTestingController;
  let tokens: TokenService;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        provideRouter([]),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpTesting = TestBed.inject(HttpTestingController);
    tokens = TestBed.inject(TokenService);
  });

  afterEach(() => httpTesting.verify());

  it('attaches the bearer token to protected requests', () => {
    tokens.store({
      token: 'jwt-token',
      userId: 1,
      name: 'Admin',
      email: 'admin@example.com',
      role: 'Admin',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
    } satisfies AuthResponse);

    http.get('/api/Products').subscribe();

    const request = httpTesting.expectOne('/api/Products');
    expect(request.request.headers.get('Authorization')).toBe('Bearer jwt-token');
    request.flush([]);
  });

  it('does not attach the bearer token to auth endpoints', () => {
    tokens.store({
      token: 'jwt-token',
      userId: 1,
      name: 'Admin',
      email: 'admin@example.com',
      role: 'Admin',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
    } satisfies AuthResponse);

    http.post('/api/Auth/login', {}).subscribe();

    const request = httpTesting.expectOne('/api/Auth/login');
    expect(request.request.headers.has('Authorization')).toBe(false);
    request.flush({});
  });
});
