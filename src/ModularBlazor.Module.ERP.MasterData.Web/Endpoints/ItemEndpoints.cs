using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases.Items;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class ItemEndpoints
{
    /// <param name="Tracking">"None", "Batch" or "Serial"; only a stocked item is tracked. Neither it nor IsStockable can be changed later.</param>
    public sealed record NewItem(
        string Code, string? NameEn, string? NameAr, string UnitCode, bool IsStockable, string? Tracking, string? Barcode, string? SalesTaxCode, string? PurchaseTaxCode,
        string? EtaCodeType = null, string? EtaCode = null);

    public sealed record ItemEdit(
        int Version, string? NameEn, string? NameAr, string UnitCode, string? Barcode, string? SalesTaxCode, string? PurchaseTaxCode, bool IsActive,
        string? EtaCodeType = null, string? EtaCode = null);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListItems");
        group.MapGet("/{code}", GetAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_GetItem");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreateItem");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdateItem");
    }

    private static async Task<Results<Ok<ItemPage>, ProblemHttpResult>> ListAsync(
        ISender sender, CancellationToken ct, string? search = null, bool stockableOnly = false, int page = 1, int pageSize = 20) =>
        (await sender.Send(new ListItemsQuery(search, stockableOnly, page, pageSize), ct)).ToOkResult();

    private static async Task<Results<Ok<ItemDto>, ProblemHttpResult>> GetAsync(string code, ISender sender, CancellationToken ct) =>
        (await sender.Send(new GetItemQuery(code), ct)).ToOkResult();

    private static async Task<Results<Created<ItemDto>, ProblemHttpResult>> CreateAsync(NewItem b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreateItemCommand(b.Code, new ItemDetails(b.NameEn, b.NameAr, b.UnitCode, b.Barcode, b.SalesTaxCode, b.PurchaseTaxCode, b.EtaCodeType, b.EtaCode),
            b.IsStockable, b.Tracking), ct)).ToCreatedResult(i => $"items/{i.Code}");

    private static async Task<Results<Ok<ItemDto>, ProblemHttpResult>> UpdateAsync(string code, ItemEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdateItemCommand(code, b.Version, new ItemDetails(b.NameEn, b.NameAr, b.UnitCode, b.Barcode, b.SalesTaxCode, b.PurchaseTaxCode, b.EtaCodeType, b.EtaCode), b.IsActive), ct)).ToOkResult();
}
