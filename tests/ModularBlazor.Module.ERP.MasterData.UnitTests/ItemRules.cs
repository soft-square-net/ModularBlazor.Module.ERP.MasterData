using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases.Items;

namespace ModularBlazor.Module.ERP.MasterData.UnitTests;

public sealed class ItemRules
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = TestClock.Start;

    private static ItemDetails Details(string unit = "PCS", string? sales = null, string? purchase = null, string? barcode = null) =>
        new("Paper", null, unit, barcode, sales, purchase);

    [Fact]
    public void OnlyAStockedItemIsTracked()
    {
        Should.Throw<DomainException>(() => Item.Create("SVC", Details(), isStockable: false, Tracking.Batch, "u", Now));
        Item.Create("SVC", Details(), isStockable: false, Tracking.None, "u", Now).IsStockable.ShouldBeFalse();
        Item.Create("MILK", Details(), isStockable: true, Tracking.Batch, "u", Now).Tracking.ShouldBe(Tracking.Batch);
        Item.Create("PHONE", Details(), isStockable: true, Tracking.Serial, "u", Now).Tracking.ShouldBe(Tracking.Serial);
        Should.Throw<DomainException>(() => Item.Create("X", Details(), true, (Tracking)9, "u", Now));
    }

    [Fact]
    public void StockedAndTrackingNeverChangeOnUpdate()
    {
        var item = Item.Create("MILK", Details(), true, Tracking.Batch, "u", Now);
        item.Update(Details("KG", barcode: " 622 "), false, "u2", Now);

        (item.IsStockable, item.Tracking, item.UnitCode, item.Barcode, item.IsActive).ShouldBe((true, Tracking.Batch, "KG", "622", false));
    }

    [Fact]
    public void OnlyAChangeOfUnitOrStateIsRemembered()
    {
        var item = Item.Create("A", Details(), true, Tracking.None, "first", Now);
        item.Update(Details(barcode: "1"), true, "second", Now);
        item.History.Count.ShouldBe(1);

        item.Update(Details("BOX"), true, "third", Now);
        item.History.Count.ShouldBe(2);
        item.History[^1].Details.ShouldContain("BOX");
    }

    [Fact]
    public void ACodeIsEnglishLettersDigitsAndHyphens()
    {
        Item.Create("a-1", Details(), true, Tracking.None, "u", Now).Code.ShouldBe("A-1");
        Should.Throw<DomainException>(() => Item.Create("ورق", Details(), true, Tracking.None, "u", Now));
        Should.Throw<DomainException>(() => Item.Create(new string('A', 31), Details(), true, Tracking.None, "u", Now));
    }

    [Fact]
    public void AUnitNeedsACodeAndAName()
    {
        UnitOfMeasure.Create("pcs", "Piece", null).NameAr.ShouldBe("Piece");
        Should.Throw<DomainException>(() => UnitOfMeasure.Create("PCS", null, null));
        Should.Throw<DomainException>(() => UnitOfMeasure.Create(new string('P', 11), "Piece", null));
    }

    private (CreateItemHandler Handler, IRepository<Item> Items, IReadRepository<UnitOfMeasure> Units, IReadRepository<TaxCode> Taxes) Create()
    {
        var items = Substitute.For<IRepository<Item>>();
        var units = Substitute.For<IReadRepository<UnitOfMeasure>>();
        var taxes = Substitute.For<IReadRepository<TaxCode>>();
        return (new CreateItemHandler(items, units, taxes, Substitute.For<IIntegrationEvents>(), Substitute.For<IAccessScopes>(), new TestClock()), items, units, taxes);
    }

    [Fact]
    public async Task AnItemNeedsAUnitThatExists()
    {
        var (handler, items, _, _) = Create();

        (await handler.Handle(new CreateItemCommand("A", Details(), true, null), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        await items.DidNotReceive().AddAsync(Arg.Any<Item>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnItemNeedsTaxCodesThatExist()
    {
        var (handler, items, units, _) = Create();
        units.FirstOrDefaultAsync(Arg.Any<UnitByCodeSpec>(), Arg.Any<CancellationToken>()).Returns(UnitOfMeasure.Create("PCS", "Piece", null));

        (await handler.Handle(new CreateItemCommand("A", Details(sales: "VAT14"), true, null), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        await items.DidNotReceive().AddAsync(Arg.Any<Item>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task AnItemWithAKnownUnitAndTaxIsAdded()
    {
        var (handler, items, units, taxes) = Create();
        units.FirstOrDefaultAsync(Arg.Any<UnitByCodeSpec>(), Arg.Any<CancellationToken>()).Returns(UnitOfMeasure.Create("PCS", "Piece", null));
        taxes.FirstOrDefaultAsync(Arg.Any<TaxCodeByCodeSpec>(), Arg.Any<CancellationToken>())
            .Returns(TaxCode.Create("VAT14", "VAT", null, TaxKind.Vat, 14m, "u", Now));

        var result = await handler.Handle(new CreateItemCommand("A", Details(sales: "VAT14", purchase: "VAT14"), true, "Serial"), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Tracking.ShouldBe("Serial");
        await items.Received(1).AddAsync(Arg.Any<Item>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ATrackingThatIsNotOneOfThreeIsRefused()
    {
        var (handler, _, _, _) = Create();

        (await handler.Handle(new CreateItemCommand("A", Details(), true, "Lot"), Ct)).Status.ShouldBe(ResultStatus.Invalid);
    }
}
