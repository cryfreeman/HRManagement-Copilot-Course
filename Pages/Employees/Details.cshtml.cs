using Microsoft.AspNetCore.Mvc;
using HRManagement.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HRManagement.Models;
using HRManagement.Services;
using HRManagement.Models;

namespace HRManagement.Pages.Employees
{
    public class DetailsModel : PageModel
     {
        private readonly EmployeeService _employeeService;

        public DetailsModel(EmployeeService employeeService)
         {
             _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
         }

        public Employee Employee { get; set; }

        public IActionResult OnGet(int id)
         {
            if (!_employeeService.TryGetEmployee(id, out Employee? employee))
              {
                return NotFound();
              }
            Employee = employee;
            return Page();
         }
     }
}
