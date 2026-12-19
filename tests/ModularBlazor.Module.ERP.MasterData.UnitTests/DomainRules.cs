using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UnitTests;

public sealed class DomainRules
{
    private static readonly DateOnly Day = new(2026, 12, 1);
    private static CompanyDetails Details(string? en = "Nile Press", string? ar = null, string? country = "eg", int month = 1) =>
        new(en, ar, country, "  ", null, month);

    [Fact]
    public void ACompanyNormalizesWhatIsTyped()
    {
        var company = Company.Create(" hq-1 ", "egp", Details(en: null, ar: "دار النيل"));

        (company.Code, company.BaseCurrency, company.Country).ShouldBe(("HQ-1", "EGP", "EG"));
        company.NameEn.ShouldBe("دار النيل");
        company.TaxRegistrationNumber.ShouldBeNull();
    }

    [Theory]
    [InlineData("", "EGP", "EG", 1)]
    [InlineData("A B", "EGP", "EG", 1)]
    [InlineData("A", "EG1", "EG", 1)]
    [InlineData("A", "EGP", "Egypt", 1)]
    [InlineData("A", "EGP", "EG", 13)]
    public void ACompanyRefusesBadValues(string code, string currency, string country, int month) =>
        Should.Throw<DomainException>(() => Company.Create(code, currency, Details(country: country, month: month)));

    [Fact]
    public void AMoveRebasesOnlyPathsAtOrBelowTheMovedUnit()
    {
        var company = Company.Create("A", "EGP", Details());
        company.SetUnit(Guid.NewGuid(), "/r/a/b");

        company.RebaseUnit("/r/ab", "/r/x").ShouldBeFalse();
        company.RebaseUnit("/r/a", "/r/c/a").ShouldBeTrue();
        (company.UnitPath, company.Version).ShouldBe(("/r/c/a/b", 0));
    }

    [Theory]
    [InlineData("EGP", 2)]
    [InlineData("KWD", 3)]
    [InlineData("JPY", 0)]
    public void ACurrencyTakesItsIsoDecimals(string code, int decimals) =>
        Currency.Create(code, "Name", null).Decimals.ShouldBe(decimals);

    [Fact]
    public void ARateIsPositiveBetweenTwoCurrencies()
    {
        ExchangeRate.Create("USD", "EGP", Day, 48.1234567m).Rate.ShouldBe(48.123457m);
        Should.Throw<DomainException>(() => ExchangeRate.Create("USD", "USD", Day, 1));
        Should.Throw<DomainException>(() => ExchangeRate.Create("USD", "EGP", Day, 0));
        Should.Throw<DomainException>(() => ExchangeRate.Create("USD", "EGP", Day, 0.0000001m));
    }

    [Fact]
    public void TheNewerRateWinsAndTheOppositePairIsInverted()
    {
        var direct = ExchangeRate.Create("USD", "EGP", Day, 48m);
        var inverse = ExchangeRate.Create("EGP", "USD", Day.AddDays(1), 0.02m);

        RateChoice.Choose(direct, inverse).ShouldBe(new AppliedRate(50m, Day.AddDays(1), true));
        RateChoice.Choose(direct, ExchangeRate.Create("EGP", "USD", Day, 0.02m))!.Inverted.ShouldBeFalse();
        RateChoice.Choose(null, null).ShouldBeNull();
    }
}
