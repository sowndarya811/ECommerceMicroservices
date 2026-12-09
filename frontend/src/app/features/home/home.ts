
import { Component, DestroyRef, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

import {
  BehaviorSubject,
  catchError,
  debounceTime,
  distinctUntilChanged,
  of,
  switchMap
} from 'rxjs';

import { takeUntilDestroyed } from '@angular/core/rxjs-interop';

import {
  Product,
  ProductService,
  ProductSearchRequest,
  ProductPagedResponse
} from '../../services/product.service';

import {
  Category,
  CategoryService
} from '../../services/category.service';

import { CartService } from '../../services/cart.service';
import { TokenService } from '../../core/services/token.service';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './home.html',
  styleUrl: './home.scss'
})
export class Home implements OnInit {

  private productService = inject(ProductService);
  private categoryService = inject(CategoryService);
  private cartService = inject(CartService);
  private tokenService = inject(TokenService);
  private router = inject(Router);
  private destroyRef = inject(DestroyRef);

  private searchSubject = new BehaviorSubject<ProductSearchRequest>({
    pageNumber: 1,
    pageSize: 8,
    sortBy: 'name',
    sortOrder: 'asc'
  });

  products: Product[] = [];
  categories: Category[] = [];

  keyword = '';
  categoryId: number | null = null;
  minPrice: number | null = null;
  maxPrice: number | null = null;

  sortBy = 'name';
  sortOrder = 'asc';

  pageNumber = 1;
  pageSize = 8;
  totalRecords = 0;
  totalPages = 0;

  selectedProduct: Product | null = null;

  errorMessage = '';
  successMessage = '';
  customerName = '';

  cartCount$ = this.cartService.cartCount$;

  ngOnInit(): void {
    this.loadCategories();
    this.loadProducts();

    if (this.tokenService.isLoggedIn()) {
      this.cartService.getCart()
        .pipe(takeUntilDestroyed(this.destroyRef))
        .subscribe({
          error: () => this.cartService.clearCartState()
        });
    }
  }

  loadCategories(): void {
    this.categoryService.getCategories()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: data => {
          this.categories = data;
        },
        error: () => {
          this.errorMessage = 'Unable to load categories.';
        }
      });
  }

  loadProducts(): void {
    this.searchSubject.pipe(
      debounceTime(200),

      distinctUntilChanged(
        (previous, current) =>
          JSON.stringify(previous) === JSON.stringify(current)
      ),

      switchMap(search =>
        this.productService.searchProducts(search).pipe(
          catchError(() => {
            this.errorMessage = 'Unable to load products.';
            this.products = [];
            return of(null);
          })
        )
      ),

      takeUntilDestroyed(this.destroyRef)

    ).subscribe((result: ProductPagedResponse | null) => {

      if (result) {
        this.products = result.products;
        this.totalRecords = result.totalRecords;
        this.pageNumber = result.pageNumber;
        this.totalPages = result.totalPages;
        this.errorMessage = '';
      }

    });

    this.searchSubject.next(this.getSearchRequest());
  }

  getSearchRequest(): ProductSearchRequest {
    return {
      keyword: this.keyword.trim() || undefined,
      categoryId: this.categoryId,
      minPrice: this.minPrice,
      maxPrice: this.maxPrice,
      sortBy: this.sortBy,
      sortOrder: this.sortOrder,
      pageNumber: this.pageNumber,
      pageSize: this.pageSize
    };
  }

  applyFilters(): void {
    this.pageNumber = 1;
    this.searchSubject.next(this.getSearchRequest());
  }

  changePage(page: number): void {
    if (page < 1 || page > this.totalPages) {
      return;
    }

    this.pageNumber = page;
    this.searchSubject.next(this.getSearchRequest());
  }

  resetFilters(): void {
    this.keyword = '';
    this.categoryId = null;
    this.minPrice = null;
    this.maxPrice = null;
    this.sortBy = 'name';
    this.sortOrder = 'asc';
    this.pageNumber = 1;

    this.applyFilters();
  }

  showDetails(product: Product): void {
    this.selectedProduct = product;
  }

  closeDetails(): void {
    this.selectedProduct = null;
  }

  addToCart(product: Product): void {

    if (!this.tokenService.isLoggedIn()) {
      this.router.navigate(['/login']);
      return;
    }

    if (product.stockQuantity <= 0) {
      this.errorMessage = 'This product is out of stock.';
      return;
    }

    this.cartService.addToCart(product.productId, 1)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({

        next: () => {
          this.successMessage =
            `${product.productName} added to cart.`;

          this.errorMessage = '';
        },

        error: error => {
          this.errorMessage =
            error.error?.message ??
            'Unable to add product. Please check available stock.';

          this.successMessage = '';
        }

      });
  }
}
