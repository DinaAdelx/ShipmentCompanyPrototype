import { Injectable, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { tap } from 'rxjs';

export interface LoginResponse {
  token: string;
  userId: number;
  username: string;
  fullName: string;
  role: string;
  department: string;
  departmentId: number;
  permissions: string[];
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly apiUrl = 'http://localhost:5130/api';
  currentUser = signal<LoginResponse | null>(this.loadUser());

  constructor(private http: HttpClient) {}

  private loadUser(): LoginResponse | null {
    const raw = localStorage.getItem('erp_user');
    return raw ? JSON.parse(raw) : null;
  }

  login(username: string, password: string) {
    return this.http.post<LoginResponse>(`${this.apiUrl}/auth/login`, { username, password }).pipe(
      tap(res => {
        localStorage.setItem('erp_token', res.token);
        localStorage.setItem('erp_user', JSON.stringify(res));
        this.currentUser.set(res);
      })
    );
  }

  logout() {
    localStorage.removeItem('erp_token');
    localStorage.removeItem('erp_user');
    this.currentUser.set(null);
  }

  getToken(): string | null {
    return localStorage.getItem('erp_token');
  }

  hasPermission(perm: string): boolean {
    const u = this.currentUser();
    if (!u) return false;
    return u.role === 'Admin' || u.permissions.includes(perm);
  }
}
