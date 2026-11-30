using EmployeeManagement.HealthChecks;
using EmployeeManagement.Middleware;
using EmployeeManagement.Models;
using EmployeeManagement.Services;

var builder = WebApplication.CreateBuilder(args);

// Read MongoDB configuration
builder.Services.Configure<MongoDbSettings>(options =>
{
    var configSection = builder.Configuration.GetSection("MongoDbSettings");
    var legacySection = builder.Configuration.GetSection("MongoDB");

    options.ConnectionString = configSection["ConnectionString"] 
        ?? legacySection["ConnectionString"] 
        ?? "mongodb://localhost:27017/?directConnection=true";

    options.DatabaseName = configSection["DatabaseName"] 
        ?? legacySection["DatabaseName"] 
        ?? "EmployeeManagementDb";

    options.CollectionName = configSection["CollectionName"] ?? "Employees";
});

// Register Controllers
builder.Services.AddControllers();

// Register Health Checks
builder.Services.AddHealthChecks()
    .AddCheck<MongoHealthCheck>("mongodb_health_check");

// Register MongoEmployeeService in DI
builder.Services.AddSingleton<IEmployeeService, MongoEmployeeService>();

var app = builder.Build();

// Week 3 Day 13: Middleware Pipeline in Proper Order
app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

// Health Check Endpoint
app.MapHealthChecks("/health");

app.MapControllers();

app.Run();

// Required for WebApplicationFactory<Program> in Integration Tests
public partial class Program { }
