
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, convertToParamMap } from '@angular/router';
import { of, throwError } from 'rxjs';

import { OrdersComponent } from './orders';
import { OrderService } from '../../services/order.service';
import { Order } from '../../core/models/order';

describe('OrdersComponent', () => {
  const sampleOrder: Order = {
    orderId: 101,
    userId: 1,
    orderDate: '2026-12-10',
    totalAmount: 2000,
    orderStatus: 'Confirmed',
    deliveryAddress: '12 Main Road, Chennai',
    paymentStatus: 'Completed',
    items: [
      {
        orderItemId: 1,
        productId: 1,
        productName: 'Laptop',
        quantity: 2,
        unitPrice: 1000,
        subtotal: 2000
      }
    ]
  };

  const orderServiceMock = {
    getOrderHistory: vi.fn(),
    getOrderById: vi.fn(),
    cancelOrder: vi.fn()
  };

  const activatedRouteMock = {
    paramMap: of(convertToParamMap({}))
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    activatedRouteMock.paramMap = of(convertToParamMap({}));

    orderServiceMock.getOrderHistory.mockReturnValue(of([sampleOrder]));
    orderServiceMock.getOrderById.mockReturnValue(of(sampleOrder));
    orderServiceMock.cancelOrder.mockReturnValue(
      of({ message: 'Order cancelled successfully' })
    );

    await TestBed.configureTestingModule({
      imports: [OrdersComponent],
      providers: [
        { provide: OrderService, useValue: orderServiceMock },
        { provide: ActivatedRoute, useValue: activatedRouteMock }
      ]
    }).compileComponents();
  });

  afterEach(() => {
    vi.unstubAllGlobals();
  });

  it('should create orders component', () => {
    const fixture = TestBed.createComponent(OrdersComponent);

    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should load order history on initialization', () => {
    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    expect(orderServiceMock.getOrderHistory).toHaveBeenCalled();
    expect(fixture.componentInstance.orders.length).toBe(1);
    expect(fixture.componentInstance.loading).toBe(false);
  });

  it('should display error when order history API fails', () => {
    orderServiceMock.getOrderHistory.mockReturnValue(
      throwError(() => ({
        error: { message: 'Unable to load orders' }
      }))
    );

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.errorMessage)
      .toBe('Unable to load orders');
    expect(fixture.componentInstance.loading).toBe(false);
  });

  it('should load order details when order ID is present', () => {
    activatedRouteMock.paramMap = of(
      convertToParamMap({ orderId: '101' })
    );

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    expect(orderServiceMock.getOrderById).toHaveBeenCalledWith(101);
    expect(fixture.componentInstance.selectedOrder?.orderId).toBe(101);
    expect(fixture.componentInstance.loading).toBe(false);
  });

  it('should display error when order details API fails', () => {
    activatedRouteMock.paramMap = of(
      convertToParamMap({ orderId: '101' })
    );

    orderServiceMock.getOrderById.mockReturnValue(
      throwError(() => ({
        error: { message: 'Order not found' }
      }))
    );

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.errorMessage).toBe('Order not found');
    expect(fixture.componentInstance.loading).toBe(false);
  });

  it('should cancel a confirmed order after confirmation', () => {
    activatedRouteMock.paramMap = of(
      convertToParamMap({ orderId: '101' })
    );

    vi.stubGlobal('confirm', vi.fn(() => true));

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    fixture.componentInstance.cancelOrder();

    expect(confirm).toHaveBeenCalled();
    expect(orderServiceMock.cancelOrder).toHaveBeenCalledWith(101);
    expect(fixture.componentInstance.successMessage)
      .toBe('Order cancelled successfully');
    expect(orderServiceMock.getOrderById).toHaveBeenCalledTimes(2);
  });

  it('should not cancel when user rejects confirmation', () => {
    activatedRouteMock.paramMap = of(
      convertToParamMap({ orderId: '101' })
    );

    vi.stubGlobal('confirm', vi.fn(() => false));

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    fixture.componentInstance.cancelOrder();

    expect(orderServiceMock.cancelOrder).not.toHaveBeenCalled();
  });

  it('should not cancel an order that is not confirmed', () => {
    activatedRouteMock.paramMap = of(
      convertToParamMap({ orderId: '101' })
    );

    orderServiceMock.getOrderById.mockReturnValue(
      of({ ...sampleOrder, orderStatus: 'Cancelled' })
    );

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    fixture.componentInstance.cancelOrder();

    expect(orderServiceMock.cancelOrder).not.toHaveBeenCalled();
  });

  it('should display error when cancellation API fails', () => {
    activatedRouteMock.paramMap = of(
      convertToParamMap({ orderId: '101' })
    );

    vi.stubGlobal('confirm', vi.fn(() => true));

    orderServiceMock.cancelOrder.mockReturnValue(
      throwError(() => ({
        error: { message: 'Cancellation failed' }
      }))
    );

    const fixture = TestBed.createComponent(OrdersComponent);
    fixture.detectChanges();

    fixture.componentInstance.cancelOrder();

    expect(fixture.componentInstance.errorMessage)
      .toBe('Cancellation failed');
  });

  it('should not cancel when no order is selected', () => {
    const fixture = TestBed.createComponent(OrdersComponent);

    fixture.componentInstance.cancelOrder();

    expect(orderServiceMock.cancelOrder).not.toHaveBeenCalled();
  });
});
