using soft.square.net.WebApi.Contracts.Lookups;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

namespace ModularBlazor.Module.ERP.MasterData.Web.Lookups;

/// <summary>
/// The lookups other modules pick from, keyed by code: <c>erp-masterdata.companies</c> and
/// <c>erp-masterdata.currencies</c>, <c>.customers</c>, <c>.suppliers</c>, <c>.payment-terms</c> and <c>.tax-codes</c>. Inactive records stay listed, marked, so a stored code still resolves.
/// </summary>
public sealed class MasterDataLookups : ILookupModule
{
    public void Register(ILookupBuilder lookups)
    {
        lookups.For<Company>("companies")
            .Label("Companies", "The tenant's companies.")
            .Key(c => c.Code)
            .Text(c => c.IsActive ? c.NameEn : c.NameEn + " (inactive)")
            .Text("ar", c => c.IsActive ? c.NameAr : c.NameAr + " (غير نشط)")
            .SearchOn(nameof(Company.NameEn), nameof(Company.NameAr), nameof(Company.Code))
            .OrderBy(c => c.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<Currency>("currencies")
            .Label("Currencies", "The tenant's currencies.")
            .Key(c => c.Code)
            .Text(c => c.IsActive ? c.NameEn : c.NameEn + " (inactive)")
            .Text("ar", c => c.IsActive ? c.NameAr : c.NameAr + " (غير نشط)")
            .SearchOn(nameof(Currency.Code), nameof(Currency.NameEn), nameof(Currency.NameAr))
            .OrderBy(c => c.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<Party>("customers")
            .Label("Customers", "The tenant's customers.")
            .Key(p => p.Code)
            .Text(p => p.IsActive ? p.NameEn : p.NameEn + " (inactive)")
            .Text("ar", p => p.IsActive ? p.NameAr : p.NameAr + " (غير نشط)")
            .Where(p => p.IsCustomer)
            .SearchOn(nameof(Party.Code), nameof(Party.NameEn), nameof(Party.NameAr), nameof(Party.TaxRegistrationNumber))
            .FoldArabic()
            .OrderBy(p => p.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<Party>("suppliers")
            .Label("Suppliers", "The tenant's suppliers.")
            .Key(p => p.Code)
            .Text(p => p.IsActive ? p.NameEn : p.NameEn + " (inactive)")
            .Text("ar", p => p.IsActive ? p.NameAr : p.NameAr + " (غير نشط)")
            .Where(p => p.IsSupplier)
            .SearchOn(nameof(Party.Code), nameof(Party.NameEn), nameof(Party.NameAr), nameof(Party.TaxRegistrationNumber))
            .FoldArabic()
            .OrderBy(p => p.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<PaymentTerm>("payment-terms")
            .Label("Payment terms", "When invoices fall due.")
            .Key(t => t.Code)
            .Text(t => t.IsActive ? t.NameEn : t.NameEn + " (inactive)")
            .Text("ar", t => t.IsActive ? t.NameAr : t.NameAr + " (غير نشط)")
            .SearchOn(nameof(PaymentTerm.Code), nameof(PaymentTerm.NameEn), nameof(PaymentTerm.NameAr))
            .OrderBy(t => t.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<TaxCode>("tax-codes")
            .Label("Tax codes", "Value added and withholding tax.")
            .Key(t => t.Code)
            .Text(t => t.IsActive ? t.NameEn : t.NameEn + " (inactive)")
            .Text("ar", t => t.IsActive ? t.NameAr : t.NameAr + " (غير نشط)")
            .SearchOn(nameof(TaxCode.Code), nameof(TaxCode.NameEn), nameof(TaxCode.NameAr))
            .OrderBy(t => t.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<UnitOfMeasure>("units")
            .Label("Units of measure", "What items are counted in.")
            .Key(u => u.Code)
            .Text(u => u.IsActive ? u.NameEn : u.NameEn + " (inactive)")
            .Text("ar", u => u.IsActive ? u.NameAr : u.NameAr + " (غير نشط)")
            .SearchOn(nameof(UnitOfMeasure.Code), nameof(UnitOfMeasure.NameEn), nameof(UnitOfMeasure.NameAr))
            .OrderBy(u => u.Code)
            .Permission(MasterDataPermissions.Read);

        lookups.For<Item>("items")
            .Label("Items", "Goods and services documents carry.")
            .Key(i => i.Code)
            .Text(i => i.IsActive ? i.NameEn : i.NameEn + " (inactive)")
            .Text("ar", i => i.IsActive ? i.NameAr : i.NameAr + " (غير نشط)")
            .SearchOn(nameof(Item.Code), nameof(Item.NameEn), nameof(Item.NameAr), nameof(Item.Barcode))
            .OrderBy(i => i.Code)
            .Permission(MasterDataPermissions.Read);
    }
}
