using ModularBlazor.Module.ERP.MasterData.UseCases.Replay;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

/// <summary>Sends the companies and items again for a module that joined late.</summary>
public static class ReplayEndpoints
{
    public static void Map(IEndpointRouteBuilder group) =>
        group.MapPost("/", ReplayAsync).RequirePermission(MasterDataPermissions.Replay).WithName("MasterData_Replay");

    private static async Task<Results<Ok<ReplayDto>, ProblemHttpResult>> ReplayAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ReplayCommand(), ct)).ToOkResult();
}
