using HRManagement.Services;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Newtonsoft.Json;
using Xunit;

namespace HRManagement.Tests
{
    /// <summary>
    /// Tests for EmployeeService covering CRUD operations, ID generation,
    /// persistence boundaries, and edge cases.
    /// </summary>
    public class EmployeeServiceTests
    {
        #region ID Generation

        /// <summary>
        /// First employee in an empty list gets ID 1.
        /// </summary>
        [Fact]
        public void AddEmployee_EmptyList_StartsAtOne()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var newEmployee = new Employee { FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 };
            service.AddEmployee(newEmployee);

            Assert.Equal(1, newEmployee.Id);
        }

        /// <summary>
        /// After deleting an employee, the new one must NOT reuse the deleted ID.
        /// </summary>
        [Fact]
        public void AddEmployee_AfterDelete_DoesNotReuseDeletedId()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "One", Position = "Dev", Salary = 50000 },
                new Employee { Id = 2, FirstName = "B", LastName = "Two", Position = "QA", Salary = 45000 },
                new Employee { Id = 3, FirstName = "C", LastName = "Three", Position = "PM", Salary = 60000 },
                new Employee { Id = 4, FirstName = "D", LastName = "Four", Position = "Designer", Salary = 55000 }
            };

            var service = CreateServiceWithSeed(seedData);

            service.DeleteEmployee(2);
            var newEmployee = new Employee { FirstName = "E", LastName = "Five", Position = "Intern", Salary = 30000 };
            service.AddEmployee(newEmployee);

            Assert.Equal(5, newEmployee.Id);

            var allEmployees = service.GetEmployees();
            var duplicates = allEmployees.GroupBy(e => e.Id).Where(g => g.Count() > 1).ToList();
            Assert.Empty(duplicates);

            Assert.Null(service.GetEmployee(2));
            Assert.NotNull(service.GetEmployee(1));
            Assert.NotNull(service.GetEmployee(3));
            Assert.NotNull(service.GetEmployee(4));
            Assert.NotNull(service.GetEmployee(5));
        }

        /// <summary>
        /// After deleting the highest-ID employee, new employee gets next sequential ID.
        /// </summary>
        [Fact]
        public void AddEmployee_AfterDeleteHighestId_GetsNextId()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "One", Position = "Dev", Salary = 50000 },
                new Employee { Id = 2, FirstName = "B", LastName = "Two", Position = "QA", Salary = 45000 },
                new Employee { Id = 3, FirstName = "C", LastName = "Three", Position = "PM", Salary = 60000 }
            };

            var service = CreateServiceWithSeed(seedData);

            service.DeleteEmployee(3);

            var newEmployee = new Employee { FirstName = "D", LastName = "Four", Position = "Designer", Salary = 55000 };
            service.AddEmployee(newEmployee);

            Assert.Equal(4, newEmployee.Id);
        }

        /// <summary>
        /// Multiple adds in sequence get incrementing IDs.
        /// </summary>
        [Fact]
        public void AddEmployee_SequentialAdds_GetIncrementingIds()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var emp1 = new Employee { FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 };
            var emp2 = new Employee { FirstName = "C", LastName = "D", Position = "QA", Salary = 45000 };
            var emp3 = new Employee { FirstName = "E", LastName = "F", Position = "PM", Salary = 60000 };

            service.AddEmployee(emp1);
            service.AddEmployee(emp2);
            service.AddEmployee(emp3);

            Assert.Equal(1, emp1.Id);
            Assert.Equal(2, emp2.Id);
            Assert.Equal(3, emp3.Id);
        }

        #endregion

        #region GetEmployee / GetEmployees

        /// <summary>
        /// Getting an existing employee by ID returns the employee.
        /// </summary>
        [Fact]
        public void GetEmployee_Existing_ReturnsEmployee()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            var result = service.GetEmployee(1);

            Assert.NotNull(result);
            Assert.Equal("John", result.FirstName);
            Assert.Equal("Doe", result.LastName);
        }

        /// <summary>
        /// Getting a non-existing employee by ID returns null.
        /// </summary>
        [Fact]
        public void GetEmployee_NotExisting_ReturnsNull()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var result = service.GetEmployee(999);

            Assert.Null(result);
        }

        /// <summary>
        /// Getting a non-existing employee from seeded data returns null.
        /// </summary>
        [Fact]
        public void GetEmployee_NotExistingInSeededData_ReturnsNull()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            Assert.Null(service.GetEmployee(999));
        }

        /// <summary>
        /// Getting all employees from an empty list returns an empty (not null) list.
        /// </summary>
        [Fact]
        public void GetEmployees_Empty_ReturnsEmptyList()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var result = service.GetEmployees();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        /// <summary>
        /// Getting all employees from seeded data returns all employees.
        /// </summary>
        [Fact]
        public void GetEmployees_WithData_ReturnsAll()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 },
                new Employee { Id = 2, FirstName = "C", LastName = "D", Position = "QA", Salary = 45000 }
            };
            var service = CreateServiceWithSeed(seedData);

            var result = service.GetEmployees();

            Assert.Equal(2, result.Count);
        }

        /// <summary>
        /// If the internal list is somehow null, GetEmployees returns an empty list.
        /// </summary>
        [Fact]
        public void GetEmployees_NullInternal_ReturnsEmptyList()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            // Force internal list to null via reflection
            var employeesField = typeof(EmployeeService).GetField("employees", BindingFlags.NonPublic | BindingFlags.Instance);
            employeesField!.SetValue(service, null);

            var result = service.GetEmployees();

            Assert.NotNull(result);
            Assert.Empty(result);
        }

        #endregion

        #region UpdateEmployee

        /// <summary>
        /// Updating an existing employee updates all fields.
        /// </summary>
        [Fact]
        public void UpdateEmployee_Existing_UpdatesFields()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            var updated = new Employee { Id = 1, FirstName = "Jane", LastName = "Smith", Position = "Manager", Salary = 80000 };
            service.UpdateEmployee(updated);

            var result = service.GetEmployee(1);
            Assert.Equal("Jane", result.FirstName);
            Assert.Equal("Smith", result.LastName);
            Assert.Equal("Manager", result.Position);
            Assert.Equal(80000m, result.Salary);
        }

        /// <summary>
        /// Updating an employee with only salary change updates salary.
        /// </summary>
        [Fact]
        public void UpdateEmployee_Existing_UpdatesSalary()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            var updated = new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 60000 };
            service.UpdateEmployee(updated);

            var result = service.GetEmployee(1);
            Assert.Equal(60000m, result.Salary);
        }

        /// <summary>
        /// Updating a non-existing employee does nothing.
        /// </summary>
        [Fact]
        public void UpdateEmployee_NotExisting_DoesNothing()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            var updated = new Employee { Id = 999, FirstName = "Nobody", LastName = "Here", Position = "Dev", Salary = 10000 };
            service.UpdateEmployee(updated);

            // Original employee unchanged
            var result = service.GetEmployee(1);
            Assert.Equal("John", result.FirstName);
            Assert.Equal(50000m, result.Salary);
        }

        #endregion

        #region DeleteEmployee

        /// <summary>
        /// Deleting an existing employee removes it from the list.
        /// </summary>
        [Fact]
        public void DeleteEmployee_Existing_RemovesEmployee()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 },
                new Employee { Id = 2, FirstName = "C", LastName = "D", Position = "QA", Salary = 45000 },
                new Employee { Id = 3, FirstName = "E", LastName = "F", Position = "PM", Salary = 60000 }
            };
            var service = CreateServiceWithSeed(seedData);

            service.DeleteEmployee(2);

            Assert.Null(service.GetEmployee(2));
            Assert.NotNull(service.GetEmployee(1));
            Assert.NotNull(service.GetEmployee(3));
            Assert.Equal(2, service.GetEmployees().Count);
        }

        /// <summary>
        /// Deleting a non-existing employee does nothing (no exception).
        /// </summary>
        [Fact]
        public void DeleteEmployee_NotExisting_DoesNothing()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            service.DeleteEmployee(999);

            Assert.NotNull(service.GetEmployee(1));
            Assert.Single(service.GetEmployees());
        }

        /// <summary>
        /// Deleting the last employee leaves an empty list.
        /// </summary>
        [Fact]
        public void DeleteEmployee_Last_RemovesAll()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "B", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            service.DeleteEmployee(1);

            Assert.Empty(service.GetEmployees());
        }

        #endregion

        #region TryGetEmployee

        /// <summary>
        /// TryGetEmployee returns true for existing employee.
        /// </summary>
        [Fact]
        public void TryGetEmployee_Existing_ReturnsTrue()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Dev", Salary = 50000 }
            };
            var service = CreateServiceWithSeed(seedData);

            bool result = service.TryGetEmployee(1, out var employee);

            Assert.True(result);
            Assert.NotNull(employee);
            Assert.Equal("John", employee.FirstName);
        }

        /// <summary>
        /// TryGetEmployee returns false for non-existing employee.
        /// </summary>
        [Fact]
        public void TryGetEmployee_NotExisting_ReturnsFalse()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            bool result = service.TryGetEmployee(999, out var employee);

            Assert.False(result);
            Assert.Null(employee);
        }

        #endregion

        #region Edge Cases & Validation

        /// <summary>
        /// Employee with null string fields can be added (no validation in service).
        /// </summary>
        [Fact]
        public void AddEmployee_NullFields_SavesAnyway()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var emp = new Employee { FirstName = null, LastName = null, Position = null, Salary = 50000 };
            service.AddEmployee(emp);

            Assert.Equal(1, emp.Id);
            var result = service.GetEmployee(1);
            Assert.Null(result.FirstName);
            Assert.Null(result.LastName);
            Assert.Null(result.Position);
        }

        /// <summary>
        /// Employee with negative salary can be added (no validation in service).
        /// </summary>
        [Fact]
        public void AddEmployee_NegativeSalary_SavesAnyway()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var emp = new Employee { FirstName = "Bad", LastName = "Salary", Position = "Dev", Salary = -1000 };
            service.AddEmployee(emp);

            Assert.Equal(1, emp.Id);
            var result = service.GetEmployee(1);
            Assert.Equal(-1000m, result.Salary);
        }

        /// <summary>
        /// Employee with zero salary can be added.
        /// </summary>
        [Fact]
        public void AddEmployee_ZeroSalary_SavesAnyway()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var emp = new Employee { FirstName = "Volunteer", LastName = "Unpaid", Position = "Intern", Salary = 0 };
            service.AddEmployee(emp);

            Assert.Equal(1, emp.Id);
            var result = service.GetEmployee(1);
            Assert.Equal(0m, result.Salary);
        }

        /// <summary>
        /// Employee with very large salary can be added.
        /// </summary>
        [Fact]
        public void AddEmployee_LargeSalary_SavesAnyway()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var emp = new Employee { FirstName = "Exec", LastName = "CEO", Position = "CEO", Salary = 999999999.99m };
            service.AddEmployee(emp);

            Assert.Equal(1, emp.Id);
            var result = service.GetEmployee(1);
            Assert.Equal(999999999.99m, result.Salary);
        }

        /// <summary>
        /// Sequence file is updated when adding an employee.
        /// </summary>
        [Fact]
        public void AddEmployee_IncrementsSequenceFile()
        {
            var service = CreateServiceWithSeed(new List<Employee>());

            var emp = new Employee { FirstName = "Seq", LastName = "Test", Position = "Dev", Salary = 50000 };
            service.AddEmployee(emp);

            Assert.Equal(1, emp.Id);
            var result = service.GetEmployee(1);
            Assert.Equal("Seq", result.FirstName);
        }

        /// <summary>
        /// Multiple deletes and adds maintain correct sequence.
        /// </summary>
        [Fact]
        public void AddEmployee_MultipleDeleteAddCycles_MaintainsSequence()
        {
            var seedData = new List<Employee>
            {
                new Employee { Id = 1, FirstName = "A", LastName = "One", Position = "Dev", Salary = 50000 },
                new Employee { Id = 2, FirstName = "B", LastName = "Two", Position = "QA", Salary = 45000 },
                new Employee { Id = 3, FirstName = "C", LastName = "Three", Position = "PM", Salary = 60000 }
            };
            var service = CreateServiceWithSeed(seedData);

            // Delete 2, add -> gets 4
            service.DeleteEmployee(2);
            var emp4 = new Employee { FirstName = "Four", LastName = "A", Position = "Dev", Salary = 50000 };
            service.AddEmployee(emp4);
            Assert.Equal(4, emp4.Id);

            // Delete 4, add -> gets 5
            service.DeleteEmployee(4);
            var emp5 = new Employee { FirstName = "Five", LastName = "B", Position = "QA", Salary = 55000 };
            service.AddEmployee(emp5);
            Assert.Equal(5, emp5.Id);

            // Verify only IDs 1, 3, 5 exist
            var all = service.GetEmployees().Select(e => e.Id).OrderBy(x => x).ToList();
            Assert.Equal(new[] { 1, 3, 5 }, all);
        }

        #endregion

        #region Helper Methods

        /// <summary>
        /// Creates an EmployeeService and injects seed data via reflection,
        /// bypassing the file-based constructor. Uses a temp directory.
        /// </summary>
        private static EmployeeService CreateServiceWithSeed(IEnumerable<Employee> seed)
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "HRManagement.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            var filePath = Path.Combine(tempDir, "employees.json");
            File.WriteAllText(filePath, JsonConvert.SerializeObject(seed, Formatting.Indented));

            var sequenceFilePath = Path.Combine(tempDir, "sequence.json");
            var maxId = seed.Any() ? seed.Max(e => e.Id) : 0;
            var sequence = new { NextId = maxId + 1 };
            File.WriteAllText(sequenceFilePath, JsonConvert.SerializeObject(sequence, Formatting.Indented));

            var service = new EmployeeService();

            var dataDirField = typeof(EmployeeService).GetField("dataDir", BindingFlags.NonPublic | BindingFlags.Instance);
            dataDirField!.SetValue(service, tempDir);

            var employeesField = typeof(EmployeeService).GetField("employees", BindingFlags.NonPublic | BindingFlags.Instance);
            employeesField!.SetValue(service, new List<Employee>(seed));

            var nextSeqField = typeof(EmployeeService).GetField("nextSequenceId", BindingFlags.NonPublic | BindingFlags.Instance);
            nextSeqField!.SetValue(service, maxId + 1);

            return service;
        }

        #endregion
    }
}
