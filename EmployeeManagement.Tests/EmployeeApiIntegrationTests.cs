using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EmployeeManagement.Models;
using Xunit;

namespace EmployeeManagement.Tests;

public class EmployeeApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public EmployeeApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetAll_Endpoint_ReturnsOkAndJsonArray()
    {
        // Act
        var response = await _client.GetAsync("/api/employees");

        // Assert
        response.EnsureSuccessStatusCode();
        var employees = await response.Content.ReadFromJsonAsync<List<Employee>>();
        Assert.NotNull(employees);
        Assert.NotEmpty(employees);
    }

    [Fact]
    public async Task GetById_WhenExists_ReturnsOkAndEmployee()
    {
        // Act
        var response = await _client.GetAsync("/api/employees/101");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var employee = await response.Content.ReadFromJsonAsync<Employee>();
        Assert.NotNull(employee);
        Assert.Equal(101, employee.Id);
    }

    [Fact]
    public async Task GetById_WhenNotFound_ReturnsNotFound()
    {
        // Act
        var response = await _client.GetAsync("/api/employees/99999");

        // Assert
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Create_ValidEmployee_ReturnsCreatedWithLocationHeader()
    {
        // Arrange
        var newEmployee = new Employee
        {
            Id = 301,
            Name = "Integration Test User",
            Department = "QA",
            Salary = 72000
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/employees", newEmployee);

        // Assert
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(response.Headers.Location);
        var created = await response.Content.ReadFromJsonAsync<Employee>();
        Assert.NotNull(created);
        Assert.Equal(301, created.Id);
    }

    [Fact]
    public async Task Create_NegativeSalary_ReturnsBadRequest()
    {
        // Arrange
        var invalidEmployee = new Employee
        {
            Id = 302,
            Name = "Invalid Salary User",
            Department = "Finance",
            Salary = -999
        };

        // Act
        var response = await _client.PostAsJsonAsync("/api/employees", invalidEmployee);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetPaged_ReturnsPagedResult()
    {
        // Act
        var response = await _client.GetAsync("/api/employees/paged?page=1&pageSize=2&sortBy=salary&sortOrder=asc");

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var pagedResult = await response.Content.ReadFromJsonAsync<PagedResult<Employee>>();
        Assert.NotNull(pagedResult);
        Assert.Equal(1, pagedResult.PageNumber);
        Assert.Equal(2, pagedResult.PageSize);
        Assert.True(pagedResult.TotalCount > 0);
    }

    [Fact]
    public async Task HealthEndpoint_ReturnsHealthyOrDegraded()
    {
        // Act
        var response = await _client.GetAsync("/health");

        // Assert: /health endpoint responds successfully
        Assert.True(response.StatusCode == HttpStatusCode.OK || response.StatusCode == HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task CorrelationIdMiddleware_AttachesCorrelationIdHeader()
    {
        // Act
        var response = await _client.GetAsync("/api/employees");

        // Assert
        Assert.True(response.Headers.Contains("X-Correlation-Id"));
        var correlationId = response.Headers.GetValues("X-Correlation-Id").FirstOrDefault();
        Assert.False(string.IsNullOrWhiteSpace(correlationId));
    }
}
