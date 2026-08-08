using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace HRManagement.Services
{
    public class EmployeeService
    {
        private List<Employee> employees;
        private readonly string dataDir;
        private readonly string sequenceFilePath;
        private int nextSequenceId;

        public EmployeeService()
        {
            dataDir = Path.Combine(Directory.GetCurrentDirectory(), "Data");
            sequenceFilePath = Path.Combine(dataDir, "sequence.json");
            LoadEmployeesFromFile();
            LoadOrReconcileSequence();
        }

        private void LoadEmployeesFromFile()
        {
            string filePath = Path.Combine(dataDir, "employees.json");
            if (File.Exists(filePath))
            {
                string json = File.ReadAllText(filePath);
                employees = JsonConvert.DeserializeObject<List<Employee>>(json);
            }
            else
            {
                employees = new List<Employee>();
            }
        }

        private void SaveEmployeesToFile()
        {
            string json = JsonConvert.SerializeObject(employees, Formatting.Indented);
            File.WriteAllText(Path.Combine(dataDir, "employees.json"), json);
        }

        private void LoadOrReconcileSequence()
        {
            if (File.Exists(sequenceFilePath))
            {
                string json = File.ReadAllText(sequenceFilePath);
                var sequence = JsonConvert.DeserializeObject<SequenceFile>(json);
                nextSequenceId = sequence?.NextId ?? 1;
            }
            else
            {
                // No sequence file yet — reconcile with existing data
                nextSequenceId = employees.Any() ? employees.Max(e => e.Id) + 1 : 1;
                SaveSequenceFile();
            }
        }

        private void SaveSequenceFile()
        {
            var sequence = new SequenceFile { NextId = nextSequenceId };
            string json = JsonConvert.SerializeObject(sequence, Formatting.Indented);
            File.WriteAllText(sequenceFilePath, json);
        }

        public List<Employee>? GetEmployees()
        {
            return employees ?? new List<Employee>();
        }

        public bool TryGetEmployee(int id, out Employee? employee)
        {
            employee = GetEmployee(id);
            return employee != null;
        }

        public Employee GetEmployee(int id)
        {
            return employees.FirstOrDefault(e => e.Id == id);
        }

        private void SaveChanges()
        {
            SaveEmployeesToFile();
            SaveSequenceFile();
        }

        public void AddEmployee(Employee employee)
        {
            employee.Id = nextSequenceId++;
            employees.Add(employee);
            SaveChanges();
        }

        public void UpdateEmployee(Employee updatedEmployee)
        {
            var employee = employees.FirstOrDefault(e => e.Id == updatedEmployee.Id);
            if (employee != null)
            {
                employee.FirstName = updatedEmployee.FirstName;
                employee.LastName = updatedEmployee.LastName;
                employee.Position = updatedEmployee.Position;
                employee.Salary = updatedEmployee.Salary;
                SaveEmployeesToFile();
            }
        }

        public void DeleteEmployee(int id)
        {
            var employee = employees.FirstOrDefault(e => e.Id == id);
            if (employee != null)
            {
                employees.Remove(employee);
                SaveEmployeesToFile();
            }
        }
    }

    // Keeps track of the next available ID so that deleted IDs are never reused.
    internal class SequenceFile
    {
        public int NextId { get; set; }
    }
}
