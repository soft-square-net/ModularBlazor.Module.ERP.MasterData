using ModularBlazor.Module.ERP.BuildingBlocks;

namespace ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;

/// <summary>From <see cref="Date"/> on, one unit of <see cref="From"/> is <see cref="Rate"/> units of <see cref="To"/>.</summary>
public sealed class ExchangeRate : AggregateRoot<int>, ITenantOwned
{
    /// <summary>The largest rate <c>decimal(19, 6)</c> holds.</summary>
    public const decimal MaxRate = 9_999_999_999_999m;

    private ExchangeRate() { } // EF Core

    public string TenantId { get; set; } = "";
    public string From { get; private set; } = "";
    public string To { get; private set; } = "";
    public DateOnly Date { get; private set; }
    public decimal Rate { get; private set; }
    public int Version { get; private set; }

    public static ExchangeRate Create(string from, string to, DateOnly date, decimal rate)
    {
        var item = new ExchangeRate { From = Rules.Currency(from), To = Rules.Currency(to), Date = date };
        if (item.From == item.To) throw new DomainException("A rate is between two different currencies.");
        item.SetRate(rate);
        return item;
    }

    public void Change(decimal rate)
    {
        SetRate(rate);
        Version++;
    }

    private void SetRate(decimal rate)
    {
        var rounded = rate is > 0 and <= MaxRate ? Amounts.Round(rate, Amounts.RateScale) : 0;
        Rate = rounded > 0 ? rounded : throw new DomainException($"A rate is above 0, with at most {Amounts.RateScale} decimals.");
    }
}

/// <summary>The rate to use on a day, and the day it was entered for.</summary>
public sealed record AppliedRate(decimal Rate, DateOnly Date, bool Inverted);

public static class RateChoice
{
    /// <summary>
    /// <paramref name="direct"/> is the latest rate of the pair on or before the day, <paramref name="inverse"/> the
    /// latest of the opposite pair. The newer one wins; on the same day, the one entered the asked way.
    /// </summary>
    public static AppliedRate? Choose(ExchangeRate? direct, ExchangeRate? inverse)
    {
        if (direct is not null && (inverse is null || direct.Date >= inverse.Date))
            return new(direct.Rate, direct.Date, false);
        return inverse is null ? null : new(Amounts.Round(1m / inverse.Rate, Amounts.RateScale), inverse.Date, true);
    }
}

/// <summary>The rate of a pair entered for one day, tracked.</summary>
public sealed class RateOfDaySpec : SingleResultSpecification<ExchangeRate>
{
    public RateOfDaySpec(string from, string to, DateOnly date) => Query.Where(r => r.From == from && r.To == to && r.Date == date);
}

/// <summary>The latest rate of a pair on or before a day.</summary>
public sealed class LatestRateSpec : SingleResultSpecification<ExchangeRate>
{
    public LatestRateSpec(string from, string to, DateOnly onOrBefore) =>
        Query.Where(r => r.From == from && r.To == to && r.Date <= onOrBefore).OrderByDescending(r => r.Date).Take(1).AsNoTracking();
}

/// <summary>One page of rates, newest first. <c>CountAsync</c> ignores the paging.</summary>
public sealed class RatesPageSpec : Specification<ExchangeRate>
{
    public RatesPageSpec(string? from, string? to, int page, int pageSize)
    {
        if (from is not null) Query.Where(r => r.From == from);
        if (to is not null) Query.Where(r => r.To == to);
        Query.OrderByDescending(r => r.Date).ThenBy(r => r.From).ThenBy(r => r.To)
            .Skip((page - 1) * pageSize).Take(pageSize)
            .AsNoTracking();
    }
}
