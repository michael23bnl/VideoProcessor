using Microsoft.EntityFrameworkCore;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shared.RabbitMq;
using VideoDataMicroservice.Application.Abstractions;
using VideoDataMicroservice.Application.Handlers;
using VideoDataMicroservice.Application.Services;
using VideoDataMicroservice.Application.Services.BackgroundServices;
using VideoDataMicroservice.Core.Abstractions;
using VideoDataMicroservice.Infrastructure;
using VideoDataMicroservice.Infrastructure.RabbitMq;
using VideoDataMicroservice.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Logging.AddOpenTelemetry(options =>
{
    options.SetResourceBuilder(ResourceBuilder.CreateDefault()
        .AddService("VideoDataMicroservice"));
    options.IncludeScopes = true;
    options.IncludeFormattedMessage = true;

    options.AddOtlpExporter(exporter =>
    {
        exporter.Endpoint = new Uri("http://localhost:3100/otlp/v1/logs");
        exporter.Protocol = OtlpExportProtocol.HttpProtobuf;
    });
});

builder.Services
    .AddOpenTelemetry()
    .ConfigureResource(resource => resource.AddService("VideoDataMicroservice"))
    .WithTracing(tracing => tracing
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddOtlpExporter(options =>
        {
            options.Endpoint = new Uri("http://localhost:4318/v1/traces");
            options.Protocol = OtlpExportProtocol.HttpProtobuf;
        }))
    .WithMetrics(metrics => metrics
        .AddAspNetCoreInstrumentation()
        .AddHttpClientInstrumentation()
        .AddRuntimeInstrumentation()
        .AddPrometheusExporter());

builder.Services.AddControllers();
builder.Services.AddSwaggerGen();
builder.Services.AddOpenApi();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<VideoMicroserviceDbContext>(options =>
{
    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<IVideoDataService, VideoDataService>();
builder.Services.AddScoped<IVideoDataRepository, VideoDataRepository>();
builder.Services.AddScoped<IVideoProcessingFailedHandler, VideoProcessingFailedHandler>();
builder.Services.AddScoped<IVideoProcessingCompletedHandler, VideoProcessingCompletedHandler>();
builder.Services.AddScoped<IVideoProcessingStartedHandler, VideoProcessingStartedHandler>();

builder.Services.AddSingleton<IRabbitMqConnection>(await RabbitMqConnection.InitializeConnectionAsync());
builder.Services.AddSingleton<IMessageSubscriber, RabbitMqSubscriber>();

builder.Services.AddHostedService<RabbitMqBackgroundService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy
            .WithOrigins("http://localhost:5173") 
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseOpenTelemetryPrometheusScrapingEndpoint();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors();

app.UseHttpsRedirection();

app.MapControllers();

app.Run();
