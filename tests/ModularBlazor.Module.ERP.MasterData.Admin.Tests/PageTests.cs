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

    [Fact]
    public void PartiesAsksForTheTermsAndAPageOfParties()
    {
        var page = Render<Parties>();

        page.WaitForAssertion(() => Api.Calls.Select(c => c.Path).ShouldBe(
            ["/api/erp-masterdata/payment-terms", "/api/erp-masterdata/parties"]));
        page.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [Fact]
    public void ANewPartyTakesContactsAndBankAccounts() => InCulture("ar", () =>
    {
        var page = Render<Parties>();
        page.FindAll("button").Single(b => b.TextContent.Trim() == "طرف جديد").Click();
        page.Find("#md-add-contact").Click();
        page.Find("#md-add-bank").Click();

        page.FindAll("[data-contact]").Count.ShouldBe(1);
        page.FindAll("[data-bank]").Count.ShouldBe(1);
        page.Find("#md-customer").HasAttribute("checked").ShouldBeTrue();
    });

    [Fact]
    public void TermsAndTaxCodesLoadTheirLists()
    {
        Render<PaymentTerms>().WaitForAssertion(() => Api.Calls.Select(c => c.Path).ShouldContain("/api/erp-masterdata/payment-terms"));
        var taxes = Render<TaxCodes>();
        taxes.WaitForAssertion(() => Api.Calls.Select(c => c.Path).ShouldContain("/api/erp-masterdata/tax-codes"));
        taxes.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [Fact]
    public void ItemsAskForUnitsTaxCodesAndAPageOfItems()
    {
        var page = Render<Items>();

        page.WaitForAssertion(() => Api.Calls.Select(c => c.Path).ShouldBe(
            ["/api/erp-masterdata/units", "/api/erp-masterdata/tax-codes", "/api/erp-masterdata/items"]));
        page.FindAll("[role=alert]").ShouldBeEmpty();
    }

    [Fact]
    public void ANewItemOffersTrackingOnlyWhenKeptInStock()
    {
        var page = Render<Items>();
        page.WaitForAssertion(() => Api.Calls.Count.ShouldBe(3));
        page.FindAll("button").Single(b => b.TextContent.Trim() == "New item").Click();

        page.Find("#md-unit").InnerHtml.ShouldContain("Piece");
        page.Find("#md-tracking").InnerHtml.ShouldContain("By serial number");

        page.Find("#md-stockable").Change(false);

        page.FindAll("#md-tracking").ShouldBeEmpty();
    }

    [Fact]
    public void AnExistingItemShowsItsTrackingAsText()
    {
        var page = Render<Items>();
        page.WaitForAssertion(() => Api.Calls.Count.ShouldBe(3));

        page.Instance.GetType().GetMethod("OpenEdit", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!
            .Invoke(page.Instance, ["MILK"]);
        page.Render();

        page.FindAll("#md-tracking").ShouldBeEmpty();
        page.Markup.ShouldContain("By batch, with expiry date");
    }

    [Fact]
    public void UnitsLoadTheirListAndSpeakArabic() => InCulture("ar", () =>
    {
        var page = Render<Units>();

        page.WaitForAssertion(() => Api.Calls.Select(c => c.Path).ShouldContain("/api/erp-masterdata/units"));
        page.Markup.ShouldContain("وحدات القياس");
        page.FindAll("[role=alert]").ShouldBeEmpty();
    });
}
