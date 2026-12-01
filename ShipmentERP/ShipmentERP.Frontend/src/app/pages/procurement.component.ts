import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-procurement',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Procurement</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div *ngIf="err" class="alert-error">{{ err }}</div>

    <div class="grid-2">
      <div class="card">
        <div class="card-title">Create Purchase Request</div>
        <div class="form-row">
          <input type="number" [(ngModel)]="pr.shipmentId" placeholder="Shipment ID (optional)" />
          <input [(ngModel)]="pr.description" placeholder="Carrier / Service Needed" />
          <input type="number" [(ngModel)]="pr.estimatedCost" placeholder="Est. Cost ($)" />
          <button class="btn" (click)="createPr()">Create PR</button>
        </div>
      </div>

      <div class="card">
        <div class="card-title">Create Purchase Order</div>
        <div class="form-row">
          <select [(ngModel)]="po.vendorId"><option *ngFor="let v of vendors" [value]="v.id">{{ v.name }}</option></select>
          <input [(ngModel)]="po.description" placeholder="Description" />
          <input type="number" [(ngModel)]="po.totalAmount" placeholder="Total Amount ($)" />
          <input type="number" [(ngModel)]="po.shipmentId" placeholder="Shipment ID (optional)" />
          <button class="btn" (click)="createPo()">Create PO</button>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-title">Purchase Requests</div>
      <table>
        <thead><tr><th>PR #</th><th>Shipment</th><th>Description</th><th>Est. Cost</th><th>Status</th></tr></thead>
        <tbody>
          <tr *ngFor="let r of prs">
            <td>{{ r.requestNumber }}</td><td>{{ r.trackingNumber || '-' }}</td>
            <td>{{ r.description }}</td><td>\${{ r.estimatedCost | number:'1.2-2' }}</td>
            <td><span class="badge badge-info">{{ r.status }}</span></td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Purchase Orders</div>
      <table>
        <thead><tr><th>PO #</th><th>Vendor</th><th>Shipment</th><th>Description</th><th>Amount</th><th>Status</th><th>Action</th></tr></thead>
        <tbody>
          <tr *ngFor="let p of pos">
            <td>{{ p.poNumber }}</td><td>{{ p.vendorName }}</td><td>{{ p.trackingNumber || '-' }}</td>
            <td>{{ p.description }}</td><td>\${{ p.totalAmount | number:'1.2-2' }}</td>
            <td><span class="badge badge-info">{{ p.status }}</span></td>
            <td style="display:flex;gap:4px;">
              <button *ngIf="p.status === 'Draft'" class="btn btn-sm btn-warning" (click)="submitPo(p.id)">Submit for Approval</button>
              <button *ngIf="p.status === 'Approved'" class="btn btn-sm btn-outline" (click)="recordVendorInvoice(p)">Record Vendor Invoice</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Vendor Invoices</div>
      <table>
        <thead><tr><th>Invoice #</th><th>Vendor</th><th>PO #</th><th>Amount</th><th>Paid</th><th>Status</th></tr></thead>
        <tbody>
          <tr *ngFor="let vi of vendorInvoices">
            <td>{{ vi.invoiceNumber }}</td><td>{{ vi.vendorName }}</td><td>{{ vi.poNumber }}</td>
            <td>\${{ vi.amount | number:'1.2-2' }}</td><td>\${{ vi.paidAmount | number:'1.2-2' }}</td>
            <td><span class="badge badge-warning">{{ vi.status }}</span></td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class ProcurementComponent implements OnInit {
  vendors: any[] = [];
  prs: any[] = [];
  pos: any[] = [];
  vendorInvoices: any[] = [];
  msg = '';
  err = '';
  pr: any = { shipmentId: null, description: 'External carrier freight quote', estimatedCost: 950, requiredByDate: new Date(Date.now() + 3 * 86400000).toISOString() };
  po: any = { vendorId: 1, description: 'External carrier freight', totalAmount: 950, shipmentId: null };

  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }

  load() {
    this.api.getVendors().subscribe(d => this.vendors = d);
    this.api.getPurchaseRequests().subscribe(d => this.prs = d);
    this.api.getPurchaseOrders().subscribe(d => this.pos = d);
    this.api.getVendorInvoices().subscribe(d => this.vendorInvoices = d);
  }

  createPr() {
    this.api.createPurchaseRequest(this.pr).subscribe({
      next: () => { this.msg = 'Purchase request created.'; this.load(); },
      error: e => this.err = e.error?.error || 'Error creating PR'
    });
  }

  createPo() {
    this.api.createPurchaseOrder({ ...this.po, vendorId: +this.po.vendorId }).subscribe({
      next: () => { this.msg = 'Purchase order created.'; this.load(); },
      error: e => this.err = e.error?.error || 'Error creating PO'
    });
  }

  submitPo(id: number) {
    this.api.submitPurchaseOrder(id).subscribe(() => {
      this.msg = 'PO submitted for Management approval.'; this.load();
    });
  }

  recordVendorInvoice(po: any) {
    const due = new Date(Date.now() + 30 * 86400000).toISOString();
    this.api.createVendorInvoice({ vendorId: po.vendorId, purchaseOrderId: po.id, amount: po.totalAmount, dueDate: due }).subscribe(() => {
      this.msg = `Vendor invoice recorded for ${po.poNumber}.`; this.load();
    });
  }
}
