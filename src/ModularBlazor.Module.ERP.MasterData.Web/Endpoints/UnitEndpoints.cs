using ModularBlazor.Module.ERP.MasterData.UseCases.Units;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class UnitEndpoints
{
    public sealed record NewUnit(string Code, string? NameEn, string? NameAr, string? EtaUnitCode = null);
    public sealed record UnitEdit(int Version, string? NameEn, string? NameAr, bool IsActive, string? EtaUnitCode = null);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListUnits");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreateUnit");
        group.MapPost("/standard", AddStandardAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_AddStandardUnits");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdateUnit");
    }

    private static async Task<Results<Ok<IReadOnlyList<UnitDto>>, ProblemHttpResult>> ListAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListUnitsQuery(), ct)).ToOkResult();

    private static async Task<Results<Created<UnitDto>, ProblemHttpResult>> CreateAsync(NewUnit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateUnitCommand(b.Code, b.NameEn, b.NameAr, b.EtaUnitCode), ct)).ToCreatedResult(u => $"units/{u.Code}");

    private static async Task<Results<Ok<IReadOnlyList<UnitDto>>, ProblemHttpResult>> AddStandardAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new AddStandardUnitsCommand(), ct)).ToOkResult();

    private static async Task<Results<Ok<UnitDto>, ProblemHttpResult>> UpdateAsync(string code, UnitEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateUnitCommand(code, b.Version, b.NameEn, b.NameAr, b.IsActive, b.EtaUnitCode), ct)).ToOkResult();
}
