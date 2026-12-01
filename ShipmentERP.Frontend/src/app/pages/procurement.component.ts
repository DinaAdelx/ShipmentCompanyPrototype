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

    <div class="card">
      <div class="card-title">Purchase Orders</div>
      <table>
        <thead><tr><th>PO #</th><th>Vendor</th><th>Shipment</th><th>Description</th><th>Amount</th><th>Status</th><th>Action</th></tr></thead>
        <tbody>
          <tr *ngFor="let p of pos">
            <td>{{ p.poNumber }}</td><td>{{ p.vendorName }}</td><td>{{ p.trackingNumber || '-' }}</td>
            <td>{{ p.description }}</td><td>\${{ p.totalAmount | number:'1.2-2' }}</td>
            <td><span class="badge badge-info">{{ p.status }}</span></td>
            <td><button *ngIf="p.status === 'Draft'" class="btn btn-sm btn-warning" (click)="submitPo(p.id)">Submit for Approval</button></td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class ProcurementComponent implements OnInit {
  vendors: any[] = [];
  pos: any[] = [];
  msg = '';
  po: any = { vendorId: 1, description: 'External carrier freight', totalAmount: 950, shipmentId: null };

  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }

  load() {
    this.api.getVendors().subscribe(d => this.vendors = d);
    this.api.getPurchaseOrders().subscribe(d => this.pos = d);
  }

  createPo() {
    this.api.createPurchaseOrder({ ...this.po, vendorId: +this.po.vendorId }).subscribe(() => {
      this.msg = 'Purchase order created.'; this.load();
    });
  }

  submitPo(id: number) {
    this.api.submitPurchaseOrder(id).subscribe(() => {
      this.msg = 'PO submitted for Management approval.'; this.load();
    });
  }
}
