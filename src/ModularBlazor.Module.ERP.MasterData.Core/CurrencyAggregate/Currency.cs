using ModularBlazor.Module.ERP.BuildingBlocks;

namespace ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;

/// <summary>A currency the tenant works in. Its code never changes: documents and other modules refer to it by code.</summary>
public sealed class Currency : AggregateRoot<int>, ITenantOwned
{
    private Currency() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public int Decimals { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; }

    /// <summary><paramref name="decimals"/> left out takes the currency's ISO 4217 minor units.</summary>
    public static Currency Create(string code, string? nameEn, string? nameAr, int? decimals = null)
    {
        var currency = new Currency { Code = Rules.Currency(code), IsActive = true };
        currency.Set(nameEn, nameAr, decimals ?? Amounts.DecimalsOf(currency.Code));
        return currency;
    }

    public void Update(string? nameEn, string? nameAr, int decimals, bool isActive)
    {
        Set(nameEn, nameAr, decimals);
        IsActive = isActive;
        Version++;
    }

    private void Set(string? nameEn, string? nameAr, int decimals)
    {
        if (decimals is < 0 or > Amounts.MoneyScale)
            throw new DomainException($"A currency has 0 to {Amounts.MoneyScale} decimals.");
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        Decimals = decimals;
    }
}

/// <summary>The currencies offered as a starting list.</summary>
public static class StandardCurrencies
{
    public static IReadOnlyList<(string Code, string NameEn, string NameAr)> All { get; } =
    [
        ("EGP", "Egyptian pound", "جنيه مصري"),
        ("USD", "US dollar", "دولار أمريكي"),
        ("EUR", "Euro", "يورو"),
        ("GBP", "Pound sterling", "جنيه إسترليني"),
        ("SAR", "Saudi riyal", "ريال سعودي"),
        ("AED", "UAE dirham", "درهم إماراتي"),
        ("KWD", "Kuwaiti dinar", "دينار كويتي")
    ];
}

/// <summary>One currency by code, tracked.</summary>
public sealed class CurrencyByCodeSpec : SingleResultSpecification<Currency>
{
    public CurrencyByCodeSpec(string code) => Query.Where(c => c.Code == code);
}

/// <summary>Every currency, by code, untracked.</summary>
public sealed class CurrenciesSpec : Specification<Currency>
{
    public CurrenciesSpec() => Query.OrderBy(c => c.Code).AsNoTracking();
}
