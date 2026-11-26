using System.Diagnostics;
using MarsCrash.Api.Common;
using MarsCrash.Application.Common;

namespace MarsCrash.Api.Endpoints;

/// <summary>
/// GET /api/admin/telemetry/check (national admins): proves the Grafana Cloud connection end to end.
/// Sends a tagged log, trace and metric through the normal pipeline, and posts one log straight to Grafana to
/// report its answer (200 = credentials accepted; 401 / 403 = instance ID or token wrong).
/// </summary>
public static class TelemetryEndpoints
{
    public static void MapTelemetryEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/admin/telemetry/check", async (GrafanaOptions grafana, IHttpClientFactory http, ILoggerFactory logs, CancellationToken ct) =>
        {
            var testId = $"tel-{DateTime.UtcNow:yyyyMMddHHmmss}-{Guid.NewGuid().ToString("N")[..6]}";
            if (!grafana.IsConfigured)
                return Results.Ok(new { enabled = false, testId, message = "Grafana is not configured: set Grafana:OtlpEndpoint, Grafana:InstanceId and Grafana:Token." });

            // Through the normal exporters (arrives within about a minute: they send in batches).
            using (var span = Telemetry.Source.StartActivity("telemetry.check", ActivityKind.Internal))
            {
                span?.SetTag("marscrash.test_id", testId);
                logs.CreateLogger("MarsCrash.Telemetry").LogWarning("Grafana telemetry check {TestId}", testId);
                Telemetry.TelemetryTests.Add(1, new KeyValuePair<string, object?>("test_id", testId));
            }

            // Straight to Grafana, to report whether it accepts the credentials.
            var (ok, status, detail) = await Telemetry.ProbeAsync(grafana, testId, http.CreateClient("grafana-probe"), ct);
            return Results.Ok(new
            {
                enabled = true,
                testId,
                endpoint = new Uri(grafana.OtlpEndpoint!).Host,
                service = grafana.ServiceName,
                grafanaAccepted = ok,
                grafanaStatus = status,
                grafanaAnswer = detail,
                findIt = $"Explore → Loki: {{service_name=\"{grafana.ServiceName}\"}} |= \"{testId}\"   ·   Tempo: span telemetry.check",
            });
        })
        .RequireAuthorization(p => p.RequireRole(Roles.NationalAdmin))
        .WithTags("Admin & Law Enforcement Governance");
    }
}
