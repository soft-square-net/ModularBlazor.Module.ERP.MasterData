using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases.Companies;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class CompanyEndpoints
{
    public sealed record NewCompany(
        string Code, string BaseCurrency, string? NameEn, string? NameAr, string? Country, string? TaxRegistrationNumber,
        string? CommercialRegister, int FiscalYearStartMonth, Guid? UnitId);

    public sealed record CompanyEdit(
        int Version, string? NameEn, string? NameAr, string? Country, string? TaxRegistrationNumber, string? CommercialRegister,
        int FiscalYearStartMonth, Guid? UnitId, bool IsActive);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListCompanies");
        group.MapGet("/{code}", GetAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_GetCompany");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreateCompany");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdateCompany");
    }

    private static async Task<Results<Ok<IReadOnlyList<CompanyDto>>, ProblemHttpResult>> ListAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListCompaniesQuery(), ct)).ToOkResult();

    private static async Task<Results<Ok<CompanyDto>, ProblemHttpResult>> GetAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetCompanyQuery(code), ct)).ToOkResult();

    private static async Task<Results<Created<CompanyDto>, ProblemHttpResult>> CreateAsync(NewCompany b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateCompanyCommand(b.Code, b.BaseCurrency,
            new CompanyDetails(b.NameEn, b.NameAr, b.Country, b.TaxRegistrationNumber, b.CommercialRegister, b.FiscalYearStartMonth), b.UnitId), ct))
        .ToCreatedResult(c => $"companies/{c.Code}");

    private static async Task<Results<Ok<CompanyDto>, ProblemHttpResult>> UpdateAsync(string code, CompanyEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateCompanyCommand(code, b.Version,
            new CompanyDetails(b.NameEn, b.NameAr, b.Country, b.TaxRegistrationNumber, b.CommercialRegister, b.FiscalYearStartMonth), b.UnitId, b.IsActive), ct))
        .ToOkResult();
}
