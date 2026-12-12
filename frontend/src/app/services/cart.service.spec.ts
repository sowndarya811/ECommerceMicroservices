import { describe, it, expect, beforeEach, afterEach } from 'vitest';
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { CartService, Cart } from './cart.service';

describe('CartService', () => {
  let service: CartService;
  let httpMock: HttpTestingController;

  const apiUrl = 'http://localhost:5035/api/cart';

  const mockCart: Cart = {
    cartId: 1,
    userId: 5,
    items: [
      {
        cartItemId: 10,
        productId: 2,
        productName: 'Laptop',
        unitPrice: 50000,
        quantity: 2,
        subtotal: 100000,
        stockQuantity: 10
      }
    ],
    totalAmount: 100000
  };

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(CartService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should fetch cart and update cart state', () => {
    let currentCart: Cart | null = null;

    service.cart$.subscribe(cart => currentCart = cart);
    service.getCart().subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('GET');
    request.flush(mockCart);

    expect(currentCart).toEqual(mockCart);
  });

  it('should add an item and extract cart from API response', () => {
    service.addToCart(2, 1).subscribe(cart => {
      expect(cart).toEqual(mockCart);
    });

    const request = httpMock.expectOne(`${apiUrl}/items`);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual({
      productId: 2,
      quantity: 1
    });

    request.flush({
      message: 'Item added successfully',
      cart: mockCart
    });
  });

  it('should update quantity and extract updated cart', () => {
    service.updateQuantity(10, 3).subscribe(cart => {
      expect(cart).toEqual(mockCart);
    });

    const request = httpMock.expectOne(`${apiUrl}/items/10`);
    expect(request.request.method).toBe('PUT');
    expect(request.request.body).toEqual({ quantity: 3 });

    request.flush({
      message: 'Cart updated successfully',
      cart: mockCart
    });
  });

  it('should remove item without another GET request', () => {
    service.removeItem(10).subscribe(cart => {
      expect(cart).toEqual(mockCart);
    });

    const request = httpMock.expectOne(`${apiUrl}/items/10`);
    expect(request.request.method).toBe('DELETE');

    request.flush({
      message: 'Item removed successfully',
      cart: mockCart
    });

    httpMock.expectNone(apiUrl);
  });

  it('should calculate cart item count', () => {
    let count = 0;
    service.cartCount$.subscribe(value => count = value);
    service.getCart().subscribe();

    httpMock.expectOne(apiUrl).flush(mockCart);

    expect(count).toBe(2);
  });

  it('should calculate total cart amount', () => {
    let total = 0;
    service.totalAmount$.subscribe(value => total = value);
    service.getCart().subscribe();

    httpMock.expectOne(apiUrl).flush(mockCart);

    expect(total).toBe(100000);
  });

  it('should clear cart state', () => {
    let currentCart: Cart | null = mockCart;
    service.cart$.subscribe(cart => currentCart = cart);

    service.clearCartState();

    expect(currentCart).toBeNull();
  });
});
