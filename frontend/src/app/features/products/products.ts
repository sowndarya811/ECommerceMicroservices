import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Product, ProductRequest, ProductService } from '../../services/product.service';
import { Category, CategoryService } from '../../services/category.service';

@Component({
  selector: 'app-products',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <h1>Product Management</h1>
    <a routerLink="/">Back to Home</a> |
    <a routerLink="/categories">Manage Categories</a>

    <form [formGroup]="form" (ngSubmit)="saveProduct()">
      <input formControlName="productName" placeholder="Product name">
      <textarea formControlName="description" placeholder="Description"></textarea>
      <input type="number" formControlName="price" placeholder="Price">

      <select formControlName="categoryId">
        <option [ngValue]="0">Select Category</option>
        @for (category of categories; track category.categoryId) {
          <option [ngValue]="category.categoryId">
            {{ category.categoryName }}
          </option>
        }
      </select>

      <button type="submit" [disabled]="form.invalid">
        {{ editingId ? 'Update Product' : 'Add Product' }}
      </button>
      @if (editingId) {
        <button type="button" (click)="resetForm()">Cancel</button>
      }
    </form>

    @if (message) {
      <p>{{ message }}</p>
    }

    <h2>Products</h2>
    @if (products.length === 0) {
      <p>No products available.</p>
    }

    @for (product of products; track product.productId) {
      <div>
        <h3>{{ product.productName }}</h3>
        <p>{{ product.description }}</p>
        <p>Category: {{ product.categoryName }}</p>
        <p>Price: &#8377;{{ product.price }}</p>
        <button type="button" (click)="editProduct(product)">Edit</button>
        <button type="button" (click)="deleteProduct(product.productId)">Delete</button>
        <hr>
      </div>
    }
  `
})
export class Products implements OnInit {
  private fb = inject(FormBuilder);
  private productService = inject(ProductService);
  private categoryService = inject(CategoryService);

  products: Product[] = [];
  categories: Category[] = [];
  message = '';
  editingId: number | null = null;

  form = this.fb.nonNullable.group({
    productName: ['', Validators.required],
    description: [''],
    price: [0, [Validators.required, Validators.min(0)]],
    categoryId: [0, [Validators.required, Validators.min(1)]]
  });

  ngOnInit(): void {
    this.loadProducts();
    this.categoryService.getCategories().subscribe({
      next: data => this.categories = data,
      error: () => this.message = 'Unable to load categories.'
    });
  }

  loadProducts(): void {
    this.productService.getProducts().subscribe({
      next: data => this.products = data,
      error: () => this.message = 'Unable to load products.'
    });
  }

  saveProduct(): void {
    if (this.form.invalid) return;

    const data: ProductRequest = this.form.getRawValue();
    const request = this.editingId
      ? this.productService.updateProduct(this.editingId, data)
      : this.productService.createProduct(data);

    request.subscribe({
      next: () => {
        this.message = this.editingId
          ? 'Product updated successfully.'
          : 'Product added successfully.';
        this.resetForm();
        this.loadProducts();
      },
      error: error => {
        this.message = error.status === 404
          ? 'Selected category or product was not found.'
          : 'Unable to save product.';
      }
    });
  }

  editProduct(product: Product): void {
    this.editingId = product.productId;
    this.form.patchValue({
      productName: product.productName,
      description: product.description ?? '',
      price: product.price,
      categoryId: product.categoryId
    });
  }

  deleteProduct(id: number): void {
    if (!confirm('Delete this product?')) return;

    this.productService.deleteProduct(id).subscribe({
      next: () => {
        this.message = 'Product deleted successfully.';
        this.loadProducts();
      },
      error: () => this.message = 'Unable to delete product.'
    });
  }

  resetForm(): void {
    this.editingId = null;
    this.form.reset({
      productName: '',
      description: '',
      price: 0,
      categoryId: 0
    });
  }
}

