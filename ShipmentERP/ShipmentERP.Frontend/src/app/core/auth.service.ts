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
  private readonly apiUrl = '/api';
  currentUser = signal<LoginResponse | null>(this.loadUser());

  constructor(private http: HttpClient) {}

  private loadUser(): LoginResponse | null {
    const raw = sessionStorage.getItem('erp_user');
    return raw ? JSON.parse(raw) : null;
  }

  login(username: string, password: string) {
    return this.http.post<LoginResponse>(`${this.apiUrl}/auth/login`, { username, password }).pipe(
      tap(res => {
        sessionStorage.setItem('erp_token', res.token);
        sessionStorage.setItem('erp_user', JSON.stringify(res));
        this.currentUser.set(res);
      })
    );
  }

  logout() {
    sessionStorage.removeItem('erp_token');
    sessionStorage.removeItem('erp_user');
    this.currentUser.set(null);
  }

  getToken(): string | null {
    return sessionStorage.getItem('erp_token');
  }

  hasPermission(perm: string): boolean {
    const u = this.currentUser();
    if (!u) return false;
    return u.role === 'Admin' || u.permissions.includes(perm);
  }

  hasRole(...roles: string[]): boolean {
    const u = this.currentUser();
    if (!u) return false;
    return u.role === 'Admin' || roles.includes(u.role);
  }

  getDefaultRoute(): string {
    const role = this.currentUser()?.role;
    switch (role) {
      case 'Admin':
      case 'Manager':
      case 'OperationsCoordinator':
      case 'FinanceAccountant':
        return '/dashboard';
      case 'SalesRep':
        return '/sales';
      case 'WarehouseStaff':
        return '/warehouse';
      case 'ProcurementOfficer':
        return '/procurement';
      case 'HROfficer':
        return '/hr';
      default:
        return '/login';
    }
  }
}
