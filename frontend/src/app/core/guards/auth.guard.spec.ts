import { describe, it, expect, beforeEach } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { Router } from '@angular/router';
import { authGuard, adminGuard } from './auth.guard';
import { TokenService } from '../services/token.service';

describe('Auth Guards', () => {
  let tokenService: TokenService;
  let router: Router;

  const mockUser = {
    userId: 5,
    fullName: 'Test User',
    email: 'test@example.com',
    role: 'Customer'
  };

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [TokenService]
    });

    tokenService = TestBed.inject(TokenService);
    router = TestBed.inject(Router);
  });

  it('should allow authenticated users through authGuard', () => {
    tokenService.saveToken('test-jwt-token');

    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as never, {} as never)
    );

    expect(result).toBe(true);
  });

  it('should redirect unauthenticated users to login', () => {
    const result = TestBed.runInInjectionContext(() =>
      authGuard({} as never, {} as never)
    );

    expect(router.serializeUrl(result as ReturnType<typeof router.createUrlTree>))
      .toBe('/login');
  });

  it('should allow Admin users through adminGuard', () => {
    tokenService.saveToken('admin-token');
    tokenService.saveUser({ ...mockUser, role: 'Admin' });

    const result = TestBed.runInInjectionContext(() =>
      adminGuard({} as never, {} as never)
    );

    expect(result).toBe(true);
  });

  it('should redirect unauthenticated users to login from adminGuard', () => {
    const result = TestBed.runInInjectionContext(() =>
      adminGuard({} as never, {} as never)
    );

    expect(router.serializeUrl(result as ReturnType<typeof router.createUrlTree>))
      .toBe('/login');
  });

  it('should block Customer users from admin routes', () => {
    tokenService.saveToken('customer-token');
    tokenService.saveUser(mockUser);

    const result = TestBed.runInInjectionContext(() =>
      adminGuard({} as never, {} as never)
    );

    expect(router.serializeUrl(result as ReturnType<typeof router.createUrlTree>))
      .toBe('/');
  });
});
