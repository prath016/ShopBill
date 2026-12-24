import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../core/auth.service';
import { errorMessage } from '../core/error-message';

interface Customer {
  id: number;
  name: string;
  phone: string | null;
  email: string | null;
  gstin: string | null;
}

@Component({
  imports: [ReactiveFormsModule],
  templateUrl: './customers.html',
})
export class Customers {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  protected readonly customers = signal<Customer[]>([]);
  protected readonly editingId = signal<number | null>(null);
  protected readonly deletingId = signal<number | null>(null);
  protected readonly error = signal('');
  private search = '';

  protected readonly form = inject(FormBuilder).nonNullable.group({
    name: ['', [Validators.required, Validators.maxLength(150)]],
    phone: ['', Validators.maxLength(20)],
    email: ['', Validators.email],
    gstin: ['', [Validators.minLength(15), Validators.maxLength(15)]],
  });

  constructor() {
    this.load();
  }

  protected find(text: string) {
    this.search = text.trim();
    this.load();
  }

  protected save() {
    const id = this.editingId();
    const { name, phone, email, gstin } = this.form.getRawValue();
    // The API treats an empty optional field as null, not as "".
    const value = { name, phone: phone || null, email: email || null, gstin: gstin || null };
    const request = id
      ? this.http.put(`/api/customers/${id}`, value)
      : this.http.post('/api/customers', value);

    request.subscribe({
      next: () => {
        this.cancel();
        this.load();
      },
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }

  protected edit(customer: Customer) {
    this.error.set('');
    this.editingId.set(customer.id);
    this.form.setValue({
      name: customer.name,
      phone: customer.phone ?? '',
      email: customer.email ?? '',
      gstin: customer.gstin ?? '',
    });
  }

  protected cancel() {
    this.error.set('');
    this.editingId.set(null);
    this.form.reset();
  }

  protected remove(id: number) {
    this.http.delete(`/api/customers/${id}`).subscribe({
      next: () => {
        this.deletingId.set(null);
        if (this.editingId() === id) this.cancel();
        this.load();
      },
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }

  private load() {
    const params: Record<string, string> = this.search ? { search: this.search } : {};
    this.http.get<Customer[]>('/api/customers', { params }).subscribe({
      next: (customers) => this.customers.set(customers),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}
