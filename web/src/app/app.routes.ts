import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';
import { Customers } from './pages/customers';
import { InvoiceNew } from './pages/invoice-new';
import { InvoiceView } from './pages/invoice-view';
import { Invoices } from './pages/invoices';
import { Login } from './pages/login';
import { Products } from './pages/products';

export const routes: Routes = [
  { path: 'login', component: Login },
  { path: 'products', component: Products, canActivate: [authGuard] },
  { path: 'customers', component: Customers, canActivate: [authGuard] },
  { path: 'invoices', component: Invoices, canActivate: [authGuard] },
  { path: 'invoices/new', component: InvoiceNew, canActivate: [authGuard] },
  { path: 'invoices/:id', component: InvoiceView, canActivate: [authGuard] },
  { path: '**', redirectTo: 'products' },
];
