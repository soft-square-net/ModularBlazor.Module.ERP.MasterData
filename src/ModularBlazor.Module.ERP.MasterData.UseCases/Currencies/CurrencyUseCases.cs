using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Currencies;

public sealed record CurrencyDto(string Code, string NameEn, string NameAr, int Decimals, bool IsActive, int Version)
{
    public static CurrencyDto From(Currency c) => new(c.Code, c.NameEn, c.NameAr, c.Decimals, c.IsActive, c.Version);
}

public sealed record ListCurrenciesQuery : IQuery<Result<IReadOnlyList<CurrencyDto>>>;

public sealed class ListCurrenciesHandler(IReadRepository<Currency> currencies)
    : IQueryHandler<ListCurrenciesQuery, Result<IReadOnlyList<CurrencyDto>>>
{
    public async ValueTask<Result<IReadOnlyList<CurrencyDto>>> Handle(ListCurrenciesQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<CurrencyDto>>.Success([.. (await currencies.ListAsync(new CurrenciesSpec(), ct)).Select(CurrencyDto.From)]);
}

public sealed record CreateCurrencyCommand(string Code, string? NameEn, string? NameAr, int? Decimals) : ICommand<Result<CurrencyDto>>;

public sealed class CreateCurrencyHandler(IRepository<Currency> currencies, IIntegrationEvents events)
    : ICommandHandler<CreateCurrencyCommand, Result<CurrencyDto>>
{
    public async ValueTask<Result<CurrencyDto>> Handle(CreateCurrencyCommand command, CancellationToken ct)
    {
        var currency = Currency.Create(command.Code, command.NameEn, command.NameAr, command.Decimals);
        if (await currencies.FirstOrDefaultAsync(new CurrencyByCodeSpec(currency.Code), ct) is not null)
            return Result<CurrencyDto>.Conflict($"The currency {currency.Code} already exists.");

        CurrencyEvents.Publish(events, currency);
        await currencies.AddAsync(currency, ct);
        return CurrencyDto.From(currency);
    }
}

public sealed record UpdateCurrencyCommand(string Code, int Version, string? NameEn, string? NameAr, int Decimals, bool IsActive)
    : ICommand<Result<CurrencyDto>>;

public sealed class UpdateCurrencyHandler(IRepository<Currency> currencies, IIntegrationEvents events)
    : ICommandHandler<UpdateCurrencyCommand, Result<CurrencyDto>>
{
    public async ValueTask<Result<CurrencyDto>> Handle(UpdateCurrencyCommand command, CancellationToken ct)
    {
        var currency = await currencies.FirstOrDefaultAsync(new CurrencyByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (currency is null) return Result<CurrencyDto>.NotFound($"There is no currency {command.Code}.");
        if (currency.Version != command.Version) return Result<CurrencyDto>.Conflict(Stale.Message($"The currency {currency.Code}"));

        currency.Update(command.NameEn, command.NameAr, command.Decimals, command.IsActive);
        CurrencyEvents.Publish(events, currency);
        await currencies.UpdateAsync(currency, ct);
        return CurrencyDto.From(currency);
    }
}

/// <summary>Adds the currencies of the starting list that the tenant does not have yet.</summary>
public sealed record AddStandardCurrenciesCommand : ICommand<Result<IReadOnlyList<CurrencyDto>>>;

public sealed class AddStandardCurrenciesHandler(IRepository<Currency> currencies, IIntegrationEvents events)
    : ICommandHandler<AddStandardCurrenciesCommand, Result<IReadOnlyList<CurrencyDto>>>
{
    public async ValueTask<Result<IReadOnlyList<CurrencyDto>>> Handle(AddStandardCurrenciesCommand command, CancellationToken ct)
    {
        var have = (await currencies.ListAsync(new CurrenciesSpec(), ct)).Select(c => c.Code).ToHashSet();
        var added = StandardCurrencies.All.Where(c => !have.Contains(c.Code))
            .Select(c => Currency.Create(c.Code, c.NameEn, c.NameAr)).ToList();
        foreach (var currency in added) CurrencyEvents.Publish(events, currency);
        if (added.Count > 0) await currencies.AddRangeAsync(added, ct);
        return Result<IReadOnlyList<CurrencyDto>>.Success([.. added.Select(CurrencyDto.From)]);
    }
}

internal static class CurrencyEvents
{
    public static void Publish(IIntegrationEvents events, Currency c) => events.Publish(
        MasterDataEvents.CurrencyChanged, new CurrencyChanged(c.Code, c.NameEn, c.NameAr, c.Decimals, c.IsActive, c.Version), $"currency:{c.Code}");
}
