
import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { map, Observable } from 'rxjs';

export interface Product {
  productId: number;
  productName: string;
  description: string | null;
  price: number;
  categoryId: number;
  categoryName: string;
  stockQuantity: number;
  isActive?: boolean;
  createdAt?: string;
}

export interface ProductRequest {
  productName: string;
  description: string;
  price: number;
  categoryId: number;
}

export interface ProductSearchRequest {
  keyword?: string;
  categoryId?: number | null;
  minPrice?: number | null;
  maxPrice?: number | null;
  sortBy?: string;
  sortOrder?: string;
  pageNumber?: number;
  pageSize?: number;
}

export interface ProductPagedResponse {
  products: Product[];
  totalRecords: number;
  pageNumber: number;
  pageSize: number;
  totalPages: number;
}

interface ProductApiResponse {
  value: Product[];
  Count: number;
}

@Injectable({ providedIn: 'root' })
export class ProductService {
  private http = inject(HttpClient);
  private apiUrl = 'http://localhost:5035/api/products';

  getProducts(): Observable<Product[]> {
    return this.http
      .get<ProductApiResponse>(this.apiUrl)
      .pipe(
        map(response => response.value ?? [])
      );
  }

  getProductById(id: number): Observable<Product> {
    return this.http.get<Product>(`${this.apiUrl}/${id}`);
  }

  searchProducts(
    search: ProductSearchRequest
  ): Observable<ProductPagedResponse> {
    let params = new HttpParams();

    if (search.keyword) {
      params = params.set('keyword', search.keyword);
    }

    if (search.categoryId) {
      params = params.set('categoryId', search.categoryId);
    }

    if (search.minPrice !== null && search.minPrice !== undefined) {
      params = params.set('minPrice', search.minPrice);
    }

    if (search.maxPrice !== null && search.maxPrice !== undefined) {
      params = params.set('maxPrice', search.maxPrice);
    }

    params = params
      .set('sortBy', search.sortBy ?? 'name')
      .set('sortOrder', search.sortOrder ?? 'asc')
      .set('pageNumber', search.pageNumber ?? 1)
      .set('pageSize', search.pageSize ?? 10);

    return this.http.get<ProductPagedResponse>(
      `${this.apiUrl}/search`,
      { params }
    );
  }

  createProduct(data: ProductRequest): Observable<Product> {
    return this.http.post<Product>(this.apiUrl, data);
  }

  updateProduct(id: number, data: ProductRequest): Observable<Product> {
    return this.http.put<Product>(`${this.apiUrl}/${id}`, data);
  }

  deleteProduct(id: number): Observable<void> {
    return this.http.delete<void>(`${this.apiUrl}/${id}`);
  }
}
