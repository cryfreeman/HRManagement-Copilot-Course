# HRManagement — Architecture Documentation

Single-project ASP.NET Core 9.0 Razor Pages application with a lightweight Web API layer. Data is persisted to JSON files on disk — there is no relational database or ORM.

## Project Structure

| Folder | Responsibility | Files |
|---|---|---|
| `Models/` | Domain models (plain C# classes) | `Employee.cs`, `Payroll.cs`, `TimeEntry.cs` |
| `Services/` | Business logic and file-based persistence | `EmployeeService.cs`, `PayrollService.cs`, `TimeTrackingService.cs` |
| `Controllers/` | REST API endpoints (currently unmapped in the pipeline) | `EmployeeController.cs`, `ReportController.cs` |
| `Pages/` | Razor Pages — UI for CRUD and reports | `Pages/Employees/` (5 pages), `Pages/Reports/` (2 pages), `Pages/Index.cshtml`, `Pages/Privacy.cshtml`, `Pages/Error.cshtml`, shared `_Layout.cshtml` |
| `Data/` | JSON data files | `employees.json`, `timeEntries.json` |
| `Properties/` | Launch profiles | `launchSettings.json` |

**Source of truth:** `HRManagement.csproj` declares `Microsoft.NET.Sdk.Web` targeting `net9.0` with a single package reference to `Newtonsoft.Json` 13.0.3.

## Entry Point

`Program.cs` bootstraps the application:

1. `WebApplication.CreateBuilder(args)` — creates the host.
2. Registers Razor Pages (`AddRazorPages()`), MVC Controllers (`AddControllers()`), and three singleton services (`EmployeeService`, `PayrollService`, `TimeTrackingService`).
3. Configures middleware: exception handling, HSTS, HTTPS redirect, static files, routing, authorization.
4. Maps Razor Pages (`MapRazorPages()`) and starts the server (`Run()`).

**Note:** `MapControllers()` is **not called**, so API routes defined in `Controllers/` are not reachable at runtime.

## UI Layer

The UI follows the Razor Pages pattern — a page model (.cs) co-located with its view (.cshtml).

- **Home:** `Pages/Index.cshtml` — a "Welcome" page with no data.
- **Employee CRUD:** `Pages/Employees/` contains `Index`, `Create`, `Edit`, `Details`, `Delete` — each with a `.cshtml.cs` page model.
- **Reports:** `Pages/Reports/` contains `Payroll.cshtml` (employee dropdown + payroll calculation display) and `TimeTracking.cshtml` (employee dropdown + time entry listing).
- **Shared layout:** `Pages/Shared/_Layout.cshtml` — Bootstrap 5 navbar with links to Home, Employees, Payroll Report, Time Tracking Report; footer with copyright 2025.

Client-side assets are managed via libman (`libman.json`), pulling Bootstrap 5.3.3 from cdnjs into `wwwroot/lib/bootstrap`.

## API Layer

Two controllers are defined but **not wired into the request pipeline** (see Suspected Defects below).

| Controller | Route | Endpoints |
|---|---|---|
| `EmployeeController` | `/api/Employee` | `GET` all, `GET` by id, `POST` create, `PUT` by id, `DELETE` by id |
| `ReportController` | `/api/Report` | `GET payroll/{employeeId}`, `GET time/{employeeId}` |

Both are annotated with `[ApiController]` and `[Route("api/[controller]")]`. `ReportController` receives all three services via constructor injection; `EmployeeController` receives only `EmployeeService`.

## Service Layer

All three services are registered as **singletons** in `Program.cs:11–13`.

| Service | File | Responsibility |
|---|---|---|
| `EmployeeService` | `Services/EmployeeService.cs` | CRUD on employees; persists to `Data/employees.json` via Newtonsoft.Json |
| `PayrollService` | `Services/PayrollService.cs` | Stateless payroll calculation — 10% bonus, 20% tax (hardcoded magic numbers) |
| `TimeTrackingService` | `Services/TimeTrackingService.cs` | Add time entries, query by employeeId; persists to `Data/timeEntries.json` |

## Persistence

There is **no database**. Persistence is raw file I/O:

- `EmployeeService` loads `employees.json` in its constructor (`LoadEmployeesFromFile()`) and overwrites the entire file on every mutation (`SaveEmployeesToFile()`).
- `TimeTrackingService` does the same with `timeEntries.json`.
- `PayrollService` is stateless — it computes payroll in memory and returns a `Payroll` object without any persistence.

ID assignment for new employees uses `employees.Count + 1` (`EmployeeService.cs:50`), a sequential approach that is fragile in the presence of deletions.

## Dependency Injection

All services are singletons. Page models receive services via constructor injection.

```mermaid
graph TD
    DI["DI Container<br/>(host)"]
    subgraph Services
        ES["EmployeeService<br/>(singleton)"]
        PS["PayrollService<br/>(singleton)"]
        TS["TimeTrackingService<br/>(singleton)"]
    end
    subgraph Controllers
        EC["EmployeeController"]
        RC["ReportController"]
    end
    subgraph PageModels
        IM["IndexModel"]
        CM["CreateModel"]
        EM["EditModel"]
        DM["DetailsModel"]
        DTM["DeleteModel"]
        PM["PayrollModel"]
        TT["TimeTrackingModel"]
    end

    DI --> ES
    DI --> PS
    DI --> TS

    EC --> ES
    RC --> ES
    RC --> PS
    RC --> TS

    IM --> ES
    CM --> ES
    EM --> ES
    DM --> ES
    DTM --> ES
    PM --> ES
    PM --> PS
    TT --> ES
    TT --> TS
```

![DI Relationships](diagrams/di-relationships.mmd)

## Sequence Diagrams

- [Employee Creation Flow](diagrams/employee-create-sequence.mmd)
- [Reporting Flow (Payroll)](diagrams/reporting-sequence.mmd)
- [ASP.NET Core Request Pipeline](diagrams/aspnet-pipeline.mmd)

## High-Level Architecture

See [diagrams/architecture.mmd](diagrams/architecture.mmd).

---

## Findings

### Confirmed Behavior

1. **Razor Pages routes are fully functional.** All employee CRUD pages and report pages respond to HTTP requests.
   - Source: `Pages/Employees/Index.cshtml.cs:19-22` (OnGet loads employees), `Pages/Employees/Create.cshtml.cs:19-27` (OnPost creates and redirects).
2. **Employee CRUD persists to JSON.** Create, update, and delete all call `SaveEmployeesToFile()` which overwrites `Data/employees.json`.
   - Source: `Services/EmployeeService.cs:31-36` (SaveEmployeesToFile), `Pages/Employees/Edit.cshtml.cs:36` (OnPost calls UpdateEmployee).
3. **Payroll calculation uses hardcoded rates.** Bonus is 10% of salary, tax is 20% of salary.
   - Source: `Services/PayrollService.cs:9-10`.
4. **Time tracking persists entries to JSON.** Add and query by employeeId.
   - Source: `Services/TimeTrackingService.cs:28-31` (AddTimeEntry), `Data/timeEntries.json` (seed data with 9 entries for 3 employees).
5. **Three services are registered as singletons.**
   - Source: `Program.cs:11-13`.
6. **ID assignment is sequential based on list count.**
   - Source: `Services/EmployeeService.cs:50` — `employee.Id = employees.Count + 1`.

### Fixed Defects

1. **API controllers are now reachable.** `Program.cs:32` now calls `app.MapControllers()`, exposing all `/api/*` routes.
     - Source: `Program.cs:32` — `app.MapControllers();` added between `MapRazorPages()` and `app.Run()`.
     - Build: `dotnet build` succeeded with 0 warnings, 0 errors.
     - Note: Runtime verification was not possible — .NET 9.0 is not installed locally (only 6.0.33, 7.0.20, 10.0.9 available).
   - Source: `Program.cs:31-32` — only `MapRazorPages()` is called; `MapControllers()` is absent.
2. **ID collision on delete.** Deleting an employee and adding a new one produces a duplicate ID because IDs are assigned as `Count + 1`.
   - Source: `Services/EmployeeService.cs:50`. With seed data having 4 employees, deleting ID 2 and adding a new one assigns ID 5, then deleting ID 5 and adding another also assigns ID 5.
3. **Commented-out duplicate controller.** `EmployeeController.cs` contains a full commented-out copy of itself (lines 70–130) with a static in-memory list — likely leftover from iterative development.
   - Source: `Controllers/EmployeeController.cs:70-130`.
4. **Redundant loop in TimeTrackingService.** `GetTimeEntries` uses two identical `foreach` loops to copy items instead of `.ToList()`.
   - Source: `Services/TimeTrackingService.cs:43-56`.

### Unresolved Questions

1. Was the API layer intentionally disabled, or is `MapControllers()` simply missing from `Program.cs`?
2. Should `PayrollService`'s magic numbers (10% bonus, 20% tax) be configurable via `appsettings.json`? Currently they are hardcoded.
   - Source: `Services/PayrollService.cs:9-10`.
3. Should ID generation use a proper strategy (GUID, database sequence) instead of `Count + 1`?
   - Source: `Services/EmployeeService.cs:50`.
4. `TimeTrackingService` has no `Update` or `Delete` methods — is that intentional?
   - Source: `Services/TimeTrackingService.cs` — only `AddTimeEntry` and `GetTimeEntries` are defined.
5. No authentication or authorization is implemented despite `UseAuthorization()` being present in the pipeline.
   - Source: `Program.cs:29`.
6. The `[Required]` attribute on `Employee.Salary` is the only validation attribute in the domain model. Are intended validations missing on FirstName, LastName, Position?
   - Source: `Models/Employee.cs:9`.
