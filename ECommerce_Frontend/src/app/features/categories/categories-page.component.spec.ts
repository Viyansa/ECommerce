import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { of, throwError } from 'rxjs';
import { CategoryService } from '../../services/category.service';
import { CategoriesPageComponent } from './categories-page.component';

describe('CategoriesPageComponent', () => {
  const category = { categoryId: 1, categoryName: 'Books' };
  const service = {
    getAll: vi.fn().mockReturnValue(of([category])),
    create: vi.fn().mockReturnValue(of(category)),
    update: vi.fn().mockReturnValue(of(category)),
    delete: vi.fn().mockReturnValue(of(void 0)),
  };

  beforeEach(async () => {
    vi.clearAllMocks();
    await TestBed.configureTestingModule({
      imports: [CategoriesPageComponent],
      providers: [{ provide: CategoryService, useValue: service }, provideRouter([])],
    }).compileComponents();
  });

  afterEach(() => vi.restoreAllMocks());

  it('loads categories on initialization and displays the returned data', () => {
    const fixture = TestBed.createComponent(CategoriesPageComponent);
    fixture.detectChanges();

    expect(service.getAll).toHaveBeenCalledOnce();
    expect((fixture.nativeElement as HTMLElement).textContent).toContain('Books');
  });

  it('does not submit an invalid category name', () => {
    const fixture = TestBed.createComponent(CategoriesPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.controls.categoryName.setValue('');

    fixture.componentInstance.save();

    expect(fixture.componentInstance.form.invalid).toBe(true);
    expect(service.create).not.toHaveBeenCalled();
  });

  it('submits a valid new category and shows confirmation', () => {
    const fixture = TestBed.createComponent(CategoriesPageComponent);
    fixture.detectChanges();
    fixture.componentInstance.form.controls.categoryName.setValue('Books');

    fixture.componentInstance.save();

    expect(service.create).toHaveBeenCalledWith({ categoryName: 'Books' });
    expect(fixture.componentInstance.successMessage).toBe('Category added.');
  });

  it('loads a category into the edit form and submits the update', () => {
    const fixture = TestBed.createComponent(CategoriesPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.edit(category);
    fixture.componentInstance.form.controls.categoryName.setValue('Books & Media');
    fixture.componentInstance.save();

    expect(service.update).toHaveBeenCalledWith(1, { categoryName: 'Books & Media' });
    expect(fixture.componentInstance.successMessage).toBe('Category updated.');
  });

  it('deletes a confirmed category and reports success', () => {
    vi.spyOn(window, 'confirm').mockReturnValue(true);
    const fixture = TestBed.createComponent(CategoriesPageComponent);
    fixture.detectChanges();

    fixture.componentInstance.remove(category);

    expect(service.delete).toHaveBeenCalledWith(1);
    expect(fixture.componentInstance.successMessage).toBe('Category deleted.');
  });

  it('shows a service error when the category list cannot be loaded', () => {
    service.getAll.mockReturnValueOnce(throwError(() => new Error('API unavailable')));
    const fixture = TestBed.createComponent(CategoriesPageComponent);
    fixture.detectChanges();

    expect(fixture.componentInstance.errorMessage).toBe('API unavailable');
  });
});
