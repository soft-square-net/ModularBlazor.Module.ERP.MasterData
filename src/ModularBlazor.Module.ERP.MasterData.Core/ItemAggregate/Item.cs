using ModularBlazor.Module.ERP.BuildingBlocks;
using ModularBlazor.Module.ERP.MasterData.Core.ChangeHistory;

namespace ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;

/// <summary>How stock of an item is told apart. A batch has an expiry date; a serial number is one unit.</summary>
public enum Tracking
{
    None = 0,
    Batch = 1,
    Serial = 2
}

/// <summary>
/// A good or a service that documents carry. Whether it is stocked and how it is tracked is decided when it is
/// created and never changes: stock already moved under one way cannot be read under another.
/// </summary>
public sealed class Item : AggregateRoot<int>, ITenantOwned
{
    public const int CodeMaxLength = 30;
    public const int BarcodeMaxLength = 50;

    private readonly List<ChangeEntry> _history = [];

    private Item() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public string UnitCode { get; private set; } = "";
    public bool IsStockable { get; private set; }
    public Tracking Tracking { get; private set; }
    public string? Barcode { get; private set; }
    public string? SalesTaxCode { get; private set; }
    public string? PurchaseTaxCode { get; private set; }

    /// <summary>For e-invoicing (ETA): "GS1" or "EGS", and the item's code of that kind. Both or neither.</summary>
    public string? EtaCodeType { get; private set; }

    public string? EtaCode { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; }
    public IReadOnlyList<ChangeEntry> History => _history;

    public static Item Create(string code, ItemDetails details, bool isStockable, Tracking tracking, string? user, DateTimeOffset at)
    {
        if (!Enum.IsDefined(tracking)) throw new DomainException("An item is not tracked, tracked by batch, or tracked by serial number.");
        if (!isStockable && tracking != Tracking.None) throw new DomainException("Only a stocked item can be tracked by batch or serial number.");
        var item = new Item { Code = Rules.Code(code, CodeMaxLength), IsStockable = isStockable, Tracking = tracking, IsActive = true };
        item.Set(details);
        item.Record(user, at);
        return item;
    }

    public void Update(ItemDetails details, bool isActive, string? user, DateTimeOffset at)
    {
        var before = (UnitCode, IsActive);
        Set(details);
        IsActive = isActive;
        Version++;
        if (before != (UnitCode, IsActive)) Record(user, at);
    }

    private void Set(ItemDetails d)
    {
        (NameEn, NameAr) = Rules.Names(d.NameEn, d.NameAr);
        UnitCode = Rules.Code(d.UnitCode, Core.UnitAggregate.UnitOfMeasure.CodeMaxLength);
        Barcode = Rules.Optional(d.Barcode, BarcodeMaxLength, "The barcode");
        SalesTaxCode = Optional(d.SalesTaxCode);
        PurchaseTaxCode = Optional(d.PurchaseTaxCode);
        (EtaCodeType, EtaCode) = EtaCodes(d.EtaCodeType, d.EtaCode);
    }

    public const int EtaCodeMaxLength = 100;

    /// <summary>ETA wants every line to name an item by a GS1 code (8, 12, 13 or 14 digits) or an EGS code (letters, digits and <c>-_.</c>).</summary>
    private static (string? Type, string? Code) EtaCodes(string? type, string? code)
    {
        var kind = string.IsNullOrWhiteSpace(type) ? null : type.Trim().ToUpperInvariant();
        var text = string.IsNullOrWhiteSpace(code) ? null : code.Trim();
        if (kind is null && text is null) return (null, null);
        if (kind is null || text is null) throw new DomainException("An ETA item code needs both its type (GS1 or EGS) and its code.");
        if (text.Length > EtaCodeMaxLength) throw new DomainException($"An ETA item code is at most {EtaCodeMaxLength} characters.");
        switch (kind)
        {
            case "GS1":
                if (!(text.Length is 8 or 12 or 13 or 14 && text.All(char.IsAsciiDigit))) throw new DomainException("A GS1 code is 8, 12, 13 or 14 digits.");
                break;
            case "EGS":
                if (!text.All(c => char.IsAsciiLetterOrDigit(c) || c is '-' or '_' or '.')) throw new DomainException("An EGS code has English letters, digits and - _ . only.");
                break;
            default:
                throw new DomainException("The ETA code type is GS1 or EGS.");
        }
        return (kind, text);
    }

    private static string? Optional(string? code) => string.IsNullOrWhiteSpace(code) ? null : Rules.Code(code, TaxCodeAggregate.TaxCode.CodeMaxLength);

    private void Record(string? user, DateTimeOffset at) => _history.Add(ChangeEntry.Of(user, at, $"unit {UnitCode}, {(IsActive ? "active" : "inactive")}"));
}

/// <summary>What an item's editor changes.</summary>
public sealed record ItemDetails(
    string? NameEn, string? NameAr, string? UnitCode, string? Barcode, string? SalesTaxCode, string? PurchaseTaxCode, string? EtaCodeType = null, string? EtaCode = null);

public sealed class ItemByCodeSpec : SingleResultSpecification<Item>
{
    public ItemByCodeSpec(string code) => Query.Where(i => i.Code == code);
}

/// <summary>A page of items by code, untracked. <c>search</c> looks in codes, names and barcodes.</summary>
public sealed class ItemsPageSpec : Specification<Item>
{
    public ItemsPageSpec(string? search, bool stockableOnly, int page, int pageSize)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            Query.Where(i => i.Code.ToLower().Contains(text) || i.NameEn.ToLower().Contains(text) || i.NameAr.ToLower().Contains(text)
                             || (i.Barcode != null && i.Barcode.ToLower().Contains(text)));
        }
        if (stockableOnly) Query.Where(i => i.IsStockable);
        Query.OrderBy(i => i.Code).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking();
    }
}
