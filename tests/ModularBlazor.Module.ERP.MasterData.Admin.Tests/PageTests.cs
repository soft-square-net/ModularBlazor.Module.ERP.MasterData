using ModularBlazor.Module.ERP.MasterData.Admin.Pages;

namespace ModularBlazor.Module.ERP.MasterData.Admin.Tests;

public sealed class PageTests : MasterDataTestContext
{
    [Fact]
    public void CompaniesAsksForTheCompaniesCurrenciesAndUnits()
    {
        var page = Render<Companies>();

        page.WaitForAssertion(() => Api.Calls.Select(c => c.Path).ShouldBe(
            ["/api/erp-masterdata/currencies", "/api/erp-masterdata/companies", "/api/organization/local/units"]));
        page.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [Fact]
    public void TheNewCompanyFormOffersTheCurrencies()
    {
        var page = Render<Companies>();
        page.WaitForAssertion(() => Api.Calls.Count.ShouldBe(3));

        page.FindAll("button").Single(b => b.TextContent.Trim() == "New company").Click();

        page.Find("#md-currency").InnerHtml.ShouldContain("Egyptian pound");
        page.Find("#md-country").GetAttribute("value").ShouldBe("EG");
    }

    [Fact]
    public void CurrenciesAndRatesLoadTheirLists()
    {
        Render<Currencies>().WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-masterdata/currencies")));
        var rates = Render<Rates>();
        rates.WaitForAssertion(() => Api.Calls.ShouldContain(("GET", "/api/erp-masterdata/rates")));
        rates.WaitForAssertion(() => rates.Markup.ShouldContain("Page 1 of 1 (1 rates)"));
    }

    [Fact]
    public void SpeaksArabic() => InCulture("ar", () =>
    {
        var page = Render<Currencies>();

        page.Markup.ShouldContain("العملات");
        page.Markup.ShouldContain("عملة جديدة");
    });
}
