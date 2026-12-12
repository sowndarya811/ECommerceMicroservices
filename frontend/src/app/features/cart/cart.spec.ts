import { describe, it, expect, beforeEach, vi } from 'vitest';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CartComponent } from './cart';
import { CartService, Cart } from '../../services/cart.service';

describe('CartComponent', () => {
  let component: CartComponent;
  let fixture: ComponentFixture<CartComponent>;
  let cartService: {
    getCart: ReturnType<typeof vi.fn>;
    updateQuantity: ReturnType<typeof vi.fn>;
    removeItem: ReturnType<typeof vi.fn>;
  };

  const mockCart: Cart = {
    cartId: 1,
    userId: 5,
    items: [{
      cartItemId: 10,
      productId: 2,
      productName: 'Laptop',
      unitPrice: 50000,
      quantity: 2,
      subtotal: 100000,
      stockQuantity: 10
    }],
    totalAmount: 100000
  };

  beforeEach(async () => {
    cartService = {
      getCart: vi.fn().mockReturnValue(of(mockCart)),
      updateQuantity: vi.fn().mockReturnValue(of(mockCart)),
      removeItem: vi.fn().mockReturnValue(of({
        ...mockCart,
        items: [],
        totalAmount: 0
      }))
    };

    await TestBed.configureTestingModule({
      imports: [CartComponent],
      providers: [
        provideRouter([]),
        { provide: CartService, useValue: cartService }
      ]
    }).compileComponents();
  });

  function createComponent(): void {
    fixture = TestBed.createComponent(CartComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  it('should create cart component', () => {
    createComponent();
    expect(component).toBeTruthy();
  });

  it('should load cart successfully', () => {
    createComponent();

    expect(cartService.getCart).toHaveBeenCalledTimes(1);
    expect(component.cart).toEqual(mockCart);
    expect(component.loading).toBe(false);
  });

  it('should display cart products', () => {
    createComponent();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Laptop');
    expect(element.textContent).toContain('Shopping Cart');
  });

  it('should display empty cart message', () => {
    cartService.getCart.mockReturnValue(
      of({ ...mockCart, items: [], totalAmount: 0 })
    );

    createComponent();

    const element = fixture.nativeElement as HTMLElement;
    expect(element.textContent).toContain('Your cart is empty.');
  });

  it('should display login message for unauthorized access', () => {
    cartService.getCart.mockReturnValue(
      throwError(() => ({ status: 401 }))
    );

    createComponent();

    expect(component.errorMessage).toBe(
      'Please login to view your cart.'
    );
  });

  it('should update item quantity successfully', () => {
    createComponent();
    component.updateQuantity(10, 3);

    expect(cartService.updateQuantity).toHaveBeenCalledWith(10, 3);
    expect(component.cart).toEqual(mockCart);
    expect(component.successMessage).toBe(
      'Cart updated successfully.'
    );
  });

  it('should reject quantity below one', () => {
    createComponent();
    component.updateQuantity(10, 0);

    expect(cartService.updateQuantity).not.toHaveBeenCalled();
    expect(component.errorMessage).toBe(
      'Quantity must be at least 1.'
    );
  });

  it('should remove item successfully', () => {
    createComponent();
    component.removeItem(10);

    expect(cartService.removeItem).toHaveBeenCalledWith(10);
    expect(component.cart?.items).toEqual([]);
    expect(component.successMessage).toBe(
      'Item removed from cart.'
    );
    expect(cartService.getCart).toHaveBeenCalledTimes(1);
  });

  it('should display error when quantity update fails', () => {
    createComponent();

    cartService.updateQuantity.mockReturnValue(
      throwError(() => ({
        error: { message: 'Insufficient stock.' }
      }))
    );

    component.updateQuantity(10, 20);

    expect(component.errorMessage).toBe('Insufficient stock.');
  });
});
