import { DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { errorMessage } from '../core/error-message';

interface Product {
  id: number;
  name: string;
  price: number;
  gstRate: number;
  stockQty: number;
}

interface Line {
  product: Product;
  qty: number;
}

interface Draft {
  customerId: number | null;
  lines: Line[];
  notes: string[];
}

const round = (value: number) => Math.round((value + Number.EPSILON) * 100) / 100;

@Component({
  imports: [DecimalPipe],
  templateUrl: './invoice-new.html',
})
export class InvoiceNew {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  protected readonly customers = signal<{ id: number; name: string }[]>([]);
  protected readonly products = signal<Product[]>([]);
  protected readonly lines = signal<Line[]>([]);
  protected readonly customerId = signal(0);
  protected readonly error = signal('');
  protected readonly saving = signal(false);
  protected readonly drafting = signal(false);
  protected readonly notes = signal<string[]>([]);

  // Preview only: the database calculates the amounts that are saved.
  protected readonly subTotal = computed(() =>
    this.lines().reduce((sum, l) => sum + round(l.product.price * l.qty), 0),
  );
  protected readonly taxTotal = computed(() =>
    this.lines().reduce((sum, l) => sum + round((l.product.price * l.qty * l.product.gstRate) / 100), 0),
  );

  constructor() {
    this.http.get<{ id: number; name: string }[]>('/api/customers').subscribe({
      next: (customers) => this.customers.set(customers),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
    this.loadProducts();
  }

  /** AI only fills the form. The user checks it and saves. */
  protected fillFromMessage(message: string) {
    if (!message.trim()) {
      this.error.set('Paste an order message first.');
      return;
    }
    this.drafting.set(true);
    this.error.set('');
    this.notes.set([]);
    this.http.post<Draft>('/api/invoices/draft', { message }).subscribe({
      next: (draft) => {
        this.drafting.set(false);
        this.notes.set(draft.notes);
        this.lines.set(draft.lines);
        this.customerId.set(draft.customerId ?? 0);
      },
      error: (e: HttpErrorResponse) => {
        this.drafting.set(false);
        this.error.set(errorMessage(e));
      },
    });
  }

  protected add(productId: string, qtyText: string) {
    const product = this.products().find((p) => p.id === Number(productId));
    const qty = Number(qtyText);
    if (!product || !Number.isInteger(qty) || qty < 1) {
      this.error.set('Choose a product and a whole quantity above zero.');
      return;
    }
    this.error.set('');
    this.lines.update((lines) => {
      const existing = lines.find((l) => l.product.id === product.id);
      return existing
        ? lines.map((l) => (l === existing ? { product, qty: l.qty + qty } : l))
        : [...lines, { product, qty }];
    });
  }

  protected remove(productId: number) {
    this.lines.update((lines) => lines.filter((l) => l.product.id !== productId));
  }

  protected save() {
    this.saving.set(true);
    this.error.set('');
    const body = {
      customerId: this.customerId(),
      lines: this.lines().map((l) => ({ productId: l.product.id, qty: l.qty })),
    };
    this.http.post<{ id: number }>('/api/invoices', body).subscribe({
      next: ({ id }) => this.router.navigate(['/invoices', id]),
      error: (e: HttpErrorResponse) => {
        this.saving.set(false);
        this.error.set(errorMessage(e));
        this.loadProducts(); // stock may have changed
      },
    });
  }

  private loadProducts() {
    this.http.get<Product[]>('/api/products').subscribe({
      next: (products) => this.products.set(products),
      error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
    });
  }
}
