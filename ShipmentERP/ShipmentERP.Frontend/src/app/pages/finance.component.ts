import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-finance',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Finance & Accounting</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div *ngIf="err" class="alert-error">{{ err }}</div>

    <div class="grid-2">
      <div class="card">
        <div class="card-title">Generate Customer Invoice</div>
        <div class="form-row">
          <input type="number" [(ngModel)]="shipmentId" placeholder="Shipment ID" />
          <button class="btn" (click)="generateInvoice()">Generate Invoice</button>
          <button class="btn btn-outline" (click)="checkProfit()">Check Profitability</button>
        </div>
        <div *ngIf="profit" style="padding:10px;background:#f8fafc;border-radius:6px;">
          <strong>{{ profit.trackingNumber }}</strong> | Revenue: \${{ profit.revenue }} | Expenses: \${{ profit.totalExpenses }} |
          Profit: <strong style="color:var(--success);">\${{ profit.profit }} ({{ profit.marginPercent }}%)</strong>
        </div>
      </div>

      <div class="card">
        <div class="card-title">Record Vendor / Shipment Expense</div>
        <div class="form-row">
          <input type="number" [(ngModel)]="exp.shipmentId" placeholder="Shipment ID" />
          <input [(ngModel)]="exp.category" placeholder="Category (CarrierCost, Fuel)" />
          <input [(ngModel)]="exp.description" placeholder="Description" />
          <input type="number" [(ngModel)]="exp.amount" placeholder="Amount ($)" />
          <button class="btn" (click)="recordExpense()">Record Expense</button>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-title">Customer Invoices (Accounts Receivable)</div>
      <table>
        <thead><tr><th>Invoice #</th><th>Customer</th><th>Shipment</th><th>Total</th><th>Paid</th><th>Balance</th><th>Status</th><th>Action</th></tr></thead>
        <tbody>
          <tr *ngFor="let i of invoices">
            <td>{{ i.invoiceNumber }}</td><td>{{ i.customerName }}</td><td>{{ i.trackingNumber }}</td>
            <td>\${{ i.totalAmount | number:'1.2-2' }}</td><td>\${{ i.paidAmount | number:'1.2-2' }}</td>
            <td>\${{ i.balance | number:'1.2-2' }}</td>
            <td><span class="badge" [class.badge-success]="i.status==='Paid'" [class.badge-warning]="i.status!=='Paid'">{{ i.status }}</span></td>
            <td><button *ngIf="i.balance > 0" class="btn btn-sm btn-success" (click)="payFull(i)">Pay Full</button></td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Vendor Invoices (Accounts Payable)</div>
      <table>
        <thead><tr><th>Invoice #</th><th>Vendor</th><th>PO #</th><th>Amount</th><th>Paid</th><th>Balance</th><th>Status</th><th>Action</th></tr></thead>
        <tbody>
          <tr *ngFor="let vi of vendorInvoices">
            <td>{{ vi.invoiceNumber }}</td><td>{{ vi.vendorName }}</td><td>{{ vi.poNumber }}</td>
            <td>\${{ vi.amount | number:'1.2-2' }}</td><td>\${{ vi.paidAmount | number:'1.2-2' }}</td>
            <td>\${{ vi.balance | number:'1.2-2' }}</td>
            <td><span class="badge" [class.badge-success]="vi.status==='Paid'" [class.badge-warning]="vi.status!=='Paid'">{{ vi.status }}</span></td>
            <td><button *ngIf="vi.balance > 0" class="btn btn-sm btn-warning" (click)="payVendor(vi)">Pay Vendor</button></td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Recorded Expenses</div>
      <table>
        <thead><tr><th>Expense #</th><th>Shipment</th><th>Vendor</th><th>Category</th><th>Description</th><th>Amount</th></tr></thead>
        <tbody>
          <tr *ngFor="let e of expenses">
            <td>{{ e.expenseNumber }}</td><td>{{ e.trackingNumber || '-' }}</td><td>{{ e.vendorName || '-' }}</td>
            <td>{{ e.category }}</td><td>{{ e.description }}</td><td>\${{ e.amount | number:'1.2-2' }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class FinanceComponent implements OnInit {
  invoices: any[] = [];
  vendorInvoices: any[] = [];
  expenses: any[] = [];
  shipmentId = 1;
  profit: any = null;
  msg = '';
  err = '';
  exp: any = { shipmentId: 2, vendorId: 1, category: 'CarrierCost', description: 'Linehaul charge', amount: 500 };

  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }

  load() {
    this.api.getInvoices().subscribe(d => this.invoices = d);
    this.api.getFinanceVendorInvoices().subscribe(d => this.vendorInvoices = d);
    this.api.getExpenses().subscribe(d => this.expenses = d);
  }

  generateInvoice() {
    this.err = ''; this.msg = '';
    this.api.generateInvoice(this.shipmentId).subscribe({
      next: () => { this.msg = 'Customer invoice generated.'; this.load(); },
      error: e => this.err = e.error?.error || 'Error generating invoice'
    });
  }

  checkProfit() {
    this.api.getProfitability(this.shipmentId).subscribe(d => this.profit = d);
  }

  payFull(inv: any) {
    this.api.recordPayment({ customerInvoiceId: inv.id, amount: inv.balance, method: 4, notes: 'Online Gateway settlement' }).subscribe(() => {
      this.msg = `Payment recorded for ${inv.invoiceNumber}.`; this.load();
    });
  }

  payVendor(vi: any) {
    this.api.recordVendorPayment({ vendorInvoiceId: vi.id, amount: vi.balance, method: 0, notes: 'Vendor disbursement' }).subscribe(() => {
      this.msg = `Vendor payment recorded for ${vi.invoiceNumber}.`; this.load();
    });
  }

  recordExpense() {
    this.api.recordExpense(this.exp).subscribe(() => { this.msg = 'Expense recorded.'; this.load(); });
  }
}
