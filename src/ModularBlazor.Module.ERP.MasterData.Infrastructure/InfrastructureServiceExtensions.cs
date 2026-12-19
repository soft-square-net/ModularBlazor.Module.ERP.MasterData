using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.MasterData.Infrastructure.Data;
using ModularBlazor.Module.ERP.MasterData.Infrastructure.Http;
using ModularBlazor.Module.ERP.MasterData.UseCases;

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure;

public static class InfrastructureServiceExtensions
{
    /// <summary>
    /// The module's data access and calls out, in the module's own container: the tenant DbContext with its repositories,
    /// the integration events (outbox and inbox), and the question to Organization about a unit.
    /// </summary>
    public static IServiceCollection AddInfrastructureServices(this IServiceCollection services)
    {
        services.AddTenantDbContext<MasterDataDbContext>();
        services.AddIntegrationEvents<MasterDataDbContext>(o => o.Source = "erp-masterdata");
        services.AddHttpContextAccessor();
        services.AddHttpClient<IUnitLookup, OrganizationUnitLookup>();
        return services;
    }
}
