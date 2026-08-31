using Microsoft.EntityFrameworkCore;
using Serilog;
using TimescaleDataAPI.Application.Extensions;
using TimescaleDataAPI.Infrastructure.Data;
using TimescaleDataAPI.Infrastructure.Extensions;
using TimescaleDataAPI.WebAPI.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c => 
{
    c.SwaggerDoc("v1", new()
    {
        Title = "Timescale Data API",
        Version = "v1",
        Description = "API for managing time-series data from CSV files"
    });
});

// Infrastructure
builder.Services.AddInfrastructureServices(builder.Configuration);

// Application
builder.Services.AddApplicationServices();

builder.Host.UseSerilog((context, config) =>
{
    // 1. Читаем конфигурацию из appsettings.json
    config.ReadFrom.Configuration(context.Configuration);
});

// CORS
builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowAll",
        policy =>
        {
            policy.AllowAnyOrigin()
                  .AllowAnyMethod()
                  .AllowAnyHeader();
        });
});

var app = builder.Build();


using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await dbContext.Database.MigrateAsync();
}

app.UseSerilogRequestLogging();


if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowAll");
app.UseAuthorization();

// Global exception handling
app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapControllers();

app.Run();