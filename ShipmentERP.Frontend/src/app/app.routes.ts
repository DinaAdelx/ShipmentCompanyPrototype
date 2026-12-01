import { Routes } from '@angular/router';
import { LoginComponent } from './pages/login.component';
import { DashboardComponent } from './pages/dashboard.component';
import { SalesComponent } from './pages/sales.component';
import { OperationsComponent } from './pages/operations.component';
import { WarehouseComponent } from './pages/warehouse.component';
import { ProcurementComponent } from './pages/procurement.component';
import { FinanceComponent } from './pages/finance.component';
import { HrComponent } from './pages/hr.component';
import { VendorsComponent } from './pages/vendors.component';
import { AdminComponent } from './pages/admin.component';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'dashboard', component: DashboardComponent },
  { path: 'sales', component: SalesComponent },
  { path: 'operations', component: OperationsComponent },
  { path: 'warehouse', component: WarehouseComponent },
  { path: 'procurement', component: ProcurementComponent },
  { path: 'finance', component: FinanceComponent },
  { path: 'hr', component: HrComponent },
  { path: 'vendors', component: VendorsComponent },
  { path: 'admin', component: AdminComponent },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];
