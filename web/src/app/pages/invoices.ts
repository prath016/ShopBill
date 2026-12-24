import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpClient, HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { errorMessage } from '../core/error-message';
import { InvoiceSummary } from '../core/models';

@Component({
  imports: [RouterLink, DatePipe, DecimalPipe],
  template: `
    <h1>Invoices</h1>
    <p><a class="button" routerLink="/invoices/new">New invoice</a></p>
    @if (error()) {
      <p class="error">{{ error() }}</p>
    }
    <table>
      <thead>
        <tr>
          <th>Invoice</th>
          <th>Date</th>
          <th>Customer</th>
          <th>Created by</th>
          <th class="num">Total (₹)</th>
        </tr>
      </thead>
      <tbody>
        @for (invoice of invoices(); track invoice.id) {
          <tr>
            <td><a [routerLink]="['/invoices', invoice.id]">{{ invoice.invoiceNo }}</a></td>
            <td>{{ invoice.createdAt | date: 'dd MMM yyyy, h:mm a' }}</td>
            <td>{{ invoice.customerName }}</td>
            <td>{{ invoice.createdBy }}</td>
            <td class="num">{{ invoice.grandTotal | number: '1.2-2' }}</td>
          </tr>
        } @empty {
          <tr>
            <td colspan="5">No invoices yet.</td>
          </tr>
        }
      </tbody>
    </table>
  `,
})
export class Invoices {
  protected readonly invoices = signal<InvoiceSummary[]>([]);
  protected readonly error = signal('');

  constructor() {
    inject(HttpClient)
      .get<InvoiceSummary[]>('/api/invoices')
      .subscribe({
        next: (invoices) => this.invoices.set(invoices),
        error: (e: HttpErrorResponse) => this.error.set(errorMessage(e)),
      });
  }
}
