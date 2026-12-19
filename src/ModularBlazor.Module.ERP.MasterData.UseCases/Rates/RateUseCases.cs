using System.Globalization;
using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ExchangeRateAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Rates;

public sealed record RateDto(int Id, string From, string To, DateOnly Date, decimal Rate, int Version)
{
    public static RateDto Of(ExchangeRate r) => new(r.Id, r.From, r.To, r.Date, r.Rate, r.Version);
}

public sealed record RatePage(IReadOnlyList<RateDto> Items, int Page, int PageSize, int Total);

/// <summary>The rate to use on a day. <see cref="EnteredFor"/> is the day of the rate applied, on or before it.</summary>
public sealed record ResolvedRate(string From, string To, DateOnly On, decimal Rate, DateOnly EnteredFor, bool Inverted);

public sealed record ListRatesQuery(string? From, string? To, int Page = 1, int PageSize = 20) : IQuery<Result<RatePage>>;

public sealed class ListRatesHandler(IReadRepository<ExchangeRate> rates, IOptions<MasterDataOptions> options)
    : IQueryHandler<ListRatesQuery, Result<RatePage>>
{
    public async ValueTask<Result<RatePage>> Handle(ListRatesQuery query, CancellationToken ct)
    {
        if (query.Page is < 1 or > 1_000_000 || query.PageSize < 1 || query.PageSize > options.Value.MaxPageSize)
            return Result<RatePage>.Invalid(new ValidationError("page", $"The page starts at 1 and holds 1 to {options.Value.MaxPageSize} rates."));

        var spec = new RatesPageSpec(
            string.IsNullOrWhiteSpace(query.From) ? null : Rules.Currency(query.From),
            string.IsNullOrWhiteSpace(query.To) ? null : Rules.Currency(query.To),
            query.Page, query.PageSize);
        var items = await rates.ListAsync(spec, ct);
        return new RatePage([.. items.Select(RateDto.Of)], query.Page, query.PageSize, await rates.CountAsync(spec, ct));
    }
}

/// <summary>Enters the rate of a pair for a day, replacing the one already entered for it.</summary>
public sealed record SetRateCommand(string From, string To, DateOnly Date, decimal Rate) : ICommand<Result<RateDto>>;

public sealed class SetRateHandler(IRepository<ExchangeRate> rates, IReadRepository<Currency> currencies, IIntegrationEvents events)
    : ICommandHandler<SetRateCommand, Result<RateDto>>
{
    public async ValueTask<Result<RateDto>> Handle(SetRateCommand command, CancellationToken ct)
    {
        var entered = ExchangeRate.Create(command.From, command.To, command.Date, command.Rate);
        foreach (var code in new[] { entered.From, entered.To })
            if (await currencies.FirstOrDefaultAsync(new CurrencyByCodeSpec(code), ct) is not { IsActive: true })
                return Result<RateDto>.Invalid(new ValidationError("currency", $"Add the currency {code}, or make it active, first."));

        var existing = await rates.FirstOrDefaultAsync(new RateOfDaySpec(entered.From, entered.To, entered.Date), ct);
        existing?.Change(entered.Rate);
        var rate = existing ?? entered;
        RateEvents.Publish(events, rate, removed: false);
        if (existing is null) await rates.AddAsync(rate, ct);
        else await rates.UpdateAsync(rate, ct);
        return RateDto.Of(rate);
    }
}

public sealed record DeleteRateCommand(int Id, int Version) : ICommand<Result>;

public sealed class DeleteRateHandler(IRepository<ExchangeRate> rates, IIntegrationEvents events) : ICommandHandler<DeleteRateCommand, Result>
{
    public async ValueTask<Result> Handle(DeleteRateCommand command, CancellationToken ct)
    {
        var rate = await rates.GetByIdAsync(command.Id, ct);
        if (rate is null) return Result.NotFound($"There is no rate {command.Id}.");
        if (rate.Version != command.Version) return Result.Conflict(Stale.Message("The rate"));

        RateEvents.Publish(events, rate, removed: true);
        await rates.DeleteAsync(rate, ct);
        return Result.Success();
    }
}

public sealed record ResolveRateQuery(string From, string To, DateOnly On) : IQuery<Result<ResolvedRate>>;

public sealed class ResolveRateHandler(IReadRepository<ExchangeRate> rates) : IQueryHandler<ResolveRateQuery, Result<ResolvedRate>>
{
    public async ValueTask<Result<ResolvedRate>> Handle(ResolveRateQuery query, CancellationToken ct)
    {
        var from = Rules.Currency(query.From);
        var to = Rules.Currency(query.To);
        if (from == to) return new ResolvedRate(from, to, query.On, 1m, query.On, false);

        var applied = RateChoice.Choose(
            await rates.FirstOrDefaultAsync(new LatestRateSpec(from, to, query.On), ct),
            await rates.FirstOrDefaultAsync(new LatestRateSpec(to, from, query.On), ct));
        return applied is null
            ? Result<ResolvedRate>.NotFound($"There is no rate from {from} to {to} on or before {query.On.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}.")
            : new ResolvedRate(from, to, query.On, applied.Rate, applied.Date, applied.Inverted);
    }
}

internal static class RateEvents
{
    public static void Publish(IIntegrationEvents events, ExchangeRate r, bool removed) => events.Publish(
        MasterDataEvents.ExchangeRateChanged, new ExchangeRateChanged(r.From, r.To, r.Date, r.Rate, removed, r.Version), $"rate:{r.From}-{r.To}");
}
