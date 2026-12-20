namespace ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;

/// <summary>When an invoice falls due: so many days after its date, or after the end of its month.</summary>
public sealed class PaymentTerm : AggregateRoot<int>, ITenantOwned
{
    public const int CodeMaxLength = 20;
    public const int MaxDays = 365;

    private PaymentTerm() { } // EF Core

    public string TenantId { get; set; } = "";
    public string Code { get; private set; } = "";
    public string NameEn { get; private set; } = "";
    public string NameAr { get; private set; } = "";
    public int DueDays { get; private set; }
    public bool FromEndOfMonth { get; private set; }
    public bool IsActive { get; private set; }
    public int Version { get; private set; }

    public static PaymentTerm Create(string code, string? nameEn, string? nameAr, int dueDays, bool fromEndOfMonth)
    {
        var term = new PaymentTerm { Code = Rules.Code(code, CodeMaxLength), IsActive = true };
        term.Set(nameEn, nameAr, dueDays, fromEndOfMonth);
        return term;
    }

    public void Update(string? nameEn, string? nameAr, int dueDays, bool fromEndOfMonth, bool isActive)
    {
        Set(nameEn, nameAr, dueDays, fromEndOfMonth);
        IsActive = isActive;
        Version++;
    }

    public DateOnly DueDate(DateOnly invoiceDate)
    {
        var start = FromEndOfMonth
            ? new DateOnly(invoiceDate.Year, invoiceDate.Month, DateTime.DaysInMonth(invoiceDate.Year, invoiceDate.Month))
            : invoiceDate;
        return start.AddDays(DueDays);
    }

    private void Set(string? nameEn, string? nameAr, int dueDays, bool fromEndOfMonth)
    {
        if (dueDays is < 0 or > MaxDays) throw new DomainException($"An invoice falls due 0 to {MaxDays} days later.");
        (NameEn, NameAr) = Rules.Names(nameEn, nameAr);
        (DueDays, FromEndOfMonth) = (dueDays, fromEndOfMonth);
    }
}

/// <summary>The terms offered as a starting list.</summary>
public static class StandardPaymentTerms
{
    public static IReadOnlyList<(string Code, string NameEn, string NameAr, int Days, bool EndOfMonth)> All { get; } =
    [
        ("CASH", "Due on receipt", "مستحق عند الاستلام", 0, false),
        ("NET15", "15 days", "15 يومًا", 15, false),
        ("NET30", "30 days", "30 يومًا", 30, false),
        ("NET60", "60 days", "60 يومًا", 60, false),
        ("EOM30", "30 days after month end", "30 يومًا بعد نهاية الشهر", 30, true)
    ];
}

public sealed class PaymentTermByCodeSpec : SingleResultSpecification<PaymentTerm>
{
    public PaymentTermByCodeSpec(string code) => Query.Where(t => t.Code == code);
}

public sealed class PaymentTermsSpec : Specification<PaymentTerm>
{
    public PaymentTermsSpec() => Query.OrderBy(t => t.DueDays).ThenBy(t => t.Code).AsNoTracking();
}
