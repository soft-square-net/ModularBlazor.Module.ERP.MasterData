using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Items;

/// <param name="Tracking">"None", "Batch" or "Serial".</param>
public sealed record ItemDto(
    string Code, string NameEn, string NameAr, string UnitCode, bool IsStockable, string Tracking, string? Barcode,
    string? SalesTaxCode, string? PurchaseTaxCode, bool IsActive, int Version, IReadOnlyList<ChangeDto> History,
    string? EtaCodeType = null, string? EtaCode = null)
{
    public static ItemDto From(Item i) => new(i.Code, i.NameEn, i.NameAr, i.UnitCode, i.IsStockable, i.Tracking.ToString(), i.Barcode,
        i.SalesTaxCode, i.PurchaseTaxCode, i.IsActive, i.Version, ChangeDto.From(i.History), i.EtaCodeType, i.EtaCode);
}

public sealed record ItemPage(IReadOnlyList<ItemDto> Items, int Page, int PageSize, int Total);

public sealed record ListItemsQuery(string? Search, bool StockableOnly, int Page = 1, int PageSize = 20) : IQuery<Result<ItemPage>>;

public sealed class ListItemsHandler(IReadRepository<Item> items, IOptions<MasterDataOptions> options) : IQueryHandler<ListItemsQuery, Result<ItemPage>>
{
    public async ValueTask<Result<ItemPage>> Handle(ListItemsQuery query, CancellationToken ct)
    {
        if (query.Page is < 1 or > 1_000_000 || query.PageSize < 1 || query.PageSize > options.Value.MaxPageSize)
            return Result<ItemPage>.Invalid(new ValidationError("page", $"The page starts at 1 and holds 1 to {options.Value.MaxPageSize} items."));

        var spec = new ItemsPageSpec(query.Search, query.StockableOnly, query.Page, query.PageSize);
        var found = await items.ListAsync(spec, ct);
        return new ItemPage([.. found.Select(ItemDto.From)], query.Page, query.PageSize, await items.CountAsync(spec, ct));
    }
}

public sealed record GetItemQuery(string Code) : IQuery<Result<ItemDto>>;

public sealed class GetItemHandler(IReadRepository<Item> items) : IQueryHandler<GetItemQuery, Result<ItemDto>>
{
    public async ValueTask<Result<ItemDto>> Handle(GetItemQuery query, CancellationToken ct) =>
        await items.FirstOrDefaultAsync(new ItemByCodeSpec(query.Code.ToUpperInvariant()), ct) is { } item
            ? ItemDto.From(item)
            : Result<ItemDto>.NotFound($"There is no item {query.Code}.");
}

/// <param name="Tracking">"None", "Batch" or "Serial"; only a stocked item is tracked.</param>
public sealed record CreateItemCommand(string Code, ItemDetails Details, bool IsStockable, string? Tracking) : ICommand<Result<ItemDto>>;

public sealed class CreateItemHandler(
    IRepository<Item> items, IReadRepository<UnitOfMeasure> units, IReadRepository<TaxCode> taxes,
    IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<CreateItemCommand, Result<ItemDto>>
{
    public async ValueTask<Result<ItemDto>> Handle(CreateItemCommand command, CancellationToken ct)
    {
        var tracking = Tracking.None;
        if (!string.IsNullOrWhiteSpace(command.Tracking) && (!Enum.TryParse(command.Tracking, ignoreCase: true, out tracking) || !Enum.IsDefined(tracking)))
            return Result<ItemDto>.Invalid(new ValidationError("tracking", "The tracking is None, Batch or Serial."));

        var item = Item.Create(command.Code, command.Details, command.IsStockable, tracking, access.UserId, clock.GetUtcNow());
        if (await items.FirstOrDefaultAsync(new ItemByCodeSpec(item.Code), ct) is not null)
            return Result<ItemDto>.Conflict($"The item {item.Code} already exists.");
        if (await ItemReferences.CheckAsync(item, null, units, taxes, ct) is { } problem) return Result<ItemDto>.Invalid(problem);

        ItemEvents.Publish(events, item);
        await items.AddAsync(item, ct);
        return ItemDto.From(item);
    }
}

public sealed record UpdateItemCommand(string Code, int Version, ItemDetails Details, bool IsActive) : ICommand<Result<ItemDto>>;

public sealed class UpdateItemHandler(
    IRepository<Item> items, IReadRepository<UnitOfMeasure> units, IReadRepository<TaxCode> taxes,
    IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<UpdateItemCommand, Result<ItemDto>>
{
    public async ValueTask<Result<ItemDto>> Handle(UpdateItemCommand command, CancellationToken ct)
    {
        var item = await items.FirstOrDefaultAsync(new ItemByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (item is null) return Result<ItemDto>.NotFound($"There is no item {command.Code}.");
        if (item.Version != command.Version) return Result<ItemDto>.Conflict(Stale.Message($"The item {item.Code}"));

        var before = (item.UnitCode, item.SalesTaxCode, item.PurchaseTaxCode);
        item.Update(command.Details, command.IsActive, access.UserId, clock.GetUtcNow());
        // A unit or tax code made inactive since stays on the items that already have it.
        if (await ItemReferences.CheckAsync(item, before, units, taxes, ct) is { } problem) return Result<ItemDto>.Invalid(problem);

        ItemEvents.Publish(events, item);
        await items.UpdateAsync(item, ct);
        return ItemDto.From(item);
    }
}

internal static class ItemReferences
{
    /// <summary>The unit and tax codes an item names must exist and be active; one it already had is not checked again.</summary>
    public static async Task<ValidationError?> CheckAsync(
        Item item, (string Unit, string? Sales, string? Purchase)? before,
        IReadRepository<UnitOfMeasure> units, IReadRepository<TaxCode> taxes, CancellationToken ct)
    {
        if (before?.Unit != item.UnitCode && await units.FirstOrDefaultAsync(new UnitByCodeSpec(item.UnitCode), ct) is not { IsActive: true })
            return new ValidationError("unitCode", $"Add the unit {item.UnitCode}, or make it active, first.");
        if (item.SalesTaxCode is { } sales && before?.Sales != sales && await Tax(sales, taxes, ct) is { } s) return s;
        if (item.PurchaseTaxCode is { } purchase && before?.Purchase != purchase && await Tax(purchase, taxes, ct) is { } p) return p;
        return null;
    }

    private static async Task<ValidationError?> Tax(string code, IReadRepository<TaxCode> taxes, CancellationToken ct) =>
        await taxes.FirstOrDefaultAsync(new TaxCodeByCodeSpec(code), ct) is { IsActive: true }
            ? null
            : new ValidationError("taxCode", $"Add the tax code {code}, or make it active, first.");
}

/// <summary>The history stays here: a module that needs it asks for the item.</summary>
internal static class ItemEvents
{
    public static void Publish(IIntegrationEvents events, Item i) => events.Publish(
        MasterDataEvents.ItemChanged,
        new ItemChanged(i.Code, i.NameEn, i.NameAr, i.UnitCode, i.IsStockable, i.Tracking.ToString(), i.Barcode, i.SalesTaxCode, i.PurchaseTaxCode, i.IsActive, i.Version, i.EtaCodeType, i.EtaCode),
        $"item:{i.Code}");
}
