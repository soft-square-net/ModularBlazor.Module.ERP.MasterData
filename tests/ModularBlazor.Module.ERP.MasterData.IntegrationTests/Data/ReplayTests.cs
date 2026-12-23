using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Data;
using soft.square.net.WebApi.Data.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Infrastructure.Data;
using ModularBlazor.Module.ERP.MasterData.UseCases;
using ModularBlazor.Module.ERP.MasterData.UseCases.Replay;

namespace ModularBlazor.Module.ERP.MasterData.IntegrationTests.Data;

/// <summary>With the platform's real integration events: a replay writes one outbox row per company and item, through its own save, and changes no record.</summary>
public sealed class ReplayTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 12, 23, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task WritesTheirEventsToTheOutboxAndChangesNothing()
    {
        await using (var seed = database.For("replay1"))
        {
            await new EfRepository<Company>(seed).AddAsync(Company.Create("HQ", "EGP", new CompanyDetails("Nile Press", null, "EG", null, null, 1)), Ct);
            await new EfRepository<Item>(seed).AddRangeAsync(
                [.. new[] { "A", "B", "C" }.Select(c => Item.Create(c, new ItemDetails("Item " + c, null, "PCS", null, null, null), true, Tracking.None, "u", Now))], Ct);
        }

        await using var context = database.For("replay1");
        var events = new IntegrationEvents<MasterDataDbContext>(context, new IntegrationEventContext(), new IntegrationEventsSettings<MasterDataDbContext>(new IntegrationEventsOptions { Source = "erp-masterdata" }));
        var result = await new ReplayHandler(new EfRepository<Company>(context), new EfRepository<Item>(context), events, Options.Create(new MasterDataOptions { MaxPageSize = 2 }))
            .Handle(new ReplayCommand(), Ct);

        result.Value.Sent.Select(s => (s.Event, s.Count)).ShouldBe([(MasterDataEvents.CompanyChanged, 1), (MasterDataEvents.ItemChanged, 3)]);
        context.ChangeTracker.Clear(); // what the handler saved, and nothing more: no SaveChanges of the test's own
        var written = await context.Set<OutboxMessage>().Select(m => m.Type).ToListAsync(Ct);
        written.Count(t => t == MasterDataEvents.CompanyChanged).ShouldBe(1);
        written.Count(t => t == MasterDataEvents.ItemChanged).ShouldBe(3);
        (await context.Set<Item>().Select(i => i.Version).ToListAsync(Ct)).ShouldAllBe(v => v == 0);
    }
}
