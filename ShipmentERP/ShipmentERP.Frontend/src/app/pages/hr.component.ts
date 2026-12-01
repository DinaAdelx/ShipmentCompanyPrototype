import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-hr',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <h2>Human Resources & Fleet Drivers</h2>
    <div *ngIf="msg" class="alert-success">{{ msg }}</div>
    <div class="card">
      <div class="card-title">Add Employee / Fleet Driver</div>
      <div class="form-row">
        <input [(ngModel)]="emp.fullName" placeholder="Full Name" />
        <input [(ngModel)]="emp.email" placeholder="Email" />
        <input [(ngModel)]="emp.phone" placeholder="Phone" />
        <input [(ngModel)]="emp.jobTitle" placeholder="Job Title" />
        <select [(ngModel)]="emp.departmentId"><option *ngFor="let d of departments" [value]="d.id">{{ d.name }}</option></select>
        <input type="number" [(ngModel)]="emp.baseSalary" placeholder="Base Salary ($)" />
        <label style="display:flex;align-items:center;gap:6px;">
          <input type="checkbox" [(ngModel)]="emp.isDriver" style="min-width:auto;" /> Fleet Driver
        </label>
        <button class="btn" (click)="createEmployee()">Add Employee</button>
      </div>
    </div>
    <div class="card">
      <div class="card-title">Employees</div>
      <table>
        <thead><tr><th>Code</th><th>Name</th><th>Job Title</th><th>Department</th><th>Attendance (Days)</th><th>Driver</th></tr></thead>
        <tbody>
          <tr *ngFor="let e of employees">
            <td>{{ e.employeeCode }}</td><td>{{ e.fullName }}</td><td>{{ e.jobTitle }}</td>
            <td>{{ e.department }}</td><td>{{ e.attendanceDaysThisMonth }}</td>
            <td><span class="badge" [class.badge-info]="e.isDriver">{{ e.isDriver ? e.driverStatus : 'No' }}</span></td>
          </tr>
        </tbody>
      </table>
    </div>
    <div class="card">
      <div class="card-title">Fleet Drivers</div>
      <table>
        <thead><tr><th>Name</th><th>License #</th><th>Vehicle</th><th>Plate</th><th>Status</th></tr></thead>
        <tbody>
          <tr *ngFor="let d of drivers">
            <td>{{ d.fullName }}</td><td>{{ d.licenseNumber }}</td><td>{{ d.vehicleType }}</td>
            <td>{{ d.vehiclePlate }}</td><td><span class="badge badge-success">{{ d.status }}</span></td>
          </tr>
        </tbody>
      </table>
    </div>
  `
})
export class HrComponent implements OnInit {
  employees: any[] = [];
  drivers: any[] = [];
  departments: any[] = [];
  msg = '';
  emp: any = { fullName: '', email: '', phone: '+1-201-555-0150', jobTitle: 'Fleet Driver', departmentId: 3, baseSalary: 5000, isDriver: true };
  constructor(private api: ErpApiService) {}
  ngOnInit() { this.load(); }
  load() {
    this.api.getEmployees().subscribe(d => this.employees = d);
    this.api.getDrivers().subscribe(d => this.drivers = d);
    this.api.getDepartments().subscribe(d => this.departments = d);
  }
  createEmployee() {
    this.api.createEmployee({ ...this.emp, departmentId: +this.emp.departmentId }).subscribe(() => {
      this.msg = 'Employee added.'; this.emp.fullName = ''; this.load();
    });
  }
}
