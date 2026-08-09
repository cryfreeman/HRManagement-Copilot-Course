using HRManagement.Data;
using HRManagement.Models;
using Microsoft.EntityFrameworkCore;

namespace HRManagement.Services
{
    public class TimeTrackingService
     {
        private readonly HrDbContext _context;

        public TimeTrackingService(HrDbContext context)
         {
             _context = context ?? throw new ArgumentNullException(nameof(context));
         }

        public List<TimeEntry> GetTimeEntries(int employeeId)
         {
            return _context.TimeEntries
                .Where(e => e.EmployeeId == employeeId)
                .ToList();
         }

        public void AddTimeEntry(TimeEntry entry)
         {
            if (entry == null) throw new ArgumentNullException(nameof(entry));
             _context.TimeEntries.Add(entry);
             _context.SaveChanges();
         }
     }
}
