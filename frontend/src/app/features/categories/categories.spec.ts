import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of } from 'rxjs';
import { Categories } from './categories';
import { CategoryService } from '../../services/category.service';

describe('Categories', () => {
  const categoryServiceMock = {
    getCategories: vi.fn().mockReturnValue(of([])),
    createCategory: vi.fn().mockReturnValue(of({})),
    updateCategory: vi.fn().mockReturnValue(of({})),
    deleteCategory: vi.fn().mockReturnValue(of(undefined))
  };

  beforeEach(async () => {
    categoryServiceMock.getCategories.mockReturnValue(of([]));

    await TestBed.configureTestingModule({
      imports: [Categories],
      providers: [
        provideRouter([]),
        { provide: CategoryService, useValue: categoryServiceMock }
      ]
    }).compileComponents();
  });

  it('should create category component', () => {
    const fixture = TestBed.createComponent(Categories);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should load categories', () => {
    const fixture = TestBed.createComponent(Categories);
    fixture.detectChanges();

    expect(categoryServiceMock.getCategories).toHaveBeenCalled();
    expect(fixture.componentInstance.categories).toEqual([]);
  });

  it('should validate empty category name', () => {
    const fixture = TestBed.createComponent(Categories);
    const component = fixture.componentInstance;

    component.form.controls.categoryName.setValue('');
    expect(component.form.invalid).toBe(true);
  });
});