import { Injectable, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs';
import { AuthUser, LoginResponse, apiUrl } from './models';

const tokenKey = 'billiards.token';
const userKey = 'billiards.user';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly current = signal<AuthUser | null>(this.readUser());
  readonly user = this.current.asReadonly();

  token(): string | null {
    return localStorage.getItem(tokenKey);
  }

  has(role: string): boolean {
    return this.current()?.roles.includes(role) ?? false;
  }

  canWrite(): boolean {
    return this.has('SuperAdmin') || this.has('TournamentAdmin');
  }

  canScore(): boolean {
    return this.canWrite() || this.has('Referee');
  }

  login(email: string, password: string) {
    return this.http.post<LoginResponse>(`${apiUrl}/api/auth/login`, { email, password }).pipe(
      tap(response => {
        localStorage.setItem(tokenKey, response.accessToken);
        localStorage.setItem(userKey, JSON.stringify(response.user));
        this.current.set(response.user);
      }),
    );
  }

  logout(): void {
    localStorage.removeItem(tokenKey);
    localStorage.removeItem(userKey);
    this.current.set(null);
  }

  private readUser(): AuthUser | null {
    const raw = localStorage.getItem(userKey);
    if (!raw) return null;
    try {
      return JSON.parse(raw) as AuthUser;
    } catch {
      return null;
    }
  }
}
