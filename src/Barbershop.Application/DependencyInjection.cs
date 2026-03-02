using Barbershop.Application.Contracts;
using Barbershop.Application.Services;
using Barbershop.Application.Validators;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace Barbershop.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IAuthService, AuthAppService>();
        services.AddScoped<ICatalogService, CatalogAppService>();
        services.AddScoped<IBarberService, BarberAppService>();
        services.AddScoped<IAppointmentService, AppointmentAppService>();
        services.AddScoped<IReportService, ReportAppService>();
        services.AddSingleton<IAvailabilityCalculator, AvailabilityCalculator>();

        services.AddValidatorsFromAssemblyContaining<RegisterCustomerRequestValidator>();

        return services;
    }
}
