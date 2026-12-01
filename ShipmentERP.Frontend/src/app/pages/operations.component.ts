import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-operations',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Operations & Shipment Management</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div *ngIf="err" class="alert-error">{{ err }}</div>

    <div class="card">
      <div class="card-title">Create Shipment from Sales Order</div>
      <div class="form-row">
        <input type="number" [(ngModel)]="newShip.salesOrderId" placeholder="Sales Order ID" />
        <input type="number" [(ngModel)]="newShip.warehouseId" placeholder="Warehouse ID (1)" />
        <label style="display:flex;align-items:center;gap:6px;">
          <input type="checkbox" [(ngModel)]="newShip.requiresExternalCarrier" style="min-width:auto;" /> External Carrier
        </label>
        <button class="btn" (click)="createFromOrder()">Create Shipment</button>
      </div>
    </div>

    <div class="card">
      <div class="card-title">Active Shipments</div>
      <table>
        <thead><tr><th>Tracking #</th><th>Customer</th><th>Route</th><th>Status</th><th>Carrier / Driver</th><th>Workflow Actions</th></tr></thead>
        <tbody>
          <tr *ngFor="let s of shipments">
            <td><strong>{{ s.trackingNumber }}</strong></td>
            <td>{{ s.customerName }}</td>
            <td>{{ s.originCity }} &rarr; {{ s.destinationCity }}</td>
            <td>
              <span class="badge" [class.badge-success]="s.status==='Delivered'" [class.badge-danger]="s.status==='Delayed'||s.status==='Exception'" [class.badge-info]="s.status!=='Delivered'&&s.status!=='Delayed'">
                {{ s.status }}
              </span>
            </td>
            <td>{{ s.externalCarrierName || s.assignments?.[0]?.driverName || 'Unassigned' }}</td>
            <td style="display:flex;gap:4px;flex-wrap:wrap;">
              <button *ngIf="s.status==='Created'" class="btn btn-sm btn-outline" (click)="whCheck(s.id)">WH Check</button>
              <button *ngIf="s.status==='WarehouseChecked'||s.status==='Created'" class="btn btn-sm" (click)="assign(s.id)">Assign FedEx+Driver</button>
              <button *ngIf="s.status==='CarrierAssigned'" class="btn btn-sm btn-warning" (click)="dispatch(s.id)">Dispatch</button>
              <button *ngIf="s.status==='Dispatched'" class="btn btn-sm" (click)="updateStatus(s.id, 4, 'Highway Hub', 'In transit')">In Transit</button>
              <button *ngIf="s.status==='InTransit'||s.status==='Delayed'" class="btn btn-sm btn-success" (click)="updateStatus(s.id, 6, s.destinationCity, 'Delivered & signed')">Deliver</button>
              <button *ngIf="s.status==='InTransit'" class="btn btn-sm btn-danger" (click)="updateStatus(s.id, 7, 'Regional Hub', 'Weather delay')">Flag Delay</button>
              <button class="btn btn-sm btn-outline" (click)="selected = s">Timeline</button>
            </td>
          </tr>
        </tbody>
      </table>
    </div>

    <div *ngIf="selected" class="card">
      <div class="card-title">Tracking History: {{ selected.trackingNumber }} <button class="btn btn-sm btn-outline" (click)="selected=null">Close</button></div>
      <table>
        <thead><tr><th>Timestamp</th><th>Status</th><th>Location</th><th>Notes</th></tr></thead>
        <tbody>
          <tr *ngFor="let t of selected.trackingHistory">
            <td>{{ t.recordedAt | date:'short' }}</td><td>{{ t.status }}</td><td>{{ t.location }}</td><td>{{ t.notes }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class OperationsComponent implements OnInit {
  shipments: any[] = [];
  selected: any = null;
  msg = '';
  err = '';
  newShip = { salesOrderId: 1, warehouseId: 1, requiresExternalCarrier: true };

  constructor(private api: ErpApiService, private route: ActivatedRoute) {}

  ngOnInit() {
    this.route.queryParams.subscribe(p => this.load(p['status']));
  }

  load(status?: string) {
    this.api.getShipments(status).subscribe(d => this.shipments = d);
  }

  createFromOrder() {
    this.err = ''; this.msg = '';
    this.api.createShipmentFromOrder(this.newShip).subscribe({
      next: () => { this.msg = 'Shipment created.'; this.load(); },
      error: e => this.err = e.error?.error || 'Failed to create shipment'
    });
  }

  whCheck(id: number) {
    this.api.warehouseCheck(id).subscribe({ next: () => { this.msg = 'Warehouse checked.'; this.load(); }, error: e => this.err = e.error?.error });
  }

  assign(id: number) {
    this.api.assignShipment(id, { driverId: 2, vendorId: 1, externalCarrierCode: 'FEDEX', assignmentNotes: 'Assigned via Ops UI' }).subscribe({
      next: () => { this.msg = 'Carrier & driver assigned.'; this.load(); }, error: e => this.err = e.error?.error
    });
  }

  dispatch(id: number) {
    this.api.dispatchShipment(id, { inventoryItemId: 1, quantityUsed: 2, location: 'Newark Hub', notes: 'Dispatched with 2 pallets' }).subscribe({
      next: () => { this.msg = 'Shipment dispatched & inventory updated.'; this.load(); }, error: e => this.err = e.error?.error
    });
  }

  updateStatus(id: number, nextStatus: number, location: string, notes: string) {
    this.api.updateShipmentStatus(id, { nextStatus, location, notes }).subscribe({
      next: () => { this.msg = 'Status updated.'; this.load(); }, error: e => this.err = e.error?.error
    });
  }
}
