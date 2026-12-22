using ModularBlazor.Module.ERP.MasterData.Core.ChangeHistory;

namespace ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;

/// <summary>Someone to reach at a party.</summary>
public sealed record PartyContact(string Name, string? Role, string? Email, string? Phone);

/// <summary>Where a party is paid: an IBAN, an account number, or both.</summary>
public sealed record PartyBankAccount(string BankName, string? AccountName, string? AccountNumber, string? Iban, string? Swift);

public sealed record PartyDetails(
    string? NameEn, string? NameAr, bool IsCustomer, bool IsSupplier, string? TaxRegistrationNumber, string? Country,
    string? Address, string? Email, string? Phone, string? PaymentTermCode,
    IReadOnlyList<PartyContact>? Contacts, IReadOnlyList<PartyBankAccount>? BankAccounts, decimal? CreditLimit = null);

/// <summary>A customer, a supplier, or both. Its code never changes: documents refer to it.</summary>
public sealed class Party : AggregateRoot<int>, ITenantOwned
{
    public const int CodeMaxLength = 20;
    public const int TextMaxLength = 50;
    public const int AddressMaxLength = 500;
    public const int EmailMaxLength = 200;
    public const int IbanMaxLength = 34;
    public const int SwiftMaxLength = 11;
    public const int MaxContacts = 20;
    public const int MaxBankAccounts = 10;

    /// <summary>The largest credit limit a decimal(19,4) column holds, kept well under so sums fit.</summary>
    public const decimal MaxCreditLimit = 999_999_999_999m;

    private readonly List<PartyContact> _contacts = [];
    private readonly List<PartyBankAccount> _bankAccounts = [];
    private readonly List<ChangeEntry> _history = [];

    private Party() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public bool IsCustomer { get; private set; }
    public bool IsSupplier { get; private set; }
    public string? TaxRegistrationNumber { get; private set; }
    public string Country { get; private set; } = "";
    public string? Address { get; private set; }
    public string? Email { get; private set; }
    public string? Phone { get; private set; }
    public string? PaymentTermCode { get; private set; }

    /// <summary>What the customer may owe at most, in the company's currency (no limit when empty). Sales checks it when it approves an order.</summary>
    public decimal? CreditLimit { get; private set; }

    public bool IsActive { get; private set; }
    public int Version { get; private set; }
    public IReadOnlyList<PartyContact> Contacts => _contacts;
    public IReadOnlyList<PartyBankAccount> BankAccounts => _bankAccounts;
    /// <summary>The bank accounts as they stood after each change to them.</summary>
    public IReadOnlyList<ChangeEntry> History => _history;

    public static Party Create(string code, PartyDetails details, string? user, DateTimeOffset at)
    {
        var party = new Party { Code = Rules.Code(code, CodeMaxLength), IsActive = true };
        party.Set(details, user, at);
        return party;
    }

    public void Update(PartyDetails details, bool isActive, string? user, DateTimeOffset at)
    {
        Set(details, user, at);
        IsActive = isActive;
        Version++;
    }

    private void Set(PartyDetails d, string? user, DateTimeOffset at)
    {
        if (!d.IsCustomer && !d.IsSupplier) throw new DomainException("A party is a customer, a supplier or both.");
        var country = d.Country?.Trim().ToUpperInvariant() ?? "";
        if (country.Length != 2 || !country.All(char.IsAsciiLetterUpper))
            throw new DomainException("A country is its two-letter code, e.g. EG.");

        // Everything is checked before anything changes.
        var (nameEn, nameAr) = Rules.Names(d.NameEn, d.NameAr);
        var tax = Rules.Optional(d.TaxRegistrationNumber, TextMaxLength, "A tax registration number");
        var address = Rules.Optional(d.Address, AddressMaxLength, "An address");
        var email = Rules.Optional(d.Email, EmailMaxLength, "An email address");
        var phone = Rules.Optional(d.Phone, TextMaxLength, "A phone number");
        var contacts = (d.Contacts ?? []).Select(Contact).ToList();
        var banks = (d.BankAccounts ?? []).Select(BankAccount).ToList();
        if (d.CreditLimit is { } limit && (limit < 0 || limit > MaxCreditLimit || decimal.Round(limit, 2) != limit))
            throw new DomainException("A credit limit is zero or more, with at most 2 decimals.");
        if (d.CreditLimit is not null && !d.IsCustomer) throw new DomainException("Only a customer has a credit limit.");
        if (contacts.Count > MaxContacts) throw new DomainException($"A party has at most {MaxContacts} contacts.");
        if (banks.Count > MaxBankAccounts) throw new DomainException($"A party has at most {MaxBankAccounts} bank accounts.");

        (NameEn, NameAr, IsCustomer, IsSupplier, Country) = (nameEn, nameAr, d.IsCustomer, d.IsSupplier, country);
        (TaxRegistrationNumber, Address, Email, Phone) = (tax, address, email, phone);
        PaymentTermCode = string.IsNullOrWhiteSpace(d.PaymentTermCode) ? null : d.PaymentTermCode.Trim().ToUpperInvariant();
        CreditLimit = d.CreditLimit;

        if (!_contacts.SequenceEqual(contacts))
        {
            _contacts.Clear();
            _contacts.AddRange(contacts);
        }
        if (!_bankAccounts.SequenceEqual(banks))
        {
            _bankAccounts.Clear();
            _bankAccounts.AddRange(banks);
            _history.Add(ChangeEntry.Of(user, at, banks.Count == 0
                ? "No bank accounts"
                : string.Join("; ", banks.Select(b => string.Join(" ", new[] { b.BankName, b.Iban, b.AccountNumber, b.Swift }.Where(x => x is not null))))));
        }
    }

    private static PartyContact Contact(PartyContact c) => new(
        Rules.Optional(c.Name, Rules.NameMaxLength, "A contact's name") ?? throw new DomainException("A contact needs a name."),
        Rules.Optional(c.Role, TextMaxLength, "A contact's role"),
        Rules.Optional(c.Email, EmailMaxLength, "An email address"),
        Rules.Optional(c.Phone, TextMaxLength, "A phone number"));

    private static PartyBankAccount BankAccount(PartyBankAccount b)
    {
        var bank = Rules.Optional(b.BankName, Rules.NameMaxLength, "A bank's name") ?? throw new DomainException("A bank account needs its bank's name.");
        var number = Rules.Optional(b.AccountNumber, TextMaxLength, "An account number");
        var iban = Rules.Optional(b.Iban?.Replace(" ", ""), IbanMaxLength, "An IBAN")?.ToUpperInvariant();
        if (number is null && iban is null) throw new DomainException("A bank account needs an IBAN or an account number.");
        if (iban is not null && !ValidIban(iban)) throw new DomainException($"{iban} is not a valid IBAN: check for a mistyped character.");
        return new PartyBankAccount(bank, Rules.Optional(b.AccountName, Rules.NameMaxLength, "An account name"), number, iban,
            Rules.Optional(b.Swift, SwiftMaxLength, "A SWIFT code")?.ToUpperInvariant());
    }

    /// <summary>ISO 13616: the check digits make the number, rearranged, leave 1 when divided by 97.</summary>
    public static bool ValidIban(string iban)
    {
        if (iban.Length is < 15 or > IbanMaxLength || !iban.All(char.IsAsciiLetterOrDigit)) return false;
        if (!char.IsAsciiLetter(iban[0]) || !char.IsAsciiLetter(iban[1]) || !char.IsAsciiDigit(iban[2]) || !char.IsAsciiDigit(iban[3])) return false;
        var remainder = 0;
        foreach (var c in iban[4..] + iban[..4])
            remainder = char.IsAsciiDigit(c)
                ? (remainder * 10 + (c - '0')) % 97
                : (remainder * 100 + (char.ToUpperInvariant(c) - 'A' + 10)) % 97;
        return remainder == 1;
    }
}

public sealed class PartyByCodeSpec : SingleResultSpecification<Party>
{
    public PartyByCodeSpec(string code) => Query.Where(p => p.Code == code);
}

/// <summary>A page of parties by code, untracked. <c>search</c> looks in codes, names and tax numbers.</summary>
public sealed class PartiesPageSpec : Specification<Party>
{
    public PartiesPageSpec(string? search, bool customers, bool suppliers, int page, int pageSize)
    {
        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim().ToLower();
            Query.Where(p => p.Code.ToLower().Contains(text) || p.NameEn.ToLower().Contains(text) || p.NameAr.ToLower().Contains(text)
                             || (p.TaxRegistrationNumber != null && p.TaxRegistrationNumber.ToLower().Contains(text)));
        }
        if (customers) Query.Where(p => p.IsCustomer);
        if (suppliers) Query.Where(p => p.IsSupplier);
        Query.OrderBy(p => p.Code).Skip((page - 1) * pageSize).Take(pageSize).AsNoTracking();
    }
}
