import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { adminGuard, authGuard, customerGuard } from './auth.guards';

describe('authentication guards', () => {
  let auth: {
    isAuthenticated: ReturnType<typeof vi.fn>;
    hasRole: ReturnType<typeof vi.fn>;
  };

  beforeEach(() => {
    auth = {
      isAuthenticated: vi.fn(),
      hasRole: vi.fn(),
    };
    TestBed.configureTestingModule({
      providers: [
        { provide: AuthService, useValue: auth },
        provideRouter([]),
      ],
    });
  });

  it('redirects unauthenticated users to login', () => {
    auth.isAuthenticated.mockReturnValue(false);
    const result = TestBed.runInInjectionContext(() => authGuard({} as never, {} as never));

    expect(result).not.toBe(true);
  });

  it('allows only admins through the admin guard', () => {
    auth.isAuthenticated.mockReturnValue(true);
    auth.hasRole.mockReturnValue(true);
    const allowed = TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));
    expect(allowed).toBe(true);

    auth.hasRole.mockReturnValue(false);
    const denied = TestBed.runInInjectionContext(() => adminGuard({} as never, {} as never));
    expect(denied).not.toBe(true);
  });

  it('allows only customers through the customer guard', () => {
    auth.isAuthenticated.mockReturnValue(true);
    auth.hasRole.mockReturnValue(true);
    expect(TestBed.runInInjectionContext(() => customerGuard({} as never, {} as never))).toBe(true);

    auth.hasRole.mockReturnValue(false);
    expect(TestBed.runInInjectionContext(() => customerGuard({} as never, {} as never))).not.toBe(true);
  });
});
