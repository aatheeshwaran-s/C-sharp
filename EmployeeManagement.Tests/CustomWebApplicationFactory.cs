using EmployeeManagement.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeManagement.Tests;

/// <summary>
/// Week 3 Day 11: WebApplicationFactory configured with a Test Double.
/// Rationale for substitution: We substitute the external MongoDB database dependency
/// with an in-memory EmployeeService so integration tests execute fast, isolated,
/// and deterministically in any CI/CD environment without needing a live MongoDB server.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            // Remove MongoDB service registration
            var descriptor = services.SingleOrDefault(d => d.ServiceType == typeof(IEmployeeService));
            if (descriptor != null)
            {
                services.Remove(descriptor);
            }

            // Substitute with in-memory Test Double
            services.AddSingleton<IEmployeeService, EmployeeService>();
        });

        builder.UseEnvironment("Testing");
    }
}
