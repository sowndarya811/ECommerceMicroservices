
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { describe, it, expect, vi, beforeEach } from 'vitest';

import { Home } from './home';
import { ProductService } from '../../services/product.service';
import { CategoryService } from '../../services/category.service';
import { CartService } from '../../services/cart.service';
import { TokenService } from '../../core/services/token.service';

describe('Home', () => {
  let component: Home;
  let fixture: ComponentFixture<Home>;

  const productServiceMock = {
    searchProducts: vi.fn()
  };

  const categoryServiceMock = {
    getCategories: vi.fn()
  };

  const cartServiceMock = {
    cartCount$: of(0),
    getCart: vi.fn(),
    addToCart: vi.fn(),
    clearCartState: vi.fn()
  };

  const tokenServiceMock = {
    isLoggedIn: vi.fn().mockReturnValue(false)
  };

  beforeEach(async () => {
    vi.clearAllMocks();

    productServiceMock.searchProducts.mockReturnValue(
      of({
        products: [],
        totalRecords: 0,
        pageNumber: 1,
        pageSize: 8,
        totalPages: 0
      })
    );

    categoryServiceMock.getCategories.mockReturnValue(of([]));
    cartServiceMock.getCart.mockReturnValue(
      of({
        cartId: 1,
        userId: 1,
        items: [],
        totalAmount: 0
      })
    );

    await TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        { provide: ProductService, useValue: productServiceMock },
        { provide: CategoryService, useValue: categoryServiceMock },
        { provide: CartService, useValue: cartServiceMock },
        { provide: TokenService, useValue: tokenServiceMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Home);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create the Home component', () => {
    expect(component).toBeTruthy();
  });

  it('should load categories on initialization', () => {
    expect(categoryServiceMock.getCategories).toHaveBeenCalled();
    expect(component.categories).toEqual([]);
  });

  it('should initialize product pagination correctly', () => {
    expect(component.pageNumber).toBe(1);
    expect(component.pageSize).toBe(8);
  });

  it('should reset all filters', () => {
    component.keyword = 'Laptop';
    component.categoryId = 2;
    component.minPrice = 100;
    component.maxPrice = 1000;

    component.resetFilters();

    expect(component.keyword).toBe('');
    expect(component.categoryId).toBeNull();
    expect(component.minPrice).toBeNull();
    expect(component.maxPrice).toBeNull();
    expect(component.pageNumber).toBe(1);
  });

  it('should create the product search request', () => {
    component.keyword = 'Laptop';

    const request = component.getSearchRequest();

    expect(request.keyword).toBe('Laptop');
    expect(request.pageNumber).toBe(1);
    expect(request.pageSize).toBe(8);
  });

  it('should initialize selected product as null', () => {
    expect(component.selectedProduct).toBeNull();
  });
});
