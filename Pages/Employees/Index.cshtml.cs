using Microsoft.AspNetCore.Mvc.RazorPages;
using HRManagement.Models;
using HRManagement.Services;
using HRManagement.Models;
using System.Collections.Generic;
using HRManagement.Models;

namespace HRManagement.Pages.Employees
{
    public class IndexModel : PageModel
    {
        private readonly EmployeeService _employeeService;

        public IndexModel(EmployeeService employeeService)
        {
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
            Employees = new List<Employee>(); // Initialize the property
        }

        public List<Employee> Employees { get; set; }

        public void OnGet()
        {
            Employees = _employeeService.GetEmployees();
        }
    }
}