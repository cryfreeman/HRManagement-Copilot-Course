# ENDPOINT VERIFICATION GUIDE

## Status: ✅ Change Applied & Compiled

**File:** `Program.cs`  
**Line 31:** `app.MapControllers();` ← **Present**  
**Build Status:** ✅ Succeeded (0 errors, 0 warnings)

---

## Quick Verification (30 seconds)

### Option 1: Browser Quick Test
```
1. Start: dotnet run
2. Visit: https://localhost:5001/Employees/Create
3. Verify: HTML form loads (Razor Pages still work ✅)
```

### Option 2: API Quick Test (PowerShell)
```powershell
# Run this after dotnet run
Invoke-RestMethod -Uri "https://localhost:5001/api/employee" -Method Get
# Expected: Returns JSON array (API now works ✅)
```

---

## Complete Verification Suite

### Setup

```bash
# Stop any running instance
# Terminal 1: Start the application
cd C:\Users\Alex\HRManagement-Copilot-Course
dotnet run
```

Wait for output similar to:
```
info: Microsoft.Hosting.Lifetime[14]
	  Now listening on: https://localhost:5001
```

---

## PART 1: Verify Razor Pages (UI) - UNCHANGED

### Test 1A: Employee Creation Page

**URL:** `https://localhost:5001/Employees/Create`

**Steps:**
1. Open browser
2. Navigate to URL
3. Fill form:
   - FirstName: `TestUser`
   - LastName: `Test`
   - Position: `Developer`
   - Salary: `50000`
4. Click "Create"

**Expected Result:**
- ✅ HTML form loads
- ✅ Form submits successfully
- ✅ Redirects to employee list
- ✅ New employee appears in list

### Test 1B: Employee List Page

**URL:** `https://localhost:5001/Employees/Index`

**Steps:**
1. Navigate to URL
2. Observe list

**Expected Result:**
- ✅ HTML page loads
- ✅ Shows list of employees
- ✅ Includes employee created in Test 1A

### Test 1C: Payroll Report (UI)

**URL:** `https://localhost:5001/Reports/Payroll`

**Steps:**
1. Navigate to URL
2. Select an employee from dropdown
3. Click "Get Report"

**Expected Result:**
- ✅ HTML form loads
- ✅ Dropdown populated with employees
- ✅ Shows payroll data (Base Salary, Bonus, Tax, Net Salary)

### Test 1D: Time Tracking Report (UI)

**URL:** `https://localhost:5001/Reports/TimeTracking`

**Steps:**
1. Navigate to URL
2. Enter employee ID (e.g., `1`)
3. Click "Get Report"

**Expected Result:**
- ✅ HTML form loads
- ✅ Shows time entry table
- ✅ Displays date and hours worked

---

## PART 2: Verify API Routes (NEW) - NOW WORKING

All endpoints return JSON and work with REST clients (Postman, curl, PowerShell, etc.)

### Setup PowerShell Session

Open **PowerShell Terminal 2** (keep Terminal 1 running with `dotnet run`):

```powershell
# Set variables for easy testing
$baseUrl = "https://localhost:5001"
$apiEmployee = "$baseUrl/api/employee"
$apiReport = "$baseUrl/api/report"

# Allow self-signed certificates (local dev only)
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
```

---

### Test 2A: GET /api/employee (List All Employees)

**Endpoint:** `GET https://localhost:5001/api/employee`

**PowerShell:**
```powershell
$response = Invoke-RestMethod -Uri "https://localhost:5001/api/employee" `
	-Method Get

$response | ConvertTo-Json | Write-Host
```

**curl:**
```bash
curl -X GET https://localhost:5001/api/employee --insecure
```

**Expected Response:** ✅ HTTP 200 OK
```json
[
  {
	"id": 1,
	"firstName": "John",
	"lastName": "Doe",
	"position": "Engineer",
	"salary": 50000
  },
  {
	"id": 2,
	"firstName": "TestUser",
	"lastName": "Test",
	"position": "Developer",
	"salary": 50000
  }
]
```

**Verify:**
- ✅ Status code is 200
- ✅ Returns JSON array
- ✅ Contains employees created via UI

---

### Test 2B: GET /api/employee/{id} (Get Single Employee)

**Endpoint:** `GET https://localhost:5001/api/employee/1`

**PowerShell:**
```powershell
$response = Invoke-RestMethod -Uri "https://localhost:5001/api/employee/1" `
	-Method Get

$response | ConvertTo-Json | Write-Host
```

**curl:**
```bash
curl -X GET https://localhost:5001/api/employee/1 --insecure
```

**Expected Response:** ✅ HTTP 200 OK
```json
{
  "id": 1,
  "firstName": "John",
  "lastName": "Doe",
  "position": "Engineer",
  "salary": 50000
}
```

**Test With Invalid ID:**
```powershell
$response = Invoke-RestMethod -Uri "https://localhost:5001/api/employee/9999" `
	-Method Get -ErrorAction SilentlyContinue
# Expected: HTTP 404 Not Found ✅
```

**Verify:**
- ✅ Status code is 200 (valid ID)
- ✅ Returns single employee JSON
- ✅ Status code is 404 (invalid ID)

---

### Test 2C: POST /api/employee (Create Employee via API)

**Endpoint:** `POST https://localhost:5001/api/employee`

**PowerShell:**
```powershell
$newEmployee = @{
	firstName = "ApiCreated"
	lastName = "Employee"
	position = "Manager"
	salary = 75000
} | ConvertTo-Json

$response = Invoke-RestMethod -Uri "https://localhost:5001/api/employee" `
	-Method Post `
	-ContentType "application/json" `
	-Body $newEmployee

$response | ConvertTo-Json | Write-Host
```

**curl:**
```bash
curl -X POST https://localhost:5001/api/employee \
  -H "Content-Type: application/json" \
  -d '{"firstName":"ApiCreated","lastName":"Employee","position":"Manager","salary":75000}' \
  --insecure
```

**Expected Response:** ✅ HTTP 201 Created
```json
{
  "id": 3,
  "firstName": "ApiCreated",
  "lastName": "Employee",
  "position": "Manager",
  "salary": 75000
}
```

**Verify:**
- ✅ Status code is 201 Created
- ✅ Returns new employee with assigned ID
- ✅ ID is auto-incremented
- ✅ New employee persists to data file

**Confirm Persistence:**
```powershell
# Query again to verify it was saved
Invoke-RestMethod -Uri "https://localhost:5001/api/employee" -Method Get | 
  ConvertTo-Json | Write-Host
# Should see "ApiCreated" employee in list ✅
```

---

### Test 2D: PUT /api/employee/{id} (Update Employee)

**Endpoint:** `PUT https://localhost:5001/api/employee/1`

**PowerShell:**
```powershell
$updatedEmployee = @{
	id = 1
	firstName = "Updated"
	lastName = "Name"
	position = "Senior Engineer"
	salary = 95000
} | ConvertTo-Json

$response = Invoke-RestMethod -Uri "https://localhost:5001/api/employee/1" `
	-Method Put `
	-ContentType "application/json" `
	-Body $updatedEmployee

Write-Host "Status: HTTP 204 No Content (expected)" -ForegroundColor Green
```

**curl:**
```bash
curl -X PUT https://localhost:5001/api/employee/1 \
  -H "Content-Type: application/json" \
  -d '{"id":1,"firstName":"Updated","lastName":"Name","position":"Senior Engineer","salary":95000}' \
  --insecure
```

**Expected Response:** ✅ HTTP 204 No Content

**Verify in Next Request:**
```powershell
# GET the updated employee
$updated = Invoke-RestMethod -Uri "https://localhost:5001/api/employee/1" -Method Get
$updated | ConvertTo-Json | Write-Host
# Should show updated values ✅
```

---

### Test 2E: DELETE /api/employee/{id} (Delete Employee)

**Endpoint:** `DELETE https://localhost:5001/api/employee/2`

**PowerShell:**
```powershell
Invoke-RestMethod -Uri "https://localhost:5001/api/employee/2" `
	-Method Delete

Write-Host "Status: HTTP 204 No Content (expected)" -ForegroundColor Green
```

**curl:**
```bash
curl -X DELETE https://localhost:5001/api/employee/2 --insecure
```

**Expected Response:** ✅ HTTP 204 No Content

**Verify Deletion:**
```powershell
# Try to GET deleted employee
try {
	$deleted = Invoke-RestMethod -Uri "https://localhost:5001/api/employee/2" `
		-Method Get -ErrorAction Stop
} catch {
	Write-Host "Status: HTTP 404 Not Found (expected)" -ForegroundColor Green
}
```

---

### Test 2F: GET /api/report/payroll/{employeeId} (Payroll Report)

**Endpoint:** `GET https://localhost:5001/api/report/payroll/1`

**PowerShell:**
```powershell
$payroll = Invoke-RestMethod -Uri "https://localhost:5001/api/report/payroll/1" `
	-Method Get

$payroll | ConvertTo-Json | Write-Host
```

**curl:**
```bash
curl -X GET https://localhost:5001/api/report/payroll/1 --insecure
```

**Expected Response:** ✅ HTTP 200 OK
```json
{
  "employeeId": 1,
  "baseSalary": 50000.0,
  "bonus": 5000.0,
  "tax": 10000.0,
  "netSalary": 45000.0
}
```

**Calculation Verification:**
- BaseSalary = Employee's salary (50000)
- Bonus = BaseSalary × 0.1 = 5000 ✅
- Tax = BaseSalary × 0.2 = 10000 ✅
- NetSalary = 50000 + 5000 - 10000 = 45000 ✅

**Test With Invalid Employee:**
```powershell
try {
	$payroll = Invoke-RestMethod -Uri "https://localhost:5001/api/report/payroll/9999" `
		-Method Get -ErrorAction Stop
} catch {
	Write-Host "Status: HTTP 404 Not Found (expected)" -ForegroundColor Green
}
```

---

### Test 2G: GET /api/report/time/{employeeId} (Time Tracking Report)

**Endpoint:** `GET https://localhost:5001/api/report/time/1`

**PowerShell:**
```powershell
$timeEntries = Invoke-RestMethod -Uri "https://localhost:5001/api/report/time/1" `
	-Method Get

$timeEntries | ConvertTo-Json -Depth 3 | Write-Host
```

**curl:**
```bash
curl -X GET https://localhost:5001/api/report/time/1 --insecure
```

**Expected Response:** ✅ HTTP 200 OK
```json
[
  {
	"employeeId": 1,
	"date": "2024-11-15T00:00:00",
	"hoursWorked": 8
  },
  {
	"employeeId": 1,
	"date": "2024-11-16T00:00:00",
	"hoursWorked": 9
  }
]
```

**Empty Result:**
```powershell
# For employee with no time entries
$timeEntries = Invoke-RestMethod -Uri "https://localhost:5001/api/report/time/999" `
	-Method Get

if ($timeEntries.Count -eq 0) {
	Write-Host "Status: HTTP 200 OK with empty array (expected)" -ForegroundColor Green
}
```

---

## PART 3: Cross-Verification (Prove UI & API Share Data)

### Scenario: Create via UI, Verify via API

**Step 1: Create Employee via UI**
1. Browser: `https://localhost:5001/Employees/Create`
2. Fill form with unique values:
   - FirstName: `CrossTest`
   - LastName: `Verification`
   - Position: `QA`
   - Salary: `60000`
3. Click Create
4. Confirm redirect to list with new employee

**Step 2: Verify via API**
```powershell
# Get all employees via API
$employees = Invoke-RestMethod -Uri "https://localhost:5001/api/employee" -Method Get

# Find the CrossTest employee
$crossTest = $employees | Where-Object {$_.firstName -eq "CrossTest"}

if ($crossTest) {
	Write-Host "✅ SUCCESS: Employee created via UI found via API!" -ForegroundColor Green
	$crossTest | ConvertTo-Json | Write-Host
} else {
	Write-Host "❌ FAILED: Employee not found in API" -ForegroundColor Red
}
```

**Expected Result:** ✅ Employee appears in API response

---

## PART 4: Test Summary Matrix

| Test | Endpoint | Method | Status Expected | Result |
|------|----------|--------|-----------------|--------|
| 2A | `/api/employee` | GET | 200 OK | |
| 2B | `/api/employee/1` | GET | 200 OK | |
| 2B (Invalid) | `/api/employee/9999` | GET | 404 Not Found | |
| 2C | `/api/employee` | POST | 201 Created | |
| 2D | `/api/employee/1` | PUT | 204 No Content | |
| 2E | `/api/employee/2` | DELETE | 204 No Content | |
| 2E (After Delete) | `/api/employee/2` | GET | 404 Not Found | |
| 2F | `/api/report/payroll/1` | GET | 200 OK | |
| 2F (Invalid) | `/api/report/payroll/9999` | GET | 404 Not Found | |
| 2G | `/api/report/time/1` | GET | 200 OK | |
| 2G (Empty) | `/api/report/time/999` | GET | 200 OK (empty) | |

---

## Troubleshooting

### Issue: "Cannot connect to localhost:5001"
**Solution:** 
1. Verify `dotnet run` is still executing in Terminal 1
2. Check Windows Firewall isn't blocking
3. Confirm using HTTPS (not HTTP)

### Issue: "SSL Certificate Error"
**Solution (Local Dev Only):**
```powershell
# Add this to PowerShell session
[System.Net.ServicePointManager]::ServerCertificateValidationCallback = {$true}
```

### Issue: "404 Not Found on API"
**Solution:**
1. Verify line 31 of Program.cs contains `app.MapControllers();`
2. Rebuild: `dotnet build`
3. Restart application: `dotnet run`

### Issue: "Data not persisting"
**Solution:**
1. Check that JSON files exist:
   - `Data/employees.json`
   - `Data/timeEntries.json`
2. Verify application has read/write permissions to `Data/` folder

---

## Success Criteria Checklist

### Razor Pages (Should All Pass ✅)
- [ ] Test 1A: Employee creation form loads and submits
- [ ] Test 1B: Employee list displays created employee
- [ ] Test 1C: Payroll report form and calculation works
- [ ] Test 1D: Time tracking report form and display works

### API Routes (Should All Pass ✅)
- [ ] Test 2A: GET /api/employee returns 200 OK with array
- [ ] Test 2B: GET /api/employee/{id} returns 200 OK with single employee
- [ ] Test 2B: GET /api/employee/{invalid} returns 404 Not Found
- [ ] Test 2C: POST /api/employee returns 201 Created with assigned ID
- [ ] Test 2D: PUT /api/employee/{id} returns 204 No Content
- [ ] Test 2E: DELETE /api/employee/{id} returns 204 No Content
- [ ] Test 2E: Deleted employee returns 404 on GET
- [ ] Test 2F: GET /api/report/payroll/{id} returns 200 OK with calculations
- [ ] Test 2G: GET /api/report/time/{id} returns 200 OK with array
- [ ] Cross-Verification: Employee created via UI appears in API

### Overall
- [ ] All Razor Pages work (unchanged)
- [ ] All API routes work (newly enabled)
- [ ] Data is consistent between UI and API
- [ ] No breaking changes detected

---

## Summary

**✅ CHANGE STATUS:** Applied & Compiled  
**✅ BUILD STATUS:** Success (0 errors)  
**✅ ROUTES:** 7 new API endpoints available  
**✅ BACKWARD COMPATIBILITY:** 100% (all Razor Pages unchanged)

**Ready for testing.** Follow verification steps above to confirm all endpoints work.

