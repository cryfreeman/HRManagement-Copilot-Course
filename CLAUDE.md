# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

HRManagement is a .NET 10.0 Razor Pages application with a REST API layer, managing employee data via JSON file storage. It uses dependency injection with singleton services and Newtonsoft.Json for serialization.

## Key Commands

```bash
# Build the solution
dotnet build

# Run all tests
dotnet test

# Run a single test class
dotnet test --filter "HRManagement.Tests.EmployeeServiceTests"

# Run a single test by name
dotnet test --filter "FullyQualifiedName~AddEmployee_AfterDelete_DoesNotReuseDeletedId"

# Run the app
dotnet run --project HRManagement.csproj
```

## Architecture

```
HRManagement/
├── Models/              # Domain entities (Employee, Payroll, TimeEntry)
├── Services/            # Business logic — file-backed, singleton-scoped
│   ├── EmployeeService  # CRUD + sequence-ID management via sequence.json
│   ├── PayrollService   # Calculates base salary, 10% bonus, 20% tax
│   └── TimeTrackingService  # In-memory list persisted to timeEntries.json
├── Controllers/         # REST API ([ApiController] + [Route("api/[controller]")])
│   ├── EmployeeController   # /api/employee — full CRUD
│   └── ReportController     # /api/report — payroll & time-tracking reports
├── Pages/               # Razor Pages (MVC-style views)
│   ├── Employees/       # Create, Edit, Delete, Details, Index
│   ├── Reports/         # Payroll, TimeTracking
│   └── Shared/          # _Layout.cshtml, validation scripts
├── Data/                # JSON data store (employees.json, timeEntries.json, sequence.json)
└── Program.cs           # DI setup + Razor Pages + MVC pipeline
```

### Service Pattern

All services are **stateful singletons** backed by JSON files on disk:

- `EmployeeService` — maintains a `List<Employee>` loaded from `Data/employees.json`. Uses a separate `sequence.json` to track the next available ID, preventing ID collisions after deletions (deleted IDs are never reused).
- `PayrollService` — stateless; computes payroll from an Employee object (base salary, 10% bonus, 20% tax).
- `TimeTrackingService` — maintains a `List<TimeEntry>` persisted to `Data/timeEntries.json`.

Services use `ArgumentNullException` guards in constructors and methods to fail fast on DI misconfiguration or null input.

### Nullable Reference Types

The project has `<Nullable>enable</Nullable>` in both the main project and test project. Key conventions:

- Model string properties (`FirstName`, `LastName`, `Position`) are `string?` — JSON deserialization and empty form submissions can produce nulls.
- Service methods that deserialize JSON collections return `List<T>?` with null-coalescing fallbacks (e.g., `employees ?? new List<Employee>()`).
- Razor page model properties that may not be populated on every request are `?`-annotated.
- Constructor parameters and method arguments for reference types use `?? throw new ArgumentNullException(...)` guards.

### ID Generation

The `SequenceFile` pattern ensures unique IDs: a `sequence.json` file stores `NextId`. On every `AddEmployee`, the current `NextId` is assigned and incremented. On startup, if `sequence.json` is missing, it reconciles from existing data (`Max(Id) + 1`).

## Testing

Tests use **xUnit** with reflection-based seed data injection into a temp directory, avoiding pollution of the real `Data/` folder. The `EmployeeServiceTests` class covers the sequence-ID regression scenarios (delete then create must not reuse IDs).

## Data Files

- `Data/employees.json` — employee records array
- `Data/timeEntries.json` — time entry records array
- `Data/sequence.json` — `{ "NextId": <int> }`, managed internally by `EmployeeService`

## Dependencies

- Newtonsoft.Json 13.0.3 — JSON serialization
- Bootstrap 5.3.3 (libman) — frontend styling
