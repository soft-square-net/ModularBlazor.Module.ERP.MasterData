using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Companies;

public sealed record CompanyDto(
    string Code, string NameEn, string NameAr, string BaseCurrency, string Country, string? TaxRegistrationNumber,
    string? CommercialRegister, int FiscalYearStartMonth, Guid? UnitId, string? UnitPath, bool IsActive, int Version)
{
    public static CompanyDto From(Company c) => new(c.Code, c.NameEn, c.NameAr, c.BaseCurrency, c.Country, c.TaxRegistrationNumber,
        c.CommercialRegister, c.FiscalYearStartMonth, c.UnitId, c.UnitPath, c.IsActive, c.Version);
}

public sealed record ListCompaniesQuery : IQuery<Result<IReadOnlyList<CompanyDto>>>;

public sealed class ListCompaniesHandler(IReadRepository<Company> companies) : IQueryHandler<ListCompaniesQuery, Result<IReadOnlyList<CompanyDto>>>
{
    public async ValueTask<Result<IReadOnlyList<CompanyDto>>> Handle(ListCompaniesQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<CompanyDto>>.Success([.. (await companies.ListAsync(new CompaniesSpec(), ct)).Select(CompanyDto.From)]);
}

public sealed record GetCompanyQuery(string Code) : IQuery<Result<CompanyDto>>;

public sealed class GetCompanyHandler(IReadRepository<Company> companies) : IQueryHandler<GetCompanyQuery, Result<CompanyDto>>
{
    public async ValueTask<Result<CompanyDto>> Handle(GetCompanyQuery query, CancellationToken ct) =>
        await companies.FirstOrDefaultAsync(new CompanyByCodeSpec(query.Code.ToUpperInvariant()), ct) is { } company
            ? CompanyDto.From(company)
            : Result<CompanyDto>.NotFound($"There is no company {query.Code}.");
}

public sealed record CreateCompanyCommand(string Code, string BaseCurrency, CompanyDetails Details, Guid? UnitId) : ICommand<Result<CompanyDto>>;

public sealed class CreateCompanyHandler(
    IRepository<Company> companies, IReadRepository<Currency> currencies, IUnitLookup units, IIntegrationEvents events)
    : ICommandHandler<CreateCompanyCommand, Result<CompanyDto>>
{
    public async ValueTask<Result<CompanyDto>> Handle(CreateCompanyCommand command, CancellationToken ct)
    {
        var company = Company.Create(command.Code, command.BaseCurrency, command.Details);
        if (await companies.FirstOrDefaultAsync(new CompanyByCodeSpec(company.Code), ct) is not null)
            return Result<CompanyDto>.Conflict($"The company {company.Code} already exists.");
        if (await currencies.FirstOrDefaultAsync(new CurrencyByCodeSpec(company.BaseCurrency), ct) is not { IsActive: true })
            return Result<CompanyDto>.Invalid(new ValidationError("baseCurrency", $"Add the currency {company.BaseCurrency}, or make it active, first."));
        var linked = await CompanyUnits.LinkAsync(company, command.UnitId, units, ct);
        if (!linked.IsSuccess) return linked.As<CompanyDto>();

        CompanyEvents.Publish(events, company);
        await companies.AddAsync(company, ct);
        return CompanyDto.From(company);
    }
}

public sealed record UpdateCompanyCommand(string Code, int Version, CompanyDetails Details, Guid? UnitId, bool IsActive)
    : ICommand<Result<CompanyDto>>;

public sealed class UpdateCompanyHandler(IRepository<Company> companies, IUnitLookup units, IIntegrationEvents events)
    : ICommandHandler<UpdateCompanyCommand, Result<CompanyDto>>
{
    public async ValueTask<Result<CompanyDto>> Handle(UpdateCompanyCommand command, CancellationToken ct)
    {
        var company = await companies.FirstOrDefaultAsync(new CompanyByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (company is null) return Result<CompanyDto>.NotFound($"There is no company {command.Code}.");
        if (company.Version != command.Version) return Result<CompanyDto>.Conflict(Stale.Message($"The company {company.Code}"));

        // An unchanged unit is not asked about again: the rest can be edited while Organization is away.
        if (command.UnitId != company.UnitId)
        {
            var linked = await CompanyUnits.LinkAsync(company, command.UnitId, units, ct);
            if (!linked.IsSuccess) return linked.As<CompanyDto>();
        }
        company.Update(command.Details, command.IsActive);
        CompanyEvents.Publish(events, company);
        await companies.UpdateAsync(company, ct);
        return CompanyDto.From(company);
    }
}

/// <summary>This module's copy of what it reads from Organization's <c>org.unit-moved.v1</c>.</summary>
public sealed record UnitMoved(Guid UnitId, string OldPath, string NewPath);

/// <summary>
/// Keeps the companies' unit paths in step with Organization's tree. The platform saves the changes with the inbox row,
/// so it never saves. Subscribers of the company events hear of the new path at the company's next change.
/// </summary>
public sealed class UnitMovedHandler(IRepository<Company> companies) : IIntegrationEventHandler
{
    public async Task HandleAsync(IntegrationEnvelope envelope, CancellationToken ct)
    {
        var moved = envelope.DataAs<UnitMoved>();
        if (string.IsNullOrEmpty(moved.OldPath) || string.IsNullOrEmpty(moved.NewPath)) return;
        foreach (var company in await companies.ListAsync(new CompaniesUnderSpec(moved.OldPath), ct))
            company.RebaseUnit(moved.OldPath, moved.NewPath);
    }
}

internal static class CompanyUnits
{
    /// <summary>The path comes from Organization, never from the caller.</summary>
    public static async Task<Result> LinkAsync(Company company, Guid? unitId, IUnitLookup units, CancellationToken ct)
    {
        if (unitId is not { } id)
        {
            company.SetUnit(null, null);
            return Result.Success();
        }
        try
        {
            if (await units.FindAsync(id, ct) is not { } unit)
                return Result.Invalid(new ValidationError("unitId", "There is no such unit in your organization."));
            company.SetUnit(unit.Id, unit.Path);
            return Result.Success();
        }
        catch (UnitLookupUnavailableException)
        {
            return Result.Unavailable("Organization cannot be reached, so the unit cannot be checked. Try again later.");
        }
    }
}

internal static class CompanyEvents
{
    public static void Publish(IIntegrationEvents events, Company c) => events.Publish(
        MasterDataEvents.CompanyChanged,
        new CompanyChanged(c.Code, c.NameEn, c.NameAr, c.BaseCurrency, c.Country, c.FiscalYearStartMonth, c.UnitId, c.UnitPath, c.IsActive, c.Version),
        $"company:{c.Code}");
}
