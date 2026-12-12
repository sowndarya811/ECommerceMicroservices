import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { Cart, CartService } from '../../services/cart.service';

@Component({
  selector: 'app-cart',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './cart.html',
  styleUrl: './cart.scss'
})
export class CartComponent implements OnInit {
  private cartService = inject(CartService);

  cart: Cart | null = null;
  errorMessage = '';
  successMessage = '';
  loading = false;

  ngOnInit(): void {
    this.loadCart();
  }

  loadCart(): void {
    this.loading = true;
    this.cartService.getCart().subscribe({
      next: cart => {
        this.cart = cart;
        this.loading = false;
      },
      error: error => {
        this.errorMessage = error.status === 401
          ? 'Please login to view your cart.'
          : 'Unable to load cart.';
        this.loading = false;
      }
    });
  }

  updateQuantity(cartItemId: number, quantity: number): void {
    if (quantity < 1) {
      this.errorMessage = 'Quantity must be at least 1.';
      return;
    }

    this.cartService.updateQuantity(cartItemId, quantity).subscribe({
      next: cart => {
        this.cart = cart;
        this.errorMessage = '';
        this.successMessage = 'Cart updated successfully.';
      },
      error: error => {
        this.errorMessage = error.error?.message
          ?? 'Unable to update quantity. Check available stock.';
      }
    });
  }

  removeItem(cartItemId: number): void {
    this.cartService.removeItem(cartItemId).subscribe({
      next: cart => {
        this.cart = cart;
        this.errorMessage = '';
        this.successMessage = 'Item removed from cart.';
      },
      error: () => {
        this.errorMessage = 'Unable to remove item.';
      }
    });
  }
}
