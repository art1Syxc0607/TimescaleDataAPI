using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TimescaleDataAPI.Domain.Interfaces;
using TimescaleDataAPI.Infrastructure.Data;
using TimescaleDataAPI.Infrastructure.Data.Repositories;

namespace TimescaleDataAPI.Infrastructure.Extensions;

public static class InfrastructureExtensions
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var password = Environment.GetEnvironmentVariable("DB_PASSWORD");

        var connectionString = configuration.GetConnectionString("DefaultConnection");

        if (!string.IsNullOrEmpty(password))
        {
            connectionString += $";Password={password}";
        }
        else
        {
            throw new InvalidOperationException(
    "Password not found. Set DB_PASSWORD environment variable.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(connectionString, npgsqlOptions =>
            {
                npgsqlOptions.UseNodaTime();
            }));

        services.AddScoped<IDataRepository, DataRepository>();

        return services;
    }
}