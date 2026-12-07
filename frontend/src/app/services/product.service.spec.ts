
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { ProductService } from './product.service';

describe('ProductService', () => {
  let service: ProductService;
  let httpMock: HttpTestingController;

  const apiUrl = 'https://localhost:7233/api/products';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(ProductService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should fetch products', () => {
    service.getProducts().subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('should create a product', () => {
    const data = {
      productName: 'Laptop',
      description: 'Gaming laptop',
      price: 55000,
      categoryId: 1
    };

    service.createProduct(data).subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(data);
    request.flush({ productId: 1, ...data, categoryName: 'Electronics' });
  });

  it('should update a product', () => {
    const data = {
      productName: 'Laptop Pro',
      description: 'Updated laptop',
      price: 65000,
      categoryId: 1
    };

    service.updateProduct(1, data).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('PUT');
    request.flush({ productId: 1, ...data, categoryName: 'Electronics' });
  });

  it('should delete a product', () => {
    service.deleteProduct(1).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});
