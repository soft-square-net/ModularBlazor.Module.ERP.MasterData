using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases.Parties;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class PartyEndpoints
{
    public sealed record NewParty(string Code, PartyDetails Details);
    public sealed record PartyEdit(int Version, PartyDetails Details, bool IsActive);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListParties");
        group.MapGet("/{code}", GetAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_GetParty");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreateParty");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdateParty");
    }

    private static async Task<Results<Ok<PartyPage>, ProblemHttpResult>> ListAsync(
        ISender sender, CancellationToken ct, string? search = null, string? role = null, int page = 1, int pageSize = 20) =>
        (await sender.Send(new ListPartiesQuery(search, role, page, pageSize), ct)).ToOkResult();

    private static async Task<Results<Ok<PartyDto>, ProblemHttpResult>> GetAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetPartyQuery(code), ct)).ToOkResult();

    private static async Task<Results<Created<PartyDto>, ProblemHttpResult>> CreateAsync(NewParty b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreatePartyCommand(b.Code, b.Details), ct)).ToCreatedResult(p => $"parties/{p.Code}");

    private static async Task<Results<Ok<PartyDto>, ProblemHttpResult>> UpdateAsync(string code, PartyEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdatePartyCommand(code, b.Version, b.Details, b.IsActive), ct)).ToOkResult();
}
