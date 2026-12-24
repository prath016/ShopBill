import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../core/auth.service';
import { errorMessage } from '../core/error-message';

interface Product {
  id: number;
  sku: string;
  name: string;
  price: number;
  gstRate: number;
  stockQty: number;
}

@Component({
  imports: [ReactiveFormsModule, DecimalPipe],
  templateUrl: './products.html',
})
export class Products {
  private readonly http = inject(HttpClient);
  protected readonly auth = inject(AuthService);

  protected readonly products = signal<Product[]>([]);
  protected readonly editingId = signal<number | null>(null);
  protected readonly deletingId = signal<number | null>(null);
  protected readonly error = signal('');
  private search = '';

  protected readonly form = inject(FormBuilder).nonNullable.group({
    sku: ['', [Validators.required, Validators.maxLength(30)]],
    name: ['', [Validators.required, Validators.maxLength(150)]],
    price: [0, [Validators.required, Validators.min(0)]],
    gstRate: [18, [Validators.required, Validators.min(0), Validators.max(100)]],
    stockQty: [0, [Validators.required, Validators.min(0), Validators.pattern(/^\d+$/)]],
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
    const value = this.form.getRawValue();
    const request = id
      ? this.http.put(`/api/products/${id}`, value)
      : this.http.post('/api/products', value);

    request.subscribe({
      next: () => {
        this.cancel();
        this.load();
      },
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }

  protected edit(product: Product) {
    this.error.set('');
    this.editingId.set(product.id);
    this.form.setValue({
      sku: product.sku,
      name: product.name,
      price: product.price,
      gstRate: product.gstRate,
      stockQty: product.stockQty,
    });
  }

  protected cancel() {
    this.error.set('');
    this.editingId.set(null);
    this.form.reset();
  }

  protected remove(id: number) {
    this.http.delete(`/api/products/${id}`).subscribe({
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
    this.http.get<Product[]>('/api/products', { params }).subscribe({
      next: (products) => this.products.set(products),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}
