using soft.square.net.WebApi.Contracts.Lookups;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;

namespace ModularBlazor.Module.ERP.MasterData.Web.Lookups;

/// <summary>
/// The lookups other modules pick from, keyed by code: <c>erp-masterdata.companies</c> and
/// <c>erp-masterdata.currencies</c>. Inactive records stay listed, marked, so a stored code still resolves.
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
    }
}
