# Registration vs. Mapping: Visual Summary

## High-Level Diagram

```
APPLICATION STARTUP SEQUENCE
=============================

Step 1: BUILD BUILDER
┌─────────────────────────────────────────────────────────┐
│ var builder = WebApplication.CreateBuilder(args);       │
└─────────────────────────────────────────────────────────┘
						↓

Step 2: SERVICE REGISTRATION (DI Setup)
┌─────────────────────────────────────────────────────────┐
│ builder.Services.AddRazorPages();           ✅ Line 9   │
│ builder.Services.AddControllers();          ✅ Line 10  │
│ builder.Services.AddSingleton<...>();      ✅ Lines 11-13
│                                                          │
│ Result: DI Container ready with:                        │
│  - Razor Pages framework                                │
│  - Controllers framework                                │
│  - 3 singleton services                                 │
└─────────────────────────────────────────────────────────┘
						↓

Step 3: BUILD APP
┌─────────────────────────────────────────────────────────┐
│ var app = builder.Build();                 Line 16      │
│                                                          │
│ EmployeeService loads Data/employees.json  (startup)    │
│ TimeTrackingService loads Data/timeEnt...  (startup)    │
└─────────────────────────────────────────────────────────┘
						↓

Step 4: CONFIGURE MIDDLEWARE PIPELINE
┌─────────────────────────────────────────────────────────┐
│ app.UseHttpsRedirection();                 Line 23      │
│ app.UseStaticFiles();                      Line 24      │
│ app.UseRouting();  ← Enable routing        Line 26      │
│ app.UseAuthorization();                    Line 28      │
└─────────────────────────────────────────────────────────┘
						↓

Step 5: ROUTE MAPPING (This is where the problem is!)
┌─────────────────────────────────────────────────────────┐
│ app.MapRazorPages();           ✅ Line 30                │
│                                                          │
│ app.MapControllers();          ❌ MISSING!              │
│                                (should be between        │
│                                 Lines 30-31)            │
│                                                          │
│ app.Run();                         Line 31               │
└─────────────────────────────────────────────────────────┘
						↓

Step 6: APPLICATION RUNNING
┌─────────────────────────────────────────────────────────┐
│ HTTP Request arrives                                    │
│                                                          │
│ If URL is /Employees/* or /Reports/*:                  │
│   ✅ Route found (mapped at Step 5)                     │
│   ✅ Page handler executes                              │
│   ✅ Services injected from DI container                │
│   ✅ Response returned                                  │
│                                                          │
│ If URL is /api/*:                                       │
│   ❌ Route NOT found (never mapped at Step 5)           │
│   ❌ 404 Not Found returned                             │
│   ❌ Controller never instantiated                      │
│   ❌ Services not injected (no handler to inject to)    │
└─────────────────────────────────────────────────────────┘
```

---

## Side-by-Side Comparison

### RAZOR PAGES FLOW (✅ Works)

```
Program.cs Line 9          DI Container              Razor Page Request
─────────────────────────  ────────────────────      ──────────────────
AddRazorPages()
	 │
	 ├─→ Framework         MapRazorPages() at           GET /Employees/
	 │   registered        Line 30                       Create
	 │                            │
	 └─→ Available for             ├─→ HTTP Pipeline
		route mapping              │   Route Resolution
								   │
								   ├─→ ✅ MATCH FOUND
								   │   (/Employees/Create)
								   │
								   ├─→ Execute:
								   │   CreateModel.OnPost()
								   │
								   ├─→ CreateModel
								   │   Constructor needs
					DI Container    │   EmployeeService
					─────────────   │
AddSingleton<Employee...>           ├─→ DI resolves
(Line 11)                           │   (provides singleton)
	 │
	 └─→ Instance provided for      ├─→ Method executes
		constructor injection        │   with service
								   │
								   ├─→ Handle form
								   │   submission
								   │
								   ├─→ Response
								   │   HTML
								   │
								   └─→ 200 OK ✅
```

### API CONTROLLER FLOW (❌ Broken)

```
Program.cs Line 10         DI Container              API Request
──────────────────────────  ───────────────────      ──────────────
AddControllers()
	 │
	 ├─→ Framework         ❌ NO MapControllers()    POST /api/
	 │   registered                                   employee
	 │                            │
	 └─→ Available for            ├─→ HTTP Pipeline
		route mapping             │   Route Resolution
		(but never used!)         │
								  ├─→ ❌ NO MATCH FOUND
					DI Container   │   (MapControllers()
					──────────     │    never called)
AddSingleton<Employee...>         │
(Lines 11-13)                     ├─→ ❌ NO HANDLER
	 │                            │   (endpoint not mapped)
	 └─→ Instance exists BUT      │
		never requested           ├─→ No controller
		(no handler to use it)    │   instantiation
								  │   (no need for it)
								  │
								  ├─→ No DI resolution
								  │   (no place to inject)
								  │
								  ├─→ Response
								  │   404 Not Found
								  │
								  └─→ 404 ❌
```

---

## Code Location Reference

### What This Application DOES Have

```
Program.cs
──────────
  9:  builder.Services.AddRazorPages();          ✅ Razor framework registered
 10:  builder.Services.AddControllers();         ✅ Controller framework registered
 11:  builder.Services.AddSingleton<EmployeeService>();        ✅ Service registered
 12:  builder.Services.AddSingleton<PayrollService>();         ✅ Service registered
 13:  builder.Services.AddSingleton<TimeTrackingService>();    ✅ Service registered
 26:  app.UseRouting();                          ✅ Routing enabled
 30:  app.MapRazorPages();                       ✅ Routes mapped for Razor Pages
 31:  app.Run();                                 ✅ Application starts
```

### What This Application IS MISSING

```
Program.cs
──────────
Between lines 30-31, it should have:

	31:  app.MapControllers();                   ❌ MISSING!

This single line would:
  • Tell routing system to map all controller routes
  • Resolve /api/employee, /api/report/*, etc.
  • Enable dependency injection for controllers
  • Allow REST API to work
```

---

## Service Injected Successfully?

### ONLY IF HANDLER EXISTS

```
Injection Chain:
────────────────

Program.cs:11  AddSingleton<EmployeeService>()
					↓
				DI Container
				has instance
					↓
			  [Handler exists?]
					↓
			  ┌─────┴──────┐
			  │             │
		 ✅ YES         ❌ NO
			  │             │
		 EmployeeService    Service
		 injected into      never
		 constructor        requested
			  │             │
		 Creates field      No impact
	_employeeService        on DI
			  │             │
		 Method uses        N/A
			  it             
			  │
		 ✅ Works


FOR RAZOR PAGES:          FOR CONTROLLERS:
──────────────            ───────────────
✅ Handler exists         ❌ Handler never created
   (Page route mapped)        (Route never mapped)
✅ Constructor called     ❌ Constructor never called
✅ Service injected       ❌ Service not needed (no handler)
✅ Method executes        ❌ Method never reached
```

---

## The Critical Missing Link

```
Current State:
───────────────

BEFORE MapRazorPages():
  Routes: ∅ (empty)

AFTER MapRazorPages():
  Routes: {
	/Employees/Create,
	/Employees/Index,
	/Reports/Payroll,
	/Reports/TimeTracking,
	...
  }

NEVER IN THIS APP:
  × app.MapControllers();

AS A RESULT:
  Routes: Still don't include /api/* endpoints

  Missing endpoints: {
	GET  /api/employee,
	GET  /api/employee/{id},
	POST /api/employee,
	PUT  /api/employee/{id},
	DELETE /api/employee/{id},
	GET  /api/report/payroll/{id},
	GET  /api/report/time/{id}
  }


Expected State (if MapControllers() existed):
──────────────────────────────────────────────

AFTER MapRazorPages():
  Routes: {
	/Employees/Create,
	/Employees/Index,
	/Reports/Payroll,
	/Reports/TimeTracking,
	...
  }

AFTER MapControllers() (proposed):
  Routes: {
	[previous routes above]
	GET  /api/employee,
	GET  /api/employee/{id},
	POST /api/employee,
	PUT  /api/employee/{id},
	DELETE /api/employee/{id},
	GET  /api/report/payroll/{id},
	GET  /api/report/time/{id}
  }
```

---

## Summary: The Exact Problem

| Component | Question | Answer | Evidence |
|-----------|----------|--------|----------|
| **Services** | Are they registered? | ✅ YES | Program.cs Lines 11-13 |
| **Razor Pages** | Are they registered? | ✅ YES | Program.cs Line 9 |
| **Razor Pages** | Are routes mapped? | ✅ YES | Program.cs Line 30 |
| **Controllers** | Are they registered? | ✅ YES | Program.cs Line 10 |
| **Controllers** | Are routes mapped? | ❌ NO | Missing `app.MapControllers()` |
| **Result** | Do Razor routes work? | ✅ YES | All page URLs work |
| **Result** | Do API routes work? | ❌ NO | All /api/* return 404 |

---

*This diagram and reference guide summarize the findings in SERVICE_REGISTRATION_ANALYSIS.md*

