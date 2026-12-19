using ModularBlazor.Module.ERP.MasterData.UseCases.Rates;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class RateEndpoints
{
    public sealed record RateEntry(string From, string To, DateOnly Date, decimal Rate);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListRates");
        group.MapGet("/resolve", ResolveAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ResolveRate")
            .WithSummary("The rate to use on a day: the latest one entered on or before it, either way round.");
        group.MapPut("/", SetAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_SetRate");
        group.MapDelete("/{id:int}", DeleteAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_DeleteRate");
    }

    private static async Task<Results<Ok<RatePage>, ProblemHttpResult>> ListAsync(
        ISender sender, CancellationToken ct, string? from = null, string? to = null, int page = 1, int pageSize = 20) =>
        (await sender.Send(new ListRatesQuery(from, to, page, pageSize), ct)).ToOkResult();

    private static async Task<Results<Ok<ResolvedRate>, ProblemHttpResult>> ResolveAsync(string from, string to, DateOnly on, ISender sender, CancellationToken ct) =>
        (await sender.Send(new ResolveRateQuery(from, to, on), ct)).ToOkResult();

    private static async Task<Results<Ok<RateDto>, ProblemHttpResult>> SetAsync(RateEntry b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new SetRateCommand(b.From, b.To, b.Date, b.Rate), ct)).ToOkResult();

    private static async Task<Results<NoContent, ProblemHttpResult>> DeleteAsync(int id, int version, ISender sender, CancellationToken ct) =>
        (await sender.Send(new DeleteRateCommand(id, version), ct)).ToNoContentResult();
}
