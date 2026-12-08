
using Shared.Extensions;
using Shared.RabbitMq;
using VideoUploadMicroservice.Application.Abstractions;
using VideoUploadMicroservice.Application.Services;
using VideoUploadMicroservice.Core.Abstractions;
using VideoUploadMicroservice.Infrastructure.Http;
using VideoUploadMicroservice.Infrastructure.RabbitMq;
using VideoUploadMicroservice.Infrastructure.S3;

var builder = WebApplication.CreateBuilder(args);

builder.AddObservability();

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestBodySize = long.MaxValue;
});

builder.Services.AddOpenApi();
builder.Services.AddControllers();

builder.Services.AddScoped<IVideoStorage, S3VideoStorage>();
builder.Services.AddScoped<IVideoUploadService, VideoUploadService>();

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

builder.Services.AddSingleton<S3Clients>();

builder.Services.AddHttpClient<IVideoMetadataClient, VideoMetadataClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["VideoDataMicroserviceUrl"]);
});

builder.AddCorsPolicy();

var app = builder.Build();

app.MapObservability();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();

app.MapControllers();

app.UseHttpsRedirection();

app.Run();