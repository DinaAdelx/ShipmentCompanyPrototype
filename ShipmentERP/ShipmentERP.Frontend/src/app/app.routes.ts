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
import { authGuard, roleGuard } from './core/auth.guard';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'dashboard', component: DashboardComponent, canActivate: [authGuard, roleGuard(['Manager', 'OperationsCoordinator', 'FinanceAccountant', 'ProcurementOfficer'])] },
  { path: 'sales', component: SalesComponent, canActivate: [authGuard, roleGuard(['Manager', 'SalesRep'])] },
  { path: 'operations', component: OperationsComponent, canActivate: [authGuard, roleGuard(['Manager', 'OperationsCoordinator'])] },
  { path: 'warehouse', component: WarehouseComponent, canActivate: [authGuard, roleGuard(['Manager', 'OperationsCoordinator', 'WarehouseStaff'])] },
  { path: 'procurement', component: ProcurementComponent, canActivate: [authGuard, roleGuard(['Manager', 'ProcurementOfficer'])] },
  { path: 'finance', component: FinanceComponent, canActivate: [authGuard, roleGuard(['Manager', 'FinanceAccountant'])] },
  { path: 'hr', component: HrComponent, canActivate: [authGuard, roleGuard(['Manager', 'HROfficer'])] },
  { path: 'vendors', component: VendorsComponent, canActivate: [authGuard, roleGuard(['Manager', 'ProcurementOfficer'])] },
  { path: 'admin', component: AdminComponent, canActivate: [authGuard, roleGuard(['Manager', 'SalesRep', 'ProcurementOfficer'])] },
  { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
];
