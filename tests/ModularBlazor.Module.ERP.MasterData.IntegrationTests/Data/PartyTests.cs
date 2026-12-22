using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;

namespace ModularBlazor.Module.ERP.MasterData.IntegrationTests.Data;

public sealed class PartyTests(PostgreSqlDatabase database) : IClassFixture<PostgreSqlDatabase>
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = new(2026, 12, 20, 9, 0, 0, TimeSpan.Zero);

    private static PartyDetails Details(string name, bool customer, bool supplier, string bankNumber) => new(
        name, "شركة " + name, customer, supplier, "123-456-789", "EG", null, null, null, null,
        [new PartyContact("Mona", "Accounts", null, "0100")], [new PartyBankAccount("NBE", null, bankNumber, null, null)]);

    private async Task AddAsync(string tenant, params Party[] parties)
    {
        await using var context = database.For(tenant);
        await new EfRepository<Party>(context).AddRangeAsync(parties, Ct);
    }

    private async Task<Party> LoadAsync(string tenant, string code)
    {
        await using var context = database.For(tenant);
        return (await new EfRepository<Party>(context).FirstOrDefaultAsync(new PartyByCodeSpec(code), Ct))!;
    }

    [Fact]
    public async Task KeepsContactsBankAccountsAndTheirHistory()
    {
        await AddAsync("parts", Party.Create("D1", Details("Delta", true, false, "1"), "u1", Now));

        await using (var context = database.For("parts"))
        {
            var repository = new EfRepository<Party>(context);
            var party = (await repository.FirstOrDefaultAsync(new PartyByCodeSpec("D1"), Ct))!;
            party.Update(Details("Delta", true, true, "2"), true, "u2", Now.AddMinutes(1));
            await repository.UpdateAsync(party, Ct);
        }

        var saved = await LoadAsync("parts", "D1");
        saved.Contacts.Single().Name.ShouldBe("Mona");
        saved.BankAccounts.Single().AccountNumber.ShouldBe("2");
        saved.History.OrderBy(h => h.ChangedAt).Select(h => h.ChangedBy).ShouldBe(["u1", "u2"]);
    }

    [Fact]
    public async Task KeepsACustomersCreditLimitAndCanClearIt()
    {
        await AddAsync("limit", Party.Create("D1", Details("Delta", true, false, "1") with { CreditLimit = 12_500.5m }, "u1", Now));
        (await LoadAsync("limit", "D1")).CreditLimit.ShouldBe(12_500.5m);

        await using (var context = database.For("limit"))
        {
            var repository = new EfRepository<Party>(context);
            var party = (await repository.FirstOrDefaultAsync(new PartyByCodeSpec("D1"), Ct))!;
            party.Update(Details("Delta", true, false, "1"), true, "u2", Now.AddMinutes(1));
            await repository.UpdateAsync(party, Ct);
        }

        (await LoadAsync("limit", "D1")).CreditLimit.ShouldBeNull();
    }

    [Fact]
    public async Task PagesAndSearchesByRole()
    {
        await AddAsync("paging",
            Party.Create("A", Details("Alpha", true, false, "1"), "u", Now),
            Party.Create("B", Details("Beta", false, true, "1"), "u", Now),
            Party.Create("C", Details("Gamma", true, true, "1"), "u", Now));

        await using var context = database.For("paging");
        var repository = new EfRepository<Party>(context);

        var customers = new PartiesPageSpec(null, customers: true, suppliers: false, page: 2, pageSize: 1);
        (await repository.ListAsync(customers, Ct)).Select(p => p.Code).ShouldBe(["C"]);
        (await repository.CountAsync(customers, Ct)).ShouldBe(2);
        (await repository.ListAsync(new PartiesPageSpec("bet", false, false, 1, 10), Ct)).Select(p => p.Code).ShouldBe(["B"]);
        (await repository.ListAsync(new PartiesPageSpec("شركة Gam", false, false, 1, 10), Ct)).Select(p => p.Code).ShouldBe(["C"]);
    }

    [Fact]
    public async Task KeepsATaxRateWithItsDecimals()
    {
        await using (var context = database.For("tax"))
            await new EfRepository<TaxCode>(context).AddAsync(TaxCode.Create("T", "Tax", null, TaxKind.Vat, 2.125m, "u", Now), Ct);

        await using var read = database.For("tax");
        var tax = (await new EfRepository<TaxCode>(read).FirstOrDefaultAsync(new TaxCodeByCodeSpec("T"), Ct))!;
        (tax.Rate, tax.History.Count).ShouldBe((2.125m, 1));
    }
}
