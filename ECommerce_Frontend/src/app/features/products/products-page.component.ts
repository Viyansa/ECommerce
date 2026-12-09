import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import {
  Observable,
  Subject,
  catchError,
  combineLatest,
  distinctUntilChanged,
  map,
  of,
  shareReplay,
  startWith,
  switchMap,
  tap,
} from 'rxjs';
import { Category, Product, ProductRequest, ProductSearchRequest } from '../../core/models/ecommerce.models';
import { AuthService } from '../../services/auth.service';
import { CategoryService } from '../../services/category.service';
import { ProductService } from '../../services/product.service';
import { ProductCardComponent } from '../../shared/product-card/product-card.component';

interface ProductSearchState {
  products: Product[];
  totalCount: number;
  totalPages: number;
  pageNumber: number;
  loading: boolean;
  error: string;
}

@Component({
  selector: 'app-products-page',
  standalone: true,
  imports: [CommonModule, ReactiveFormsModule, ProductCardComponent],
  templateUrl: './products-page.component.html',
  styleUrl: './products-page.component.css',
})
export class ProductsPageComponent implements OnInit {
  private readonly productsApi = inject(ProductService);
  private readonly categoriesApi = inject(CategoryService);
  private readonly auth = inject(AuthService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly changeDetector = inject(ChangeDetectorRef);
  private readonly reloadSearch = new Subject<void>();

  readonly isAdmin = this.auth.hasRole('Admin');
  readonly searchForm = this.formBuilder.group({
    keyword: this.formBuilder.nonNullable.control(''),
    categoryId: this.formBuilder.control<number | null>(null),
    minPrice: this.formBuilder.control<number | null>(null),
    maxPrice: this.formBuilder.control<number | null>(null),
    sortBy: this.formBuilder.nonNullable.control<'name' | 'price'>('name'),
    sortOrder: this.formBuilder.nonNullable.control<'asc' | 'desc'>('asc'),
    pageNumber: this.formBuilder.nonNullable.control(1),
    pageSize: this.formBuilder.nonNullable.control(12),
  });

  readonly form = this.formBuilder.nonNullable.group({
    productName: ['', [Validators.required, Validators.maxLength(200)]],
    price: [0, [Validators.required, Validators.min(0.01)]],
    stock: [0, [Validators.required, Validators.min(0)]],
    categoryId: [0, [Validators.required, Validators.min(1)]],
  });

  categories: Category[] = [];
  products: Product[] = [];
  editingId: number | null = null;
  showForm = false;
  saving = false;
  errorMessage = '';
  successMessage = '';

  private readonly categories$: Observable<Category[]> = this.categoriesApi.getAll().pipe(
    tap((categories) => {
      this.categories = categories;
    }),
    catchError((error: Error) => {
      this.errorMessage = error.message;
      return of([]);
    }),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  private readonly filters$: Observable<ProductSearchRequest> = this.searchForm.valueChanges.pipe(
    startWith(this.searchForm.getRawValue()),
    map((value) => ({
      keyword: value.keyword?.trim() || undefined,
      categoryId: value.categoryId || undefined,
      minPrice: value.minPrice ?? undefined,
      maxPrice: value.maxPrice ?? undefined,
      sortBy: value.sortBy ?? 'name',
      sortOrder: value.sortOrder ?? 'asc',
      pageNumber: value.pageNumber ?? 1,
      pageSize: value.pageSize ?? 12,
    })),
    distinctUntilChanged((previous, current) => JSON.stringify(previous) === JSON.stringify(current)),
  );

  readonly searchState$: Observable<ProductSearchState> = combineLatest([
    this.categories$,
    this.filters$,
    this.reloadSearch.pipe(startWith(undefined)),
  ]).pipe(
    switchMap(([, filters]) => {
      return this.productsApi.search(filters).pipe(
        map((response) => ({
          products: response.products,
          totalCount: response.totalCount,
          totalPages: response.totalPages,
          pageNumber: response.pageNumber,
          loading: false,
          error: '',
        })),
        startWith({
          products: this.products,
          totalCount: 0,
          totalPages: 0,
          pageNumber: filters.pageNumber,
          loading: true,
          error: '',
        }),
        catchError((error: Error) =>
          of({
            products: [],
            totalCount: 0,
            totalPages: 0,
            pageNumber: filters.pageNumber,
            loading: false,
            error: error.message,
          }),
        ),
        tap((state) => {
          if (!state.loading) this.products = state.products;
        }),
      );
    }),
    shareReplay({ bufferSize: 1, refCount: true }),
  );

  ngOnInit(): void {
    this.categories$.pipe(takeUntilDestroyed(this.destroyRef)).subscribe();
  }

  get filteredProducts(): Product[] {
    return this.products;
  }

  categoryName(categoryId: number): string {
    return this.categories.find((category) => category.categoryId === categoryId)?.categoryName
      ?? 'Unknown category';
  }

  changePage(pageNumber: number, totalPages: number): void {
    if (pageNumber < 1 || pageNumber > totalPages) return;
    this.searchForm.controls.pageNumber.setValue(pageNumber);
  }

  filtersChanged(): void {
    this.searchForm.controls.pageNumber.setValue(1);
  }

  startCreate(): void {
    if (!this.isAdmin) return;
    this.editingId = null;
    this.form.reset({ productName: '', price: 0, stock: 0, categoryId: 0 });
    this.showForm = true;
    this.successMessage = '';
  }

  edit(product: Product): void {
    if (!this.isAdmin) return;
    this.editingId = product.productId;
    this.form.setValue({
      productName: product.productName,
      price: product.price,
      stock: product.stock,
      categoryId: product.categoryId,
    });
    this.showForm = true;
    this.successMessage = '';
  }

  cancelEdit(): void {
    this.editingId = null;
    this.showForm = false;
    this.form.reset({ productName: '', price: 0, stock: 0, categoryId: 0 });
  }

  save(): void {
    if (!this.isAdmin) return;
    this.errorMessage = '';
    this.successMessage = '';
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const request: ProductRequest = this.form.getRawValue();
    this.saving = true;
    const operation = this.editingId === null
      ? this.productsApi.create(request)
      : this.productsApi.update(this.editingId, request);

    operation.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = this.editingId === null ? 'Product added.' : 'Product updated.';
        this.saving = false;
        this.cancelEdit();
        this.reloadSearch.next();
        this.changeDetector.markForCheck();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
        this.changeDetector.markForCheck();
      },
    });
  }

  remove(productId: number): void {
    if (!this.isAdmin) return;
    const product = this.products.find((item) => item.productId === productId);
    if (!product || !window.confirm(`Delete "${product.productName}"?`)) return;

    this.errorMessage = '';
    this.successMessage = '';
    this.productsApi.delete(productId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = 'Product deleted.';
        this.reloadSearch.next();
        this.changeDetector.markForCheck();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.changeDetector.markForCheck();
      },
    });
  }

  viewDetails(productId: number): void {
    void this.router.navigate(['/products', productId]);
  }
}
