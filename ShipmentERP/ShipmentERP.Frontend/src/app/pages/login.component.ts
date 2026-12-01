import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div style="min-height:100vh;display:flex;align-items:center;justify-content:center;background:#0f172a;padding:20px;">
      <div class="card" style="width:440px;max-width:100%;">
        <h2 style="margin-bottom:4px;">GlobalTrans ShipmentERP</h2>
        <p style="color:var(--muted);margin-bottom:18px;">Sign in with your department credentials</p>
        <div *ngIf="error" class="alert-error">{{ error }}</div>
        <form (ngSubmit)="submit()">
          <div style="margin-bottom:12px;">
            <label style="display:block;font-weight:600;margin-bottom:4px;">Username</label>
            <input [(ngModel)]="username" name="username" style="width:100%;" required />
          </div>
          <div style="margin-bottom:16px;">
            <label style="display:block;font-weight:600;margin-bottom:4px;">Password</label>
            <input [(ngModel)]="password" name="password" type="password" style="width:100%;" required />
          </div>
          <button class="btn" style="width:100%;" type="submit">Sign In</button>
        </form>
        <div style="margin-top:18px;border-top:1px solid var(--border);padding-top:12px;">
          <div style="font-size:12px;color:var(--muted);margin-bottom:8px;">Quick Demo Login (Password123!):</div>
          <div style="display:flex;flex-wrap:wrap;gap:6px;">
            <button *ngFor="let r of demoUsers" class="btn btn-sm btn-outline" type="button" (click)="quickLogin(r)">{{ r }}</button>
          </div>
        </div>
      </div>
    </div>
  `
})
export class LoginComponent {
  username = 'admin';
  password = 'Password123!';
  error = '';
  demoUsers = ['admin', 'manager', 'sales', 'ops', 'warehouse', 'procurement', 'finance', 'hr'];

  constructor(private auth: AuthService, private router: Router) {}

  quickLogin(user: string) {
    this.username = user;
    this.password = 'Password123!';
    this.submit();
  }

  submit() {
    this.error = '';
    this.auth.login(this.username, this.password).subscribe({
      next: () => this.router.navigate([this.auth.getDefaultRoute()]),
      error: (err) => this.error = err.error?.error || 'Login failed'
    });
  }
}
