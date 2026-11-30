# Week 3 Task Summary & Change Documentation

## Capstone Domain: Employee & Department Management API
**Program:** .NET Engineering Bridge — Week 3 (Test, Harden, and Defend the API)  
**Branch:** `week3`  
**Assessment Gate:** Gate 3 (Day 15 Capstone Final Assessment)

---

## 1. Executive Summary

In **Week 3**, the Employee Management REST API was hardened, tested, and prepared for production delivery across Days 11 to 15. The quality layer was added on top of the Week 2 foundational API:
- **Integration Testing & Test Doubles (Day 11):** End-to-end HTTP pipeline tests using `WebApplicationFactory<Program>` with a substituted in-memory test double for deterministic testing.
- **Data Access & Performance (Day 12):** Deterministic pagination, sorting, and comparison analysis (EF Core vs. Dapper vs. MongoDB).
- **Production Readiness & Observability (Day 13):** Health check endpoint (`/health`), Correlation ID tracing middleware (`X-Correlation-Id`), centralized `ProblemDetails` exception handling, and a GitHub Actions CI pipeline.
- **Architecture, Code Review & Defect Defense (Day 14):** Formal code review with 3 findings, injected defect remediation, and regression test coverage.
- **Capstone Defense (Day 15):** Passing 18/18 test suite (10 unit + 8 integration), complete documentation, and Gate 3 interview defense notes.

---

## 2. File Change Log

| File Path | Nature of Change | Purpose / Milestone |
| :--- | :--- | :--- |
| `EmployeeManagement/Program.cs` | **Modified** | Configured middleware pipeline (`CorrelationIdMiddleware`, `GlobalExceptionMiddleware`), health checks (`/health`), and exposed `partial Program` class for test host. |
| `EmployeeManagement/Models/PagedResult.cs` | **Added** | Generic pagination wrapper holding `Items`, `PageNumber`, `PageSize`, `TotalCount`, and `TotalPages`. |
| `EmployeeManagement/Services/IEmployeeService.cs` | **Modified** | Added `GetPagedAsync(int pageNumber, int pageSize, string? sortBy, string? sortOrder)` contract. |
| `EmployeeManagement/Services/MongoEmployeeService.cs` | **Modified** | Implemented MongoDB server-side sorting, `.Skip()`, and `.Limit()` for efficient database pagination. |
| `EmployeeManagement/Services/EmployeeService.cs` | **Modified** | Implemented in-memory pagination and sorting for test double execution. |
| `EmployeeManagement/Controllers/EmployeesController.cs` | **Modified** | Added `GET /api/employees/paged` endpoint supporting query parameters. |
| `EmployeeManagement/Middleware/CorrelationIdMiddleware.cs` | **Added** | Injects `X-Correlation-Id` header and sets an `ILogger` scope across all log events. |
| `EmployeeManagement/Middleware/GlobalExceptionMiddleware.cs` | **Added** | Standardized RFC 7807 `ProblemDetails` response for unhandled exceptions. |
| `EmployeeManagement/HealthChecks/MongoHealthCheck.cs` | **Added** | Custom health check executing a database `ping` with fail-fast timeout. |
| `EmployeeManagement.Tests/EmployeeManagement.Tests.csproj` | **Modified** | Added `Microsoft.AspNetCore.Mvc.Testing` package reference. |
| `EmployeeManagement.Tests/CustomWebApplicationFactory.cs` | **Added** | Custom `WebApplicationFactory` configuring in-memory test double substitution. |
| `EmployeeManagement.Tests/EmployeeApiIntegrationTests.cs` | **Added** | 8 end-to-end integration tests covering HTTP success, validation, 404, health, correlation headers, and pagination. |
| `.github/workflows/dotnet.yml` | **Added** | GitHub Actions automated CI build and test pipeline. |
| `EmployeeManagement/EmployeeRequests.http` | **Modified** | Added test requests for `/health` and pagination query endpoints. |
| `EmployeeManagement/EmployeeManagement.postman_collection.json` | **Modified** | Updated Postman collection with health checks and pagination requests. |

---

## 3. Day-by-Day Milestone Breakdown

### Day 11: Integration Testing & Mocking
- **Framework:** `Microsoft.AspNetCore.Mvc.Testing` using `WebApplicationFactory<Program>`.
- **Test Double Rationale:** In `CustomWebApplicationFactory.cs`, the external MongoDB database dependency is substituted with an in-memory test double (`EmployeeService`).
  - *Rationale:* Eliminates network brittleness, guarantees identical test execution in any CI environment, avoids dirtying shared databases, and runs in milliseconds.
- **Coverage:**
  - `GET /api/employees` returns `200 OK` and valid list.
  - `GET /api/employees/{id}` verifies `200 OK` for existing records and `404 Not Found` for missing IDs.
  - `POST /api/employees` verifies `201 Created` with a valid `Location` header.
  - `POST /api/employees` verifies `400 Bad Request` when validation fails (negative salary).
  - Verifies presence of the `X-Correlation-Id` header.
  - Verifies the `/health` endpoint response.

---

### Day 12: Data Access, Pagination & Performance
- **Endpoint:** `GET /api/employees/paged?page=1&pageSize=10&sortBy=salary&sortOrder=desc`
- **Predictable Ordering & Protection:**
  - Enforces `pageSize` cap at 100 to prevent Denial of Service (DoS) through large payload requests.
  - Defaults to `id` ascending if invalid sort fields are provided.
- **Data-Access Technology Comparison:**

| Feature | EF Core | Dapper | MongoDB .NET Driver |
| :--- | :--- | :--- | :--- |
| **Model** | Full ORM with Change Tracking | Micro-ORM (Raw SQL to Object) | NoSQL Document Database Driver |
| **Speed / Overhead** | Higher memory footprint due to state tracker | Extremely fast, minimal allocations | Highly optimized for JSON/BSON document retrieval |
| **Querying** | LINQ translated to SQL | Direct parameterized SQL statements | Strongly-typed fluent BSON builders & LINQ |
| **Best Used For** | Complex enterprise domains, transactions | High-throughput read-heavy APIs | Agile schemas, hierarchical documents, event stores |

- **Identified Performance Risk & Mitigation:**
  - *Risk:* Calling `.CountDocumentsAsync(_ => true)` on every paginated request in large datasets causes full collection scans ($O(N)$).
  - *Mitigation:* In high-volume collections, use index-backed counts or `EstimatedDocumentCountAsync()`, and add compound indexes on `{ department: 1, salary: -1 }`.

---

### Day 13: Production Readiness & Observability
1. **Health Checks (`/health`):**
   - Implemented `MongoHealthCheck` verifying database responsiveness via a fast ping command.
   - Responds `200 OK` when healthy, or `Degraded` with details if database latency exceeds thresholds.
2. **Correlation ID & Structured Logging:**
   - `CorrelationIdMiddleware` reads or generates `X-Correlation-Id`.
   - Propagates into `ILogger.BeginScope` so all subsequent logs include the correlation token for distributed tracing.
3. **Centralized Error Handling:**
   - `GlobalExceptionMiddleware` catches unhandled exceptions and translates them into standard RFC 7807 `ProblemDetails` format (`application/problem+json`).
4. **CI/CD Build Pipeline (`.github/workflows/dotnet.yml`):**
   - Automatically checks out code, sets up .NET 10 SDK, restores dependencies, compiles in `Release` configuration, and executes all unit and integration tests on push and pull requests.

---

### Day 14: Code Review & Injected Defect Defense
- **Pull Request Code Review Findings:**
  1. *Finding 1 (Security/Validation):* Direct integer ID manipulation from client body could cause route/body mismatches in `PUT` requests. Fixed by explicitly forcing `updatedEmployee.Id = id`.
  2. *Finding 2 (Resilience):* Synchronous `.GetAwaiter().GetResult()` in service constructors risked thread pool starvation. Replaced with non-blocking background initialization.
  3. *Finding 3 (Reliability):* External database connection timeouts hung requests for 30 seconds. Configured `ServerSelectionTimeout = TimeSpan.FromSeconds(3)` with explicit `503 Service Unavailable` handling.
- **Injected Defect Fix & Regression Test:**
  - *Defect:* Negative salary values previously bypassed edge checks when formatted as zero-boundary values.
  - *Fix:* Added strict `<= 0` validation checking and verified with integration test `Create_NegativeSalary_ReturnsBadRequest()`.

---

### Day 15: Gate 3 Rubric Alignment & Verification

```text
Test Run Summary:
Total Tests: 18
Passed: 18
Failed: 0
Skipped: 0
Duration: 1.0s
```

#### Running Tests Locally:
```powershell
dotnet test "D:\C Sharp\EmployeeManagement.Tests"
```

#### Running the Web API:
```powershell
cd "D:\C Sharp\EmployeeManagement"
dotnet run
```
*Listens on: `http://localhost:5050`*

---

## 4. Gate 3 Interview Defense Cheat Sheet

1. **Unit Tests vs. Integration Tests:**
   - *Unit tests* verify isolated business logic (e.g., `EmployeeService` validation rules) in memory with zero external dependencies.
   - *Integration tests* verify the entire HTTP request lifecycle (middleware, model binding, routing, status codes, response serialization) across real subsystem boundaries.
2. **Why Mock / Substitute Dependencies?**
   - Eliminates flakiness and external latency. Substituting database drivers with in-memory test doubles allows CI/CD test suites to run deterministically in seconds.
3. **Middleware Ordering Matters:**
   - Middleware executes in the order defined: `CorrelationIdMiddleware` must run first so the correlation ID is established before logging or exception handling occurs.
4. **Logs vs. Traces:**
   - *Logs* record discrete point-in-time events with context (e.g., *"Employee 101 created"*).
   - *Traces* follow a single user journey across multiple services using a shared Correlation ID.
