
import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { Order } from '../../core/models/order';
import { OrderService } from '../../services/order.service';

@Component({
  selector: 'app-orders',
  standalone: true,
  imports: [CommonModule, RouterLink],
  templateUrl: './orders.html',
  styleUrl: './orders.scss'
})
export class OrdersComponent implements OnInit {
  private orderService = inject(OrderService);
  private route = inject(ActivatedRoute);

  orders: Order[] = [];
  selectedOrder: Order | null = null;
  loading = false;
  errorMessage = '';
  successMessage = '';

  ngOnInit(): void {
    this.route.paramMap.subscribe(params => {
      const orderId = Number(params.get('orderId'));

      if (orderId > 0) {
        this.loadOrderDetails(orderId);
      } else {
        this.loadOrderHistory();
      }
    });
  }

  loadOrderHistory(): void {
    this.loading = true;
    this.selectedOrder = null;
    this.errorMessage = '';

    this.orderService.getOrderHistory().subscribe({
      next: orders => {
        this.orders = orders;
        this.loading = false;
      },
      error: error => {
        this.errorMessage =
          error.error?.message ?? 'Unable to load order history.';
        this.loading = false;
      }
    });
  }

  loadOrderDetails(orderId: number): void {
    this.loading = true;
    this.selectedOrder = null;
    this.errorMessage = '';

    this.orderService.getOrderById(orderId).subscribe({
      next: order => {
        this.selectedOrder = order;
        this.loading = false;
      },
      error: error => {
        this.errorMessage =
          error.error?.message ?? 'Unable to load order details.';
        this.loading = false;
      }
    });
  }

  cancelOrder(): void {
    if (!this.selectedOrder ||
      this.selectedOrder.orderStatus !== 'Confirmed') {
      return;
    }

    if (!confirm('Are you sure you want to cancel this order?')) {
      return;
    }

    const orderId = this.selectedOrder.orderId;

    this.orderService.cancelOrder(orderId).subscribe({
      next: response => {
        this.successMessage = response.message;
        this.loadOrderDetails(orderId);
      },
      error: error => {
        this.errorMessage =
          error.error?.message ?? 'Unable to cancel this order.';
      }
    });
  }
}
