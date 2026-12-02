
using Amazon.S3;
using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using Shared.RabbitMq;
using VideoProcessingMicroservice.Application.Abstractions;
using VideoProcessingMicroservice.Application.Handlers;
using VideoProcessingMicroservice.Application.Services;
using VideoProcessingMicroservice.Application.Services.BackgroundServices;
using VideoProcessingMicroservice.Core.Abstractions;
using VideoProcessingMicroservice.Infrastructure.Ffmpeg;
using VideoProcessingMicroservice.Infrastructure.RabbitMq;
using VideoProcessingMicroservice.Infrastructure.S3;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();

builder.Logging.AddOpenTelemetry(options =>
{
    options.SetResourceBuilder(ResourceBuilder.CreateDefault()
        .AddService("VideoProcessingMicroservice"));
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
    .ConfigureResource(resource => resource.AddService("VideoProcessingMicroservice"))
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

builder.Services.AddOpenApi();

builder.Services.AddScoped<IVideoStorage, S3VideoStorage>();
builder.Services.AddScoped<IVideoProcessingService, VideoProcessingService>();
builder.Services.AddScoped<IVideoUploadedHandler, VideoUploadedHandler>();
builder.Services.AddScoped<IVideoProcessor, FfmpegVideoProcessor>();
//builder.Services.AddScoped<IVideoProcessor, FfmpegVideoMultiProcessor>();

builder.Services.AddSingleton<IRabbitMqConnection>(await RabbitMqConnection.InitializeConnectionAsync());
builder.Services.AddSingleton<IMessageProducer>(sp =>
{
    var connection = sp.GetRequiredService<IRabbitMqConnection>();

    return RabbitMqProducer
        .CreateAsync(connection, CancellationToken.None)
        .GetAwaiter()
        .GetResult();
});
builder.Services.AddSingleton<IMessageSubscriber, RabbitMqSubscriber>();

builder.Services.AddHostedService<RabbitMqBackgroundService>();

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

var app = builder.Build();

app.UseOpenTelemetryPrometheusScrapingEndpoint();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();