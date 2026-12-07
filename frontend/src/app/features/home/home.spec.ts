
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { Home } from './home';
import { ProductService } from '../../services/product.service';

describe('Home', () => {
  let component: Home;
  let fixture: ComponentFixture<Home>;

  const productServiceMock = {
    getProducts: vi.fn().mockReturnValue(of([]))
  };

  beforeEach(async () => {
    productServiceMock.getProducts.mockReturnValue(of([]));

    await TestBed.configureTestingModule({
      imports: [Home],
      providers: [
        provideRouter([]),
        { provide: ProductService, useValue: productServiceMock }
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(Home);
    component = fixture.componentInstance;
    fixture.detectChanges();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });

  it('should display the welcome message', () => {
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('h1')?.textContent)
      .toContain('Welcome to E-Commerce!');
  });

  it('should increase cart count when addToCart is called', () => {
    component.addToCart();
    expect(component.cartCount).toBe(1);
  });

  it('should update customer name', () => {
    component.customerName = 'Sowndarya';
    fixture.detectChanges();

    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.textContent).toContain('Welcome, Sowndarya!');
  });

  it('should load products on initialization', () => {
    expect(productServiceMock.getProducts).toHaveBeenCalled();
    expect(component.products).toEqual([]);
  });
});
