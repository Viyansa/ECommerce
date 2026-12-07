import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { CategoryService } from '../../services/category.service';
import { Category } from '../../core/models/ecommerce.models';

@Component({
  selector: 'app-categories-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './categories-page.component.html',
})
export class CategoriesPageComponent implements OnInit {
  private readonly service = inject(CategoryService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly form = this.formBuilder.nonNullable.group({
    categoryName: ['', [Validators.required, Validators.maxLength(100)]],
  });

  categories: Category[] = [];
  searchTerm = '';
  editingId: number | null = null;
  loading = false;
  saving = false;
  errorMessage = '';
  successMessage = '';

  get filteredCategories(): Category[] {
    const search = this.searchTerm.trim().toLocaleLowerCase();
    return this.categories.filter((category) =>
      category.categoryName.toLocaleLowerCase().includes(search),
    );
  }

  ngOnInit(): void {
    this.loadCategories();
  }

  loadCategories(): void {
    this.loading = true;
    this.errorMessage = '';
    this.service
      .getAll()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (categories) => {
          this.categories = categories;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.loading = false;
          this.changeDetector.markForCheck();
        },
      });
  }

  save(): void {
    this.successMessage = '';
    this.errorMessage = '';
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    const request = this.form.getRawValue();
    const operation = this.editingId === null
      ? this.service.create(request)
      : this.service.update(this.editingId, request);

    operation.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = this.editingId === null ? 'Category added.' : 'Category updated.';
        this.saving = false;
        this.cancelEdit();
        this.changeDetector.markForCheck();
        this.loadCategories();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
        this.changeDetector.markForCheck();
      },
    });
  }

  edit(category: Category): void {
    this.editingId = category.categoryId;
    this.form.setValue({ categoryName: category.categoryName });
    this.successMessage = '';
  }

  cancelEdit(): void {
    this.editingId = null;
    this.form.reset({ categoryName: '' });
  }

  remove(category: Category): void {
    if (!window.confirm(`Delete category "${category.categoryName}"?`)) {
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.service
      .delete(category.categoryId)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.successMessage = 'Category deleted.';
          this.changeDetector.markForCheck();
          this.loadCategories();
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.changeDetector.markForCheck();
        },
      });
  }
}
