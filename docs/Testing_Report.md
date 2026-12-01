# Testing & Acceptance Report

## Test Strategy
1. **Domain Unit Tests (`DomainRulesTests.cs`):** Validate `ShipmentLifecycleRules` state transitions, invalid transition rejection, and `Money` value object currency safety.
2. **End-to-End Integration & Workflow Tests (`ErpAcceptanceTests.cs`):** Executed against the full ASP.NET Core `Program` pipeline using `WebApplicationFactory<Program>` and an isolated SQLite in-memory database with full seeded data, JWT authentication, and department authorization policies.

## Acceptance Criteria Coverage (`ERP-01` – `ERP-15`)

| ID | Scenario | Automated Test Method | Status |
| :--- | :--- | :--- | :--- |
| **ERP-01** | Create customer & shipment request | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-02** | Convert approved quotation to sales order | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-03** | Create shipment from sales order | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-04** | Assign carrier and driver | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-05** | Dispatch shipment from warehouse | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-06** | Update shipment status | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-07** | Complete delivery | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-08** | Generate customer invoice | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-09** | Record vendor expense | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-10** | Calculate shipment profitability | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-11** | Unauthorized department accesses restricted data | `ERP11_UnauthorizedDepartment_AccessesRestrictedData_IsDenied` | **Passed** |
| **ERP-12** | Approval is rejected | `ERP12_ApprovalRejected_BlocksOrderConversion` | **Passed** |
| **ERP-13** | Vendor delivery is delayed | `ERP13_VendorDeliveryDelayed_VisibleInOperationsAndManagement` | **Passed** |
| **ERP-14** | Generate management dashboard | `EndToEnd_Workflow_ERP01_To_ERP10_And_ERP14` | **Passed** |
| **ERP-15** | Add a new shipment provider adapter | `ERP15_AddNewShipmentProviderAdapter_WorksWithoutChangingWorkflow` | **Passed** |

## Latest Automated Test Execution Results
- **Backend (`dotnet test`):** `Passed! - Failed: 0, Passed: 10, Skipped: 0, Total: 10` (Duration: 16s).
- **Frontend (`npm run build` / `ng build`):** `Application bundle generation complete` with 0 errors.
