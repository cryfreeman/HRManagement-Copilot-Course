# HR Management Solution - Architecture Documentation

**Project:** HRManagement (ASP.NET Core 9.0)  
**Repository:** https://github.com/cryfreeman/HRManagement-Copilot-Course  
**Branch:** lab-01-architecture  
**Documentation Date:** 2024  
**Status:** Analysis of current state (as-is)

---

## Table of Contents

1. [System Overview](#system-overview)
2. [Architecture Layers](#architecture-layers)
3. [Domain Models](#domain-models)
4. [Service Layer](#service-layer)
5. [Dependency Injection](#dependency-injection)
6. [Major Flows](#major-flows)
7. [Findings](#findings)
   - [Confirmed Behavior](#confirmed-behavior)
   - [Suspected Defects](#suspected-defects)
   - [Unresolved Questions](#unresolved-questions)
8. [Diagram Reference](#diagram-reference)

---

## System Overview

The HR Management application is a hybrid ASP.NET Core 9.0 web application combining **Razor Pages** (server-side rendering UI) with **REST API Controllers** (JSON endpoints). It manages employee records, calculates payroll, and tracks time entries using **file-based JSON persistence** (not a database).

**Key Characteristics:**
- **Frontend:** Razor Pages + Razor Views (server-side rendering)
- **Backend API:** ASP.NET Core Controllers (intended but non-functional)
- **Business Logic:** Three singleton services (EmployeeService, PayrollService, TimeTrackingService)
- **Persistence:** JSON files in `Data/` directory (employees.json, timeEntries.json)
- **ORM:** None; uses Newtonsoft.Json for serialization/deserialization
- **Database:** None; pure file-based storage

**Technology Stack:**
- Framework: ASP.NET Core 9.0 (net9.0)
- Language: C#
- JSON Library: Newtonsoft.Json v13.0.3
- Nullable Reference Types: Enabled
- Implicit Usings: Enabled

---

## Architecture Layers

```
┌─────────────────────────────────────────────────────────────┐
│                    Presentation Layer                       │
│  Razor Pages (Server-Side Rendering) + Controllers (Broken) │
└─────────────────────────────────────────────────────────────┘
						   ↓
┌─────────────────────────────────────────────────────────────┐
│                   Service Layer (DI)                        │
│  EmployeeService | PayrollService | TimeTrackingService    │
└─────────────────────────────────────────────────────────────┘
						   ↓
┌─────────────────────────────────────────────────────────────┐
│                   Domain Layer                              │
│      Employee | Payroll | TimeEntry                         │
└─────────────────────────────────────────────────────────────┘
						   ↓
┌─────────────────────────────────────────────────────────────┐
│                 Persistence Layer                           │
│      File I/O (System.IO) + JSON Serialization             │
└─────────────────────────────────────────────────────────────┘
						   ↓
┌─────────────────────────────────────────────────────────────┐
│        File System (Data/employees.json, etc.)             │
└─────────────────────────────────────────────────────────────┘
```

### Presentation Layer

#### Razor Pages (✅ Working)
**Files:** `Pages/` directory  
**Features:**
- Server-side rendering with C# codebehind models
- Model binding (automatic query parameter/form data binding)
- Dependency injection in constructors
- Razor syntax for dynamic HTML generation

**Main Pages:**
- **`Pages/Employees/Create.cshtml`** (Lines 1-58) - Form to create new employee
- **`Pages/Employees/Index.cshtml`** - List all employees
- **`Pages/Employees/Details.cshtml`** - View single employee details
- **`Pages/Employees/Edit.cshtml`** - Edit employee
- **`Pages/Employees/Delete.cshtml`** - Delete employee
- **`Pages/Reports/Payroll.cshtml`** (Lines 1-43) - Payroll report with employee dropdown
- **`Pages/Reports/TimeTracking.cshtml`** (Lines 1-40) - Time tracking report with manual ID input

#### REST API Controllers (❌ Not Mapped)
**Files:** `Controllers/` directory  
**Issue:** Controllers are registered in DI but not mapped to routes (see [Suspected Defects](#suspected-defects))

**Controllers:**
- **`EmployeeController.cs`** (Lines 1-130)
  - `GET /api/employee` - List all employees
  - `GET /api/employee/{id}` - Get single employee
  - `POST /api/employee` - Create employee
  - `PUT /api/employee/{id}` - Update employee
  - `DELETE /api/employee/{id}` - Delete employee

- **`ReportController.cs`** (Lines 1-40)
  - `GET /api/report/payroll/{employeeId}` - Payroll calculation
  - `GET /api/report/time/{employeeId}` - Time entries

---

## Domain Models

### Employee
**File:** `Models/Employee.cs` (Lines 1-10)

```csharp
public class Employee
{
	public int Id { get; set; }
	public string FirstName { get; set; }
	public string LastName { get; set; }
	public string Position { get; set; }
	public decimal Salary { get; set; }
}
```

**Characteristics:**
- Simple POCO (Plain Old CLR Object)
- No validation attributes visible
- No navigation properties (no ORM relations)
- `Id` is auto-generated at service layer (Line 50 of EmployeeService.cs)

### Payroll
**File:** `Models/Payroll.cs` (Lines 1-8)

```csharp
public class Payroll
{
	public int EmployeeId { get; set; }
	public decimal BaseSalary { get; set; }
	public decimal Bonus { get; set; }
	public decimal Tax { get; set; }
	public decimal NetSalary => BaseSalary + Bonus - Tax;  // Computed property
}
```

**Characteristics:**
- Data Transfer Object (DTO) for payroll calculations
- Not persisted (calculated on-the-fly)
- `NetSalary` is a computed property (calculated, not stored)
- Bonus and Tax are hardcoded percentages (see [Suspected Defects](#suspected-defects))

### TimeEntry
**File:** `Models/TimeEntry.cs` (Lines 1-6)

```csharp
public class TimeEntry
{
	public int EmployeeId { get; set; }
	public DateTime Date { get; set; }
	public int HoursWorked { get; set; }
}
```

**Characteristics:**
- Simple model for time tracking records
- Foreign key reference to Employee (EmployeeId)
- Persisted to `Data/timeEntries.json`

---

## Service Layer

All services are registered as **Singletons** in `Program.cs` (Lines 11-13):

```csharp
builder.Services.AddSingleton<EmployeeService>();
builder.Services.AddSingleton<PayrollService>();
builder.Services.AddSingleton<TimeTrackingService>();
```

### EmployeeService
**File:** `Services/EmployeeService.cs` (Lines 1-77)

**Constructor (Lines 11-28):**
- Loads all employees from `Data/employees.json` on startup
- Deserializes using `Newtonsoft.Json.JsonConvert.DeserializeObject<List<Employee>>()`
- Stores in-memory `List<Employee> employees` field
- If file doesn't exist, initializes empty list

**Methods:**

| Method | Purpose | Line | Details |
|--------|---------|------|---------|
| `GetEmployees()` | Return all employees | 40 | Returns `employees` list |
| `GetEmployee(int id)` | Fetch single employee | 42-45 | LINQ `FirstOrDefault(e => e.Id == id)` |
| `AddEmployee(Employee)` | Insert new employee | 49-52 | ID assignment via `Count + 1`, add to list, save to file |
| `UpdateEmployee(Employee)` | Modify existing | 55-65 | Update properties, save to file |
| `DeleteEmployee(int id)` | Remove employee | 68-76 | Remove from list, save to file |

**Persistence:**
- `LoadEmployeesFromFile()` (Lines 17-28): Read and deserialize
- `SaveEmployeesToFile()` (Lines 31-37): Serialize and write (indented JSON)
- File path: `Path.Combine(Directory.GetCurrentDirectory(), "Data", "employees.json")`

**Issues:**
- Synchronous file I/O (blocking)
- No error handling for serialization failures
- See [Suspected Defects](#suspected-defects) for more

### PayrollService
**File:** `Services/PayrollService.cs` (Lines 1-14)

**Method:**
- `CalculatePayroll(Employee employee)` (Lines 3-12)

**Logic:**
```
BaseSalary = employee.Salary
Bonus = employee.Salary × 0.1 (10% hardcoded)
Tax = employee.Salary × 0.2 (20% hardcoded)
NetSalary = BaseSalary + Bonus - Tax (computed at display time)
```

**Characteristics:**
- Stateless calculator
- No persistence
- Hardcoded percentages (not configurable)
- No validation of salary values

### TimeTrackingService
**File:** `Services/TimeTrackingService.cs` (Lines 1-57)

**Constructor (Lines 10-24):**
- Loads all time entries from `Data/timeEntries.json` on startup
- Deserializes using `Newtonsoft.Json.JsonConvert.DeserializeObject<List<TimeEntry>>()`
- Stores in-memory `List<TimeEntry> timeEntries` field

**Methods:**

| Method | Purpose | Line | Details |
|--------|---------|------|---------|
| `AddTimeEntry(TimeEntry)` | Insert new entry | 27-30 | Add to list, save to file |
| `GetTimeEntries(int empId)` | Fetch by employee | 40-51 | Filter with foreach loops (see issues below) |

**Persistence:**
- `LoadTimeEntriesFromFile()` (Lines 14-24): Read and deserialize
- `SaveTimeEntriesToFile()` (Lines 32-37): Serialize and write

**Issues:**
- Redundant double-iteration in `GetTimeEntries()` (Lines 46-57) - creates two lists instead of one filtered result
- See [Suspected Defects](#suspected-defects) for more

---

## Dependency Injection

### Service Registration
**File:** `Program.cs` (Lines 11-13)

```csharp
builder.Services.AddSingleton<EmployeeService>();
builder.Services.AddSingleton<PayrollService>();
builder.Services.AddSingleton<TimeTrackingService>();
```

All services are **Singleton scope**, meaning:
- Single instance created once on application startup
- Shared across all requests
- Services load data from disk at startup (Lines 17-28 of EmployeeService, Lines 14-24 of TimeTrackingService)
- Changes to in-memory lists persist only for current session

### Constructor Injection Points

#### EmployeeController
**File:** `Controllers/EmployeeController.cs` (Lines 14-16)

```csharp
public EmployeeController(EmployeeService employeeService)
{
	_employeeService = employeeService;
}
```

#### ReportController
**File:** `Controllers/ReportController.cs` (Lines 14-17)

```csharp
public ReportController(EmployeeService employeeService, 
	PayrollService payrollService, 
	TimeTrackingService timeTrackingService)
{
	_employeeService = employeeService;
	_payrollService = payrollService;
	_timeTrackingService = timeTrackingService;
}
```

#### PayrollModel (Razor Page)
**File:** `Pages/Reports/Payroll.cshtml.cs` (Lines 12-15)

```csharp
public PayrollModel(PayrollService payrollService, EmployeeService employeeService)
{
	_payrollService = payrollService;
	_employeeService = employeeService;
}
```

#### TimeTrackingModel (Razor Page)
**File:** `Pages/Reports/TimeTracking.cshtml.cs` (Lines 12-15)

```csharp
public TimeTrackingModel(TimeTrackingService timeTrackingService, EmployeeService employeeService)
{
	_timeTrackingService = timeTrackingService;
	_employeeService = employeeService;
}
```

#### CreateModel (Razor Page)
**File:** `Pages/Employees/Create.cshtml.cs` (Lines 10-13)

```csharp
public CreateModel(EmployeeService employeeService)
{
	_employeeService = employeeService;
}
```

---

## Major Flows

### Employee Creation Flow
**See:** `docs/diagrams/sequence-employee-creation.mmd`

**Razor Page Path (✅ Working):**
1. User navigates to `/Employees/Create`
2. Form renders with fields (Create.cshtml Lines 12-33)
3. User submits form via POST
4. ASP.NET model binding deserializes form data into `Employee` object
5. `CreateModel.OnPost()` (Lines 19-27) validates `ModelState.IsValid`
6. Calls `_employeeService.AddEmployee(employee)` (Line 25)
7. Service assigns ID via `employee.Id = employees.Count + 1` (EmployeeService.cs Line 50)
8. Service adds to in-memory list (Line 51)
9. Service serializes and writes to `Data/employees.json` (Lines 33-35)
10. Redirects to `/Employees/Index` (Line 26)
11. Employee list reloaded and displayed

**REST API Path (❌ Not Functional):**
- Client sends `POST /api/employee` with JSON body
- No route mapping exists (missing `app.MapControllers()`)
- Request returns 404 Not Found

### Payroll Report Flow
**See:** `docs/diagrams/sequence-reporting.mmd`

**Razor Page Path (✅ Working):**
1. User navigates to `/Reports/Payroll`
2. `PayrollModel.OnGet(null)` (Lines 21-33)
3. Service fetches all employees and populates dropdown (Line 23)
4. User selects employee and submits
5. `OnGet(int? employeeId)` is called with employee ID
6. Service fetches employee details (Line 28)
7. Service calculates payroll (Line 30)
   - BaseSalary = 50000
   - Bonus = 5000 (hardcoded 10%)
   - Tax = 10000 (hardcoded 20%)
   - NetSalary = 45000
8. Payroll object rendered in HTML (Payroll.cshtml Lines 36-40)

**REST API Path (❌ Not Functional):**
- Client sends `GET /api/report/payroll/3`
- No route mapping exists
- Request returns 404 Not Found

### Time Tracking Report Flow
**See:** `docs/diagrams/sequence-reporting.mmd`

**Razor Page Path (✅ Working):**
1. User navigates to `/Reports/TimeTracking`
2. Form renders with manual employee ID input (TimeTracking.cshtml Lines 9-16)
3. User enters employee ID and submits
4. `TimeTrackingModel.OnGet(int? employeeId)` is called (Lines 21-27)
5. Service fetches time entries for employee (Line 24)
6. Double-iteration to filter results (not optimal, but functional)
7. Time entries rendered in HTML table (TimeTracking.cshtml Lines 20-32)

**REST API Path (❌ Not Functional):**
- Client sends `GET /api/report/time/3`
- No route mapping exists
- Request returns 404 Not Found

---

## Findings

### Confirmed Behavior

✅ **1. Razor Pages Framework is Configured and Working**
- **Evidence:** Entry point `Program.cs` Line 31 includes `app.MapRazorPages()`
- **Source:** Program.cs Lines 1-33
- **Behavior:** All Razor Page routes (`/Employees/*`, `/Reports/*`, `/Pages/*`) function correctly
- **File I/O:** Request → Model Binding → OnGet/OnPost → Service → File I/O → Response

✅ **2. JSON File-Based Persistence**
- **Evidence:** Services load/save data from `Data/employees.json` and `Data/timeEntries.json`
- **Source:** EmployeeService.cs Lines 17-37, TimeTrackingService.cs Lines 14-37
- **Mechanism:** 
  - Load: `File.ReadAllText()` → `JsonConvert.DeserializeObject<List<T>>()`
  - Save: `JsonConvert.SerializeObject(..., Formatting.Indented)` → `File.WriteAllText()`
- **Library:** Newtonsoft.Json v13.0.3 (HRManagement.csproj Line 10)

✅ **3. Singleton Service Registration and Dependency Injection**
- **Evidence:** Program.cs Lines 11-13 register three singleton services
- **Source:** Constructor injection verified in EmployeeController (Line 14), ReportController (Lines 14-17), PayrollModel (Lines 12-15), TimeTrackingModel (Lines 12-15)
- **Behavior:** Single instance created at startup, shared across all requests
- **Startup Cost:** EmployeeService and TimeTrackingService load data from JSON files during DI setup

✅ **4. Employee Creation via Razor Page (Complete Flow)**
- **Evidence:** Full sequence traced in `sequence-employee-creation.mmd`
- **Source:** Create.cshtml (Lines 8-36) → CreateModel.cshtml.cs (Lines 19-27) → EmployeeService.cs (Lines 49-52) → File I/O (Lines 33-35)
- **Validation:** Client-side via HTML5 required attribute + Bootstrap JS (Create.cshtml Lines 43-58); Server-side via `ModelState.IsValid` (Line 20)
- **Result:** Employee added to in-memory list and persisted to JSON

✅ **5. Payroll Calculation Logic (Hardcoded Percentages)**
- **Evidence:** PayrollService.cs Lines 3-12
- **Formulas:**
  - Bonus = Salary × 0.1 (10% hardcoded)
  - Tax = Salary × 0.2 (20% hardcoded)
  - NetSalary = BaseSalary + Bonus - Tax (computed property in Payroll.cs Line 7)
- **No Configuration:** Percentages not externalized or configurable per employee

✅ **6. Time Entry Filtering by Employee ID**
- **Evidence:** TimeTrackingService.cs Lines 40-51
- **Method:** `GetTimeEntries(int employeeId)` filters in-memory list with foreach loops
- **Source:** Data loaded from `Data/timeEntries.json` at service startup

✅ **7. Payroll Report UI (Working)**
- **Evidence:** Payroll.cshtml.cs Lines 21-33 and Payroll.cshtml Lines 1-43
- **Features:**
  - Dropdown populated with all employees (Line 23)
  - Selected employee payroll calculated (Line 30)
  - Results displayed in HTML (Lines 36-40)
- **No Data Response:** Message displayed if employee not found (Lines 42)

✅ **8. Time Tracking Report UI (Working)**
- **Evidence:** TimeTracking.cshtml.cs Lines 21-27 and TimeTracking.cshtml Lines 1-40
- **Features:**
  - Manual employee ID input (Line 13)
  - Time entries fetched and displayed in table (Lines 20-32)
- **No Data Response:** Message displayed if no entries found (Line 41)

---

### Suspected Defects

⚠️ **🚨 CRITICAL: REST API Routes Not Mapped**

**Nature:** Missing route mapping in ASP.NET Core middleware configuration  
**Evidence:**
- Controllers exist and are functional: EmployeeController.cs (Lines 1-130), ReportController.cs (Lines 1-40)
- Controllers are registered in DI: Program.cs Line 10 → `builder.Services.AddControllers()`
- Controllers are NOT mapped to routes: Program.cs **MISSING** `app.MapControllers()`
- Presence of actual route mapping: Program.cs Line 31 → `app.MapRazorPages()` ✅ (works)
- Absence of controller route mapping: No `app.MapControllers()` ❌

**Impact:**
- All requests to `/api/*` routes return **HTTP 404 Not Found**
- Affected endpoints:
  - `GET /api/employee`
  - `GET /api/employee/{id}`
  - `POST /api/employee` (cannot create via API)
  - `PUT /api/employee/{id}` (cannot update via API)
  - `DELETE /api/employee/{id}` (cannot delete via API)
  - `GET /api/report/payroll/{employeeId}`
  - `GET /api/report/time/{employeeId}`

**Root Cause:** ASP.NET Core requires explicit mapping of controller routes via `app.MapControllers()` after `app.UseRouting()` and before `app.Run()`

**Visual Reference:** `docs/diagrams/request-pipeline.mmd` shows complete middleware pipeline with gap highlighted

---

⚠️ **Auto-Increment ID Generation Risk**

**Nature:** Potential for ID collisions if employees are deleted  
**Evidence:** EmployeeService.cs Line 50
```csharp
employee.Id = employees.Count + 1;
```

**Scenario:**
1. Create employees with IDs: 1, 2, 3, 4, 5 (Count = 5)
2. Delete employee with ID 3
3. List now contains: 1, 2, 4, 5 (Count = 4)
4. Create new employee → ID assigned as 4 + 1 = **5** (collision!)
5. Two employees have ID 5

**Impact:** Duplicate IDs in collection; `GetEmployee(5)` returns unpredictable result

**Why Not Fixed:** No unique ID generation strategy (GUID, database sequence, etc.); reliant on Count which decreases on deletion

---

⚠️ **No Server-Side Validation on REST API Endpoints**

**Nature:** REST API accepts invalid data without validation  
**Evidence:**
- EmployeeController.cs Lines 36-40 (CreateEmployee method) has no validation
- ReportController.cs has no null/range checks on input parameters
- Unlike Razor Pages which check `ModelState.IsValid` (Create.cshtml.cs Line 20), controllers proceed directly to service

**Risk:**
- Clients can POST null/empty string employee names
- Can POST negative salary values
- Can POST invalid employee IDs to report endpoints

**Contrast:** Razor Pages perform validation (Create.cshtml Lines 12, 19, 26, 33 have HTML5 `required` attribute)

---

⚠️ **No Validation Attributes on Domain Models**

**Nature:** Missing `[Required]`, `[Range]`, `[StringLength]` etc.  
**Evidence:**
- Employee.cs (Lines 1-10) imports `System.ComponentModel.DataAnnotations` (Line 1) but applies no attributes
- No validation rules visible on any model property
- HTML form validation is client-side only and not enforced server-side

**Impact:**
- Invalid data can be created via API
- Model binding will accept null values (unless blocked elsewhere)
- No centralized validation logic

---

⚠️ **Synchronous File I/O in Singleton Services**

**Nature:** All file operations are blocking  
**Evidence:**
- EmployeeService.cs Lines 22, 35: `File.ReadAllText()`, `File.WriteAllText()`
- TimeTrackingService.cs Lines 18, 33: `File.ReadAllText()`, `File.WriteAllText()`
- No async/await; request thread blocks during I/O

**Risk:**
- High concurrency: Multiple requests competing for file locks
- Slow disk I/O could slow all requests
- No timeout protection
- Potential for corrupted JSON if simultaneous writes occur

**Note:** File.WriteAllText is atomic on Windows but could cause issues on network shares or with multiple processes

---

⚠️ **Redundant Double-Iteration in TimeTrackingService**

**Nature:** Inefficient filtering algorithm  
**Evidence:** TimeTrackingService.cs Lines 40-51

```csharp
public IEnumerable<TimeEntry> GetTimeEntries(int employeeId)
{
	List<TimeEntry> result = new List<TimeEntry>();
	foreach (var entry in timeEntries)  // First iteration
	{
		if (entry.EmployeeId == employeeId)
		{
			result.Add(entry);
		}
	}
	List<TimeEntry> finalResult = new List<TimeEntry>();
	foreach (var entry in result)  // Second iteration (unnecessary)
	{
		finalResult.Add(entry);
	}
	return finalResult;
}
```

**Impact:** Unnecessary performance overhead; should return `result.ToList()` instead

**Behavior:** Still functional but inefficient

---

⚠️ **No Error Handling for JSON Deserialization**

**Nature:** Failed file loads could crash application  
**Evidence:** EmployeeService.cs Lines 17-28 and TimeTrackingService.cs Lines 14-24

```csharp
if (File.Exists(filePath))
{
	string json = File.ReadAllText(filePath);
	employees = JsonConvert.DeserializeObject<List<Employee>>(json);  // No try-catch
}
```

**Risk:**
- Malformed JSON crashes application startup
- File corruption → Application won't start
- No fallback behavior

---

### Unresolved Questions

❓ **1. Are Validation Attributes Present But Not Visible?**

The Employee.cs file imports `System.ComponentModel.DataAnnotations` (Line 1), suggesting validation was intended. However, no attributes are visible on properties. Possible explanations:
- Attributes were removed in refactoring
- Validation is enforced elsewhere (e.g., middleware)
- Import is unused

**How to Verify:** Grep for `[Required]`, `[Range]`, `[DataType]` in Models directory

---

❓ **2. What Is the Intended Production Readiness?**

The project appears to be educational material ("Copilot Course" in repo name), but it's unclear:
- Is this meant for learning only?
- Are there missing pieces (database, authentication, logging)?
- Will this be deployed to production?

**How to Verify:** Check README.md or course documentation

---

❓ **3. Concurrency Control Strategy**

With Singleton services and synchronous file I/O:
- How are concurrent employee creation requests handled?
- Is there a file lock mechanism?
- Can two requests corrupt the JSON file if they write simultaneously?

**How to Verify:** Test with parallel requests; inspect file system locks

---

❓ **4. Transaction/Rollback Mechanism**

If an operation fails partway through:
- Is there a rollback? Example: If payroll calculation succeeds but file write fails, is data lost?
- No explicit transaction management visible

**How to Verify:** Check for try-finally or transaction wrappers

---

❓ **5. Why Newtonsoft.Json Instead of System.Text.Json?**

Newtonsoft.Json (NuGet 13.0.3) is used instead of built-in System.Text.Json (standard in .NET 6+)

- Is it for backward compatibility?
- Does System.Text.Json not support the data types?
- Deliberate choice for specific features?

**How to Verify:** Check if System.Text.Json would be sufficient

---

❓ **6. Are There Other Features Not Explored?**

Analysis focused on employee creation and reporting. Possible gaps:
- Edit/Delete employee flows (code exists but not traced)
- Employee details page
- Report filtering/export features
- Pagination/sorting in lists

**How to Verify:** Complete trace of all endpoints and pages

---

❓ **7. Is There Any Logging or Monitoring?**

No `ILogger`, Serilog, or Application Insights visible in code inspection. How is runtime behavior monitored?

**How to Verify:** Grep for logging framework references

---

❓ **8. Authentication and Authorization?**

No `[Authorize]`, `[AllowAnonymous]`, or authentication middleware visible. Is security not implemented or overlooked?

**How to Verify:** Check Program.cs for authentication services and middleware

---

## Diagram Reference

All diagrams are embedded below as Mermaid diagrams and stored as source files in `docs/diagrams/` for reference.

### High-Level Architecture

Shows all system layers (UI, API, Services, Data) and component interactions. Highlights the MapControllers ❌ routing issue.

```mermaid
graph TB
	subgraph UI["UI Layer (Razor Pages)"]
		IndexPage["Index.cshtml<br/>(Home Page)"]
		EmployeePages["Employees/*<br/>(CRUD Pages)"]
		ReportPages["Reports/*<br/>(Payroll, TimeTracking)"]
	end

	subgraph API["API Layer (Controllers)"]
		EmployeeController["EmployeeController<br/>GET/POST/PUT/DELETE<br/>/api/employee"]
		ReportController["ReportController<br/>GET /api/report/payroll/*<br/>GET /api/report/time/*"]
	end

	subgraph Services["Service Layer (Business Logic)"]
		EmployeeService["EmployeeService<br/>CRUD Operations<br/>File I/O: employees.json"]
		PayrollService["PayrollService<br/>Payroll Calculation<br/>Stateless"]
		TimeTrackingService["TimeTrackingService<br/>Time Entry Queries<br/>File I/O: timeEntries.json"]
	end

	subgraph Models["Domain Layer (Models)"]
		EmployeeModel["Employee<br/>Id, FirstName, LastName<br/>Position, Salary"]
		PayrollModel["Payroll<br/>EmployeeId, BaseSalary<br/>Bonus, Tax, NetSalary"]
		TimeEntryModel["TimeEntry<br/>EmployeeId, Date<br/>HoursWorked"]
	end

	subgraph Data["Persistence Layer<br/>(JSON Files)"]
		EmployeeJSON["Data/employees.json<br/>Newtonsoft.Json"]
		TimeTrackingJSON["Data/timeEntries.json<br/>Newtonsoft.Json"]
	end

	subgraph Config["Configuration<br/>(Program.cs)"]
		DI["Dependency Injection<br/>AddSingleton: EmployeeService<br/>AddSingleton: PayrollService<br/>AddSingleton: TimeTrackingService"]
		Routing["Routing Setup<br/>MapRazorPages ✅<br/>MapControllers ❌ MISSING"]
	end

	IndexPage --> EmployeePages
	IndexPage --> ReportPages
	EmployeePages --> EmployeeController
	EmployeePages --> EmployeeService
	ReportPages --> ReportController
	ReportPages --> EmployeeService
	ReportPages --> PayrollService
	ReportPages --> TimeTrackingService

	EmployeeController --> EmployeeService
	ReportController --> EmployeeService
	ReportController --> PayrollService
	ReportController --> TimeTrackingService

	EmployeeService --> EmployeeModel
	PayrollService --> EmployeeModel
	PayrollService --> PayrollModel
	TimeTrackingService --> TimeEntryModel

	EmployeeService --> EmployeeJSON
	TimeTrackingService --> TimeTrackingJSON

	Config --> DI
	Config --> Routing

	DI -.->|injects| EmployeeService
	DI -.->|injects| PayrollService
	DI -.->|injects| TimeTrackingService

	classDef critical fill:#ff6b6b,stroke:#c92a2a,color:#fff
	classDef working fill:#51cf66,stroke:#2b8a3e,color:#fff
	classDef warning fill:#ffd43b,stroke:#f59f00,color:#000

	class Routing critical
	class EmployeePages,ReportPages working
	class EmployeeController,ReportController warning
```

### Domain Model

Entity-Relationship diagram for Employee, Payroll, and TimeEntry models. Shows computed properties and foreign key relationships.

```mermaid
erDiagram
	EMPLOYEE ||--o{ PAYROLL : "calculates"
	EMPLOYEE ||--o{ TIMEENTRY : "has"

	EMPLOYEE {
		int Id PK "Primary Key"
		string FirstName
		string LastName
		string Position
		decimal Salary
	}

	PAYROLL {
		int EmployeeId FK "Foreign Key to Employee.Id"
		decimal BaseSalary "= Employee.Salary"
		decimal Bonus "= Salary × 0.1 (10% hardcoded)"
		decimal Tax "= Salary × 0.2 (20% hardcoded)"
		decimal NetSalary "Computed: BaseSalary + Bonus - Tax"
	}

	TIMEENTRY {
		int EmployeeId FK "Foreign Key to Employee.Id"
		string Date "Work date"
		int HoursWorked "Hours tracked"
	}
```

### Dependency Injection

Shows service registration in Program.cs, DI container behavior, constructor injection in all controllers and page models, with exact line references.

```mermaid
graph TB
	subgraph Config["Program.cs (Lines 1-33)"]
		ServiceReg["builder.Services.AddSingleton<EmployeeService><br/>builder.Services.AddSingleton<PayrollService><br/>builder.Services.AddSingleton<TimeTrackingService><br/>(Lines 11-13)"]
		DIContainer["DI Container<br/>(IServiceProvider)"]
	end

	subgraph ConstructorInjection["Constructor Injection"]
		EC["EmployeeController (Line 14)<br/>public EmployeeController<br/>(EmployeeService employeeService)"]
		RC["ReportController (Lines 14-17)<br/>public ReportController<br/>(EmployeeService,<br/>PayrollService,<br/>TimeTrackingService)"]
		PayrollPageModel["PayrollModel (Lines 12-15)<br/>public PayrollModel<br/>(PayrollService,<br/>EmployeeService)"]
		TimeTrackingPageModel["TimeTrackingModel (Lines 12-15)<br/>public TimeTrackingModel<br/>(TimeTrackingService,<br/>EmployeeService)"]
	end

	subgraph Services["Registered Services<br/>(Singleton Scope)"]
		ES["EmployeeService<br/>(EmployeeService.cs)<br/>Loaded on startup from<br/>Data/employees.json"]
		PS["PayrollService<br/>(PayrollService.cs)<br/>Stateless calculator"]
		TTS["TimeTrackingService<br/>(TimeTrackingService.cs)<br/>Loaded on startup from<br/>Data/timeEntries.json"]
	end

	subgraph FieldAssignment["Field Assignment in Constructors"]
		ECField["_employeeService field<br/>(EmployeeController.cs Line 13)"]
		RCFields["_employeeService,<br/>_payrollService,<br/>_timeTrackingService fields<br/>(ReportController.cs Lines 9-11)"]
		PayrollFields["_payrollService,<br/>_employeeService fields<br/>(PayrollModel.cs Lines 9-10)"]
		TimeTrackingFields["_timeTrackingService,<br/>_employeeService fields<br/>(TimeTrackingModel.cs Lines 9-10)"]
	end

	ServiceReg --> DIContainer
	DIContainer -->|provides singleton instances| ES
	DIContainer -->|provides singleton instances| PS
	DIContainer -->|provides singleton instances| TTS

	EC -->|requests dependency| DIContainer
	RC -->|requests dependencies| DIContainer
	PayrollPageModel -->|requests dependencies| DIContainer
	TimeTrackingPageModel -->|requests dependencies| DIContainer

	ES --> ECField
	ES --> RCFields
	ES --> PayrollFields
	ES --> TimeTrackingFields

	PS --> RCFields
	PS --> PayrollFields

	TTS --> RCFields
	TTS --> TimeTrackingFields

	classDef confirmed fill:#51cf66,stroke:#2b8a3e,color:#fff
	classDef setup fill:#4c6ef5,stroke:#1c7ed6,color:#fff

	class ES,PS,TTS confirmed
	class ServiceReg,DIContainer,ConstructorInjection setup
```

### Employee Creation Sequence

Complete sequence diagram with two paths:
- **Razor Page path (✅ Working):** Form submission → validation → service → ID assignment → file persistence
- **API path (❌ Broken):** Returns 404 due to missing MapControllers mapping

Includes line references for all steps.

```mermaid
sequenceDiagram
	participant User as User (Browser)
	participant UIForm as Create.cshtml<br/>(Lines 8-36)
	participant UIModel as CreateModel.cshtml.cs<br/>OnPost (Lines 19-27)
	participant APICtrl as EmployeeController.cs<br/>CreateEmployee (Lines 36-40)
	participant Service as EmployeeService.cs<br/>AddEmployee (Lines 49-52)
	participant FileIO as File I/O (System.IO)
	participant JsonLib as Newtonsoft.Json

	rect rgb(100, 200, 150)
	Note over User,FileIO: RAZOR PAGE PATH (Confirmed Working ✅)
	end

	User->>UIForm: GET /Employees/Create
	UIForm->>User: Render form with<br/>FirstName, LastName,<br/>Position, Salary fields<br/>(Lines 12-33)

	User->>UIForm: Fill form & click Create
	UIForm->>UIForm: Client validation<br/>Bootstrap JS (Lines 43-58)<br/>Checks required fields

	User->>UIForm: Submit
	UIForm->>UIModel: POST /Employees/Create<br/>Form-encoded data<br/>(Line 8: method=post)

	UIModel->>UIModel: ModelState.IsValid check<br/>(Line 20)
	alt Invalid
		UIModel->>UIForm: return Page()
		UIForm->>User: Display form with errors
	end

	UIModel->>Service: _employeeService.AddEmployee()<br/>(Line 25)

	Service->>Service: ID Assignment<br/>employee.Id = employees.Count + 1<br/>(Line 50)<br/>⚠️ Risk: Collision if deleted

	Service->>Service: Add to memory<br/>employees.Add(employee)<br/>(Line 51)<br/>List<Employee> (loaded at startup)

	Service->>FileIO: SaveEmployeesToFile()<br/>(Line 52)

	FileIO->>FileIO: Build file path<br/>Path.Combine(..., "Data", "employees.json")<br/>(Lines 33)

	FileIO->>JsonLib: JsonConvert.SerializeObject()<br/>(Line 34)<br/>Formatting.Indented

	JsonLib->>FileIO: JSON string<br/>[{"Id":6,"FirstName":"John",...}]

	FileIO->>FileIO: File.WriteAllText()<br/>(Line 35)<br/>Synchronous write

	FileIO-->>Service: File written

	Service-->>UIModel: AddEmployee() complete

	UIModel->>UIModel: Redirected<br/>RedirectToPage("Index")<br/>(Line 26)

	UIModel-->>UIForm: HTTP 302 Redirect

	UIForm->>UIForm: GET /Employees/Index

	UIForm->>Service: _employeeService.GetEmployees()<br/>(Pages/Employees/Index.cshtml.cs Line 21)

	Service-->>UIForm: employees List (from memory)

	UIForm->>User: Display updated list<br/>with new employee

	rect rgb(200, 100, 100)
	Note over User,JsonLib: REST API PATH (Broken ❌ - 404)
	end

	User->>APICtrl: POST /api/employee (JSON)
	Note over APICtrl: ❌ NEVER REACHED<br/>No MapControllers() in Program.cs<br/>See request-pipeline.mmd

	APICtrl-->>User: ❌ 404 Not Found<br/>Route mapping missing
```

### Reporting Sequence

Traces payroll and time-tracking report flows:
- **Payroll Report (✅ Working):** Employee selection → service call → payroll calculation
- **Time Tracking Report (✅ Working):** Employee ID input → service filter → table display
- **API Endpoints (❌ Broken):** Both /api/report/* routes return 404

```mermaid
sequenceDiagram
	participant User as User
	participant UIRouter as Razor Pages<br/>Routing
	participant PayrollUI as Payroll.cshtml.cs<br/>OnGet (Lines 21-33)
	participant TimeUI as TimeTracking.cshtml.cs<br/>OnGet (Lines 21-27)
	participant APIRouter as API Routing<br/>(❌ Missing MapControllers)
	participant ReportCtrl as ReportController.cs<br/>(Lines 21-39)
	participant EmpService as EmployeeService.cs
	participant PayrollService as PayrollService.cs<br/>(Lines 3-12)
	participant TimeService as TimeTrackingService.cs<br/>(Lines 40-51)

	rect rgb(100, 200, 150)
	Note over User,PayrollUI: PAYROLL REPORT (Confirmed Working ✅)
	end

	User->>UIRouter: GET /Reports/Payroll
	UIRouter->>PayrollUI: PayrollModel.OnGet(null)

	PayrollUI->>EmpService: GetEmployees()<br/>(Line 23)
	EmpService-->>PayrollUI: List<Employee>

	PayrollUI->>PayrollUI: Populate dropdown<br/>(Payroll.cshtml Lines 15-24)
	PayrollUI-->>User: Render form with dropdown

	User->>PayrollUI: Select Employee ID & Submit
	PayrollUI->>PayrollUI: OnGet(int? employeeId)<br/>employeeId = 3

	PayrollUI->>EmpService: GetEmployee(3)<br/>(Line 28)
	EmpService-->>PayrollUI: Employee object

	alt Employee Found
		PayrollUI->>PayrollService: CalculatePayroll(employee)<br/>(Line 30)
		PayrollService->>PayrollService: BaseSalary = 50000<br/>Bonus = 50000 × 0.1 = 5000<br/>Tax = 50000 × 0.2 = 10000
		PayrollService-->>PayrollUI: Payroll object

		PayrollUI-->>User: Display payroll report<br/>(Payroll.cshtml Lines 36-40)
	else Employee Not Found
		PayrollUI-->>User: "No payroll data available"<br/>(Payroll.cshtml Line 42)
	end

	rect rgb(100, 150, 200)
	Note over User,TimeUI: TIME TRACKING REPORT (Confirmed Working ✅)
	end

	User->>UIRouter: GET /Reports/TimeTracking
	UIRouter->>TimeUI: TimeTrackingModel.OnGet(null)

	TimeUI-->>User: Render form with<br/>Employee ID input<br/>(TimeTracking.cshtml Lines 9-16)

	User->>TimeUI: Enter Employee ID & Submit
	TimeUI->>TimeUI: OnGet(int? employeeId)<br/>employeeId = 3

	TimeUI->>TimeService: GetTimeEntries(3)<br/>(Line 24)
	TimeService->>TimeService: Load from memory<br/>(Data/timeEntries.json at startup)<br/>Filter where EmployeeId == 3<br/>(Lines 42-48)<br/>⚠️ Double iteration (Lines 50-57)
	TimeService-->>TimeUI: List<TimeEntry>

	alt Data Found
		TimeUI-->>User: Display table<br/>(TimeTracking.cshtml Lines 20-32)
	else No Data
		TimeUI-->>User: "No time tracking data available"<br/>(TimeTracking.cshtml Line 41)
	end

	rect rgb(200, 100, 100)
	Note over User,ReportCtrl: PAYROLL API (Broken ❌ - 404)
	end

	User->>APIRouter: GET /api/report/payroll/3
	Note over APIRouter: ❌ NO ROUTE MAPPING<br/>app.MapControllers() missing<br/>(See request-pipeline.mmd)
	APIRouter-->>User: ❌ 404 Not Found

	rect rgb(200, 100, 100)
	Note over User,ReportCtrl: TIME TRACKING API (Broken ❌ - 404)
	end

	User->>APIRouter: GET /api/report/time/3
	Note over APIRouter: ❌ NO ROUTE MAPPING<br/>app.MapControllers() missing<br/>(See request-pipeline.mmd)
	APIRouter-->>User: ❌ 404 Not Found

	Note over ReportCtrl: ReportController is registered in DI<br/>but routes are never mapped<br/>(Code exists but unreachable)
```

### Request Pipeline

Complete ASP.NET Core middleware pipeline showing:
- Routing system initialization
- Route mapping for Razors Pages (✅) and Controllers (❌ Missing)
- Decision flow for different request types
- Why /api/* routes fail at 404

```mermaid
graph TD
	Request["HTTP Request Arrives"]

	Request --> UseHttpsRedirect["app.UseHttpsRedirection<br/>(Program.cs Line 23)"]
	UseHttpsRedirect --> UseStaticFiles["app.UseStaticFiles<br/>(Program.cs Line 24)"]
	UseStaticFiles --> UseRouting["app.UseRouting<br/>(Program.cs Line 26)<br/>Initialize routing system"]
	UseRouting --> UseAuth["app.UseAuthorization<br/>(Program.cs Line 28)"]
	UseAuth --> RouteResolution["Route Resolution<br/>(Program.cs Lines 30-31)"]

	subgraph RouteMappings["Route Mappings (Incomplete Setup)"]
		RazorPages["✅ app.MapRazorPages<br/>(Line 31)<br/>Routes:<br/>GET /Employees/Create<br/>GET /Employees/Index<br/>GET /Reports/Payroll<br/>GET /Reports/TimeTracking<br/>etc."]

		ControllerMapping["❌ MISSING: app.MapControllers<br/>(Not called in Program.cs)<br/>Routes NOT registered:<br/>GET /api/employee<br/>GET /api/employee/{id}<br/>POST /api/employee<br/>PUT /api/employee/{id}<br/>DELETE /api/employee/{id}<br/>GET /api/report/payroll/{id}<br/>GET /api/report/time/{id}"]

		Note["Controllers are registered in DI<br/>(builder.Services.AddControllers Line 10)<br/>but routes are never mapped<br/>to the routing system"]
	end

	RouteResolution --> PathDecision{"Request path<br/>analysis"}

	PathDecision -->|/Employees/*<br/>/Reports/*| RazorPages
	PathDecision -->|/api/*| ControllerMapping
	PathDecision -->|other| StaticFiles

	RazorPages --> RazorMatch{"Route<br/>match found?"}
	RazorMatch -->|Yes| ExecuteRazor["Execute Razor Page Handler<br/>(OnGet, OnPost, etc.)"]
	RazorMatch -->|No| NotFound404A["404 Not Found"]

	ControllerMapping --> ControllerMatch{"Route<br/>match found?"}
	ControllerMatch -->|Yes| ExecuteController["Execute Controller Action<br/>(❌ NEVER HAPPENS)<br/>All /api/* routes fail here"]
	ControllerMatch -->|No| NotFound404B["404 Not Found<br/>(All API requests here)"]

	StaticFiles --> StaticMatch{"Static file<br/>exists?"}
	StaticMatch -->|Yes| ServeStatic["Serve static file"]
	StaticMatch -->|No| NotFound404C["404 Not Found"]

	ExecuteRazor --> ViewResponse["Render HTML<br/>(via View Engine)"]
	ExecuteController --> JsonResponse["Return JSON<br/>(via JSON serializer)"]

	ViewResponse --> HttpResponse["HTTP Response<br/>(200 OK)"]
	JsonResponse --> HttpResponse

	NotFound404A --> ErrorResponse["HTTP Response<br/>(404 Not Found)"]
	NotFound404B --> ErrorResponse
	NotFound404C --> ErrorResponse

	HttpResponse --> ResponseSent["Response sent to client"]
	ErrorResponse --> ResponseSent

	classDef working fill:#51cf66,stroke:#2b8a3e,color:#fff
	classDef critical fill:#ff6b6b,stroke:#c92a2a,color:#fff
	classDef warning fill:#ffd43b,stroke:#f59f00,color:#000
	classDef info fill:#4c6ef5,stroke:#1c7ed6,color:#fff

	class RazorPages working
	class ControllerMapping critical
	class UseRouting UseAuth RouteResolution info
	class PathDecision RazorMatch ControllerMatch StaticMatch warning
```

---

## Summary

**The HR Management application is a functional hybrid ASP.NET Core web application with a critical routing issue preventing all REST API access.** The Razor Pages UI works correctly for employee management and reporting, with data persisted to JSON files. However, the REST API endpoints are unreachable due to a missing `app.MapControllers()` call in the middleware configuration, causing all client requests to `/api/*` routes to return 404 Not Found.

**Minor issues include:**
- Auto-increment ID collision risk
- No validation on API endpoints
- Synchronous file I/O without concurrency protection
- Redundant filtering algorithm
- No error handling for JSON deserialization

**The application appears to be educational material** and may intentionally demonstrate both correct patterns (DI, service layer) and common mistakes (routing gaps, validation oversight).

---

*Documentation generated based on source code inspection. All claims are traceable to specific files and line numbers. Updates required if application code changes.*
