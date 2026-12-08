
import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import {
  HttpTestingController,
  provideHttpClientTesting
} from '@angular/common/http/testing';
import { CategoryService } from './category.service';

describe('CategoryService', () => {
  let service: CategoryService;
  let httpMock: HttpTestingController;

  const apiUrl = 'http://localhost:5035/api/categories';

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(CategoryService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('should fetch categories', () => {
    service.getCategories().subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('GET');
    request.flush([]);
  });

  it('should create a category', () => {
    const data = {
      categoryName: 'Electronics',
      description: 'Electronic products'
    };

    service.createCategory(data).subscribe();

    const request = httpMock.expectOne(apiUrl);
    expect(request.request.method).toBe('POST');
    expect(request.request.body).toEqual(data);
    request.flush({ categoryId: 1, ...data, productCount: 0 });
  });

  it('should update a category', () => {
    const data = {
      categoryName: 'Fashion',
      description: 'Fashion products'
    };

    service.updateCategory(1, data).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('PUT');
    request.flush({ categoryId: 1, ...data, productCount: 0 });
  });

  it('should delete a category', () => {
    service.deleteCategory(1).subscribe();

    const request = httpMock.expectOne(`${apiUrl}/1`);
    expect(request.request.method).toBe('DELETE');
    request.flush(null);
  });
});

