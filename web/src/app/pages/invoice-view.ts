import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { errorMessage } from '../core/error-message';
import { InvoiceDetail } from '../core/models';

@Component({
  imports: [RouterLink, DatePipe, DecimalPipe],
  templateUrl: './invoice-view.html',
})
export class InvoiceView {
  protected readonly detail = signal<InvoiceDetail | null>(null);
  protected readonly error = signal('');

  constructor() {
    const id = inject(ActivatedRoute).snapshot.paramMap.get('id');
    inject(HttpClient)
      .get<InvoiceDetail>(`/api/invoices/${id}`)
      .subscribe({
        next: (detail) => this.detail.set(detail),
        error: (e: HttpErrorResponse) =>
          this.error.set(e.status === 404 ? 'Invoice not found.' : errorMessage(e)),
      });
  }
}
