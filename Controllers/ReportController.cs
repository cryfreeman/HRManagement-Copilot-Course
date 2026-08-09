using Microsoft.AspNetCore.Mvc;
using HRManagement.Models;
using HRManagement.Services;
using HRManagement.Models;

namespace HRManagement.Controllers
{
     [ApiController]
     [Route("api/[controller]")]
    public class ReportController : ControllerBase
     {
        private readonly EmployeeService _employeeService;
        private readonly PayrollService _payrollService;
        private readonly TimeTrackingService _timeTrackingService;

        public ReportController(EmployeeService employeeService, PayrollService payrollService, TimeTrackingService timeTrackingService)
         {
             _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
             _payrollService = payrollService ?? throw new ArgumentNullException(nameof(payrollService));
             _timeTrackingService = timeTrackingService ?? throw new ArgumentNullException(nameof(timeTrackingService));
         }

          [HttpGet("payroll/{employeeId}")]
        public IActionResult GetPayrollReport(int employeeId)
         {
            if (!_employeeService.TryGetEmployee(employeeId, out var employee))
              {
                return NotFound();
              }
            var payroll = _payrollService.CalculatePayroll(employee);
            return Ok(payroll);
         }

          [HttpGet("time/{employeeId}")]
        public IActionResult GetTimeTrackingReport(int employeeId)
         {
            var timeEntries = _timeTrackingService.GetTimeEntries(employeeId);
            return Ok(timeEntries);
         }
     }
}
