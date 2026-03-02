using Barbershop.Application.Contracts;
using Barbershop.Infrastructure.Persistence;
using Barbershop.Infrastructure.Seeding;
using Barbershop.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Barbershop.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Host=localhost;Port=5432;Database=barbershopdb;Username=postgres;Password=postgres";

        services.AddDbContext<BarbershopDbContext>(options =>
            options.UseNpgsql(connectionString));

        services.AddScoped<IApplicationDbContext>(provider => provider.GetRequiredService<BarbershopDbContext>());
        services.AddScoped<IJwtTokenService, JwtTokenService>();
        services.AddScoped<IPasswordService, PasswordService>();
        services.AddSingleton<IClockService, ClockService>();
        services.AddScoped<INotificationService, NotificationService>();
        services.AddScoped<SeedDataInitializer>();

        return services;
    }
}
