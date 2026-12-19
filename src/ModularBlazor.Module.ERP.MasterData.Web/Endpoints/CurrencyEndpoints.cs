using ModularBlazor.Module.ERP.MasterData.UseCases.Currencies;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class CurrencyEndpoints
{
    public sealed record NewCurrency(string Code, string? NameEn, string? NameAr, int? Decimals);
    public sealed record CurrencyEdit(int Version, string? NameEn, string? NameAr, int Decimals, bool IsActive);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListCurrencies");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreateCurrency");
        group.MapPost("/standard", AddStandardAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_AddStandardCurrencies");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdateCurrency");
    }

    private static async Task<Results<Ok<IReadOnlyList<CurrencyDto>>, ProblemHttpResult>> ListAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListCurrenciesQuery(), ct)).ToOkResult();

    private static async Task<Results<Created<CurrencyDto>, ProblemHttpResult>> CreateAsync(NewCurrency b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateCurrencyCommand(b.Code, b.NameEn, b.NameAr, b.Decimals), ct)).ToCreatedResult(c => $"currencies/{c.Code}");

    private static async Task<Results<Ok<IReadOnlyList<CurrencyDto>>, ProblemHttpResult>> AddStandardAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new AddStandardCurrenciesCommand(), ct)).ToOkResult();

    private static async Task<Results<Ok<CurrencyDto>, ProblemHttpResult>> UpdateAsync(string code, CurrencyEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateCurrencyCommand(code, b.Version, b.NameEn, b.NameAr, b.Decimals, b.IsActive), ct)).ToOkResult();
}
