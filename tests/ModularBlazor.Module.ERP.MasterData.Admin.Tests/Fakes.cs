using System.Net;
using System.Text;
using Microsoft.Extensions.Localization;
using soft.square.net.ModularBlazor.Abstractions.MudTail;
using soft.square.net.ModularBlazor.Abstractions.Shell;
using soft.square.net.Share.All.Localization;

namespace ModularBlazor.Module.ERP.MasterData.Admin.Tests;

/// <summary>What every component test registers: the module's texts through the platform's own localizer, a fake API.</summary>
public abstract class MasterDataTestContext : BunitContext
{
    protected FakeApi Api { get; } = new();

    protected MasterDataTestContext()
    {
        // The host's localizer: each assembly's embedded i18n/{culture}.json, keys are the English texts.
        Services.AddSingleton<IStringLocalizerFactory>(new EmbeddedJsonStringLocalizerFactory());
        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient(Arg.Any<string>()).Returns(_ => new HttpClient(Api) { BaseAddress = new Uri("http://localhost/") });
        Services.AddSingleton(factory);
        Services.AddScoped<MudTailRuntime>();
        JSInterop.Mode = JSRuntimeMode.Loose;
        ComponentFactories.AddStub<PageHeader>();
    }

    /// <summary>Runs <paramref name="test"/> with the UI in <paramref name="culture"/>, as a user who chose that language.</summary>
    protected static void InCulture(string culture, Action test)
    {
        var before = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = new CultureInfo(culture);
            test();
        }
        finally
        {
            CultureInfo.CurrentUICulture = before;
        }
    }
}

/// <summary>The module's API, answered from memory; every call is recorded.</summary>
public sealed class FakeApi : HttpMessageHandler
{
    public List<(string Method, string Path)> Calls { get; } = [];

    private static readonly Dictionary<string, string> Answers = new()
    {
        ["/api/erp-masterdata/companies"] = """
            [ { "code": "HQ", "nameEn": "Nile Press", "nameAr": "دار النيل", "baseCurrency": "EGP", "country": "EG",
                "fiscalYearStartMonth": 1, "isActive": true, "version": 0 } ]
            """,
        ["/api/erp-masterdata/currencies"] = """
            [ { "code": "EGP", "nameEn": "Egyptian pound", "nameAr": "جنيه مصري", "decimals": 2, "isActive": true, "version": 0 } ]
            """,
        ["/api/erp-masterdata/rates"] = """
            { "items": [ { "id": 1, "from": "USD", "to": "EGP", "date": "2026-12-01", "rate": 48.5, "version": 0 } ],
              "page": 1, "pageSize": 20, "total": 1 }
            """,
        ["/api/organization/local/units"] = "[]",
        ["/api/erp-masterdata/parties"] = """
            { "items": [ { "code": "D1", "nameEn": "Delta Foods", "nameAr": "دلتا للأغذية", "isCustomer": true, "isSupplier": false,
                           "country": "EG", "isActive": true, "version": 0, "contacts": [], "bankAccounts": [], "history": [] } ],
              "page": 1, "pageSize": 20, "total": 1 }
            """,
        ["/api/erp-masterdata/payment-terms"] = """
            [ { "code": "NET30", "nameEn": "30 days", "nameAr": "30 يومًا", "dueDays": 30, "fromEndOfMonth": false, "isActive": true, "version": 0 } ]
            """,
        ["/api/erp-masterdata/tax-codes"] = """
            [ { "code": "VAT14", "nameEn": "VAT 14%", "nameAr": "ضريبة 14%", "kind": "Vat", "rate": 14, "isActive": true, "version": 0, "history": [] } ]
            """,
        ["/api/erp-masterdata/units"] = """
            [ { "code": "PCS", "nameEn": "Piece", "nameAr": "قطعة", "isActive": true, "version": 0 } ]
            """,
        ["/api/erp-masterdata/items"] = """
            { "items": [ { "code": "MILK", "nameEn": "Milk", "nameAr": "لبن", "unitCode": "PCS", "isStockable": true, "tracking": "Batch",
                           "isActive": true, "version": 0, "history": [] } ],
              "page": 1, "pageSize": 20, "total": 1 }
            """,
    };

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var path = request.RequestUri!.AbsolutePath.TrimEnd('/');
        Calls.Add((request.Method.Method, path));
        return Task.FromResult(Answers.TryGetValue(path, out var json)
            ? new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(json, Encoding.UTF8, "application/json") }
            : new HttpResponseMessage(HttpStatusCode.NotFound));
    }
}
