import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';

@Injectable({ providedIn: 'root' })
export class ErpApiService {
  readonly baseUrl = 'http://localhost:5130/api';

  constructor(private http: HttpClient) {}

  // BI & Reports
  getExecutiveReport(filters: Record<string, any> = {}) {
    let params = new HttpParams();
    Object.entries(filters).forEach(([k, v]) => { if (v !== null && v !== undefined && v !== '') params = params.set(k, v); });
    return this.http.get<any>(`${this.baseUrl}/reports/executive`, { params });
  }
  getOperationsReport(filters: Record<string, any> = {}) {
    let params = new HttpParams();
    Object.entries(filters).forEach(([k, v]) => { if (v !== null && v !== undefined && v !== '') params = params.set(k, v); });
    return this.http.get<any>(`${this.baseUrl}/reports/operations`, { params });
  }
  getFinanceReport() { return this.http.get<any>(`${this.baseUrl}/reports/finance`); }
  getVendorReport() { return this.http.get<any[]>(`${this.baseUrl}/reports/vendors`); }
  exportShipmentsCsv() { return this.http.get(`${this.baseUrl}/reports/export/shipments.csv`, { responseType: 'blob' }); }

  // Sales & CRM
  getCustomers() { return this.http.get<any[]>(`${this.baseUrl}/sales/customers`); }
  createCustomer(body: any) { return this.http.post<any>(`${this.baseUrl}/sales/customers`, body); }
  getQuotations() { return this.http.get<any[]>(`${this.baseUrl}/sales/quotations`); }
  createQuotation(body: any) { return this.http.post<any>(`${this.baseUrl}/sales/quotations`, body); }
  submitQuotation(id: number) { return this.http.post<any>(`${this.baseUrl}/sales/quotations/${id}/submit`, {}); }
  convertQuotation(id: number, requestedDeliveryDate: string) {
    return this.http.post<any>(`${this.baseUrl}/sales/quotations/${id}/convert`, { requestedDeliveryDate });
  }
  getSalesOrders() { return this.http.get<any[]>(`${this.baseUrl}/sales/orders`); }

  // Operations & Shipments
  getShipments(status?: string) {
    const params = status ? new HttpParams().set('status', status) : undefined;
    return this.http.get<any[]>(`${this.baseUrl}/shipments`, { params });
  }
  createShipmentFromOrder(body: any) { return this.http.post<any>(`${this.baseUrl}/shipments/from-order`, body); }
  warehouseCheck(id: number) { return this.http.post<any>(`${this.baseUrl}/shipments/${id}/warehouse-check`, {}); }
  assignShipment(id: number, body: any) { return this.http.post<any>(`${this.baseUrl}/shipments/${id}/assign`, body); }
  dispatchShipment(id: number, body: any) { return this.http.post<any>(`${this.baseUrl}/shipments/${id}/dispatch`, body); }
  updateShipmentStatus(id: number, body: any) { return this.http.post<any>(`${this.baseUrl}/shipments/${id}/status`, body); }

  // Warehouse & Inventory
  getWarehouses() { return this.http.get<any[]>(`${this.baseUrl}/warehouse/warehouses`); }
  getInventory() { return this.http.get<any[]>(`${this.baseUrl}/warehouse/inventory`); }
  getInventoryMovements() { return this.http.get<any[]>(`${this.baseUrl}/warehouse/movements`); }
  recordInventoryMovement(body: any) { return this.http.post<any>(`${this.baseUrl}/warehouse/movements`, body); }

  // Procurement & Vendors
  getVendors() { return this.http.get<any[]>(`${this.baseUrl}/procurement/vendors`); }
  createVendor(body: any) { return this.http.post<any>(`${this.baseUrl}/procurement/vendors`, body); }
  getPurchaseRequests() { return this.http.get<any[]>(`${this.baseUrl}/procurement/purchase-requests`); }
  createPurchaseRequest(body: any) { return this.http.post<any>(`${this.baseUrl}/procurement/purchase-requests`, body); }
  getPurchaseOrders() { return this.http.get<any[]>(`${this.baseUrl}/procurement/purchase-orders`); }
  createPurchaseOrder(body: any) { return this.http.post<any>(`${this.baseUrl}/procurement/purchase-orders`, body); }
  submitPurchaseOrder(id: number) { return this.http.post<any>(`${this.baseUrl}/procurement/purchase-orders/${id}/submit`, {}); }

  // Finance
  getInvoices() { return this.http.get<any[]>(`${this.baseUrl}/finance/invoices`); }
  generateInvoice(shipmentId: number, taxRatePercent = 8) {
    return this.http.post<any>(`${this.baseUrl}/finance/invoices/generate`, { shipmentId, taxRatePercent });
  }
  recordPayment(body: any) { return this.http.post<any>(`${this.baseUrl}/finance/payments`, body); }
  getExpenses() { return this.http.get<any[]>(`${this.baseUrl}/finance/expenses`); }
  recordExpense(body: any) { return this.http.post<any>(`${this.baseUrl}/finance/expenses`, body); }
  getProfitability(shipmentId: number) { return this.http.get<any>(`${this.baseUrl}/finance/profitability/${shipmentId}`); }

  // HR & Drivers
  getEmployees() { return this.http.get<any[]>(`${this.baseUrl}/hr/employees`); }
  createEmployee(body: any) { return this.http.post<any>(`${this.baseUrl}/hr/employees`, body); }
  getDrivers() { return this.http.get<any[]>(`${this.baseUrl}/hr/drivers`); }

  // Approvals & Admin
  getApprovals() { return this.http.get<any[]>(`${this.baseUrl}/approvals`); }
  decideApproval(id: number, approved: boolean, comments: string) {
    return this.http.post<any>(`${this.baseUrl}/approvals/${id}/decide`, { approved, comments });
  }
  getUsers() { return this.http.get<any[]>(`${this.baseUrl}/admin/users`); }
  createUser(body: any) { return this.http.post<any>(`${this.baseUrl}/admin/users`, body); }
  getDepartments() { return this.http.get<any[]>(`${this.baseUrl}/admin/departments`); }
  getRoles() { return this.http.get<any[]>(`${this.baseUrl}/admin/roles`); }
  getApprovalPolicies() { return this.http.get<any[]>(`${this.baseUrl}/admin/approval-policies`); }
  getAuditLogs() { return this.http.get<any[]>(`${this.baseUrl}/admin/audit-logs`); }
  getNotifications() { return this.http.get<any[]>(`${this.baseUrl}/admin/notifications`); }
  markNotificationRead(id: number) { return this.http.post<any>(`${this.baseUrl}/admin/notifications/${id}/read`, {}); }
}
