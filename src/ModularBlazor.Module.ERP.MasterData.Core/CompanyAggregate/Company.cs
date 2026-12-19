namespace ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;

/// <summary>What can be changed about a company. Its code and base currency cannot: documents are kept in them.</summary>
public sealed record CompanyDetails(
    string? NameEn, string? NameAr, string? Country, string? TaxRegistrationNumber, string? CommercialRegister, int FiscalYearStartMonth);

/// <summary>A legal entity inside the tenant, with books of its own. It may point to its Organization unit.</summary>
public sealed class Company : AggregateRoot<int>, ITenantOwned
{
    public const int RegistrationMaxLength = 50;
    public const int PathMaxLength = 1024;

    private Company() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string BaseCurrency { get; private set; } = "";
    public string Country { get; private set; } = "";
    public string? TaxRegistrationNumber { get; private set; }
    public string? CommercialRegister { get; private set; }
    public int FiscalYearStartMonth { get; private set; }
    public Guid? UnitId { get; private set; }
    public string? UnitPath { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; }

    public static Company Create(string code, string baseCurrency, CompanyDetails details)
    {
        var company = new Company
        {
            Code = Rules.Code(code, Rules.CompanyCodeMaxLength),
            BaseCurrency = Rules.Currency(baseCurrency),
            IsActive = true
        };
        company.Set(details);
        return company;
    }

    public void Update(CompanyDetails details, bool isActive)
    {
        Set(details);
        IsActive = isActive;
        Version++;
    }

    /// <summary>Points the company at an Organization unit, or at none. Part of a create or an update: no version of its own.</summary>
    public void SetUnit(Guid? unitId, string? path)
    {
        if (unitId is not null && (string.IsNullOrWhiteSpace(path) || path.Length > PathMaxLength))
            throw new DomainException("A unit needs its path.");
        UnitId = unitId;
        UnitPath = unitId is null ? null : path;
    }

    /// <summary>Organization moved the unit, or one above it (<c>org.unit-moved</c>). Not an edit: the version stays.</summary>
    public bool RebaseUnit(string oldPath, string newPath)
    {
        if (UnitPath is null || !(UnitPath == oldPath || UnitPath.StartsWith(oldPath + "/", StringComparison.Ordinal))) return false;
        UnitPath = newPath + UnitPath[oldPath.Length..];
        return true;
    }

    private void Set(CompanyDetails d)
    {
        (NameEn, NameAr) = Rules.Names(d.NameEn, d.NameAr);
        var country = d.Country?.Trim().ToUpperInvariant() ?? "";
        if (country.Length != 2 || !country.All(char.IsAsciiLetterUpper))
            throw new DomainException("A country is its two-letter code, e.g. EG.");
        if (d.FiscalYearStartMonth is < 1 or > 12) throw new DomainException("The fiscal year starts in a month from 1 to 12.");
        Country = country;
        TaxRegistrationNumber = Rules.Optional(d.TaxRegistrationNumber, RegistrationMaxLength, "A tax registration number");
        CommercialRegister = Rules.Optional(d.CommercialRegister, RegistrationMaxLength, "A commercial register number");
        FiscalYearStartMonth = d.FiscalYearStartMonth;
    }
}

/// <summary>One company by code, tracked.</summary>
public sealed class CompanyByCodeSpec : SingleResultSpecification<Company>
{
    public CompanyByCodeSpec(string code) => Query.Where(c => c.Code == code);
}

/// <summary>Every company, by code, untracked. A tenant has few.</summary>
public sealed class CompaniesSpec : Specification<Company>
{
    public CompaniesSpec() => Query.OrderBy(c => c.Code).AsNoTracking();
}

/// <summary>The companies at or below a unit path, tracked.</summary>
public sealed class CompaniesUnderSpec : Specification<Company>
{
    public CompaniesUnderSpec(string path)
    {
        var below = path + "/";
        Query.Where(c => c.UnitPath != null && (c.UnitPath == path || c.UnitPath.StartsWith(below)));
    }
}
