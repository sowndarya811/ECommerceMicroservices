import { describe, it, expect, beforeEach } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { TokenService } from './token.service';

describe('TokenService', () => {
  let service: TokenService;

  const mockUser = {
    userId: 5,
    fullName: 'Test User',
    email: 'test@example.com',
    role: 'Customer'
  };

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({});
    service = TestBed.inject(TokenService);
  });

  it('should create TokenService', () => {
    expect(service).toBeTruthy();
  });

  it('should save and retrieve JWT token', () => {
    service.saveToken('test-jwt-token');

    expect(service.getToken()).toBe('test-jwt-token');
  });

  it('should return null when token does not exist', () => {
    expect(service.getToken()).toBeNull();
  });

  it('should save and retrieve user details', () => {
    service.saveUser(mockUser);

    expect(service.getUser()).toEqual(mockUser);
  });

  it('should return null when user does not exist', () => {
    expect(service.getUser()).toBeNull();
  });

  it('should return the user role', () => {
    service.saveUser(mockUser);

    expect(service.getRole()).toBe('Customer');
  });

  it('should return null when user role does not exist', () => {
    expect(service.getRole()).toBeNull();
  });

  it('should return true when token exists', () => {
    service.saveToken('test-jwt-token');

    expect(service.isLoggedIn()).toBe(true);
  });

  it('should return false when token does not exist', () => {
    expect(service.isLoggedIn()).toBe(false);
  });

  it('should clear token and user details', () => {
    service.saveToken('test-jwt-token');
    service.saveUser(mockUser);

    service.clear();

    expect(service.getToken()).toBeNull();
    expect(service.getUser()).toBeNull();
    expect(service.isLoggedIn()).toBe(false);
  });
});
