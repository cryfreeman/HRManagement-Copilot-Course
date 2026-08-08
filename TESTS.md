# Tests

A xUnit test project covering the three core services of the HRManagement application.

## Prerequisites

- **.NET 10.0 SDK** — the test project targets `net10.0`.
- **NuGet packages**: `xunit` 2.9.3, `xunit.runner.visualstudio` 3.1.4, `Microsoft.NET.Test.Sdk`, `Moq` 4.20.72, `coverlet.collector` 6.0.4.
- **Newtonsoft.Json** 13.0.3 — used by the application and for seed-data serialization in tests.

No external database or service is required. All tests use **file-backed** services with **in-memory seed data** injected via reflection into **temp directories**, so no test pollutes the real `Data/` folder.

## Project Structure

```
HRManagement.Tests/
├── HRManagement.Tests.csproj
├── EmployeeServiceTests.cs      # 26 tests — CRUD, ID generation, edge cases
├── PayrollServiceTests.cs       # 10 tests — payroll calculations, null handling
└── TimeTrackingServiceTests.cs  # 6 tests  — time entry CRUD, filtering, persistence
```

All three classes live in the `HRManagement.Tests` namespace and reference the main `HRManagement` project via `<ProjectReference>`.

## Test Categories

### EmployeeServiceTests (26 tests)

| Category | Tests |
|---|---|
| **ID Generation** | `AddEmployee_EmptyList_StartsAtOne`, `AddEmployee_AfterDelete_DoesNotReuseDeletedId`, `AddEmployee_AfterDeleteHighestId_GetsNextId`, `AddEmployee_SequentialAdds_GetIncrementingIds`, `AddEmployee_MultipleDeleteAddCycles_MaintainsSequence` |
| **GetEmployee / GetEmployees** | `GetEmployee_Existing_ReturnsEmployee`, `GetEmployee_NotExisting_ReturnsNull`, `GetEmployee_NotExistingInSeededData_ReturnsNull`, `GetEmployees_Empty_ReturnsEmptyList`, `GetEmployees_WithData_ReturnsAll`, `GetEmployees_NullInternal_ReturnsEmptyList` |
| **UpdateEmployee** | `UpdateEmployee_Existing_UpdatesFields`, `UpdateEmployee_Existing_UpdatesSalary`, `UpdateEmployee_NotExisting_DoesNothing` |
| **DeleteEmployee** | `DeleteEmployee_Existing_RemovesEmployee`, `DeleteEmployee_NotExisting_DoesNothing`, `DeleteEmployee_Last_RemovesAll` |
| **TryGetEmployee** | `TryGetEmployee_Existing_ReturnsTrue`, `TryGetEmployee_NotExisting_ReturnsFalse` |
| **Edge Cases** | `AddEmployee_NullFields_SavesAnyway`, `AddEmployee_NegativeSalary_SavesAnyway`, `AddEmployee_ZeroSalary_SavesAnyway`, `AddEmployee_LargeSalary_SavesAnyway`, `AddEmployee_IncrementsSequenceFile` |

### PayrollServiceTests (10 tests)

| Category | Tests |
|---|---|
| **Constructor** | `PayrollService_Constructor_DoesNotThrow` |
| **Payroll Calculations** | `CalculatePayroll_ValidEmployee_ReturnsCorrectValues`, `CalculatePayroll_ZeroSalary_ReturnsAllZeros`, `CalculatePayroll_ZeroId_ReturnsCorrectValues`, `CalculatePayroll_NegativeId_ReturnsCorrectValues`, `CalculatePayroll_EmptyStringProperties_ReturnsCorrectValues`, `CalculatePayroll_NullStringProperties_ReturnsCorrectValues`, `CalculatePayroll_DecimalPrecision_ReturnsCorrectRoundedValues` |
| **Statelessness** | `CalculatePayroll_MultipleCalls_ReturnsConsistentResults` |
| **Null Guard** | `CalculatePayroll_NullEmployee_ThrowsArgumentNullException` |

### TimeTrackingServiceTests (6 tests)

| Category | Tests |
|---|---|
| **Constructor** | `Constructor_DoesNotThrow` |
| **Add / Get** | `AddTimeEntry_PersistsToFile`, `GetTimeEntries_EmptyList_ReturnsEmpty`, `GetTimeEntries_WithEntries_ReturnsOnlyTheirEntries` |
| **Edge Cases** | `AddTimeEntry_NullProperties_Persists`, `AddTimeEntry_NegativeHoursWorked_Persists` |
| **Multiple Adds** | `AddTimeEntry_MultipleAdds_PersistAll` |

## Commands

```bash
# Build the entire solution
dotnet build

# Run all tests
dotnet test

# Run a single test class
dotnet test --filter "HRManagement.Tests.EmployeeServiceTests"

# Run a single test by name
dotnet test --filter "FullyQualifiedName~AddEmployee_AfterDelete_DoesNotReuseDeletedId"

# Run with coverage reporting
dotnet test /p:CollectCoverage=true /p:CoverletOutputFormat=lcov
```

## Data Isolation

Each test creates a **unique temp directory** under `Path.GetTempPath()` using `Guid.NewGuid().ToString("N")`. Seed data is written as JSON files (`employees.json`, `sequence.json`, `timeEntries.json`) into that temp directory. The service's internal `dataDir` field is injected via reflection (`BindingFlags.NonPublic | BindingFlags.Instance`) so the service reads/writes from the temp directory instead of the real `Data/` folder. This guarantees:

- **No cross-test pollution** — every test runs in its own sandbox.
- **No side effects on disk** — temp directories are left behind (could be cleaned up in a test fixture teardown if needed).
- **Deterministic results** — seed data is fully controlled by the test.

## Current Coverage

| Service | Tests | Status |
|---|---|---|
| `EmployeeService` | 26 | All passing |
| `PayrollService` | 10 | All passing |
| `TimeTrackingService` | 6 | All passing |
| **Total** | **42** | **All passing, 0 errors** |

## Known Gaps

| Area | Gap |
|---|---|
| **REST API Controllers** | No tests for `EmployeeController` or `ReportController` (HTTP layer, routing, serialization, status codes). |
| **Razor Pages** | No tests for page models in `Pages/` (form submission, validation, redirect behavior). |
| **Validation** | The services perform **no input validation** — null names, negative salaries, invalid positions all persist. No tests assert validation rules (because none exist). |
| **Concurrency** | Services are singleton instances; no tests for concurrent access or thread safety. |
| **File I/O resilience** | No tests for corrupt JSON files, missing files, or permission errors. |
| **Sequence file edge cases** | No test for `sequence.json` missing on startup (reconciliation logic), or overflow of `NextId`. |
| **Payroll edge cases** | No tests for very large salaries, null employee names in payroll reports, or multi-employee payroll summaries. |
| **TimeTracking filters** | No tests for date-range filtering or aggregation (total hours, average hours). |
| **Integration** | No end-to-end tests spanning controller → service → file. |

## How to Add a Regression Test

1. **Pick the right test class** — match the service under test (`EmployeeServiceTests`, `PayrollServiceTests`, `TimeTrackingServiceTests`).

2. **Use the `CreateServiceWithSeed` helper** — each test class has a static private helper that:
   - Creates a temp directory.
   - Writes seed data as JSON.
   - Creates the service and injects seed data via reflection.
   - Returns the configured service instance.

   Example:
   ```csharp
   var seedData = new List<Employee>
   {
       new Employee { Id = 1, FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 }
   };
   var service = CreateServiceWithSeed(seedData);
   ```

3. **Follow the Arrange/Act/Assert pattern** with clear comment summaries:
   ```csharp
   /// <summary>
   /// Short description of what the test verifies.
   /// </summary>
   [Fact]
   public void MethodName_Condition_ExpectsResult()
   {
       // Arrange
       // Act
       // Assert
   }
   ```

4. **Name convention**: `{MethodName}_{Condition}_{ExpectedResult}` — e.g., `DeleteEmployee_Existing_RemovesEmployee`.

5. **Run the test** to verify it passes:
   ```bash
   dotnet test --filter "FullyQualifiedName~YourNewTestName"
   ```

6. **Run all tests** to ensure no regressions:
   ```bash
   dotnet test
   ```
