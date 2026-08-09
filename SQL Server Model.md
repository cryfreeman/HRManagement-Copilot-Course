# SQL Server Model

## Logical Model

### Entity Relationship Diagram

```mermaid
erDiagram
    EMPLOYEE ||--o{ TIME_ENTRY : "has"
    EMPLOYEE ||--o{ PAYROLL : "has"

    EMPLOYEE {
        int Id PK
        string FirstName
        string LastName
        string Position
        decimal Salary
    }

    TIME_ENTRY {
        int Id PK
        int EmployeeId FK
        DateTime Date
        decimal HoursWorked
    }

    PAYROLL {
        int Id PK
        int EmployeeId FK
        decimal BaseSalary
        decimal Bonus
        decimal Tax
        decimal NetSalary
    }
```

### Tables

#### Employees

| Column       | Type       | Constraints         |
|-------------|-----------|--------------------|
| Id           | int        | PK, Identity        |
| FirstName    | nvarchar   | Required, Max 100   |
| LastName     | nvarchar   | Required, Max 100   |
| Position     | nvarchar   | Required, Max 200   |
| Salary       | decimal    | Decimal(18,2)       |

#### TimeEntries

| Column       | Type       | Constraints         |
|-------------|-----------|--------------------|
| Id           | int        | PK, Identity        |
| EmployeeId   | int        | FK, Required        |
| Date         | datetime   | Required            |
| HoursWorked  | decimal    | Decimal(4,1)        |

#### Payroll

| Column       | Type       | Constraints         |
|-------------|-----------|--------------------|
| Id           | int        | PK, Identity        |
| EmployeeId   | int        | FK, Required        |
| BaseSalary   | decimal    | Decimal(18,2)       |
| Bonus        | decimal    | Decimal(18,2)       |
| Tax          | decimal    | Decimal(18,2)       |
| NetSalary    | decimal    | Computed            |

### Keys

- **Primary Keys**: `Id` in each table (Identity/Computed)
- **Foreign Keys**:
  - `TimeEntries.EmployeeId` → `Employees.Id`
  - `Payroll.EmployeeId` → `Employees.Id`

### Relationships

- `Employee` 1 → * `TimeEntry`
- `Employee` 1 → * `Payroll`

### Constraints

- `FirstName`, `LastName`, `Position` are required (NOT NULL)
- `Salary` must be ≥ 0
- `HoursWorked` must be ≥ 0 and ≤ 24
- `Bonus` is calculated as 10% of `Salary`
- `Tax` is calculated as 20% of `Salary`
- `NetSalary` is computed as `BaseSalary + Bonus - Tax`

### Indexes

| Index Name             | Table         | Columns                | Unique |
|-----------------------|--------------|-----------------------|--------|
| PK_Employees           | Employees     | Id                     | Yes     |
| PK_TimeEntries         | TimeEntries   | Id                     | Yes     |
| PK_Payroll             | Payroll       | Id                     | Yes     |
| IX_TimeEntries_EmployeeId | TimeEntries | EmployeeId         | No      |
| IX_Payroll_EmployeeId    | Payroll    | EmployeeId           | No      |

## Connection Strings

### Development Connection String

```json
{
    "ConnectionStrings": {
        "DefaultConnection": "${DB_CONNECTION_STRING}"
    }
}
```

For development, use Windows Authentication (`Trusted_Connection=True`) or a local SQL Server instance.

### LocalDB

For local development, SQL Server LocalDB can be used:

```json
{
    "ConnectionStrings": {
        "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=HRManagement;Trusted_Connection=True;"
    }
}
```

## Migrations

### Creating Migrations

```bash
# Add a new migration
dotnet ef migrations add AddEmployeeTable --project HRManagement --startup-project HRManagement

# Apply migrations to database
dotnet ef database update --project HRManagement --startup-project HRManagement
```

### Migration History

| Migration        | Description                     |
|-----------------|--------------------------------|
| InitialCreate    | Initial schema creation         |
| AddEmployeeTable | Add Employee table              |
| AddTimeEntry     | Add TimeEntry table             |
| AddPayroll       | Add Payroll table               |

## Seed/Import Process

### Seed Data

```csharp
// In DbContext.OnModelCreating
protected override void OnModelCreating(ModelBuilder modelBuilder)
{
    modelBuilder.Entity<Employee>().HasData(
        new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Developer", Salary = 75000 },
        new Employee { Id = 2, FirstName = "Jane", LastName = "Smith", Position = "Manager", Salary = 85000 }
    );
}
```

### Import Process

1. Export data from source system (CSV, JSON, etc.)
2. Validate data format and required fields
3. Import data using EF Core or Dapper
4. Verify import results and fix any errors

## Azure SQL Compatibility

### Azure SQL Database

- Compatible with Azure SQL Database (single database and managed instance)
- Supports Azure SQL Elastic Pool
- Compatible with Azure SQL Managed Instance

### Azure SQL Features

- Azure SQL Database Automatic Tuning
- Azure SQL Database Advanced Security
- Azure SQL Database Data Discovery & Classification
- Azure SQL Database Vulnerability Assessment

### Azure SQL Connection String

```json
{
    "ConnectionStrings": {
        "DefaultConnection": "Server=tcp:<server>.database.windows.net,1433;Initial Catalog=<database>;Persist Security Info=False;User Id=<user>;Password=<password>;MultipleResultSets=False;Encrypt=True;TrustServerCertificate=False;Connection Timeout=30;"
    }
}
```

> **Security Note**: Never commit passwords, connection strings with credentials, or machine-specific secrets to version control. Use Azure Key Vault or environment variables for production secrets.

### Azure SQL Deployment

1. Create Azure SQL Server
2. Create Azure SQL Database
3. Configure firewall rules
4. Apply migrations
5. Deploy to Azure App Service

### Azure SQL Performance

- Use Azure SQL Database Performance Tiers
- Use Azure SQL Database Elastic Pool for multiple databases
- Use Azure SQL Database Automatic Tuning for performance optimization

### Azure SQL High Availability

- Use Azure SQL Database Geo-Replication for disaster recovery
- Use Azure SQL Database Automatic Backup for backup and restore
- Use Azure SQL Database Point-in-Time Restore for recovery

## Security

### Azure Key Vault Integration

```csharp
// In Program.cs
builder.Configuration.AddAzureKeyVault(
    new Uri(builder.Configuration["KeyVaultUri"]),
    new DefaultAzureCredential());
```

### Azure SQL Security

- Use Azure SQL Database Transparent Data Encryption
- Use Azure SQL Database Advanced Security
- Use Azure SQL Database Data Discovery & Classification
- Use Azure SQL Database Vulnerability Assessment

### Azure SQL Auditing

- Use Azure SQL Database Auditing for audit logs
- Use Azure SQL Database Threat Detection for security threats
- Use Azure SQL Database Row Level Security for data access control

## Monitoring

### Azure Monitor

- Use Azure Monitor for Azure SQL Database
- Use Azure SQL Database Performance Insights
- Use Azure SQL Database Query Performance Insight

### Application Insights

- Use Application Insights for Azure SQL Database
- Use Application Insights Azure SQL Database Dependency
- Use Application Insights Azure SQL Database Transaction

## Backup and Recovery

### Azure SQL Backup

- Use Azure SQL Database Automatic Backup
- Use Azure SQL Database Point-in-Time Restore
- Use Azure SQL Database Geo-Replication for disaster recovery

### Azure SQL Recovery

- Use Azure SQL Database Restore
- Use Azure SQL Database Point-in-Time Restore
- Use Azure SQL Database Geo-Replication for disaster recovery

## Scaling

### Azure SQL Scaling

- Use Azure SQL Database Scale Up/Scale Down
- Use Azure SQL Database Elastic Pool for multiple databases

### Azure SQL Performance

- Use Azure SQL Database Performance Tiers
- Use Azure SQL Database Automatic Tuning for performance optimization

## Troubleshooting

### Common Issues

- Connection timeout: Check firewall rules and Azure SQL Server settings
- Authentication failure: Check credentials and Azure AD settings
- Performance issues: Check query performance and indexes

### Support

- Use Azure SQL Database Support for assistance
- Use Azure SQL Database Documentation for reference
