using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases;
using ModularBlazor.Module.ERP.MasterData.UseCases.Parties;

namespace ModularBlazor.Module.ERP.MasterData.UnitTests;

public sealed class PartyRules
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly DateTimeOffset Now = TestClock.Start;
    private const string Iban = "EG380019000500000000263180002";

    private static PartyDetails Details(bool customer = true, string? term = null, params PartyBankAccount[] banks) =>
        new("Delta Foods", null, customer, false, null, "eg", null, null, null, term, [], banks);

    [Fact]
    public void APartyIsACustomerOrASupplier() =>
        Should.Throw<DomainException>(() => Party.Create("D1", Details(customer: false), "u", Now));

    private static PartyDetails Limited(decimal? limit, bool customer = true) =>
        Details(customer) with { CreditLimit = limit };

    [Fact]
    public void ACustomerKeepsItsCreditLimit()
    {
        var party = Party.Create("D1", Limited(25_000m), "u", Now);
        party.CreditLimit.ShouldBe(25_000m);

        party.Update(Limited(null), true, "u", Now);
        party.CreditLimit.ShouldBeNull();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10.005)]
    [InlineData(2_000_000_000_000)]
    public void ACreditLimitIsZeroOrMoreWithTwoDecimals(double limit) =>
        Should.Throw<DomainException>(() => Party.Create("D1", Limited((decimal)limit), "u", Now));

    [Fact]
    public void OnlyACustomerHasACreditLimit() =>
        Should.Throw<DomainException>(() => Party.Create("D1", new PartyDetails("Delta", null, false, true, null, "eg", null, null, null, null, [], [], 100m), "u", Now));

    [Fact]
    public void AMistypedIbanIsRefused()
    {
        Party.ValidIban(Iban).ShouldBeTrue();
        Should.Throw<DomainException>(() =>
            Party.Create("D1", Details(banks: new PartyBankAccount("NBE", null, null, Iban[..^1] + "3", null)), "u", Now));
    }

    [Fact]
    public void OnlyAChangeOfBankAccountsIsRemembered()
    {
        var bank = new PartyBankAccount("NBE", null, null, "eg38 0019 0005 0000 0000 2631 8000 2", null);
        var party = Party.Create("D1", Details(banks: bank), "first", Now);
        party.Update(Details(banks: bank), true, "second", Now);
        party.History.Single().ChangedBy.ShouldBe("first");

        party.Update(Details(banks: new PartyBankAccount("CIB", null, "100200", null, null)), true, "third", Now);
        party.History.Count.ShouldBe(2);
        party.History[^1].Details.ShouldContain("100200");
    }

    [Theory]
    [InlineData(0, false, "2026-02-10")]
    [InlineData(30, false, "2026-03-12")]
    [InlineData(30, true, "2026-03-30")]
    public void ATermCountsFromTheInvoiceOrTheEndOfItsMonth(int days, bool monthEnd, string due) =>
        PaymentTerm.Create("T", "Term", null, days, monthEnd).DueDate(new DateOnly(2026, 2, 10)).ShouldBe(DateOnly.Parse(due, System.Globalization.CultureInfo.InvariantCulture));

    [Fact]
    public void ATaxCodeKeepsItsRatesAndAnExemptOneHasNone()
    {
        Should.Throw<DomainException>(() => TaxCode.Create("X", "Exempt", null, TaxKind.Exempt, 1m, "u", Now));
        var vat = TaxCode.Create("VAT", "VAT", null, TaxKind.Vat, 14m, "u", Now);
        vat.Update("Value added tax", null, 14m, true, "u", Now);
        vat.History.Count.ShouldBe(1);
        vat.Update("Value added tax", null, 15m, true, "u", Now);
        vat.History.Select(h => h.Details).ShouldBe(["14%, active", "15%, active"]);
    }

    [Fact]
    public async Task APartyNeedsAPaymentTermThatExists()
    {
        var parties = Substitute.For<IRepository<Party>>();
        var handler = new CreatePartyHandler(parties, Substitute.For<IReadRepository<PaymentTerm>>(), Substitute.For<IIntegrationEvents>(),
            Substitute.For<IAccessScopes>(), new TestClock());

        (await handler.Handle(new CreatePartyCommand("D1", Details(term: "NET30")), Ct)).Status.ShouldBe(ResultStatus.Invalid);
        await parties.DidNotReceive().AddAsync(Arg.Any<Party>(), Arg.Any<CancellationToken>());
    }
}
