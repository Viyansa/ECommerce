import { CommonModule, CurrencyPipe } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { forkJoin, switchMap } from 'rxjs';
import { Category, Product } from '../../core/models/ecommerce.models';
import { CategoryService } from '../../services/category.service';
import { AuthService } from '../../services/auth.service';
import { CartService } from '../../services/cart.service';
import { ProductService } from '../../services/product.service';

@Component({
  selector: 'app-product-detail-page',
  standalone: true,
  imports: [CommonModule, CurrencyPipe, ReactiveFormsModule, RouterLink],
  templateUrl: './product-detail-page.component.html',
  styles: [`
    .detail-cart-form {
      display: flex;
      align-items: flex-end;
      gap: 0.75rem;
      margin-top: 1rem;
    }

    .detail-cart-form .field {
      width: 120px;
    }
  `],
})
export class ProductDetailPageComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly productsApi = inject(ProductService);
  private readonly categoriesApi = inject(CategoryService);
  private readonly cartApi = inject(CartService);
  private readonly auth = inject(AuthService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  product: Product | null = null;
  categories: Category[] = [];
  loading = false;
  errorMessage = '';
  cartMessage = '';
  addingToCart = false;
  readonly isCustomer = this.auth.hasRole('Customer');
  readonly quantityForm = this.formBuilder.nonNullable.group({
    quantity: [1, [Validators.required, Validators.min(1)]],
  });

  get categoryName(): string {
    return this.categories.find((category) => category.categoryId === this.product?.categoryId)
      ?.categoryName ?? 'Unknown category';
  }

  ngOnInit(): void {
    this.route.paramMap
      .pipe(
        switchMap((params) => {
          this.loading = true;
          this.errorMessage = '';
          const id = Number(params.get('id'));
          return forkJoin({
            product: this.productsApi.getById(id),
            categories: this.categoriesApi.getAll(),
          });
        }),
        takeUntilDestroyed(this.destroyRef),
      )
      .subscribe({
        next: ({ product, categories }) => {
          this.product = product;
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

  addToCart(): void {
    this.cartMessage = '';
    this.errorMessage = '';
    if (!this.isCustomer || !this.product) {
      return;
    }

    const quantity = this.quantityForm.controls.quantity.value;
    if (!Number.isInteger(quantity) || quantity <= 0) {
      this.quantityForm.markAllAsTouched();
      this.errorMessage = 'Enter a positive quantity.';
      return;
    }

    if (quantity > this.product.stock) {
      this.errorMessage = 'Requested quantity exceeds available stock.';
      return;
    }

    if (this.quantityForm.invalid) {
      this.quantityForm.markAllAsTouched();
      this.errorMessage = 'Enter a valid quantity.';
      return;
    }

    this.addingToCart = true;
    this.cartApi.addItem(this.product.productId, quantity)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.cartMessage = 'Added to your cart.';
          this.addingToCart = false;
          this.changeDetector.markForCheck();
        },
        error: (error: Error) => {
          this.errorMessage = error.message;
          this.addingToCart = false;
          this.changeDetector.markForCheck();
        },
      });
  }
}
