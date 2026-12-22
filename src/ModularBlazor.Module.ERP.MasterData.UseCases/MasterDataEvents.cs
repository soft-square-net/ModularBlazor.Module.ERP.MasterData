namespace ModularBlazor.Module.ERP.MasterData.UseCases;

/// <summary>
/// The module's integration events. Each carries the whole record, keyed by codes, so a module that keeps a copy
/// replaces it with what arrives (a lower version than the copy's is stale). Never change a published version's data:
/// add a <c>v2</c> next to it.
/// </summary>
public static class MasterDataEvents
{
    public const string CompanyChanged = "erp-masterdata.company-changed.v1";
    public const string CurrencyChanged = "erp-masterdata.currency-changed.v1";
    public const string ExchangeRateChanged = "erp-masterdata.exchange-rate-changed.v1";

    public const string PartyChanged = "erp-masterdata.party-changed.v1";
    public const string PaymentTermChanged = "erp-masterdata.payment-term-changed.v1";
    public const string TaxCodeChanged = "erp-masterdata.tax-code-changed.v1";
    public const string UnitChanged = "erp-masterdata.unit-changed.v1";
    public const string ItemChanged = "erp-masterdata.item-changed.v1";

    /// <summary>Organization's unit moves, to keep the companies' unit paths.</summary>
    public const string UnitMoved = "org.unit-moved.v1";

    /// <summary>The patterns this module handles (the manifest's <c>Subscriptions</c>).</summary>
    public static IReadOnlyList<string> Subscriptions { get; } = [UnitMoved];
}

public sealed record CompanyChanged(
    string Code, string NameEn, string NameAr, string BaseCurrency, string Country, int FiscalYearStartMonth,
    Guid? UnitId, string? UnitPath, bool IsActive, int Version);

public sealed record CurrencyChanged(string Code, string NameEn, string NameAr, int Decimals, bool IsActive, int Version);

/// <summary><see cref="Removed"/>: the pair no longer has a rate entered for that day.</summary>
public sealed record ExchangeRateChanged(string From, string To, DateOnly Date, decimal Rate, bool Removed, int Version);

public sealed record PartyChanged(
    string Code, string NameEn, string NameAr, bool IsCustomer, bool IsSupplier, string? TaxRegistrationNumber, string Country,
    string? PaymentTermCode, bool IsActive, int Version, decimal? CreditLimit = null);

public sealed record PaymentTermChanged(string Code, string NameEn, string NameAr, int DueDays, bool FromEndOfMonth, bool IsActive, int Version);

/// <param name="Kind">"Vat", "Exempt" or "Withholding".</param>
/// <param name="Rate">A percentage.</param>
public sealed record TaxCodeChanged(string Code, string NameEn, string NameAr, string Kind, decimal Rate, bool IsActive, int Version);

public sealed record UnitChanged(string Code, string NameEn, string NameAr, bool IsActive, int Version, string? EtaUnitCode = null);

/// <param name="Tracking">"None", "Batch" or "Serial". Whether an item is stocked and how it is tracked never change.</param>
public sealed record ItemChanged(
    string Code, string NameEn, string NameAr, string UnitCode, bool IsStockable, string Tracking, string? Barcode,
    string? SalesTaxCode, string? PurchaseTaxCode, bool IsActive, int Version, string? EtaCodeType = null, string? EtaCode = null);
