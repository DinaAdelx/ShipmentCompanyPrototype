import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Administration, Approvals & Audit Logs</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>

    <div class="card">
      <div class="card-title">Approval Queue</div>
      <table>
        <thead><tr><th>Type</th><th>Reference</th><th>Summary</th><th>Amount</th><th>Status</th><th>Decision</th></tr></thead>
        <tbody>
          <tr *ngFor="let a of approvals">
            <td>{{ a.entityType }}</td><td>{{ a.entityReference }}</td><td>{{ a.summary }}</td>
            <td>\${{ a.amount | number:'1.2-2' }}</td>
            <td><span class="badge" [class.badge-warning]="a.status==='Pending'" [class.badge-success]="a.status==='Approved'" [class.badge-danger]="a.status==='Rejected'">{{ a.status }}</span></td>
            <td *ngIf="a.status==='Pending'" style="display:flex;gap:6px;">
              <button class="btn btn-sm btn-success" (click)="decide(a.id, true)">Approve</button>
              <button class="btn btn-sm btn-danger" (click)="decide(a.id, false)">Reject</button>
            </td>
            <td *ngIf="a.status!=='Pending'">Decided</td>
          </tr>
        </tbody>
      </table>
    </div>

    <div class="grid-2">
      <div class="card">
        <div class="card-title">Departments</div>
        <table>
          <thead><tr><th>Code</th><th>Name</th><th>Description</th></tr></thead>
          <tbody>
            <tr *ngFor="let d of departments"><td>{{ d.code }}</td><td>{{ d.name }}</td><td>{{ d.description }}</td></tr>
          </tbody>
        </table>
      </div>
      <div class="card">
        <div class="card-title">Approval Policies</div>
        <div class="form-row">
          <select [(ngModel)]="newPolicy.entityType"><option [value]="0">Quotation</option><option [value]="2">PurchaseOrder</option></select>
          <select [(ngModel)]="newPolicy.departmentId"><option *ngFor="let d of departments" [value]="d.id">{{ d.name }}</option></select>
          <input type="number" [(ngModel)]="newPolicy.minAmountThreshold" placeholder="Min Threshold ($)" />
          <button class="btn btn-sm" (click)="createPolicy()">Add Policy</button>
        </div>
        <table>
          <thead><tr><th>Entity</th><th>Department</th><th>Required Role</th><th>Min Amount</th></tr></thead>
          <tbody>
            <tr *ngFor="let p of policies"><td>{{ p.entityType }}</td><td>{{ p.department }}</td><td>{{ p.requiredRole }}</td><td>\${{ p.minAmountThreshold }}</td></tr>
          </tbody>
        </table>
      </div>
    </div>

    <div class="card">
      <div class="card-title">System Audit Log</div>
      <table>
        <thead><tr><th>Timestamp</th><th>User</th><th>Department</th><th>Action</th><th>Entity</th><th>Details</th></tr></thead>
        <tbody>
          <tr *ngFor="let l of logs">
            <td>{{ l.timestamp | date:'short' }}</td><td>{{ l.username }}</td><td>{{ l.department }}</td>
            <td><strong>{{ l.action }}</strong></td><td>{{ l.entityName }} ({{ l.entityId }})</td><td>{{ l.details }}</td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class AdminComponent implements OnInit {
  approvals: any[] = [];
  departments: any[] = [];
  policies: any[] = [];
  logs: any[] = [];
  msg = '';
  newPolicy: any = { entityType: 0, departmentId: 2, requiredRoleId: 2, minAmountThreshold: 5000 };

  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }

  load() {
    this.api.getApprovals().subscribe(d => this.approvals = d);
    this.api.getDepartments().subscribe(d => this.departments = d);
    this.api.getApprovalPolicies().subscribe({ next: d => this.policies = d, error: () => {} });
    this.api.getAuditLogs().subscribe({ next: d => this.logs = d, error: () => {} });
  }

  createPolicy() {
    this.api.createApprovalPolicy({
      entityType: +this.newPolicy.entityType,
      departmentId: +this.newPolicy.departmentId,
      requiredRoleId: +this.newPolicy.requiredRoleId,
      minAmountThreshold: +this.newPolicy.minAmountThreshold
    }).subscribe(() => { this.msg = 'Approval policy added.'; this.load(); });
  }

  decide(id: number, approved: boolean) {
    this.api.decideApproval(id, approved, approved ? 'Approved by management' : 'Rejected by management').subscribe(() => {
      this.msg = `Request ${approved ? 'Approved' : 'Rejected'}.`;
      this.load();
    });
  }
}
