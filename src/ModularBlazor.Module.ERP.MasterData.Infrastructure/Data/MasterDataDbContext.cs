using System.Reflection;
using Microsoft.EntityFrameworkCore;
using soft.square.net.WebApi.Contracts.Tenancy;
using soft.square.net.WebApi.Data;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data;

/// <summary>
/// The module's tenant data: schema "erp_masterdata" in each tenant's database (table prefix on engines without schemas).
/// The platform's <see cref="TenantDbContext"/> adds the tenant filter on every <c>ITenantOwned</c> entity, stamps the
/// tenant on save and dispatches domain events. The entity mappings are the <c>IEntityTypeConfiguration</c> classes in
/// <c>Data/Config</c>; the migrations, one set per engine, are in <c>Data/Migrations/&lt;Provider&gt;</c>.
/// <para><see cref="UsesIntegrationEvents"/> maps the platform's integration outbox and inbox (tables
/// <c>integration_outbox</c> and <c>integration_inbox</c> in this schema; migration <c>IntegrationEvents</c>). A module
/// that neither publishes nor subscribes removes the override, that migration and <c>AddIntegrationEvents</c>.</para>
/// </summary>
public sealed class MasterDataDbContext(DbContextOptions<MasterDataDbContext> options, ITenantContext tenant) : TenantDbContext(options, tenant)
{
    protected override string Schema => "erp_masterdata";

    protected override bool UsesIntegrationEvents => true;

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Currency> Currencies => Set<Currency>();
    public DbSet<ExchangeRate> ExchangeRates => Set<ExchangeRate>();
    public DbSet<Party> Parties => Set<Party>();
    public DbSet<PaymentTerm> PaymentTerms => Set<PaymentTerm>();
    public DbSet<TaxCode> TaxCodes => Set<TaxCode>();
    public DbSet<UnitOfMeasure> Units => Set<UnitOfMeasure>();
    public DbSet<Item> Items => Set<Item>();

    protected override void ConfigureModel(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
}
