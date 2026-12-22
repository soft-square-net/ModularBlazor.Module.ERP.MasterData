using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ModularBlazor.Module.ERP.BuildingBlocks;
using ModularBlazor.Module.ERP.MasterData.Core;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ChangeHistory;
using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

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

public sealed class PaymentTermConfiguration : IEntityTypeConfiguration<PaymentTerm>
{
    public void Configure(EntityTypeBuilder<PaymentTerm> term)
    {
        term.ToTable("payment_terms");
        term.Property(t => t.Code).HasMaxLength(PaymentTerm.CodeMaxLength);
        term.Property(t => t.NameEn).HasMaxLength(Rules.NameMaxLength);
        term.Property(t => t.NameAr).HasMaxLength(Rules.NameMaxLength);
        term.Property(t => t.Version).IsConcurrencyToken();
        term.HasIndex(t => new { t.TenantId, t.Code }).IsUnique();
    }
}

public sealed class TaxCodeConfiguration : IEntityTypeConfiguration<TaxCode>
{
    public void Configure(EntityTypeBuilder<TaxCode> tax)
    {
        tax.ToTable("tax_codes");
        tax.Property(t => t.Code).HasMaxLength(TaxCode.CodeMaxLength);
        tax.Property(t => t.NameEn).HasMaxLength(Rules.NameMaxLength);
        tax.Property(t => t.NameAr).HasMaxLength(Rules.NameMaxLength);
        tax.Property(t => t.Rate).HasPrecision(Amounts.Precision, Amounts.RateScale);
        tax.Property(t => t.Version).IsConcurrencyToken();
        tax.HasIndex(t => new { t.TenantId, t.Code }).IsUnique();
        tax.OwnsMany(t => t.History, history => ChangeHistoryMapping.Map(history, "tax_code_history"));
    }
}

public sealed class UnitConfiguration : IEntityTypeConfiguration<UnitOfMeasure>
{
    public void Configure(EntityTypeBuilder<UnitOfMeasure> unit)
    {
        unit.ToTable("units");
        unit.Property(u => u.Code).HasMaxLength(UnitOfMeasure.CodeMaxLength);
        unit.Property(u => u.EtaUnitCode).HasMaxLength(5);
        unit.Property(u => u.NameEn).HasMaxLength(Rules.NameMaxLength);
        unit.Property(u => u.NameAr).HasMaxLength(Rules.NameMaxLength);
        unit.Property(u => u.Version).IsConcurrencyToken();
        unit.HasIndex(u => new { u.TenantId, u.Code }).IsUnique();
    }
}

public sealed class ItemConfiguration : IEntityTypeConfiguration<Item>
{
    public void Configure(EntityTypeBuilder<Item> item)
    {
        item.ToTable("items");
        item.Property(i => i.Code).HasMaxLength(Item.CodeMaxLength);
        item.Property(i => i.NameEn).HasMaxLength(Rules.NameMaxLength);
        item.Property(i => i.NameAr).HasMaxLength(Rules.NameMaxLength);
        item.Property(i => i.UnitCode).HasMaxLength(UnitOfMeasure.CodeMaxLength);
        item.Property(i => i.Tracking).HasConversion<string>().HasMaxLength(10);
        item.Property(i => i.Barcode).HasMaxLength(Item.BarcodeMaxLength);
        item.Property(i => i.EtaCodeType).HasMaxLength(3);
        item.Property(i => i.EtaCode).HasMaxLength(Item.EtaCodeMaxLength);
        item.Property(i => i.SalesTaxCode).HasMaxLength(TaxCode.CodeMaxLength);
        item.Property(i => i.PurchaseTaxCode).HasMaxLength(TaxCode.CodeMaxLength);
        item.Property(i => i.Version).IsConcurrencyToken();
        item.HasIndex(i => new { i.TenantId, i.Code }).IsUnique();
        item.HasIndex(i => new { i.TenantId, i.Barcode });
        item.OwnsMany(i => i.History, history => ChangeHistoryMapping.Map(history, "item_history"));
    }
}

public sealed class PartyConfiguration : IEntityTypeConfiguration<Party>
{
    public void Configure(EntityTypeBuilder<Party> party)
    {
        party.ToTable("parties");
        party.Property(p => p.Code).HasMaxLength(Party.CodeMaxLength);
        party.Property(p => p.NameEn).HasMaxLength(Rules.NameMaxLength);
        party.Property(p => p.NameAr).HasMaxLength(Rules.NameMaxLength);
        party.Property(p => p.TaxRegistrationNumber).HasMaxLength(Party.TextMaxLength);
        party.Property(p => p.Country).HasMaxLength(2);
        party.Property(p => p.Address).HasMaxLength(Party.AddressMaxLength);
        party.Property(p => p.Email).HasMaxLength(Party.EmailMaxLength);
        party.Property(p => p.Phone).HasMaxLength(Party.TextMaxLength);
        party.Property(p => p.PaymentTermCode).HasMaxLength(PaymentTerm.CodeMaxLength);
        party.Property(p => p.CreditLimit).HasPrecision(19, 4);
        party.Property(p => p.Version).IsConcurrencyToken();
        party.HasIndex(p => new { p.TenantId, p.Code }).IsUnique();

        party.OwnsMany(p => p.Contacts, contact =>
        {
            contact.ToTable("party_contacts");
            contact.WithOwner().HasForeignKey("PartyId");
            contact.Property<int>("Id");
            contact.HasKey("Id");
            contact.Property(c => c.Name).HasMaxLength(Rules.NameMaxLength);
            contact.Property(c => c.Role).HasMaxLength(Party.TextMaxLength);
            contact.Property(c => c.Email).HasMaxLength(Party.EmailMaxLength);
            contact.Property(c => c.Phone).HasMaxLength(Party.TextMaxLength);
        });
        party.OwnsMany(p => p.BankAccounts, account =>
        {
            account.ToTable("party_bank_accounts");
            account.WithOwner().HasForeignKey("PartyId");
            account.Property<int>("Id");
            account.HasKey("Id");
            account.Property(a => a.BankName).HasMaxLength(Rules.NameMaxLength);
            account.Property(a => a.AccountName).HasMaxLength(Rules.NameMaxLength);
            account.Property(a => a.AccountNumber).HasMaxLength(Party.TextMaxLength);
            account.Property(a => a.Iban).HasMaxLength(Party.IbanMaxLength);
            account.Property(a => a.Swift).HasMaxLength(Party.SwiftMaxLength);
        });
        party.OwnsMany(p => p.History, history => ChangeHistoryMapping.Map(history, "party_history"));
    }
}

internal static class ChangeHistoryMapping
{
    public static void Map<TOwner>(OwnedNavigationBuilder<TOwner, ChangeEntry> history, string table) where TOwner : class
    {
        history.ToTable(table);
        history.WithOwner().HasForeignKey("OwnerId");
        history.Property<int>("Id");
        history.HasKey("Id");
        history.Property(c => c.ChangedBy).HasMaxLength(ChangeEntry.UserMaxLength);
        history.Property(c => c.ChangedAt);
        history.Property(c => c.Details).HasMaxLength(ChangeEntry.DetailsMaxLength);
    }
}
