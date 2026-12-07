import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Category, CategoryService } from '../../services/category.service';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, RouterLink],
  template: `
    <h1>Category Management</h1>
    <a routerLink="/">Back to Home</a>

    <form [formGroup]="form" (ngSubmit)="saveCategory()">
      <input formControlName="categoryName" placeholder="Category name">
      <textarea formControlName="description" placeholder="Description"></textarea>
      <button type="submit" [disabled]="form.invalid">
        {{ editingId ? 'Update Category' : 'Add Category' }}
      </button>
      @if (editingId) {
        <button type="button" (click)="resetForm()">Cancel</button>
      }
    </form>

    @if (message) {
      <p>{{ message }}</p>
    }

    <h2>Categories</h2>
    @if (categories.length === 0) {
      <p>No categories available.</p>
    }

    @for (category of categories; track category.categoryId) {
      <div>
        <h3>{{ category.categoryName }}</h3>
        <p>{{ category.description }}</p>
        <p>Products: {{ category.productCount }}</p>
        <button type="button" (click)="editCategory(category)">Edit</button>
        <button type="button" (click)="deleteCategory(category.categoryId)">Delete</button>
        <hr>
      </div>
    }
  `
})
export class Categories implements OnInit {
  private fb = inject(FormBuilder);
  private service = inject(CategoryService);

  categories: Category[] = [];
  message = '';
  editingId: number | null = null;

  form = this.fb.nonNullable.group({
    categoryName: ['', [Validators.required, Validators.maxLength(100)]],
    description: ['']
  });

  ngOnInit(): void {
    this.loadCategories();
  }

  loadCategories(): void {
    this.service.getCategories().subscribe({
      next: data => this.categories = data,
      error: () => this.message = 'Unable to load categories.'
    });
  }

  saveCategory(): void {
    if (this.form.invalid) return;

    const data = this.form.getRawValue();
    const request = this.editingId
      ? this.service.updateCategory(this.editingId, data)
      : this.service.createCategory(data);

    request.subscribe({
      next: () => {
        this.message = this.editingId
          ? 'Category updated successfully.'
          : 'Category added successfully.';
        this.resetForm();
        this.loadCategories();
      },
      error: error => {
        this.message = error.status === 409
          ? 'Category already exists or cannot be changed.'
          : 'Unable to save category.';
      }
    });
  }

  editCategory(category: Category): void {
    this.editingId = category.categoryId;
    this.form.patchValue({
      categoryName: category.categoryName,
      description: category.description ?? ''
    });
  }

  deleteCategory(id: number): void {
    if (!confirm('Delete this category?')) return;

    this.service.deleteCategory(id).subscribe({
      next: () => {
        this.message = 'Category deleted successfully.';
        this.loadCategories();
      },
      error: error => {
        this.message = error.status === 409
          ? 'Cannot delete a category that contains products.'
          : 'Unable to delete category.';
      }
    });
  }

  resetForm(): void {
    this.editingId = null;
    this.form.reset({ categoryName: '', description: '' });
  }
}

