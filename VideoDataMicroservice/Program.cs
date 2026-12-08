using Microsoft.EntityFrameworkCore;
using Shared.Extensions;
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

builder.AddObservability();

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

builder.Services.AddSingleton<IRabbitMqConnection>(await RabbitMqConnection
    .InitializeConnectionAsync(builder.Configuration));
builder.Services.AddSingleton<IMessageSubscriber, RabbitMqSubscriber>();

builder.Services.AddHostedService<RabbitMqBackgroundService>();

builder.AddCorsPolicy();

var app = builder.Build();

app.MapObservability();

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
