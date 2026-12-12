import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import {
  BehaviorSubject,
  Observable,
  combineLatest,
  filter,
  map,
  tap
} from 'rxjs';

export interface CartItem {
  cartItemId: number;
  productId: number;
  productName: string;
  unitPrice: number;
  quantity: number;
  subtotal: number;
  stockQuantity: number;
}

export interface Cart {
  cartId: number;
  userId: number;
  items: CartItem[];
  totalAmount: number;
}

interface CartApiResponse {
  message: string;
  cart: Cart;
}

@Injectable({ providedIn: 'root' })
export class CartService {
  private http = inject(HttpClient);
  private apiUrl = 'http://localhost:5035/api/cart';

  private cartSubject = new BehaviorSubject<Cart | null>(null);

  readonly cart$ = this.cartSubject.asObservable();

  readonly authenticatedCart$ = this.cart$.pipe(
    filter((cart): cart is Cart => cart !== null)
  );

  readonly items$ = this.cart$.pipe(
    map(cart => cart?.items ?? [])
  );

  readonly cartCount$ = this.items$.pipe(
    map(items => items.reduce((total, item) => total + item.quantity, 0))
  );

  readonly totalAmount$ = this.cart$.pipe(
    map(cart => cart?.totalAmount ?? 0)
  );

  readonly cartView$ = combineLatest([
    this.items$,
    this.totalAmount$
  ]).pipe(
    map(([items, totalAmount]) => ({ items, totalAmount }))
  );

  getCart(): Observable<Cart> {
    return this.http.get<Cart>(this.apiUrl).pipe(
      tap(cart => this.cartSubject.next(cart))
    );
  }

  addToCart(productId: number, quantity: number): Observable<Cart> {
    return this.http.post<CartApiResponse>(
      `${this.apiUrl}/items`,
      { productId, quantity }
    ).pipe(
      map(response => response.cart),
      tap(cart => this.cartSubject.next(cart))
    );
  }

  updateQuantity(cartItemId: number, quantity: number): Observable<Cart> {
    return this.http.put<CartApiResponse>(
      `${this.apiUrl}/items/${cartItemId}`,
      { quantity }
    ).pipe(
      map(response => response.cart),
      tap(cart => this.cartSubject.next(cart))
    );
  }

  removeItem(cartItemId: number): Observable<Cart> {
    return this.http.delete<CartApiResponse>(
      `${this.apiUrl}/items/${cartItemId}`
    ).pipe(
      map(response => response.cart),
      tap(cart => this.cartSubject.next(cart))
    );
  }

  clearCartState(): void {
    this.cartSubject.next(null);
  }
}
