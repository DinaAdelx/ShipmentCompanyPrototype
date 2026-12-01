import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-warehouse',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Warehouse & Inventory</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div class="grid-2">
      <div class="card">
        <div class="card-title">Warehouses</div>
        <table>
          <thead><tr><th>Code</th><th>Name</th><th>City</th><th>Utilization</th></tr></thead>
          <tbody>
            <tr *ngFor="let w of warehouses">
              <td>{{ w.code }}</td><td>{{ w.name }}</td><td>{{ w.city }}</td><td>{{ w.usedUnits }} / {{ w.capacityUnits }} ({{ w.utilizationPercent }}%)</td>
            </tr>
          </tbody>
        </table>
      </div>
      <div class="card">
        <div class="card-title">Record Inventory Movement</div>
        <div class="form-row">
          <select [(ngModel)]="move.inventoryItemId"><option *ngFor="let i of inventory" [value]="i.id">{{ i.sku }} - {{ i.name }}</option></select>
          <select [(ngModel)]="move.movementType"><option [value]="0">Inbound</option><option [value]="1">Outbound</option><option [value]="3">Damaged</option></select>
          <input type="number" [(ngModel)]="move.quantity" placeholder="Qty" />
          <input [(ngModel)]="move.referenceNumber" placeholder="Ref #" />
          <button class="btn" (click)="recordMove()">Record</button>
        </div>
      </div>
    </div>

    <div class="card">
      <div class="card-title">Inventory Stock Levels</div>
      <table>
        <thead><tr><th>SKU</th><th>Name</th><th>Warehouse</th><th>On Hand</th><th>Reserved</th><th>Available</th><th>Unit Value</th></tr></thead>
        <tbody>
          <tr *ngFor="let i of inventory">
            <td>{{ i.sku }}</td><td>{{ i.name }}</td><td>{{ i.warehouseCode }}</td>
            <td>{{ i.quantityOnHand }}</td><td>{{ i.reservedQuantity }}</td>
            <td><strong>{{ i.availableQuantity }}</strong></td><td>\${{ i.unitValue }}</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="card">
      <div class="card-title">Recent Inventory Movements</div>
      <table>
        <thead><tr><th>Date</th><th>SKU</th><th>Type</th><th>Qty</th><th>Ref #</th><th>Notes</th></tr></thead>
        <tbody>
          <tr *ngFor="let m of movements">
            <td>{{ m.movementDate | date:'short' }}</td><td>{{ m.sku }}</td><td>{{ m.movementType }}</td>
            <td>{{ m.quantity }}</td><td>{{ m.referenceNumber }}</td><td>{{ m.notes }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class WarehouseComponent implements OnInit {
  warehouses: any[] = [];
  inventory: any[] = [];
  movements: any[] = [];
  msg = '';
  move: any = { inventoryItemId: 1, movementType: 0, quantity: 10, referenceNumber: 'ADJ-001', notes: 'Stock replenishment' };

  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }

  load() {
    this.api.getWarehouses().subscribe(d => this.warehouses = d);
    this.api.getInventory().subscribe(d => this.inventory = d);
    this.api.getInventoryMovements().subscribe(d => this.movements = d);
  }

  recordMove() {
    this.api.recordInventoryMovement({ ...this.move, inventoryItemId: +this.move.inventoryItemId, movementType: +this.move.movementType }).subscribe(() => {
      this.msg = 'Inventory movement recorded.';
      this.load();
    });
  }
}
