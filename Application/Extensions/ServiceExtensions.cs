using Microsoft.Extensions.DependencyInjection;
using TimescaleDataAPI.Application.Mappings;
using TimescaleDataAPI.Application.Services;
using TimescaleDataAPI.Domain.Services;

namespace TimescaleDataAPI.Application.Extensions
{
    public static class ServiceExtensions
    {
        public static IServiceCollection AddApplicationServices(this IServiceCollection services)
        {
            services.AddScoped<IDataService, DataService>();
            services.AddAutoMapper(typeof(MappingProfile));

            return services;
        }
    }
}