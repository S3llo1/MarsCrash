using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Net.Http.Headers;
using System.Text;
using OpenTelemetry;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace MarsCrash.Api.Common;

/// <summary>
/// Grafana Cloud settings (section <c>Grafana</c>). From the stack's "OpenTelemetry" tile in grafana.com:
/// <c>OtlpEndpoint</c> (e.g. https://otlp-gateway-prod-eu-west-2.grafana.net/otlp), <c>InstanceId</c> and a
/// <c>Token</c> with the metrics:write, logs:write and traces:write scopes.
/// Local: dotnet user-secrets. Azure: app settings Grafana__OtlpEndpoint, Grafana__InstanceId, Grafana__Token.
/// </summary>
public sealed class GrafanaOptions
{
    public string? OtlpEndpoint { get; set; }
    public string? InstanceId { get; set; }
    public string? Token { get; set; }
    public string ServiceName { get; set; } = "marscrash-api";

    /// <summary>On only with all three settings and an absolute http(s) endpoint, so a bad value never stops startup.</summary>
    public bool IsConfigured =>
        HasValidEndpoint && !string.IsNullOrWhiteSpace(InstanceId) && !string.IsNullOrWhiteSpace(Token);

    public bool HasValidEndpoint =>
        Uri.TryCreate(OtlpEndpoint?.Trim(), UriKind.Absolute, out var u) && (u.Scheme == Uri.UriSchemeHttps || u.Scheme == Uri.UriSchemeHttp);

    /// <summary>Basic auth as Grafana Cloud expects: base64("instanceId:token").</summary>
    public string AuthorizationHeader => "Basic " + Convert.ToBase64String(Encoding.UTF8.GetBytes($"{InstanceId!.Trim()}:{Token!.Trim()}"));

    public Uri SignalUri(string signal) => new($"{OtlpEndpoint!.Trim().TrimEnd('/')}/v1/{signal}");
}

/// <summary>Logs, request traces and metrics to Grafana Cloud over OTLP. Off until the settings exist.</summary>
public static class Telemetry
{
    public const string SourceName = "MarsCrash.Api";
    public static readonly ActivitySource Source = new(SourceName);
    private static readonly Meter Meter = new(SourceName);
    public static readonly Counter<long> TelemetryTests = Meter.CreateCounter<long>("marscrash.telemetry.tests");

    public static WebApplicationBuilder AddGrafanaTelemetry(this WebApplicationBuilder builder)
    {
        var grafana = builder.Configuration.GetSection("Grafana").Get<GrafanaOptions>() ?? new GrafanaOptions();
        builder.Services.AddSingleton(grafana);
        if (!grafana.IsConfigured) return builder;

        void Otlp(OtlpExporterOptions o, string signal)
        {
            o.Protocol = OtlpExportProtocol.HttpProtobuf;
            o.Endpoint = grafana.SignalUri(signal);
            o.Headers = $"Authorization={grafana.AuthorizationHeader}";
        }

        var resource = ResourceBuilder.CreateDefault()
            .AddService(grafana.ServiceName, serviceVersion: typeof(Telemetry).Assembly.GetName().Version?.ToString())
            .AddAttributes([new("deployment.environment.name", builder.Environment.EnvironmentName.ToLowerInvariant())]);

        builder.Services.AddOpenTelemetry()
            .WithTracing(t => t
                .SetResourceBuilder(resource)
                .AddSource(SourceName)
                .AddAspNetCoreInstrumentation(o =>
                {
                    o.RecordException = true;
                    // SignalR keeps long-lived connections open: tracing them adds noise, not insight.
                    o.Filter = ctx => !ctx.Request.Path.StartsWithSegments("/hubs");
                })
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(o => Otlp(o, "traces")))
            .WithMetrics(m => m
                .SetResourceBuilder(resource)
                .AddMeter(SourceName)
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddRuntimeInstrumentation()
                .AddOtlpExporter(o => Otlp(o, "metrics")));

        builder.Logging.AddOpenTelemetry(o =>
        {
            o.SetResourceBuilder(resource);
            o.IncludeFormattedMessage = true;
            o.IncludeScopes = true;
            o.ParseStateValues = true;
            o.AddOtlpExporter(e => Otlp(e, "logs"));
        });

        // Never ship one-time PINs (the Development console sender logs them) or SQL text to Grafana.
        builder.Logging.AddFilter<OpenTelemetryLoggerProvider>("MarsCrash.Infrastructure.Auth.ConsoleOtpSender", LogLevel.None);
        builder.Logging.AddFilter<OpenTelemetryLoggerProvider>("Microsoft.EntityFrameworkCore", LogLevel.Warning);
        return builder;
    }

    /// <summary>
    /// Sends one log line straight to the Grafana OTLP endpoint and reports what Grafana answered, so a wrong
    /// endpoint, instance ID or token shows up at once (the exporter itself fails silently).
    /// </summary>
    public static async Task<(bool Ok, int Status, string Detail)> ProbeAsync(GrafanaOptions g, string testId, HttpClient http, CancellationToken ct)
    {
        var now = (DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() * 1_000_000).ToString();
        // One OTLP/JSON log record (https://opentelemetry.io/docs/specs/otlp/#json-protobuf-encoding).
        var body = System.Text.Json.JsonSerializer.Serialize(new
        {
            resourceLogs = new[]
            {
                new
                {
                    resource = new { attributes = new[] { new { key = "service.name", value = new { stringValue = g.ServiceName } } } },
                    scopeLogs = new[]
                    {
                        new
                        {
                            scope = new { name = SourceName + ".Probe" },
                            logRecords = new[]
                            {
                                new
                                {
                                    timeUnixNano = now,
                                    severityNumber = 9,
                                    severityText = "INFO",
                                    body = new { stringValue = $"Grafana connection probe {testId}" },
                                    attributes = new[] { new { key = "marscrash.test_id", value = new { stringValue = testId } } },
                                },
                            },
                        },
                    },
                },
            },
        });
        using var req = new HttpRequestMessage(HttpMethod.Post, g.SignalUri("logs"))
        {
            Content = new StringContent(body, Encoding.UTF8, "application/json"),
        };
        req.Headers.Authorization = AuthenticationHeaderValue.Parse(g.AuthorizationHeader);
        try
        {
            using var res = await http.SendAsync(req, ct);
            var text = await res.Content.ReadAsStringAsync(ct);
            return (res.IsSuccessStatusCode, (int)res.StatusCode, text.Length > 300 ? text[..300] : text);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            return (false, 0, ex.Message);
        }
    }
}
