
import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import {
  FormBuilder,
  ReactiveFormsModule,
  Validators
} from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { Cart, CartService } from '../../services/cart.service';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-checkout',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  templateUrl: './checkout.html',
  styleUrl: './checkout.scss'
})
export class CheckoutComponent implements OnInit {
  private fb = inject(FormBuilder);
  private cartService = inject(CartService);
  private orderService = inject(OrderService);
  private router = inject(Router);

  cart: Cart | null = null;
  loading = false;
  submitting = false;
  errorMessage = '';

  checkoutForm = this.fb.group({
    deliveryAddress: [
      '',
      [
        Validators.required,
        Validators.minLength(10),
        Validators.maxLength(500)
      ]
    ],
    paymentMethod: ['Simulated', Validators.required]
  });

  ngOnInit(): void {
    this.loading = true;

    this.cartService.getCart().subscribe({
      next: cart => {
        this.cart = cart;
        this.loading = false;

        if (!cart.items || cart.items.length === 0) {
          this.errorMessage = 'Your cart is empty. Add products before checkout.';
        }
      },
      error: () => {
        this.errorMessage = 'Unable to load your cart. Please login and try again.';
        this.loading = false;
      }
    });
  }

  placeOrder(): void {
    this.errorMessage = '';

    if (this.checkoutForm.invalid) {
      this.checkoutForm.markAllAsTouched();
      return;
    }

    if (!this.cart || this.cart.items.length === 0) {
      this.errorMessage = 'Your cart is empty.';
      return;
    }

    this.submitting = true;

    this.orderService.checkout({
      deliveryAddress: this.checkoutForm.value.deliveryAddress!.trim(),
      paymentMethod: this.checkoutForm.value.paymentMethod!
    }).subscribe({
      next: response => {
        this.submitting = false;
        this.router.navigate(['/orders', response.order.orderId]);
      },
      error: error => {
        this.submitting = false;
        this.errorMessage =
          error.error?.message ?? 'Unable to place order. Please try again.';
      }
    });
  }
}
