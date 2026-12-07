import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { Category, Product, ProductRequest } from '../../core/models/ecommerce.models';
import { CategoryService } from '../../services/category.service';
import { ProductService } from '../../services/product.service';
import { ProductCardComponent } from '../../shared/product-card/product-card.component';
import { Router } from '@angular/router';

@Component({
  selector: 'app-products-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule, ProductCardComponent],
  templateUrl: './products-page.component.html',
})
export class ProductsPageComponent implements OnInit {
  private readonly productsApi = inject(ProductService);
  private readonly categoriesApi = inject(CategoryService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly router = inject(Router);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly form = this.formBuilder.nonNullable.group({
    productName: ['', [Validators.required, Validators.maxLength(200)]],
    price: [0, [Validators.required, Validators.min(0.01)]],
    stock: [0, [Validators.required, Validators.min(0)]],
    categoryId: [0, [Validators.required, Validators.min(1)]],
  });

  products: Product[] = [];
  categories: Category[] = [];
  searchTerm = '';
  editingId: number | null = null;
  showForm = false;
  loading = false;
  saving = false;
  errorMessage = '';
  successMessage = '';

  get filteredProducts(): Product[] {
    const search = this.searchTerm.trim().toLocaleLowerCase();
    return this.products.filter((product) =>
      product.productName.toLocaleLowerCase().includes(search)
      || this.categoryName(product.categoryId).toLocaleLowerCase().includes(search),
    );
  }

  ngOnInit(): void {
    this.loadData();
  }

  loadData(): void {
    this.loading = true;
    this.errorMessage = '';
    forkJoin({
      products: this.productsApi.getAll(),
      categories: this.categoriesApi.getAll(),
    })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ products, categories }) => {
          this.products = products;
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

  categoryName(categoryId: number): string {
    return this.categories.find((category) => category.categoryId === categoryId)?.categoryName
      ?? 'Unknown category';
  }

  startCreate(): void {
    this.editingId = null;
    this.form.reset({ productName: '', price: 0, stock: 0, categoryId: 0 });
    this.showForm = true;
    this.successMessage = '';
  }

  edit(product: Product): void {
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
        this.changeDetector.markForCheck();
        this.loadData();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
        this.changeDetector.markForCheck();
      },
    });
  }

  remove(productId: number): void {
    const product = this.products.find((item) => item.productId === productId);
    if (!product || !window.confirm(`Delete "${product.productName}"?`)) {
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.productsApi.delete(productId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = 'Product deleted.';
        this.changeDetector.markForCheck();
        this.loadData();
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
