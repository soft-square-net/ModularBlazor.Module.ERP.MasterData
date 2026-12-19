using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;

namespace ModularBlazor.Module.ERP.MasterData.IntegrationTests.Data;

/// <summary>The mappings and specifications on PostgreSQL. Each test uses a tenant of its own.</summary>
public sealed class PostgreSqlTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static readonly DateOnly Day = new(2026, 12, 1);
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private async Task AddAsync<T>(string tenant, params T[] items) where T : class, IAggregateRoot
    {
        await using var context = database.For(tenant);
        await new EfRepository<T>(context).AddRangeAsync(items, Ct);
    }

    private static Company NewCompany(string code, string? path = null)
    {
        var company = Company.Create(code, "EGP", new CompanyDetails(code, null, "EG", null, null, 7));
        if (path is not null) company.SetUnit(Guid.NewGuid(), path);
        return company;
    }

    [Fact]
    public async Task TheMigrationsBuildTheDatabaseTheModelDescribes()
    {
        await using var context = database.For("acme");

        (await context.Database.GetPendingMigrationsAsync(Ct)).ShouldBeEmpty();
        context.Database.HasPendingModelChanges().ShouldBeFalse();
    }

    [Fact]
    public async Task ACodeIsUniqueInItsTenantOnly()
    {
        await AddAsync("codes", NewCompany("HQ"));
        await AddAsync("other-codes", NewCompany("HQ"));

        await Should.ThrowAsync<DbUpdateException>(() => AddAsync("codes", NewCompany("HQ")));
    }

    [Fact]
    public async Task FindsTheLatestRateOnOrBeforeADayWithAllItsDecimals()
    {
        await AddAsync("rates",
            ExchangeRate.Create("USD", "EGP", Day, 47.5m),
            ExchangeRate.Create("USD", "EGP", Day.AddDays(5), 48.123456m),
            ExchangeRate.Create("USD", "EGP", Day.AddDays(20), 60m));

        await using var context = database.For("rates");
        var found = await new EfRepository<ExchangeRate>(context).FirstOrDefaultAsync(new LatestRateSpec("USD", "EGP", Day.AddDays(10)), Ct);

        (found!.Date, found.Rate).ShouldBe((Day.AddDays(5), 48.123456m));
    }

    [Fact]
    public async Task FindsTheCompaniesUnderAUnit()
    {
        await AddAsync("units", NewCompany("A", "/r/a"), NewCompany("B", "/r/a/b"), NewCompany("C", "/r/ab"), NewCompany("D"));

        await using var context = database.For("units");
        var under = await new EfRepository<Company>(context).ListAsync(new CompaniesUnderSpec("/r/a"), Ct);

        under.Select(c => c.Code).Order().ShouldBe(["A", "B"]);
    }

    [Fact]
    public async Task AStaleEditIsRefused()
    {
        await AddAsync("stale", Currency.Create("EGP", "Egyptian pound", null));

        await using var first = database.For("stale");
        await using var second = database.For("stale");
        var mine = await new EfRepository<Currency>(first).FirstOrDefaultAsync(new CurrencyByCodeSpec("EGP"), Ct);
        var theirs = await new EfRepository<Currency>(second).FirstOrDefaultAsync(new CurrencyByCodeSpec("EGP"), Ct);

        mine!.Update("Mine", null, 2, true);
        await new EfRepository<Currency>(first).UpdateAsync(mine, Ct);

        theirs!.Update("Theirs", null, 2, true);
        await Should.ThrowAsync<DbUpdateConcurrencyException>(() => new EfRepository<Currency>(second).UpdateAsync(theirs, Ct));
    }
}
