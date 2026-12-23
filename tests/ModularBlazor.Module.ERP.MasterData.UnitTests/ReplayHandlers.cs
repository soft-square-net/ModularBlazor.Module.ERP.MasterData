using Microsoft.Extensions.Options;
using NSubstitute.ReceivedExtensions;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases;
using ModularBlazor.Module.ERP.MasterData.UseCases.Replay;

namespace ModularBlazor.Module.ERP.MasterData.UnitTests;

public sealed class ReplayHandlers
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    private readonly IRepository<Company> _companies = Substitute.For<IRepository<Company>>();
    private readonly IReadRepository<Item> _items = Substitute.For<IReadRepository<Item>>();
    private readonly IIntegrationEvents _events = Substitute.For<IIntegrationEvents>();

    private static Item NewItem(string code) => Item.Create(code, new ItemDetails("Item " + code, null, "PCS", null, null, null), true, Tracking.None, "u", Now);

    private static Company NewCompany(string code) => Company.Create(code, "EGP", new CompanyDetails("Co " + code, null, "EG", null, null, 1));

    private ReplayHandler Handler(int pageSize) => new(_companies, _items, _events, Options.Create(new MasterDataOptions { MaxPageSize = pageSize }));

    private List<(string Type, string Subject)> Published() =>
        [.. _events.ReceivedCalls().Where(c => c.GetMethodInfo().Name == nameof(IIntegrationEvents.Publish))
            .Select(c => ((string)c.GetArguments()[0]!, (string)c.GetArguments()[2]!))];

    [Fact]
    public async Task SendsEveryCompanyAndEveryItemWithTheCurrentVersionAndSavesAfterEachBatch()
    {
        _companies.ListAsync(Arg.Any<CompaniesSpec>(), Arg.Any<CancellationToken>()).Returns([NewCompany("A"), NewCompany("B")]);
        _items.ListAsync(Arg.Any<ItemsPageSpec>(), Arg.Any<CancellationToken>())
            .Returns([NewItem("I1"), NewItem("I2")], [NewItem("I3")]);

        var result = await Handler(2).Handle(new ReplayCommand(), Ct);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Sent.Select(s => (s.Event, s.Count)).ShouldBe([(MasterDataEvents.CompanyChanged, 2), (MasterDataEvents.ItemChanged, 3)]);
        Published().Select(p => p.Subject).ShouldBe(["company:A", "company:B", "item:I1", "item:I2", "item:I3"]);
        Published().Count(p => p.Type == MasterDataEvents.CompanyChanged).ShouldBe(2);
        // one save for the companies, one per page of items (the platform writes the outbox rows with it)
        await _companies.Received(3).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task CarriesTheVersionOfTheRecord()
    {
        var company = NewCompany("A");
        _companies.ListAsync(Arg.Any<CompaniesSpec>(), Arg.Any<CancellationToken>()).Returns([company]);
        _items.ListAsync(Arg.Any<ItemsPageSpec>(), Arg.Any<CancellationToken>()).Returns([]);

        await Handler(100).Handle(new ReplayCommand(), Ct);

        var sent = (CompanyChanged)_events.ReceivedCalls().Single(c => c.GetMethodInfo().Name == nameof(IIntegrationEvents.Publish)).GetArguments()[1]!;
        (sent.Code, sent.Version).ShouldBe(("A", company.Version));
    }

    [Fact]
    public async Task WithNothingStoredSendsNothing()
    {
        _companies.ListAsync(Arg.Any<CompaniesSpec>(), Arg.Any<CancellationToken>()).Returns([]);
        _items.ListAsync(Arg.Any<ItemsPageSpec>(), Arg.Any<CancellationToken>()).Returns([]);

        var result = await Handler(100).Handle(new ReplayCommand(), Ct);

        result.Value.Sent.Sum(s => s.Count).ShouldBe(0);
        Published().ShouldBeEmpty();
    }

    [Fact]
    public void ReplayIsItsOwnPermissionAndIsBlockedWhileActing()
    {
        var permission = MasterDataPermissions.All.Single(p => p.Name == MasterDataPermissions.Replay);
        permission.BlockedWhileActing.ShouldBeTrue();
        MasterDataPermissions.Replay.ShouldBe("erp-masterdata.replay");
        MasterDataPermissions.Replay.ShouldNotBe(MasterDataPermissions.Read);
        MasterDataPermissions.Replay.ShouldNotBe(MasterDataPermissions.Write);
    }
}
