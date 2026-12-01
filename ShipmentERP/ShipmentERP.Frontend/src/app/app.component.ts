import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { AuthService } from './core/auth.service';
import { ErpApiService } from './core/erp-api.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [CommonModule, RouterOutlet, RouterLink, RouterLinkActive],
  template: `
    <ng-container *ngIf="auth.currentUser() as user; else loginOnly">
      <div class="layout">
        <aside class="sidebar">
          <div class="sidebar-brand">GlobalTrans <span>ERP</span></div>
          <nav class="nav-list">
            <a *ngIf="auth.hasRole('Manager','OperationsCoordinator','FinanceAccountant','ProcurementOfficer')" routerLink="/dashboard" routerLinkActive="active">BI Dashboards</a>
            <a *ngIf="auth.hasRole('Manager','SalesRep')" routerLink="/sales" routerLinkActive="active">Sales &amp; CRM</a>
            <a *ngIf="auth.hasRole('Manager','OperationsCoordinator')" routerLink="/operations" routerLinkActive="active">Operations &amp; Shipments</a>
            <a *ngIf="auth.hasRole('Manager','OperationsCoordinator','WarehouseStaff')" routerLink="/warehouse" routerLinkActive="active">Warehouse &amp; Inventory</a>
            <a *ngIf="auth.hasRole('Manager','ProcurementOfficer')" routerLink="/procurement" routerLinkActive="active">Procurement</a>
            <a *ngIf="auth.hasRole('Manager','FinanceAccountant')" routerLink="/finance" routerLinkActive="active">Finance &amp; Accounting</a>
            <a *ngIf="auth.hasRole('Manager','HROfficer')" routerLink="/hr" routerLinkActive="active">Human Resources</a>
            <a *ngIf="auth.hasRole('Manager','ProcurementOfficer')" routerLink="/vendors" routerLinkActive="active">Vendors &amp; Carriers</a>
            <a *ngIf="auth.hasRole('Manager')" routerLink="/admin" routerLinkActive="active">Admin &amp; Approvals</a>
          </nav>
        </aside>
        <div class="main-area">
          <header class="topbar">
            <div>
              <strong>{{ user.fullName }}</strong>
              <span class="badge badge-info" style="margin-left:8px;">{{ user.department }} &bull; {{ user.role }}</span>
            </div>
            <div style="display:flex;align-items:center;gap:12px;">
              <button class="btn btn-sm btn-outline" (click)="toggleNotifications()">
                Notifications ({{ unreadCount }})
              </button>
              <button class="btn btn-sm btn-outline" (click)="logout()">Logout</button>
            </div>
          </header>
          <div *ngIf="showNotifs" class="card" style="margin:12px 24px 0 24px;">
            <div class="card-title">Department Notifications <button class="btn btn-sm btn-outline" (click)="showNotifs=false">Close</button></div>
            <div *ngFor="let n of notifications" style="padding:6px 0;border-bottom:1px solid var(--border);display:flex;justify-content:space-between;">
              <div><strong>{{ n.title }}</strong>: {{ n.message }}</div>
              <button *ngIf="!n.isRead" class="btn btn-sm btn-outline" (click)="markRead(n.id)">Mark Read</button>
            </div>
          </div>
          <main class="content">
            <router-outlet></router-outlet>
          </main>
        </div>
      </div>
    </ng-container>
    <ng-template #loginOnly>
      <router-outlet></router-outlet>
    </ng-template>
  `
})
export class AppComponent implements OnInit {
  notifications: any[] = [];
  showNotifs = false;

  get unreadCount() { return this.notifications.filter(n => !n.isRead).length; }

  constructor(public auth: AuthService, private api: ErpApiService, private router: Router) {}

  ngOnInit() {
    if (!this.auth.currentUser()) {
      this.router.navigate(['/login']);
    } else {
      this.loadNotifs();
    }
  }

  loadNotifs() {
    this.api.getNotifications().subscribe({ next: d => this.notifications = d, error: () => {} });
  }

  toggleNotifications() {
    this.showNotifs = !this.showNotifs;
    if (this.showNotifs) this.loadNotifs();
  }

  markRead(id: number) {
    this.api.markNotificationRead(id).subscribe(() => this.loadNotifs());
  }

  logout() {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
