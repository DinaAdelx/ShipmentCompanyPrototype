import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-vendors',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Vendor & Partner Management</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div class="grid-2">
      <div class="card">
        <div class="card-title">Register New Vendor / Carrier</div>
        <div class="form-row">
          <input [(ngModel)]="v.name" placeholder="Vendor Name" />
          <input [(ngModel)]="v.contactEmail" placeholder="Email" />
          <input [(ngModel)]="v.contactPhone" placeholder="Phone" />
          <input [(ngModel)]="v.serviceRegions" placeholder="Service Regions" />
          <input type="number" [(ngModel)]="v.baseRatePerKg" placeholder="Rate/kg ($)" />
          <button class="btn" (click)="create()">Register Vendor</button>
        </div>
      </div>

      <div class="card">
        <div class="card-title">Add Vendor Contract</div>
        <div class="form-row">
          <select [(ngModel)]="c.vendorId"><option *ngFor="let item of vendors" [value]="item.id">{{ item.name }}</option></select>
          <input [(ngModel)]="c.contractNumber" placeholder="Contract #" />
          <input type="number" [(ngModel)]="c.agreedRatePerShipment" placeholder="Agreed Rate ($)" />
          <input [(ngModel)]="c.slaTerms" placeholder="SLA Terms" />
          <button class="btn" (click)="createContract()">Add Contract</button>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-title">Registered Vendors & Carriers</div>
      <table>
        <thead><tr><th>Code</th><th>Name</th><th>Type</th><th>Regions</th><th>Rate/kg</th><th>Contracts</th><th>Score</th></tr></thead>
        <tbody>
          <tr *ngFor="let item of vendors">
            <td>{{ item.vendorCode }}</td><td>{{ item.name }}</td><td>{{ item.vendorType }}</td>
            <td>{{ item.serviceRegions }}</td><td>\${{ item.baseRatePerKg }}</td>
            <td>{{ item.contractsCount }}</td>
            <td><span class="badge badge-success">{{ item.performanceScore }}%</span></td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Vendor Contracts &amp; SLAs</div>
      <table>
        <thead><tr><th>Contract #</th><th>Vendor</th><th>Agreed Rate</th><th>SLA Terms</th><th>Valid Until</th></tr></thead>
        <tbody>
          <tr *ngFor="let ct of contracts">
            <td>{{ ct.contractNumber }}</td><td>{{ ct.vendorName }}</td>
            <td>\${{ ct.agreedRatePerShipment | number:'1.2-2' }}</td>
            <td>{{ ct.slaTerms }}</td><td>{{ ct.endDate | date:'mediumDate' }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class VendorsComponent implements OnInit {
  vendors: any[] = [];
  contracts: any[] = [];
  msg = '';
  v: any = { name: '', vendorType: 0, contactEmail: '', contactPhone: '', serviceRegions: 'US Nationwide', baseRatePerKg: 1.75 };
  c: any = { vendorId: 1, contractNumber: 'VC-2026-02', startDate: new Date().toISOString(), endDate: new Date(Date.now() + 365 * 86400000).toISOString(), agreedRatePerShipment: 900, slaTerms: '97% On-Time SLA' };
  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }
  load() {
    this.api.getVendors().subscribe(d => this.vendors = d);
    this.api.getVendorContracts().subscribe(d => this.contracts = d);
  }
  create() {
    this.api.createVendor(this.v).subscribe(() => { this.msg = 'Vendor registered.'; this.v.name = ''; this.load(); });
  }
  createContract() {
    this.api.createVendorContract({ ...this.c, vendorId: +this.c.vendorId }).subscribe(() => { this.msg = 'Vendor contract added.'; this.load(); });
  }
}
