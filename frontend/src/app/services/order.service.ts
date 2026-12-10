
import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import {
  ApiMessage,
  CheckoutRequest,
  CheckoutResponse,
  Order
} from '../core/models/order';

@Injectable({
  providedIn: 'root'
})
export class OrderService {
  private http = inject(HttpClient);

  private readonly apiUrl = 'http://localhost:5035/api/orders';

  checkout(request: CheckoutRequest): Observable<CheckoutResponse> {
    return this.http.post<CheckoutResponse>(
      `${this.apiUrl}/checkout`,
      request
    );
  }

  getOrderHistory(): Observable<Order[]> {
    return this.http.get<Order[]>(this.apiUrl);
  }

  getOrderById(orderId: number): Observable<Order> {
    return this.http.get<Order>(`${this.apiUrl}/${orderId}`);
  }

  cancelOrder(orderId: number): Observable<ApiMessage> {
    return this.http.put<ApiMessage>(
      `${this.apiUrl}/${orderId}/cancel`,
      {}
    );
  }
}
