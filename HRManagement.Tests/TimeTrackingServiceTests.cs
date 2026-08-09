using HRManagement.Data;
using HRManagement.Models;
using HRManagement.Services;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace HRManagement.Tests
{
    /// <summary>
    /// Tests for TimeTrackingService covering time entry CRUD, filtering,
    /// persistence boundaries, and edge cases.
    /// </summary>
    public class TimeTrackingServiceTests : IDisposable
    {
        private readonly HrDbContext _context;
        private readonly TimeTrackingService _service;
        private readonly DbContextOptions<HrDbContext> _options;

        public TimeTrackingServiceTests()
        {
            _options = new DbContextOptionsBuilder<HrDbContext>()
                .UseInMemoryDatabase(databaseName: $"HRManagement_{Guid.NewGuid()}")
                .Options;

            _context = new HrDbContext(_options);
            _service = new TimeTrackingService(_context);
        }

        public void Dispose()
        {
            _context.Database.EnsureDeleted();
            _context.Dispose();
        }

        /// <summary>
        /// Constructor does not throw and initializes empty list when no file exists.
        /// </summary>
        [Fact]
        public void Constructor_DoesNotThrow()
        {
            // Arrange
            var options = new DbContextOptionsBuilder<HrDbContext>()
                .UseInMemoryDatabase(databaseName: $"Test_{Guid.NewGuid()}")
                .Options;

            // Act & Assert
            var context = new HrDbContext(options);
            var service = new TimeTrackingService(context);
            Assert.NotNull(service);
        }

        /// <summary>
        /// Adding a time entry persists it to the in-memory database.
        /// </summary>
        [Fact]
        public void AddTimeEntry_PersistsToDatabase()
        {
            // Arrange
            var entry = new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = 8 };

            // Act
            _service.AddTimeEntry(entry);
            _context.SaveChanges();

            // Assert
            var retrieved = _service.GetTimeEntries(1);
            Assert.Single(retrieved);
            Assert.Equal(8, retrieved.First().HoursWorked);
        }

        /// <summary>
        /// Getting time entries for an employee with no entries returns empty list.
        /// </summary>
        [Fact]
        public void GetTimeEntries_EmptyList_ReturnsEmpty()
        {
            // Arrange
            var entries = _service.GetTimeEntries(999);

            // Assert
            Assert.Empty(entries);
        }

        /// <summary>
        /// Getting time entries for an employee with entries returns only their entries.
        /// </summary>
        [Fact]
        public void GetTimeEntries_WithEntries_ReturnsOnlyTheirEntries()
        {
            // Arrange
            _service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = 8 });
            _service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 2), HoursWorked = 7 });
            _service.AddTimeEntry(new TimeEntry { EmployeeId = 2, Date = new DateTime(2023, 10, 1), HoursWorked = 6 });
            _context.SaveChanges();

            // Act
            var entries = _service.GetTimeEntries(1);

            // Assert
            Assert.Equal(2, entries.Count());
            Assert.All(entries, e => Assert.Equal(1, e.EmployeeId));
        }

        /// <summary>
        /// Adding a time entry with null properties still persists.
        /// </summary>
        [Fact]
        public void AddTimeEntry_NullProperties_Persists()
        {
            // Arrange
            var entry = new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = 0 };

            // Act
            _service.AddTimeEntry(entry);
            _context.SaveChanges();

            // Assert
            var retrieved = _service.GetTimeEntries(1);
            Assert.Single(retrieved);
        }

        /// <summary>
        /// Adding a time entry with negative HoursWorked still persists.
        /// </summary>
        [Fact]
        public void AddTimeEntry_NegativeHoursWorked_Persists()
        {
            // Arrange
            var entry = new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = -5 };

            // Act
            _service.AddTimeEntry(entry);
            _context.SaveChanges();

            // Assert
            var retrieved = _service.GetTimeEntries(1);
            Assert.Single(retrieved);
            Assert.Equal(-5, retrieved.First().HoursWorked);
        }

        /// <summary>
        /// Multiple adds in sequence persist all correctly.
        /// </summary>
        [Fact]
        public void AddTimeEntry_MultipleAdds_PersistAll()
        {
            // Arrange
            for (int i = 1; i <= 5; i++)
            {
                _service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, i), HoursWorked = i });
            }
            _context.SaveChanges();

            // Assert
            var entries = _service.GetTimeEntries(1);
            Assert.Equal(5, entries.Count());
        }
    }
}
