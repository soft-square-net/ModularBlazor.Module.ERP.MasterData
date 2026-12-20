using System.Globalization;
using ModularBlazor.Module.ERP.BuildingBlocks;
using ModularBlazor.Module.ERP.MasterData.Core.ChangeHistory;

namespace ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;

/// <summary>Zero-rated is value added tax at 0; exempt is outside it. Tax returns report the two apart.</summary>
public enum TaxKind
{
    Vat = 0,
    Exempt = 1,
    Withholding = 2
}

/// <summary>A tax a document line can carry, as a percentage. Its code and kind never change.</summary>
public sealed class TaxCode : AggregateRoot<int>, ITenantOwned
{
    public const int CodeMaxLength = 20;

    private readonly List<ChangeEntry> _history = [];

    private TaxCode() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public TaxKind Kind { get; private set; }
    public decimal Rate { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; }
    public IReadOnlyList<ChangeEntry> History => _history;

    public static TaxCode Create(string code, string? nameEn, string? nameAr, TaxKind kind, decimal rate, string? user, DateTimeOffset at)
    {
        if (!Enum.IsDefined(kind)) throw new DomainException("A tax is value added tax, exempt or withholding.");
        var tax = new TaxCode { Code = Rules.Code(code, CodeMaxLength), Kind = kind, IsActive = true };
        tax.Set(nameEn, nameAr, rate);
        tax.Record(user, at);
        return tax;
    }

    public void Update(string? nameEn, string? nameAr, decimal rate, bool isActive, string? user, DateTimeOffset at)
    {
        var before = (Rate, IsActive);
        Set(nameEn, nameAr, rate);
        IsActive = isActive;
        Version++;
        if (before != (Rate, IsActive)) Record(user, at);
    }

    private void Set(string? nameEn, string? nameAr, decimal rate)
    {
        if (rate is < 0 or > 100 || decimal.Round(rate, Amounts.RateScale) != rate)
            throw new DomainException($"A rate is a percentage from 0 to 100, with at most {Amounts.RateScale} decimals.");
        if (Kind == TaxKind.Exempt && rate != 0) throw new DomainException("An exempt tax code has no rate.");
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        Rate = rate;
    }

    private void Record(string? user, DateTimeOffset at) => _history.Add(ChangeEntry.Of(
        user, at, $"{Rate.ToString("0.######", CultureInfo.InvariantCulture)}%, {(IsActive ? "active" : "inactive")}"));
}

/// <summary>
/// Egypt's usual codes, as a starting list an accountant should check against the current law: value added tax, and the
/// withholding rates on payments to local suppliers.
/// </summary>
public static class StandardTaxCodes
{
    public static IReadOnlyList<(string Code, string NameEn, string NameAr, TaxKind Kind, decimal Rate)> All { get; } =
    [
        ("VAT14", "VAT 14%", "ضريبة القيمة المضافة 14%", TaxKind.Vat, 14m),
        ("VAT0", "Zero-rated VAT", "ضريبة قيمة مضافة بسعر صفر", TaxKind.Vat, 0m),
        ("EXEMPT", "Exempt from VAT", "معفى من ضريبة القيمة المضافة", TaxKind.Exempt, 0m),
        ("WHT1", "Withholding on supplies and contracting", "خصم من المنبع على التوريدات والمقاولات", TaxKind.Withholding, 1m),
        ("WHT3", "Withholding on services", "خصم من المنبع على الخدمات", TaxKind.Withholding, 3m),
        ("WHT5", "Withholding on professional fees", "خصم من المنبع على أتعاب المهن الحرة", TaxKind.Withholding, 5m)
    ];
}

public sealed class TaxCodeByCodeSpec : SingleResultSpecification<TaxCode>
{
    public TaxCodeByCodeSpec(string code) => Query.Where(t => t.Code == code);
}

public sealed class TaxCodesSpec : Specification<TaxCode>
{
    public TaxCodesSpec() => Query.OrderBy(t => t.Kind).ThenBy(t => t.Code).AsNoTracking();
}
