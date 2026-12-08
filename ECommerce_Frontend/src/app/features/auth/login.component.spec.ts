import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { LoginComponent } from './login.component';

describe('LoginComponent', () => {
  const auth = {
    login: vi.fn().mockReturnValue(of({
      role: 'Customer',
      token: 'token',
      expiresAt: new Date(Date.now() + 60000).toISOString(),
    })),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [LoginComponent],
      providers: [
        { provide: AuthService, useValue: auth },
        provideRouter([
          { path: 'login', component: LoginComponent },
          { path: 'products', component: LoginComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('requires valid email and password', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    fixture.componentInstance.submit();

    expect(fixture.componentInstance.form.invalid).toBe(true);
    expect(auth.login).not.toHaveBeenCalled();
  });

  it('submits valid login credentials', () => {
    const fixture = TestBed.createComponent(LoginComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({
      email: 'customer@example.com',
      password: 'Customer@123',
    });

    fixture.componentInstance.submit();

    expect(auth.login).toHaveBeenCalledWith({
      email: 'customer@example.com',
      password: 'Customer@123',
    });
  });
});
