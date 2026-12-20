using ModularBlazor.Module.ERP.MasterData.UseCases.TaxCodes;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class TaxCodeEndpoints
{
    public sealed record NewTaxCode(string Code, string? NameEn, string? NameAr, string Kind, decimal Rate);
    public sealed record TaxCodeEdit(int Version, string? NameEn, string? NameAr, decimal Rate, bool IsActive);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListTaxCodes");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreateTaxCode");
        group.MapPost("/standard", AddStandardAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_AddStandardTaxCodes");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdateTaxCode");
    }

    private static async Task<Results<Ok<IReadOnlyList<TaxCodeDto>>, ProblemHttpResult>> ListAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListTaxCodesQuery(), ct)).ToOkResult();

    private static async Task<Results<Created<TaxCodeDto>, ProblemHttpResult>> CreateAsync(NewTaxCode b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateTaxCodeCommand(b.Code, b.NameEn, b.NameAr, b.Kind, b.Rate), ct)).ToCreatedResult(t => $"tax-codes/{t.Code}");

    private static async Task<Results<Ok<IReadOnlyList<TaxCodeDto>>, ProblemHttpResult>> AddStandardAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new AddStandardTaxCodesCommand(), ct)).ToOkResult();

    private static async Task<Results<Ok<TaxCodeDto>, ProblemHttpResult>> UpdateAsync(string code, TaxCodeEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateTaxCodeCommand(code, b.Version, b.NameEn, b.NameAr, b.Rate, b.IsActive), ct)).ToOkResult();
}
