import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-sales',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Sales & CRM</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div *ngIf="err" class="alert-error">{{ err }}</div>

    <div class="grid-2">
      <div class="card">
        <div class="card-title">Create Quotation (Shipment Request)</div>
        <div class="form-row">
          <select [(ngModel)]="newQuot.customerId">
            <option *ngFor="let c of customers" [value]="c.id">{{ c.companyName }}</option>
          </select>
          <input [(ngModel)]="newQuot.originCity" placeholder="Origin City" />
          <input [(ngModel)]="newQuot.destinationCity" placeholder="Destination City" />
          <input [(ngModel)]="newQuot.cargoDescription" placeholder="Cargo Description" />
          <input type="number" [(ngModel)]="newQuot.weightKg" placeholder="Weight (kg)" />
          <input type="number" [(ngModel)]="newQuot.quotedAmount" placeholder="Quoted Amount ($)" />
          <button class="btn" (click)="createQuotation()">Create Quotation</button>
        </div>
      </div>

      <div class="card">
        <div class="card-title">Register New Customer & Primary Contact</div>
        <div class="form-row">
          <input [(ngModel)]="newCust.companyName" placeholder="Company Name" />
          <input [(ngModel)]="newCust.email" placeholder="Company Email" />
          <input [(ngModel)]="newCust.phone" placeholder="Phone" />
          <input [(ngModel)]="newCust.contractSummary" placeholder="Contract Summary" />
          <input [(ngModel)]="newCust.primaryContactName" placeholder="Contact Name" />
          <input [(ngModel)]="newCust.primaryContactEmail" placeholder="Contact Email" />
          <button class="btn" (click)="createCustomer()">Add Customer</button>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-title">Quotations</div>
      <table>
        <thead><tr><th>Number</th><th>Customer</th><th>Route</th><th>Cargo</th><th>Amount</th><th>Status</th><th>Actions</th></tr></thead>
        <tbody>
          <tr *ngFor="let q of quotations">
            <td>{{ q.quotationNumber }}</td><td>{{ q.customerName }}</td>
            <td>{{ q.originCity }} &rarr; {{ q.destinationCity }}</td>
            <td>{{ q.cargoDescription }} ({{ q.weightKg }}kg)</td>
            <td>\${{ q.quotedAmount | number:'1.2-2' }}</td>
            <td><span class="badge badge-info">{{ q.status }}</span></td>
            <td>
              <button *ngIf="q.status === 'Draft'" class="btn btn-sm btn-warning" (click)="submitQuot(q.id)">Submit for Approval</button>
              <button *ngIf="q.status === 'Approved'" class="btn btn-sm btn-success" (click)="convertQuot(q.id)">Convert to Order</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Sales Orders</div>
      <table>
        <thead><tr><th>Order #</th><th>Customer</th><th>Route</th><th>Total</th><th>Status</th><th>Shipment</th></tr></thead>
        <tbody>
          <tr *ngFor="let o of orders">
            <td>{{ o.orderNumber }}</td><td>{{ o.customerName }}</td>
            <td>{{ o.originCity }} &rarr; {{ o.destinationCity }}</td>
            <td>\${{ o.totalAmount | number:'1.2-2' }}</td>
            <td><span class="badge badge-success">{{ o.status }}</span></td>
            <td>{{ o.trackingNumber || 'Pending Operations' }}</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Customers, Contracts &amp; Communication History</div>
      <table>
        <thead><tr><th>Code</th><th>Company</th><th>Contract</th><th>Primary Contact</th><th>Last Communication</th><th>Log Note</th></tr></thead>
        <tbody>
          <tr *ngFor="let c of customers">
            <td>{{ c.customerCode }}</td><td>{{ c.companyName }}</td><td>{{ c.contractSummary }}</td>
            <td>{{ c.contacts?.[0]?.fullName || '-' }} ({{ c.contacts?.[0]?.email || '-' }})</td>
            <td>{{ c.contacts?.[0]?.lastCommunicationNote || 'None' }}</td>
            <td style="display:flex;gap:4px;" *ngIf="c.contacts?.[0]">
              <input [(ngModel)]="commNotes[c.id]" placeholder="Log call/email note" style="min-width:120px;" />
              <button class="btn btn-sm btn-outline" (click)="logComm(c.id, c.contacts[0].id)">Save</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class SalesComponent implements OnInit {
  customers: any[] = [];
  quotations: any[] = [];
  orders: any[] = [];
  commNotes: Record<number, string> = {};
  msg = '';
  err = '';
  newQuot: any = { customerId: 1, originCity: 'Newark, NJ', destinationCity: 'Dallas, TX', cargoDescription: 'Industrial Valves', weightKg: 600, quotedAmount: 2900 };
  newCust: any = { companyName: '', taxId: 'US-0001', email: '', phone: '+1-555-0100', billingAddress: '100 Main St', creditTerms: 'Net 30', creditLimit: 50000, contractSummary: 'Standard Freight SLA', primaryContactName: '', primaryContactEmail: '' };

  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }

  load() {
    this.api.getCustomers().subscribe(d => { this.customers = d; if (d.length && !this.newQuot.customerId) this.newQuot.customerId = d[0].id; });
    this.api.getQuotations().subscribe(d => this.quotations = d);
    this.api.getSalesOrders().subscribe(d => this.orders = d);
  }

  createCustomer() {
    this.err = ''; this.msg = '';
    this.api.createCustomer(this.newCust).subscribe({
      next: () => { this.msg = 'Customer registered.'; this.newCust.companyName = ''; this.load(); },
      error: e => this.err = e.error?.error || 'Error creating customer'
    });
  }

  logComm(customerId: number, contactId: number) {
    const note = this.commNotes[customerId];
    if (!note) return;
    this.api.logCommunication(customerId, { contactId, note }).subscribe(() => {
      this.msg = 'Communication logged.';
      this.commNotes[customerId] = '';
      this.load();
    });
  }

  createQuotation() {
    this.err = ''; this.msg = '';
    this.api.createQuotation({ ...this.newQuot, customerId: +this.newQuot.customerId }).subscribe({
      next: () => { this.msg = 'Quotation created.'; this.load(); },
      error: e => this.err = e.error?.error || 'Error creating quotation'
    });
  }

  submitQuot(id: number) {
    this.api.submitQuotation(id).subscribe({
      next: () => { this.msg = 'Submitted for Management approval.'; this.load(); },
      error: e => this.err = e.error?.error || 'Error submitting'
    });
  }

  convertQuot(id: number) {
    const dt = new Date(Date.now() + 5 * 86400000).toISOString();
    this.api.convertQuotation(id, dt).subscribe({
      next: () => { this.msg = 'Converted to Sales Order!'; this.load(); },
      error: e => this.err = e.error?.error || 'Error converting'
    });
  }
}
