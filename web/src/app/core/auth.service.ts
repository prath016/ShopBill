import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, catchError, map, of, tap } from 'rxjs';

export interface User {
  userName: string;
  role: 'Admin' | 'Staff';
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  readonly user = signal<User | null>(null);
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');

  login(userName: string, password: string) {
    return this.http
      .post<User>('/api/auth/login', { userName, password })
      .pipe(tap((user) => this.user.set(user)));
  }

  logout() {
    return this.http.post<void>('/api/auth/logout', {}).pipe(tap(() => this.user.set(null)));
  }

  /** True when there is a session; asks the server after a page reload. */
  check(): Observable<boolean> {
    if (this.user()) return of(true);
    return this.http.get<User>('/api/auth/me').pipe(
      tap((user) => this.user.set(user)),
      map(() => true),
      catchError(() => of(false)),
    );
  }
}
