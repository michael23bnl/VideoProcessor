
using Amazon.S3;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.DataProtection;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shared.RabbitMq;
using VideoUploadMicroservice.Application.Abstractions;
using VideoUploadMicroservice.Application.Services;
using VideoUploadMicroservice.Core.Abstractions;
using VideoUploadMicroservice.Infrastructure.Http;
using VideoUploadMicroservice.Infrastructure.RabbitMq;
using VideoUploadMicroservice.Infrastructure.S3;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Logging.AddOpenTelemetry(options =>
{
    options.SetResourceBuilder(ResourceBuilder.CreateDefault()
        .AddService("VideoUploadMicroservice"));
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
    .ConfigureResource(resource => resource.AddService("VideoUploadMicroservice"))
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

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = long.MaxValue;
});

builder.Services.AddOpenApi();
builder.Services.AddControllers();

builder.Services.AddScoped<IVideoStorage, S3VideoStorage>();
builder.Services.AddScoped<IVideoUploadService, VideoUploadService>();

builder.Services.AddSingleton<IRabbitMqConnection>(await RabbitMqConnection.InitializeConnectionAsync());
builder.Services.AddSingleton<IMessageProducer>(sp =>
{
    var connection = sp.GetRequiredService<IRabbitMqConnection>();

    return RabbitMqProducer
        .CreateAsync(connection, CancellationToken.None)
        .GetAwaiter()
        .GetResult();
});
builder.Services.AddSingleton<IAmazonS3>(_ =>
{
    var minioConfig = builder.Configuration.GetSection("Minio");
    var config = new AmazonS3Config
    {
        ServiceURL = minioConfig["EndpointUrl"], // эндпоинт MinIO
        ForcePathStyle = true,                
        UseHttp = true
    };
    var accessKey = minioConfig["AccessKey"];
    var secretKey = minioConfig["SecretKey"];

    return new AmazonS3Client(accessKey, secretKey, config);
});

builder.Services.AddHttpClient<IVideoMetadataClient, VideoMetadataClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["VideoDataMicroserviceUrl"]);
});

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
}

app.UseCors();

app.MapControllers();

app.UseHttpsRedirection();

app.Run();