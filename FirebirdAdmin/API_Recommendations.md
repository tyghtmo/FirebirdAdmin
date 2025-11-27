# API Endpoint Recommendations

Based on the existing domain model and services in `FirebirdAdmin`, here are the recommended API endpoints to expose the functionality of the application.

## 1. Database Management
These endpoints allow managing the Firebird database connections that the application monitors.

| Method | Endpoint | Description | Request Body | Response |
|--------|----------|-------------|--------------|----------|
| `GET` | `/api/databases` | List all configured databases. | - | `IEnumerable<DatabaseSummaryDto>` |
| `GET` | `/api/databases/{id}` | Get details of a specific database configuration. | - | `DatabaseDetailDto` |
| `POST` | `/api/databases` | Register a new database to monitor. | `CreateDatabaseDto` | `DatabaseDetailDto` |
| `PUT` | `/api/databases/{id}` | Update an existing database configuration. | `UpdateDatabaseDto` | `DatabaseDetailDto` |
| `DELETE` | `/api/databases/{id}` | Remove a database configuration. | - | `204 No Content` |
| `POST` | `/api/databases/{id}/test-connection` | Test the connection to a configured database. | - | `ConnectionResultDto` |

**Notes:**
- **Security:** The `CreateDatabaseDto` and `UpdateDatabaseDto` should accept a plain text password, which the service layer should encrypt before saving (using `CredentialManager`). The `GET` endpoints should **never** return the password (even encrypted).
- **Validation:** Ensure inputs like `Port`, `PollingIntervalSeconds` are validated.

## 2. Monitoring Operations
These endpoints interact with the monitoring capabilities of the system.

| Method | Endpoint | Description | Request Body | Response |
|--------|----------|-------------|--------------|----------|
| `POST` | `/api/monitoring/collect` | Trigger an immediate monitoring collection run. | `CollectRequestDto` (optional, e.g., to filter by DB) | `202 Accepted` or `CollectionResultDto` |
| `GET` | `/api/databases/{id}/monitoring-runs` | Get a history of monitoring runs for a specific database. | - | `PagedResult<MonitoringRunDto>` |
| `GET` | `/api/monitoring-runs/{id}` | Get details of a specific monitoring run. | - | `MonitoringRunDetailDto` |
| `GET` | `/api/monitoring-runs/{id}/attachments` | Get the list of attachments (connections) captured during a specific run. | - | `IEnumerable<AttachmentDto>` |
| `GET` | `/api/monitoring-runs/{id}/transactions` | Get the list of transactions captured during a specific run. | - | `IEnumerable<TransactionDto>` |

**Notes:**
- **Pagination:** The `/monitoring-runs` endpoint should likely support pagination (`page`, `pageSize`) as this data will grow over time.
- **Filtering:** Consider adding query parameters to filter attachments/transactions (e.g., by `State`, `User`, `RemoteAddress`).

## 3. Dashboard / Statistics (Optional)
Endpoints to support a dashboard view.

| Method | Endpoint | Description | Request Body | Response |
|--------|----------|-------------|--------------|----------|
| `GET` | `/api/dashboard/summary` | Get high-level statistics (e.g., total databases, status of last run). | - | `DashboardSummaryDto` |

## Implementation 

- **DTOs:** Create a separate folder for Data Transfer Objects (DTOs) to decouple the API from the Domain entities.
- **Mapping:** Use manual mapping to convert between Domain entities and DTOs.
- **Error Handling:** Implement global exception handling to return standard error responses (e.g., `ProblemDetails`).
- **Routes:**  Use minimal API route defnitions. Routes should be grouped into static classes with related endpoints.
