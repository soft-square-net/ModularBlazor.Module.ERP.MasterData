using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Infrastructure;
using ModularBlazor.Module.ERP.MasterData.UseCases;
using ModularBlazor.Module.ERP.MasterData.UseCases.Companies;

namespace ModularBlazor.Module.ERP.MasterData.Web.Configurations;

public static class ServiceConfigs
{
    public static IServiceCollection AddServiceConfigs(this IServiceCollection services, IConfiguration settings)
    {
        services.Configure<MasterDataOptions>(settings.GetSection("MasterData"));
        services.AddInfrastructureServices();
        services.TryAddSingleton(TimeProvider.System);

        // Integration event handlers, by pattern; the same patterns are the manifest's Subscriptions.
        services.AddIntegrationHandler<UnitMovedHandler>(MasterDataEvents.UnitMoved);

        services.AddMediatorSourceGen();
        return services;
    }
}
