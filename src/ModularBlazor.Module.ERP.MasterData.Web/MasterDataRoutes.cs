using Carter;
using ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

namespace ModularBlazor.Module.ERP.MasterData.Web;

public sealed class MasterDataRoutes : ICarterModule
{
    public void AddRoutes(IEndpointRouteBuilder app)
    {
        // Problem details for domain rules and lost races, on the module's own groups (module code, unloads with them).
        RouteGroupBuilder Group(string path, string tag) => app.MapGroup(path).WithTags(tag).AddEndpointFilter<MasterDataProblemsFilter>();

        CompanyEndpoints.Map(Group("/companies", "Companies"));
        CurrencyEndpoints.Map(Group("/currencies", "Currencies"));
        RateEndpoints.Map(Group("/rates", "Rates"));
        PartyEndpoints.Map(Group("/parties", "Parties"));
        PaymentTermEndpoints.Map(Group("/payment-terms", "PaymentTerms"));
        TaxCodeEndpoints.Map(Group("/tax-codes", "TaxCodes"));
        UnitEndpoints.Map(Group("/units", "Units"));
        ItemEndpoints.Map(Group("/items", "Items"));
        ReplayEndpoints.Map(Group("/replay", "Replay"));
    }
}
