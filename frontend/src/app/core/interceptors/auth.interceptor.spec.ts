import { describe, it, expect, beforeEach } from 'vitest';
import { TestBed } from '@angular/core/testing';
import {
  HttpClient,
  provideHttpClient,
  withInterceptors
} from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { authInterceptor } from './auth.interceptor';
import { TokenService } from '../services/token.service';

describe('AuthInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let tokenService: TokenService;

  beforeEach(() => {
    localStorage.clear();

    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        TokenService
      ]
    });

    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    tokenService = TestBed.inject(TokenService);
  });

  it('should attach JWT token to request when token exists', () => {
    tokenService.saveToken('test-jwt-token');

    http.get('/api/test').subscribe();

    const request = httpMock.expectOne('/api/test');

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer test-jwt-token');

    request.flush({ success: true });
  });

  it('should send request without Authorization header when token is absent', () => {
    http.get('/api/test').subscribe();

    const request = httpMock.expectOne('/api/test');

    expect(request.request.headers.has('Authorization')).toBe(false);

    request.flush({ success: true });
  });

  it('should not modify the original request headers', () => {
    tokenService.saveToken('test-jwt-token');

    http.get('/api/test', {
      headers: { 'X-Custom-Header': 'test-value' }
    }).subscribe();

    const request = httpMock.expectOne('/api/test');

    expect(request.request.headers.get('X-Custom-Header'))
      .toBe('test-value');

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer test-jwt-token');

    request.flush({ success: true });
  });

  it('should send request with updated token', () => {
    tokenService.saveToken('old-token');
    tokenService.saveToken('new-token');

    http.get('/api/test').subscribe();

    const request = httpMock.expectOne('/api/test');

    expect(request.request.headers.get('Authorization'))
      .toBe('Bearer new-token');

    request.flush({ success: true });
  });
});
