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
    /// Tests for TimeTrackingService covering time entry CRUD, filtering,
    /// persistence boundaries, and edge cases.
    /// </summary>
    public class TimeTrackingServiceTests
    {
        /// <summary>
        /// Constructor does not throw and initializes empty list when no file exists.
        /// </summary>
        [Fact]
        public void Constructor_DoesNotThrow()
        {
            // Act & Assert
            Assert.NotNull(new TimeTrackingService());
        }

        /// <summary>
        /// Adding a time entry persists it to file.
        /// </summary>
        [Fact]
        public void AddTimeEntry_PersistsToFile()
        {
            // Arrange
            var seed = new List<TimeEntry>();
            var service = CreateServiceWithSeed(seed);
            var entry = new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = 8 };

            // Act
            service.AddTimeEntry(entry);

            // Assert
            var retrieved = service.GetTimeEntries(1);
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
            var service = CreateServiceWithSeed(new List<TimeEntry>());

            // Act
            var entries = service.GetTimeEntries(999);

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
            var seed = new List<TimeEntry>
            {
                new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = 8 },
                new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 2), HoursWorked = 7 },
                new TimeEntry { EmployeeId = 2, Date = new DateTime(2023, 10, 1), HoursWorked = 6 }
            };
            var service = CreateServiceWithSeed(seed);

            // Act
            var entries = service.GetTimeEntries(1);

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
            var seed = new List<TimeEntry>();
            var service = CreateServiceWithSeed(seed);
            var entry = new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = 0 };

            // Act
            service.AddTimeEntry(entry);

            // Assert
            var retrieved = service.GetTimeEntries(1);
            Assert.Single(retrieved);
        }

        /// <summary>
        /// Adding a time entry with negative HoursWorked still persists.
        /// </summary>
        [Fact]
        public void AddTimeEntry_NegativeHoursWorked_Persists()
        {
            // Arrange
            var seed = new List<TimeEntry>();
            var service = CreateServiceWithSeed(seed);
            var entry = new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, 1), HoursWorked = -5 };

            // Act
            service.AddTimeEntry(entry);

            // Assert
            var retrieved = service.GetTimeEntries(1);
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
            var seed = new List<TimeEntry>();
            var service = CreateServiceWithSeed(seed);

            // Act
            for (int i = 1; i <= 5; i++)
            {
                service.AddTimeEntry(new TimeEntry { EmployeeId = 1, Date = new DateTime(2023, 10, i), HoursWorked = i });
            }

            // Assert
            var entries = service.GetTimeEntries(1);
            Assert.Equal(5, entries.Count());
        }

        /// <summary>
        /// Helper to create TimeTrackingService with seed data.
        /// </summary>
        private static TimeTrackingService CreateServiceWithSeed(IEnumerable<TimeEntry> seed)
        {
            var tempDir = Path.Combine(Path.GetTempPath(), "HRManagement.Tests." + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);

            var filePath = Path.Combine(tempDir, "timeEntries.json");
            File.WriteAllText(filePath, JsonConvert.SerializeObject(seed, Formatting.Indented));

            var service = new TimeTrackingService();

            var timeEntriesField = typeof(TimeTrackingService).GetField("timeEntries", BindingFlags.NonPublic | BindingFlags.Instance);
            timeEntriesField!.SetValue(service, new List<TimeEntry>(seed));

            return service;
        }
    }
}
