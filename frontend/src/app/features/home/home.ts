import { Component, OnInit, OnDestroy, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { Product, ProductService } from '../../services/product.service';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './home.html',
  styleUrl: './home.scss'
})
export class Home implements OnInit, OnDestroy {
  private productService = inject(ProductService);
  products: Product[] = [];
  errorMessage = '';
  customerName = '';
  cartCount = 0;

  ngOnInit(): void {
    this.productService.getProducts().subscribe({
      next: data => this.products = data,
      error: error => {
        console.error(error);
        this.errorMessage = 'Unable to load products.';
      }
    });
  }

  ngOnDestroy(): void {
    console.log('Home component destroyed');
  }

  addToCart(): void {
    this.cartCount++;
  }
}
