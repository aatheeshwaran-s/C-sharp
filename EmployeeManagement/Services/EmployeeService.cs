using EmployeeManagement.Models;

namespace EmployeeManagement.Services;

public class EmployeeService : IEmployeeService
{
    private readonly List<Employee> _employees = new()
    {
        new Employee { Id = 101, Name = "Alice Johnson", Department = "IT", Salary = 75000 },
        new Employee { Id = 102, Name = "Bob Smith", Department = "HR", Salary = 60000 }
    };

    public Task<IEnumerable<Employee>> GetAllAsync()
    {
        return Task.FromResult<IEnumerable<Employee>>(_employees.ToList());
    }

    public Task<PagedResult<Employee>> GetPagedAsync(int pageNumber, int pageSize, string? sortBy = "id", string? sortOrder = "asc")
    {
        if (pageNumber < 1) pageNumber = 1;
        if (pageSize < 1) pageSize = 10;
        if (pageSize > 100) pageSize = 100;

        IEnumerable<Employee> query = _employees;

        query = sortBy?.ToLowerInvariant() switch
        {
            "name" => sortOrder?.ToLowerInvariant() == "desc" ? query.OrderByDescending(e => e.Name) : query.OrderBy(e => e.Name),
            "salary" => sortOrder?.ToLowerInvariant() == "desc" ? query.OrderByDescending(e => e.Salary) : query.OrderBy(e => e.Salary),
            "department" => sortOrder?.ToLowerInvariant() == "desc" ? query.OrderByDescending(e => e.Department) : query.OrderBy(e => e.Department),
            _ => sortOrder?.ToLowerInvariant() == "desc" ? query.OrderByDescending(e => e.Id) : query.OrderBy(e => e.Id)
        };

        var totalCount = _employees.Count;
        var pagedItems = query.Skip((pageNumber - 1) * pageSize).Take(pageSize).ToList();

        var result = new PagedResult<Employee>
        {
            Items = pagedItems,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };

        return Task.FromResult(result);
    }

    public Task<Employee?> GetByIdAsync(int id)
    {
        var emp = _employees.FirstOrDefault(e => e.Id == id);
        return Task.FromResult(emp);
    }

    public Task<Employee> CreateAsync(Employee employee)
    {
        if (employee.Salary < 0)
        {
            throw new ArgumentException("Salary cannot be negative.");
        }

        if (string.IsNullOrWhiteSpace(employee.Name))
        {
            throw new ArgumentException("Employee name is required.");
        }

        if (_employees.Any(e => e.Id == employee.Id))
        {
            throw new InvalidOperationException($"Employee with ID {employee.Id} already exists.");
        }

        _employees.Add(employee);
        return Task.FromResult(employee);
    }

    public Task<bool> UpdateAsync(int id, Employee updatedEmployee)
    {
        var existing = _employees.FirstOrDefault(e => e.Id == id);
        if (existing == null)
        {
            return Task.FromResult(false);
        }

        if (updatedEmployee.Salary < 0)
        {
            throw new ArgumentException("Salary cannot be negative.");
        }

        existing.Name = updatedEmployee.Name;
        existing.Department = updatedEmployee.Department;
        existing.Salary = updatedEmployee.Salary;
        return Task.FromResult(true);
    }

    public Task<bool> DeleteAsync(int id)
    {
        var existing = _employees.FirstOrDefault(e => e.Id == id);
        if (existing == null)
        {
            return Task.FromResult(false);
        }

        _employees.Remove(existing);
        return Task.FromResult(true);
    }

    public Task<bool> ExistsAsync(int id)
    {
        return Task.FromResult(_employees.Any(e => e.Id == id));
    }
}
