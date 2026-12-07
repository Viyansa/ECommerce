import { CommonModule } from '@angular/common';
import { ChangeDetectorRef, Component, DestroyRef, OnInit, inject } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Customer, CustomerRequest } from '../../core/models/ecommerce.models';
import { CustomerService } from '../../services/customer.service';

@Component({
  selector: 'app-customers-page',
  standalone: true,
  imports: [CommonModule, FormsModule, ReactiveFormsModule],
  templateUrl: './customers-page.component.html',
})
export class CustomersPageComponent implements OnInit {
  private readonly service = inject(CustomerService);
  private readonly formBuilder = inject(FormBuilder);
  private readonly destroyRef = inject(DestroyRef);
  private readonly changeDetector = inject(ChangeDetectorRef);

  readonly form = this.formBuilder.nonNullable.group({
    customerName: ['', [Validators.required, Validators.maxLength(150)]],
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
  });

  customers: Customer[] = [];
  searchTerm = '';
  editingId: number | null = null;
  showForm = false;
  loading = false;
  saving = false;
  errorMessage = '';
  successMessage = '';

  get filteredCustomers(): Customer[] {
    const search = this.searchTerm.trim().toLocaleLowerCase();
    return this.customers.filter((customer) =>
      customer.customerName.toLocaleLowerCase().includes(search)
      || customer.email.toLocaleLowerCase().includes(search),
    );
  }

  ngOnInit(): void {
    this.loadCustomers();
  }

  loadCustomers(): void {
    this.loading = true;
    this.errorMessage = '';
    this.service.getAll().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (customers) => {
        this.customers = customers;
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

  startCreate(): void {
    this.editingId = null;
    this.form.reset({ customerName: '', email: '' });
    this.showForm = true;
    this.successMessage = '';
  }

  edit(customer: Customer): void {
    this.editingId = customer.customerId;
    this.form.setValue({ customerName: customer.customerName, email: customer.email });
    this.showForm = true;
    this.successMessage = '';
  }

  cancelEdit(): void {
    this.editingId = null;
    this.showForm = false;
    this.form.reset({ customerName: '', email: '' });
  }

  save(): void {
    this.errorMessage = '';
    this.successMessage = '';
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.saving = true;
    const request: CustomerRequest = this.form.getRawValue();
    const operation = this.editingId === null
      ? this.service.create(request)
      : this.service.update(this.editingId, request);

    operation.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = this.editingId === null ? 'Customer added.' : 'Customer updated.';
        this.saving = false;
        this.cancelEdit();
        this.changeDetector.markForCheck();
        this.loadCustomers();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.saving = false;
        this.changeDetector.markForCheck();
      },
    });
  }

  remove(customer: Customer): void {
    if (!window.confirm(`Delete "${customer.customerName}"?`)) {
      return;
    }

    this.errorMessage = '';
    this.successMessage = '';
    this.service.delete(customer.customerId).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.successMessage = 'Customer deleted.';
        this.changeDetector.markForCheck();
        this.loadCustomers();
      },
      error: (error: Error) => {
        this.errorMessage = error.message;
        this.changeDetector.markForCheck();
      },
    });
  }
}
