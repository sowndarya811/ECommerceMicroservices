import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { AuthService } from './auth.service';
import { TokenService } from './token.service';

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;
  let tokenService: TokenService;

  const apiUrl = 'http://localhost:5035/api/auth';

  const mockResponse = {
    userId: 5,
    fullName: 'Test User',
    email: 'test@example.com',
    role: 'Customer',
    token: 'test-jwt-token'
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(AuthService);
    tokenService = TestBed.inject(TokenService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    tokenService.clear();
  });

  it('should create AuthService', () => {
    expect(service).toBeTruthy();
  });

  it('should register a user', () => {
    const registerData = {
      fullName: 'Test User',
      email: 'test@example.com',
      password: 'Test@123'
    };

    service.register(registerData).subscribe(response => {
      expect(response).toEqual(mockResponse);
    });

    const request = httpMock.expectOne(`${apiUrl}/register`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(registerData);

    request.flush(mockResponse);
  });

  it('should login and save token and user details', () => {
    const loginData = {
      email: 'test@example.com',
      password: 'Test@123'
    };

    service.login(loginData).subscribe(response => {
      expect(response).toEqual(mockResponse);
    });

    const request = httpMock.expectOne(`${apiUrl}/login`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(loginData);

    request.flush(mockResponse);

    expect(tokenService.getToken()).toBe('test-jwt-token');
    expect(tokenService.getUser()).toEqual({
      userId: 5,
      fullName: 'Test User',
      email: 'test@example.com',
      role: 'Customer'
    });
  });

  it('should clear authentication data on logout', () => {
    tokenService.saveToken('test-jwt-token');
    tokenService.saveUser({
      userId: 5,
      fullName: 'Test User',
      email: 'test@example.com',
      role: 'Customer'
    });

    service.logout();

    expect(tokenService.getToken()).toBeNull();
    expect(tokenService.getUser()).toBeNull();
  });

  it('should return logged-in status', () => {
    tokenService.saveToken('test-jwt-token');

    expect(service.isLoggedIn()).toBe(true);
  });

  it('should return false when user is logged out', () => {
    expect(service.isLoggedIn()).toBe(false);
  });

  it('should return the current user role', () => {
    tokenService.saveUser({
      userId: 5,
      fullName: 'Test User',
      email: 'test@example.com',
      role: 'Admin'
    });

    expect(service.getRole()).toBe('Admin');
  });
});
