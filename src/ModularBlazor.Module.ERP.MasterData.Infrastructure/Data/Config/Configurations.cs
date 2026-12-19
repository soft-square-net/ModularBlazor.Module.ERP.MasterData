using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularBlazor.Module.ERP.BuildingBlocks;
using ModularBlazor.Module.ERP.MasterData.Core;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;

namespace ModularBlazor.Module.ERP.MasterData.Infrastructure.Data.Config;

public sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> company)
    {
        company.ToTable("companies");
        company.Property(c => c.Code).HasMaxLength(Rules.CompanyCodeMaxLength);
        company.Property(c => c.NameEn).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.NameAr).HasMaxLength(Rules.NameMaxLength);
        company.Property(c => c.BaseCurrency).HasMaxLength(3);
        company.Property(c => c.Country).HasMaxLength(2);
        company.Property(c => c.TaxRegistrationNumber).HasMaxLength(Company.RegistrationMaxLength);
        company.Property(c => c.CommercialRegister).HasMaxLength(Company.RegistrationMaxLength);
        company.Property(c => c.UnitPath).HasMaxLength(Company.PathMaxLength);
        company.Property(c => c.Version).IsConcurrencyToken();
        company.HasIndex(c => new { c.TenantId, c.Code }).IsUnique();
    }
}

public sealed class CurrencyConfiguration : IEntityTypeConfiguration<Currency>
{
    public void Configure(EntityTypeBuilder<Currency> currency)
    {
        currency.ToTable("currencies");
        currency.Property(c => c.Code).HasMaxLength(3);
        currency.Property(c => c.NameEn).HasMaxLength(Rules.NameMaxLength);
        currency.Property(c => c.NameAr).HasMaxLength(Rules.NameMaxLength);
        currency.Property(c => c.Version).IsConcurrencyToken();
        currency.HasIndex(c => new { c.TenantId, c.Code }).IsUnique();
    }
}

public sealed class ExchangeRateConfiguration : IEntityTypeConfiguration<ExchangeRate>
{
    public void Configure(EntityTypeBuilder<ExchangeRate> rate)
    {
        rate.ToTable("exchange_rates");
        rate.Property(r => r.From).HasColumnName("from_currency").HasMaxLength(3);
        rate.Property(r => r.To).HasColumnName("to_currency").HasMaxLength(3);
        rate.Property(r => r.Rate).HasPrecision(Amounts.Precision, Amounts.RateScale);
        rate.Property(r => r.Version).IsConcurrencyToken();
        rate.HasIndex(r => new { r.TenantId, r.From, r.To, r.Date }).IsUnique();
    }
}
