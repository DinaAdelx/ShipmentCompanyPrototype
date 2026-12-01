import { Component, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ErpApiService } from '../core/erp-api.service';

@Component({
  selector: 'app-hr',
  standalone: true,
  imports: [CommonModule],
  template: `
    <h2>Human Resources & Fleet Drivers</h2>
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
  constructor(private api: ErpApiService) {}
  ngOnInit() {
    this.api.getEmployees().subscribe(d => this.employees = d);
    this.api.getDrivers().subscribe(d => this.drivers = d);
  }
}
