
using Amazon.S3;
using Shared.Extensions;
using Shared.RabbitMq;
using VideoProcessingMicroservice.Application.Abstractions;
using VideoProcessingMicroservice.Application.Handlers;
using VideoProcessingMicroservice.Application.Services;
using VideoProcessingMicroservice.Application.Services.BackgroundServices;
using VideoProcessingMicroservice.Core.Abstractions;
using VideoProcessingMicroservice.Infrastructure.Ffmpeg;
using VideoProcessingMicroservice.Infrastructure.Metrics;
using VideoProcessingMicroservice.Infrastructure.RabbitMq;
using VideoProcessingMicroservice.Infrastructure.S3;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability("VideoProcessingMicroservice.FFmpeg");

builder.Services.AddOpenApi();

builder.Services.AddScoped<IVideoStorage, S3VideoStorage>();
builder.Services.AddScoped<IVideoProcessingService, VideoProcessingService>();
builder.Services.AddScoped<IVideoUploadedHandler, VideoUploadedHandler>();
builder.Services.AddScoped<IVideoProcessor, FfmpegVideoProcessor>();
//builder.Services.AddScoped<IVideoProcessor, FfmpegVideoMultiProcessor>();
builder.Services.AddSingleton<FfmpegMetrics>();
builder.Services.AddSingleton<IRabbitMqConnection>(await RabbitMqConnection
    .InitializeConnectionAsync(builder.Configuration));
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

builder.Services.AddSingleton<ProcessRunner>();
builder.Services.AddSingleton<FfmpegCommandFactory>();

var ffmpegOptions = builder.Configuration
    .GetSection("FFmpeg")
    .Get<FfmpegOptions>() ?? new FfmpegOptions();

builder.Services.AddSingleton(ffmpegOptions);

var app = builder.Build();

app.MapObservability();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.Run();