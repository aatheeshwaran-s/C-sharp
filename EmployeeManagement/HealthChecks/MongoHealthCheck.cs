using EmployeeManagement.Models;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;

namespace EmployeeManagement.HealthChecks;

public class MongoHealthCheck : IHealthCheck
{
    private readonly MongoDbSettings _settings;

    public MongoHealthCheck(IOptions<MongoDbSettings> settings)
    {
        _settings = settings.Value;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var clientSettings = MongoClientSettings.FromConnectionString(_settings.ConnectionString);
            clientSettings.ServerSelectionTimeout = TimeSpan.FromSeconds(2);
            var client = new MongoClient(clientSettings);

            var database = client.GetDatabase(_settings.DatabaseName);
            await database.RunCommandAsync((Command<BsonDocument>)"{ping:1}", cancellationToken: cancellationToken);

            return HealthCheckResult.Healthy($"MongoDB is healthy and responding on {_settings.ConnectionString}");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Degraded($"MongoDB is degraded or unreachable: {ex.Message}");
        }
    }
}
