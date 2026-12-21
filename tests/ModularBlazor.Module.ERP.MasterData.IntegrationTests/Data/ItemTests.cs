using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

namespace ModularBlazor.Module.ERP.MasterData.IntegrationTests.Data;

public sealed class ItemTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 12, 21, 9, 0, 0, TimeSpan.Zero);

    private static Item NewItem(string code, string name, Tracking tracking = Tracking.None, bool stockable = true, string? barcode = null) =>
        Item.Create(code, new ItemDetails(name, "صنف " + name, "PCS", barcode, "VAT14", null), stockable, tracking, "u", Now);

    [Fact]
    public async Task KeepsATrackedItemWithItsHistory()
    {
        await using (var context = database.For("items"))
            await new EfRepository<Item>(context).AddAsync(NewItem("MILK", "Milk", Tracking.Batch, barcode: "6221"), Ct);

        await using (var context = database.For("items"))
        {
            var repository = new EfRepository<Item>(context);
            var item = (await repository.FirstOrDefaultAsync(new ItemByCodeSpec("MILK"), Ct))!;
            item.Update(new ItemDetails("Milk", null, "L", "6221", "VAT14", null), true, "u2", Now.AddMinutes(1));
            await repository.UpdateAsync(item, Ct);
        }

        await using var read = database.For("items");
        var saved = (await new EfRepository<Item>(read).FirstOrDefaultAsync(new ItemByCodeSpec("MILK"), Ct))!;
        (saved.Tracking, saved.UnitCode, saved.SalesTaxCode, saved.Version).ShouldBe((Tracking.Batch, "L", "VAT14", 1));
        saved.History.OrderBy(h => h.ChangedAt).Select(h => h.ChangedBy).ShouldBe(["u", "u2"]);
    }

    [Fact]
    public async Task PagesAndSearchesByCodeNameAndBarcode()
    {
        await using (var context = database.For("search"))
            await new EfRepository<Item>(context).AddRangeAsync(
                [NewItem("A", "Alpha", barcode: "111"), NewItem("B", "Beta", Tracking.Serial, barcode: "222"), NewItem("S", "Service", stockable: false)], Ct);

        await using var read = database.For("search");
        var repository = new EfRepository<Item>(read);

        (await repository.ListAsync(new ItemsPageSpec(null, false, 2, 1), Ct)).Select(i => i.Code).ShouldBe(["B"]);
        (await repository.CountAsync(new ItemsPageSpec(null, true, 1, 10), Ct)).ShouldBe(2);
        (await repository.ListAsync(new ItemsPageSpec("222", false, 1, 10), Ct)).Select(i => i.Code).ShouldBe(["B"]);
        (await repository.ListAsync(new ItemsPageSpec("صنف gam", false, 1, 10), Ct)).ShouldBeEmpty();
        (await repository.ListAsync(new ItemsPageSpec("صنف Alp", false, 1, 10), Ct)).Select(i => i.Code).ShouldBe(["A"]);
    }

    [Fact]
    public async Task ACodeIsUniquePerTenantAndUnitsAreSaved()
    {
        await using (var context = database.For("tenant-a"))
        {
            await new EfRepository<Item>(context).AddAsync(NewItem("X", "Same"), Ct);
            await new EfRepository<UnitOfMeasure>(context).AddAsync(UnitOfMeasure.Create("PCS", "Piece", "قطعة"), Ct);
        }
        await using (var context = database.For("tenant-b"))
            await new EfRepository<Item>(context).AddAsync(NewItem("X", "Same"), Ct);

        await using var read = database.For("tenant-a");
        (await new EfRepository<UnitOfMeasure>(read).FirstOrDefaultAsync(new UnitByCodeSpec("PCS"), Ct))!.NameAr.ShouldBe("قطعة");

        await Should.ThrowAsync<Exception>(async () =>
        {
            await using var context = database.For("tenant-a");
            await new EfRepository<Item>(context).AddAsync(NewItem("X", "Again"), Ct);
        });
    }
}
