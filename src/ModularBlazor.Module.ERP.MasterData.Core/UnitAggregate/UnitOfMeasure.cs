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
    public int Version { get; private set; }

    public static UnitOfMeasure Create(string code, string? nameEn, string? nameAr)
    {
        var unit = new UnitOfMeasure { Code = Rules.Code(code, CodeMaxLength), IsActive = true };
        (unit.NameEn, unit.NameAr) = Rules.Names(nameEn, nameAr);
        return unit;
    }

    public void Update(string? nameEn, string? nameAr, bool isActive)
    {
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        IsActive = isActive;
        Version++;
    }
}

/// <summary>A starting list of common units, for the tenant to add in one step.</summary>
public static class StandardUnits
{
    public static IReadOnlyList<(string Code, string NameEn, string NameAr)> All { get; } =
    [
        ("PCS", "Piece", "قطعة"),
        ("KG", "Kilogram", "كيلوجرام"),
        ("G", "Gram", "جرام"),
        ("L", "Litre", "لتر"),
        ("M", "Metre", "متر"),
        ("BOX", "Box", "علبة"),
        ("CARTON", "Carton", "كرتونة"),
        ("PACK", "Pack", "عبوة"),
        ("HOUR", "Hour", "ساعة")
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
