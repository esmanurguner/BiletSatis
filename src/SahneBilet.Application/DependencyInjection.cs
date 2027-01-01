using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using SahneBilet.Application.Interfaces.Helpers;
using SahneBilet.Application.Interfaces.Services;
using SahneBilet.Application.Services;

namespace SahneBilet.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddValidatorsFromAssembly(typeof(DependencyInjection).Assembly);

        services.AddScoped<ICityService, CityService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<ITripService, TripService>();
        services.AddScoped<ITicketOrderService, TicketOrderService>();

        services.AddTransient<ISeatLayoutGenerator, SeatLayoutGenerator>();
        services.AddTransient<ITicketPricingCalculator, TicketPricingCalculator>();

        services.AddSingleton<IPnrGenerator, PnrGenerator>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
