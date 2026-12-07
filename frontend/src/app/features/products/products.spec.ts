import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { Products } from './products';
import { ProductService } from '../../services/product.service';
import { CategoryService } from '../../services/category.service';

describe('Products', () => {
  const productServiceMock = {
    getProducts: vi.fn().mockReturnValue(of([])),
    createProduct: vi.fn().mockReturnValue(of({})),
    updateProduct: vi.fn().mockReturnValue(of({})),
    deleteProduct: vi.fn().mockReturnValue(of(undefined))
  };

  const categoryServiceMock = {
    getCategories: vi.fn().mockReturnValue(of([]))
  };

  beforeEach(async () => {
    productServiceMock.getProducts.mockReturnValue(of([]));
    categoryServiceMock.getCategories.mockReturnValue(of([]));

    await TestBed.configureTestingModule({
      imports: [Products],
      providers: [
        provideRouter([]),
        { provide: ProductService, useValue: productServiceMock },
        { provide: CategoryService, useValue: categoryServiceMock }
      ]
    }).compileComponents();
  });

  it('should create product component', () => {
    const fixture = TestBed.createComponent(Products);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should load products and categories', () => {
    const fixture = TestBed.createComponent(Products);
    fixture.detectChanges();

    expect(productServiceMock.getProducts).toHaveBeenCalled();
    expect(categoryServiceMock.getCategories).toHaveBeenCalled();
  });

  it('should reject negative product prices', () => {
    const fixture = TestBed.createComponent(Products);
    const component = fixture.componentInstance;

    component.form.controls.price.setValue(-100);
    expect(component.form.invalid).toBe(true);
  });

  it('should reject missing category selection', () => {
    const fixture = TestBed.createComponent(Products);
    const component = fixture.componentInstance;

    component.form.controls.categoryId.setValue(0);
    expect(component.form.invalid).toBe(true);
  });
});