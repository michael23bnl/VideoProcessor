using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Shared.Extensions;

public static class ObservabilityExtensions
{
    public static WebApplicationBuilder AddObservability(
        this WebApplicationBuilder builder,
        params string[] meterNames)
    {
        builder.Logging.ClearProviders();

        builder.Logging.AddOpenTelemetry(options =>
        {
            options.SetResourceBuilder(
                ResourceBuilder.CreateDefault()
                    .AddService(builder.Configuration["Observability:ServiceName"]!));

            options.IncludeScopes = true;
            options.IncludeFormattedMessage = true;

            options.AddOtlpExporter(exporter =>
            {
                exporter.Endpoint = new Uri(
                    builder.Configuration["Observability:LokiEndpoint"]!);

                exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
            });
        });

        builder.Services
            .AddOpenTelemetry()
            .ConfigureResource(resource =>
                resource.AddService(builder.Configuration["Observability:ServiceName"]!))
            .WithTracing(tracing => tracing
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddOtlpExporter(options =>
                {
                    options.Endpoint = new Uri(
                        builder.Configuration["Observability:TempoEndpoint"]!);

                    options.Protocol = OtlpExportProtocol.HttpProtobuf;
                }))
            .WithMetrics(metrics =>
            {
                metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation();

                foreach (var meterName in meterNames)
                    metrics.AddMeter(meterName);

                metrics.AddPrometheusExporter();
            });

        return builder;
    }
    
    public static WebApplication MapObservability(
        this WebApplication app)
    {
        app.MapPrometheusScrapingEndpoint();
        
        return app;
    }
}
