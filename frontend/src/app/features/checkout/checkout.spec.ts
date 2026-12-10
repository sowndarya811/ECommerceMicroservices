
import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';

import { CheckoutComponent } from './checkout';
import { CartService } from '../../services/cart.service';
import { OrderService } from '../../services/order.service';

@Component({
  standalone: true,
  template: ''
})
class TestOrderRoute {}

describe('CheckoutComponent', () => {
  const cartServiceMock = {
    getCart: vi.fn()
  };

  const orderServiceMock = {
    checkout: vi.fn()
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    cartServiceMock.getCart.mockReturnValue(of({
      cartId: 1,
      userId: 1,
      items: [{
        cartItemId: 1,
        productId: 1,
        productName: 'Laptop',
        quantity: 2,
        unitPrice: 1000,
        subtotal: 2000
      }],
      totalAmount: 2000
    }));

    orderServiceMock.checkout.mockReturnValue(of({
      message: 'Order placed',
      order: { orderId: 101 }
    }));

    await TestBed.configureTestingModule({
      imports: [CheckoutComponent],
      providers: [
        provideRouter([
          { path: 'orders/:orderId', component: TestOrderRoute }
        ]),
        { provide: CartService, useValue: cartServiceMock },
        { provide: OrderService, useValue: orderServiceMock }
      ]
    }).compileComponents();
  });

  it('should create checkout component', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);

    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should load cart on initialization', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    fixture.detectChanges();

    expect(cartServiceMock.getCart).toHaveBeenCalled();
    expect(fixture.componentInstance.cart?.items.length).toBe(1);
  });

  it('should reject an empty delivery address', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    component.checkoutForm.controls.deliveryAddress.setValue('');

    expect(component.checkoutForm.invalid).toBe(true);
  });

  it('should reject a short delivery address', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    component.checkoutForm.controls.deliveryAddress.setValue('Chennai');

    expect(component.checkoutForm.invalid).toBe(true);
  });

  it('should accept a valid delivery address', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    component.checkoutForm.controls.deliveryAddress
      .setValue('12 Main Road, Chennai');

    expect(component.checkoutForm.valid).toBe(true);
  });

  it('should not checkout when form is invalid', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    component.placeOrder();

    expect(orderServiceMock.checkout).not.toHaveBeenCalled();
  });

  it('should submit a valid checkout request', () => {
    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    fixture.detectChanges();

    component.checkoutForm.controls.deliveryAddress
      .setValue('12 Main Road, Chennai');

    component.placeOrder();

    expect(orderServiceMock.checkout).toHaveBeenCalledWith({
      deliveryAddress: '12 Main Road, Chennai',
      paymentMethod: 'Simulated'
    });

    expect(component.submitting).toBe(false);
  });

  it('should display checkout error when API fails', () => {
    orderServiceMock.checkout.mockReturnValue(
      throwError(() => ({
        error: { message: 'Insufficient stock' }
      }))
    );

    const fixture = TestBed.createComponent(CheckoutComponent);
    const component = fixture.componentInstance;

    fixture.detectChanges();

    component.checkoutForm.controls.deliveryAddress
      .setValue('12 Main Road, Chennai');

    component.placeOrder();

    expect(component.errorMessage).toBe('Insufficient stock');
    expect(component.submitting).toBe(false);
  });
});
