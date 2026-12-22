using ModularBlazor.Module.ERP.BuildingBlocks;

namespace ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

/// <summary>What an item is counted in: piece, kilogram, box. Its code never changes.</summary>
public sealed class UnitOfMeasure : AggregateRoot<int>, ITenantOwned
{
    public const int CodeMaxLength = 10;

    private UnitOfMeasure() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public bool IsActive { get; private set; }

    /// <summary>For e-invoicing (ETA): the unit's international code (UN/ECE Recommendation 20), such as EA, KGM or LTR.</summary>
    public string? EtaUnitCode { get; private set; }
    public int Version { get; private set; }

    public static UnitOfMeasure Create(string code, string? nameEn, string? nameAr, string? etaUnitCode = null)
    {
        var unit = new UnitOfMeasure { Code = Rules.Code(code, CodeMaxLength), IsActive = true };
        (unit.NameEn, unit.NameAr) = Rules.Names(nameEn, nameAr);
        unit.EtaUnitCode = EtaUnit(etaUnitCode);
        return unit;
    }

    public void Update(string? nameEn, string? nameAr, bool isActive, string? etaUnitCode = null)
    {
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        EtaUnitCode = EtaUnit(etaUnitCode);
        IsActive = isActive;
        Version++;
    }

    private static string? EtaUnit(string? code)
    {
        var text = code?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(text)) return null;
        return text.Length is >= 2 and <= 5 && text.All(char.IsAsciiLetterOrDigit) ? text : throw new DomainException("An ETA unit code is 2 to 5 letters or digits, such as EA or KGM.");
    }
}

/// <summary>A starting list of common units, for the tenant to add in one step.</summary>
public static class StandardUnits
{
    public static IReadOnlyList<(string Code, string NameEn, string NameAr, string EtaCode)> All { get; } =
    [
        ("PCS", "Piece", "قطعة", "EA"),
        ("KG", "Kilogram", "كيلوجرام", "KGM"),
        ("G", "Gram", "جرام", "GRM"),
        ("L", "Litre", "لتر", "LTR"),
        ("M", "Metre", "متر", "MTR"),
        ("BOX", "Box", "علبة", "BX"),
        ("CARTON", "Carton", "كرتونة", "CT"),
        ("PACK", "Pack", "عبوة", "PK"),
        ("HOUR", "Hour", "ساعة", "HUR")
    ];
}

public sealed class UnitByCodeSpec : SingleResultSpecification<UnitOfMeasure>
{
    public UnitByCodeSpec(string code) => Query.Where(u => u.Code == code);
}

public sealed class UnitsSpec : Specification<UnitOfMeasure>
{
    public UnitsSpec() => Query.OrderBy(u => u.Code).AsNoTracking();
}
