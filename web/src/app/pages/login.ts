import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';
import { errorMessage } from '../core/error-message';

@Component({
  imports: [ReactiveFormsModule],
  template: `
    <form class="card login" [formGroup]="form" (ngSubmit)="submit()">
      <h1>ShopBill</h1>
      <label>User name <input formControlName="userName" autocomplete="username" /></label>
      <label>Password <input type="password" formControlName="password" autocomplete="current-password" /></label>
      @if (error()) {
        <p class="error">{{ error() }}</p>
      }
      <button type="submit" [disabled]="form.invalid">Log in</button>
    </form>
  `,
})
export class Login {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  protected readonly error = signal('');
  protected readonly form = inject(FormBuilder).nonNullable.group({
    userName: ['', Validators.required],
    password: ['', Validators.required],
  });

  protected submit() {
    const { userName, password } = this.form.getRawValue();
    this.error.set('');
    this.auth.login(userName, password).subscribe({
      next: () => this.router.navigate(['/products']),
      error: (e: HttpErrorResponse) =>
        this.error.set(e.status === 401 ? 'Wrong user name or password.' : errorMessage(e)),
    });
  }
}
