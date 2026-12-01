import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ErpApiService } from '../core/erp-api.service';
import { AuthService } from '../core/auth.service';

@Component({
  selector: 'app-dashboard',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:16px;">
      <h2>Management & BI Dashboards</h2>
      <div class="no-print" style="display:flex;gap:8px;">
        <button *ngIf="canViewOps" class="btn btn-outline" (click)="exportCsv()">Export CSV</button>
        <button class="btn btn-outline" (click)="printPdf()">Print / PDF</button>
      </div>
    </div>

    <div class="card no-print">
      <div class="form-row" style="margin-bottom:0;align-items:center;">
        <input type="date" [(ngModel)]="filters.fromDate" placeholder="From Date" />
        <input type="date" [(ngModel)]="filters.toDate" placeholder="To Date" />
        <input [(ngModel)]="filters.destination" placeholder="Filter Destination (e.g. Chicago)" />
        <select [(ngModel)]="filters.status">
          <option value="">All Statuses</option>
          <option value="Created">Created</option>
          <option value="InTransit">InTransit</option>
          <option value="Delivered">Delivered</option>
          <option value="Delayed">Delayed</option>
          <option value="Exception">Exception</option>
        </select>
        <button class="btn" (click)="loadAll()">Apply Filters</button>
      </div>
    </div>

    <div class="tabs no-print">
      <button *ngIf="canViewExec" class="tab-btn" [class.active]="activeTab === 'executive'" (click)="activeTab = 'executive'">Executive</button>
      <button *ngIf="canViewOps" class="tab-btn" [class.active]="activeTab === 'operations'" (click)="activeTab = 'operations'">Operations</button>
      <button *ngIf="canViewFinance" class="tab-btn" [class.active]="activeTab === 'finance'" (click)="activeTab = 'finance'">Finance</button>
      <button *ngIf="canViewVendors" class="tab-btn" [class.active]="activeTab === 'vendors'" (click)="activeTab = 'vendors'">Vendors</button>
    </div>

    <div *ngIf="activeTab === 'executive' && exec">
      <div class="grid-4">
        <div class="kpi-card" (click)="drillToShipments()" style="cursor:pointer;">
          <div class="kpi-label">Total Shipments (Drill-down)</div>
          <div class="kpi-value">{{ exec.totalShipments }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">In Progress</div>
          <div class="kpi-value" style="color:var(--primary);">{{ exec.shipmentsInProgress }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Delivered</div>
          <div class="kpi-value" style="color:var(--success);">{{ exec.deliveredShipments }}</div>
        </div>
        <div class="kpi-card" (click)="drillToShipments('Delayed')" style="cursor:pointer;">
          <div class="kpi-label">Delayed / Exceptions</div>
          <div class="kpi-value" style="color:var(--danger);">{{ exec.delayedShipments }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Total Revenue</div>
          <div class="kpi-value">\${{ exec.totalRevenue | number:'1.2-2' }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Total Expenses</div>
          <div class="kpi-value">\${{ exec.totalExpenses | number:'1.2-2' }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Estimated Profit</div>
          <div class="kpi-value" style="color:var(--success);">\${{ exec.estimatedProfit | number:'1.2-2' }}</div>
        </div>
        <div class="kpi-card">
          <div class="kpi-label">Outstanding Receivables</div>
          <div class="kpi-value" style="color:var(--warning);">\${{ exec.outstandingCustomerInvoices | number:'1.2-2' }}</div>
        </div>
      </div>
    </div>

    <div *ngIf="activeTab === 'operations' && ops" class="grid-2">
      <div class="card">
        <div class="card-title">Shipments by Status <span class="badge badge-info">Avg Delivery: {{ ops.averageDeliveryHours }} hrs</span></div>
        <div *ngFor="let s of ops.shipmentsByStatus" class="bar-row">
          <div class="bar-label">{{ s.status }}</div>
          <div class="bar-track"><div class="bar-fill" [style.width.%]="(s.count / maxStatusCount) * 100"></div></div>
          <strong>{{ s.count }}</strong>
        </div>
      </div>
      <div class="card">
        <div class="card-title">Warehouse Utilization</div>
        <div *ngFor="let w of ops.warehouseUtilization" class="bar-row">
          <div class="bar-label">{{ w.code }}</div>
          <div class="bar-track"><div class="bar-fill" [style.width.%]="w.utilizationPercent"></div></div>
          <strong>{{ w.utilizationPercent }}%</strong>
        </div>
      </div>
      <div class="card">
        <div class="card-title">Shipment Volume by Destination</div>
        <table>
          <thead><tr><th>Destination</th><th>Shipments</th><th>Total Weight (kg)</th></tr></thead>
          <tbody>
            <tr *ngFor="let d of ops.volumeByDestination">
              <td>{{ d.destination }}</td><td>{{ d.count }}</td><td>{{ d.totalWeightKg }}</td>
            </tr>
          </tbody>
        </table>
      </div>
    </div>

    <div *ngIf="activeTab === 'finance' && fin">
      <div class="grid-4">
        <div class="kpi-card"><div class="kpi-label">Revenue</div><div class="kpi-value">\${{ fin.totalRevenue | number:'1.2-2' }}</div></div>
        <div class="kpi-card"><div class="kpi-label">Expenses</div><div class="kpi-value">\${{ fin.totalExpenses | number:'1.2-2' }}</div></div>
        <div class="kpi-card"><div class="kpi-label">Net Profit</div><div class="kpi-value" style="color:var(--success);">\${{ fin.netProfit | number:'1.2-2' }}</div></div>
        <div class="kpi-card"><div class="kpi-label">Vendor Payables</div><div class="kpi-value" style="color:var(--warning);">\${{ fin.outstandingVendorPayables | number:'1.2-2' }}</div></div>
      </div>
      <div class="card">
        <div class="card-title">Revenue by Customer</div>
        <div *ngFor="let c of fin.revenueByCustomer" class="bar-row">
          <div class="bar-label">{{ c.customer }}</div>
          <div class="bar-track"><div class="bar-fill" [style.width.%]="(c.revenue / (fin.totalRevenue || 1)) * 100"></div></div>
          <strong>\${{ c.revenue | number:'1.0-0' }}</strong>
        </div>
      </div>
    </div>

    <div *ngIf="activeTab === 'vendors'" class="card">
      <div class="card-title">Vendor Performance & Costs</div>
      <table>
        <thead><tr><th>Code</th><th>Vendor</th><th>Shipments</th><th>Late/Exception</th><th>Total Cost</th><th>Score</th></tr></thead>
        <tbody>
          <tr *ngFor="let v of vendors">
            <td>{{ v.vendorCode }}</td><td>{{ v.name }}</td><td>{{ v.shipmentsCount }}</td>
            <td>{{ v.lateDeliveries }}</td><td>\${{ v.totalCost | number:'1.2-2' }}</td>
            <td><span class="badge badge-success">{{ v.performanceScore }}%</span></td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class DashboardComponent implements OnInit {
  activeTab: 'executive' | 'operations' | 'finance' | 'vendors' = 'executive';
  filters: any = { fromDate: '', toDate: '', destination: '', status: '' };
  exec: any;
  ops: any;
  fin: any;
  vendors: any[] = [];
  maxStatusCount = 1;

  canViewExec = false;
  canViewOps = false;
  canViewFinance = false;
  canViewVendors = false;

  constructor(private api: ErpApiService, private auth: AuthService, private router: Router) {
    this.canViewExec = this.auth.hasRole('Manager');
    this.canViewOps = this.auth.hasRole('Manager', 'OperationsCoordinator');
    this.canViewFinance = this.auth.hasRole('Manager', 'FinanceAccountant');
    this.canViewVendors = this.auth.hasRole('Manager', 'ProcurementOfficer');
    this.activeTab = this.canViewExec ? 'executive' : this.canViewOps ? 'operations' : this.canViewFinance ? 'finance' : 'vendors';
  }

  ngOnInit() { this.loadAll(); }

  loadAll() {
    if (this.canViewExec) this.api.getExecutiveReport(this.filters).subscribe(d => this.exec = d);
    if (this.canViewOps) this.api.getOperationsReport(this.filters).subscribe(d => {
      this.ops = d;
      this.maxStatusCount = Math.max(1, ...(d.shipmentsByStatus?.map((x: any) => x.count) || [1]));
    });
    if (this.canViewFinance) this.api.getFinanceReport(this.filters).subscribe(d => this.fin = d);
    if (this.canViewVendors) this.api.getVendorReport(this.filters).subscribe(d => this.vendors = d);
  }

  drillToShipments(status?: string) {
    this.router.navigate(['/operations'], { queryParams: status ? { status } : {} });
  }

  exportCsv() {
    this.api.exportShipmentsCsv().subscribe(blob => {
      const url = URL.createObjectURL(blob);
      const a = document.createElement('a');
      a.href = url;
      a.download = 'shipments-report.csv';
      a.click();
      URL.revokeObjectURL(url);
    });
  }

  printPdf() { window.print(); }
}
