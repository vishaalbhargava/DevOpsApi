using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace MasterLookup.Api.Services;

/// <summary>
/// Verifies the JSON data files backing <see cref="JsonLookupStore"/> exist and are readable.
/// </summary>
public sealed class DataStoreHealthCheck(IWebHostEnvironment env) : IHealthCheck
{
    private static readonly string[] RequiredFiles = ["masters.json", "master-details.json"];

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var dataDir = Path.Combine(env.ContentRootPath, "Data");
        var data = new Dictionary<string, object> { ["dataDirectory"] = dataDir };

        try
        {
            foreach (var file in RequiredFiles)
            {
                var path = Path.Combine(dataDir, file);
                if (!File.Exists(path))
                    return Task.FromResult(HealthCheckResult.Unhealthy($"Data file '{file}' is missing.", data: data));

                using var _ = File.OpenRead(path);
                data[file] = new FileInfo(path).Length;
            }

            return Task.FromResult(HealthCheckResult.Healthy("Data files are present and readable.", data));
        }
        catch (Exception ex)
        {
            return Task.FromResult(HealthCheckResult.Unhealthy("Data files are not accessible.", ex, data));
        }
    }
}
