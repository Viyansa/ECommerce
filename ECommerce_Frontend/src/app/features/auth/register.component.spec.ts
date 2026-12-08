import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { AuthService } from '../../services/auth.service';
import { RegisterComponent } from './register.component';

describe('RegisterComponent', () => {
  const auth = { register: vi.fn().mockReturnValue(of({ role: 'Customer' })) };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [RegisterComponent],
      providers: [
        { provide: AuthService, useValue: auth },
        provideRouter([
          { path: 'login', component: RegisterComponent },
          { path: 'register', component: RegisterComponent },
        ]),
      ],
    }).compileComponents();
  });

  it('rejects mismatched passwords', () => {
    const fixture = TestBed.createComponent(RegisterComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({
      name: 'Casey',
      email: 'casey@example.com',
      password: 'Customer@123',
      confirmPassword: 'Different@123',
    });

    fixture.componentInstance.submit();

    expect(fixture.componentInstance.form.hasError('passwordMismatch')).toBe(true);
    expect(auth.register).not.toHaveBeenCalled();
  });

  it('registers valid customer data', () => {
    const fixture = TestBed.createComponent(RegisterComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.setValue({
      name: 'Casey',
      email: 'casey@example.com',
      password: 'Customer@123',
      confirmPassword: 'Customer@123',
    });

    fixture.componentInstance.submit();

    expect(auth.register).toHaveBeenCalledWith({
      name: 'Casey',
      email: 'casey@example.com',
      password: 'Customer@123',
    });
  });
});
