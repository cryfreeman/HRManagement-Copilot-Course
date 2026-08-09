using HRManagement.Data;
using HRManagement.Models;

namespace HRManagement.Services
{
    public class EmployeeService
    {
        private readonly HrDbContext _context;

        public EmployeeService(HrDbContext context)
        {
            _context = context ?? throw new ArgumentNullException(nameof(context));
        }

        public List<Employee> GetEmployees()
        {
            return _context.Employees.ToList();
        }

        public Employee? GetEmployee(int id)
        {
            return _context.Employees.Find(id);
        }

        public void AddEmployee(Employee employee)
        {
            if (employee == null) throw new ArgumentNullException(nameof(employee));
            _context.Employees.Add(employee);
            _context.SaveChanges();
        }

        public void UpdateEmployee(Employee updatedEmployee)
        {
            if (updatedEmployee == null) throw new ArgumentNullException(nameof(updatedEmployee));
            var existing = _context.Employees.Find(updatedEmployee.Id);
            if (existing == null) return;
            existing.FirstName = updatedEmployee.FirstName;
            existing.LastName = updatedEmployee.LastName;
            existing.Position = updatedEmployee.Position;
            existing.Salary = updatedEmployee.Salary;
            _context.SaveChanges();
        }

        public void DeleteEmployee(int id)
        {
            var employee = _context.Employees.Find(id);
            if (employee == null) return;
            _context.Employees.Remove(employee);
            _context.SaveChanges();
        }

        public bool TryGetEmployee(int id, out Employee? employee)
        {
            employee = _context.Employees.Find(id);
            return employee != null;
        }
    }
}
