using Microsoft.AspNetCore.Mvc;
using HRManagement.Models;
using Microsoft.AspNetCore.Mvc.RazorPages;
using HRManagement.Models;
using HRManagement.Services;
using HRManagement.Models;

namespace HRManagement.Pages.Employees
{
    public class DeleteModel : PageModel
     {
        private readonly EmployeeService _employeeService;

        public DeleteModel(EmployeeService employeeService)
         {
             _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
         }

         [BindProperty]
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

        public IActionResult OnPost()
         {
             _employeeService.DeleteEmployee(Employee.Id);
            return RedirectToPage("Index");
         }
     }
}
