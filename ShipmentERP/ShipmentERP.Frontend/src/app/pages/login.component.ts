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
      <div class="card" style="width:420px;max-width:100%;">
        <h2 style="margin-bottom:4px;">GlobalTrans ShipmentERP</h2>
        <p style="color:var(--muted);margin-bottom:18px;">Sign in with your department credentials</p>
        <div *ngIf="error" class="alert-error">{{ error }}</div>
        <form (ngSubmit)="submit()">
          <div style="margin-bottom:12px;">
            <label style="display:block;font-weight:600;margin-bottom:4px;">Username</label>
            <input [(ngModel)]="username" name="username" autocomplete="username" placeholder="Enter username" style="width:100%;" required />
          </div>
          <div style="margin-bottom:16px;">
            <label style="display:block;font-weight:600;margin-bottom:4px;">Password</label>
            <input [(ngModel)]="password" name="password" type="password" autocomplete="current-password" placeholder="Enter password" style="width:100%;" required />
          </div>
          <button class="btn" style="width:100%;" type="submit">Sign In</button>
        </form>
      </div>
    </div>
  `
})
export class LoginComponent {
  username = '';
  password = '';
  error = '';

  constructor(private auth: AuthService, private router: Router) {}

  submit() {
    this.error = '';
    this.auth.login(this.username, this.password).subscribe({
      next: () => this.router.navigate([this.auth.getDefaultRoute()]),
      error: (err) => this.error = err.error?.error || 'Login failed'
    });
  }
}
