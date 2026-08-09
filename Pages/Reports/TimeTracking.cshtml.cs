using Microsoft.AspNetCore.Mvc.RazorPages;
using HRManagement.Models;
using HRManagement.Services;
using HRManagement.Models;
using System.Collections.Generic;
using HRManagement.Models;

namespace HRManagement.Pages.Reports
{
    public class TimeTrackingModel : PageModel
    {
        private readonly TimeTrackingService _timeTrackingService;
        private readonly EmployeeService _employeeService;

        public TimeTrackingModel(TimeTrackingService timeTrackingService, EmployeeService employeeService)
        {
            _timeTrackingService = timeTrackingService ?? throw new ArgumentNullException(nameof(timeTrackingService));
            _employeeService = employeeService ?? throw new ArgumentNullException(nameof(employeeService));
        }

        public List<TimeEntry> TimeEntries { get; set; }
        public int? EmployeeId { get; set; }

        public void OnGet(int? employeeId)
        {
            EmployeeId = employeeId;
            if (employeeId.HasValue)
            {
                TimeEntries = _timeTrackingService.GetTimeEntries(employeeId.Value).ToList();
            }
        }
    }
}