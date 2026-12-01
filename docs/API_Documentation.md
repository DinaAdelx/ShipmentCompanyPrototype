# API Documentation (`ShipmentERP.API`)

Base URL: `http://localhost:5000/api`  
Swagger UI: `http://localhost:5000/swagger`  
SignalR Hub: `http://localhost:5000/hubs/notifications`

All endpoints except `/api/auth/login` require `Authorization: Bearer <JWT_TOKEN>`.

## Authentication & Administration
| Method | Endpoint | Policy | Description |
| :--- | :--- | :--- | :--- |
| `POST` | `/api/auth/login` | Anonymous | Authenticate user & receive JWT + permissions |
| `GET` | `/api/auth/me` | Authenticated | Current user profile & department |
| `GET/POST` | `/api/admin/users` | `AdminAccess` | List or create users |
| `GET/POST` | `/api/admin/departments` | Auth / `AdminAccess` | List or create departments |
| `GET` | `/api/admin/roles` | `AdminAccess` | List roles & permissions |
| `GET/POST` | `/api/admin/approval-policies` | `ApprovalAccess` / `Admin` | Manage configurable approval thresholds |
| `GET` | `/api/admin/audit-logs` | `ApprovalAccess` | Query system audit trail |
| `GET` | `/api/admin/notifications` | Authenticated | Department-scoped notifications |

## Sales & CRM (`SalesAccess`)
| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET/POST` | `/api/sales/customers` | List or register customers & primary contacts |
| `GET/POST` | `/api/sales/quotations` | List or create shipment quotations |
| `POST` | `/api/sales/quotations/{id}/submit` | Submit quotation for approval |
| `POST` | `/api/sales/quotations/{id}/convert` | Convert approved quotation to Sales Order |
| `GET` | `/api/sales/orders` | List sales orders |

## Approvals (`ApprovalAccess` for Decide)
| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET` | `/api/approvals` | List approval requests & history |
| `POST` | `/api/approvals/{id}/decide` | Approve or reject (`{ approved, comments }`) |

## Operations & Shipments (`OperationsAccess`)
| Method | Endpoint | Description |
| :--- | :--- | :--- |
| `GET` | `/api/shipments?status=` | List shipments with tracking & assignments |
| `POST` | `/api/shipments/from-order` | Create shipment from Sales Order |
| `POST` | `/api/shipments/{id}/warehouse-check` | Verify warehouse capacity |
| `POST` | `/api/shipments/{id}/assign` | Assign driver, vendor, or external carrier adapter (`FEDEX`/`DHL`) |
| `POST` | `/api/shipments/{id}/dispatch` | Dispatch shipment & log Outbound inventory movement |
| `POST` | `/api/shipments/{id}/status` | Advance status (`InTransit`, `Delivered`, `Delayed`, `Exception`) |

## Warehouse (`WarehouseAccess`), Procurement (`ProcurementAccess`), Finance (`FinanceAccess`), HR (`HrAccess`), BI (`Authenticated`)
- **Warehouse:** `GET /api/warehouse/warehouses`, `GET/POST /api/warehouse/inventory`, `GET/POST /api/warehouse/movements`
- **Procurement:** `GET/POST /api/procurement/vendors`, `GET/POST /api/procurement/purchase-requests`, `GET/POST /api/procurement/purchase-orders`, `POST /api/procurement/purchase-orders/{id}/submit`
- **Finance:** `GET /api/finance/invoices`, `POST /api/finance/invoices/generate`, `POST /api/finance/payments`, `GET/POST /api/finance/expenses`, `GET /api/finance/profitability/{shipmentId}`
- **HR:** `GET/POST /api/hr/employees`, `GET /api/hr/drivers`
- **BI Reports:** `GET /api/reports/executive`, `GET /api/reports/operations`, `GET /api/reports/finance`, `GET /api/reports/vendors`, `GET /api/reports/export/shipments.csv`
