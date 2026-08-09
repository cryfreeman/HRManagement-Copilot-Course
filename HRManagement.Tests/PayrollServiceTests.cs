using HRManagement.Models;
using HRManagement.Services;
using System;
using Xunit;

namespace HRManagement.Tests
{
    /// <summary>
    /// Tests for PayrollService covering payroll calculations, edge cases,
    /// null handling, and decimal precision.
    /// </summary>
    public class PayrollServiceTests
    {
        /// <summary>
        /// PayrollService constructor does not throw (stateless singleton).
        /// </summary>
        [Fact]
        public void PayrollService_Constructor_DoesNotThrow()
        {
            Assert.NotNull(new PayrollService());
        }

        /// <summary>
        /// CalculatePayroll with valid employee returns correct base salary, bonus, tax, and net salary.
        /// </summary>
        [Fact]
        public void CalculatePayroll_ValidEmployee_ReturnsCorrectValues()
        {
            // Arrange
            var employee = new Employee { Id = 1, FirstName = "John", LastName = "Doe", Position = "Developer", Salary = 10000m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(1, payroll.EmployeeId);
            Assert.Equal(10000m, payroll.BaseSalary);
            Assert.Equal(1000m, payroll.Bonus); // 10% of 10000
            Assert.Equal(2000m, payroll.Tax); // 20% of 10000
            Assert.Equal(9000m, payroll.NetSalary); // 10000 + 1000 - 2000
        }

        /// <summary>
        /// CalculatePayroll with zero salary returns all zeros.
        /// </summary>
        [Fact]
        public void CalculatePayroll_ZeroSalary_ReturnsAllZeros()
        {
            // Arrange
            var employee = new Employee { Id = 1, Salary = 0m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(1, payroll.EmployeeId);
            Assert.Equal(0m, payroll.BaseSalary);
            Assert.Equal(0m, payroll.Bonus);
            Assert.Equal(0m, payroll.Tax);
            Assert.Equal(0m, payroll.NetSalary);
        }

        /// <summary>
        /// CalculatePayroll with null employee throws ArgumentNullException.
        /// </summary>
        [Fact]
        public void CalculatePayroll_NullEmployee_ThrowsArgumentNullException()
        {
            // Arrange
            var service = new PayrollService();

            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => service.CalculatePayroll(null));
        }

        /// <summary>
        /// CalculatePayroll with zero Id returns correct values.
        /// </summary>
        [Fact]
        public void CalculatePayroll_ZeroId_ReturnsCorrectValues()
        {
            // Arrange
            var employee = new Employee { Id = 0, Salary = 5000m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(0, payroll.EmployeeId);
            Assert.Equal(5000m, payroll.BaseSalary);
            Assert.Equal(500m, payroll.Bonus);
            Assert.Equal(1000m, payroll.Tax);
            Assert.Equal(4500m, payroll.NetSalary);
        }

        /// <summary>
        /// CalculatePayroll with negative Id returns correct values.
        /// </summary>
        [Fact]
        public void CalculatePayroll_NegativeId_ReturnsCorrectValues()
        {
            // Arrange
            var employee = new Employee { Id = -1, Salary = 5000m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(-1, payroll.EmployeeId);
            Assert.Equal(5000m, payroll.BaseSalary);
        }

        /// <summary>
        /// CalculatePayroll with empty string properties returns correct values.
        /// </summary>
        [Fact]
        public void CalculatePayroll_EmptyStringProperties_ReturnsCorrectValues()
        {
            // Arrange
            var employee = new Employee { Id = 1, FirstName = "", LastName = "", Position = "", Salary = 5000m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(5000m, payroll.BaseSalary);
            Assert.Equal(500m, payroll.Bonus);
            Assert.Equal(1000m, payroll.Tax);
            Assert.Equal(4500m, payroll.NetSalary);
        }

        /// <summary>
        /// CalculatePayroll with null string properties returns correct values.
        /// </summary>
        [Fact]
        public void CalculatePayroll_NullStringProperties_ReturnsCorrectValues()
        {
            // Arrange
            var employee = new Employee { Id = 1, FirstName = null, LastName = null, Position = null, Salary = 5000m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(5000m, payroll.BaseSalary);
            Assert.Equal(500m, payroll.Bonus);
            Assert.Equal(1000m, payroll.Tax);
            Assert.Equal(4500m, payroll.NetSalary);
        }

        /// <summary>
        /// CalculatePayroll with decimal precision returns correct rounded values.
        /// </summary>
        [Fact]
        public void CalculatePayroll_DecimalPrecision_ReturnsCorrectRoundedValues()
        {
            // Arrange
            var employee = new Employee { Id = 1, Salary = 100.55m };
            var service = new PayrollService();

            // Act
            var payroll = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(100.55m, payroll.BaseSalary);
            Assert.Equal(10.055m, payroll.Bonus);
            Assert.Equal(20.11m, payroll.Tax); // 20% of 100.55 = 20.11 (rounded)
            Assert.Equal(90.495m, payroll.NetSalary);
        }

        /// <summary>
        /// Multiple calls to CalculatePayroll with same employee return same results (stateless).
        /// </summary>
        [Fact]
        public void CalculatePayroll_MultipleCalls_ReturnsConsistentResults()
        {
            // Arrange
            var employee = new Employee { Id = 1, Salary = 10000m };
            var service = new PayrollService();

            // Act
            var payroll1 = service.CalculatePayroll(employee);
            var payroll2 = service.CalculatePayroll(employee);
            var payroll3 = service.CalculatePayroll(employee);

            // Assert
            Assert.Equal(payroll1.BaseSalary, payroll2.BaseSalary);
            Assert.Equal(payroll1.BaseSalary, payroll3.BaseSalary);
            Assert.Equal(payroll1.Bonus, payroll2.Bonus);
            Assert.Equal(payroll1.Tax, payroll3.Tax);
            Assert.Equal(payroll1.NetSalary, payroll2.NetSalary);
        }
    }
}
