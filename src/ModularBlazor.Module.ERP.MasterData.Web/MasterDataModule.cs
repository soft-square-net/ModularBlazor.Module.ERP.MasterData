using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using soft.square.net.WebApi.Contracts;
using ModularBlazor.Module.ERP.MasterData.Web.Configurations;

namespace ModularBlazor.Module.ERP.MasterData.Web;

public sealed class MasterDataModule : IRuntimeModule
{
    public ModuleManifest Manifest { get; } = new("erp-masterdata", "MasterData", "0.2.0", "erp-masterdata")
    {
        Description = "ERP master data: companies, currencies and exchange rates.",
        DefaultSettings = new Dictionary<string, string?> { ["MasterData:MaxPageSize"] = "100", ["MasterData:ApiBaseUrl"] = "" },
        Permissions = MasterDataPermissions.All,
        Subscriptions = MasterDataEvents.Subscriptions
    };

    public void ConfigureServices(IServiceCollection services, IConfiguration settings) => services.AddServiceConfigs(settings);
}
