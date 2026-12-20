using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using ModularBlazor.Module.ERP.MasterData.Core.TaxCodeAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.TaxCodes;

/// <param name="Kind">"Vat", "Exempt" or "Withholding".</param>
public sealed record TaxCodeDto(
    string Code, string NameEn, string NameAr, string Kind, decimal Rate, bool IsActive, int Version, IReadOnlyList<ChangeDto> History)
{
    public static TaxCodeDto From(TaxCode t) =>
        new(t.Code, t.NameEn, t.NameAr, t.Kind.ToString(), t.Rate, t.IsActive, t.Version, ChangeDto.From(t.History));
}

public sealed record ListTaxCodesQuery : IQuery<Result<IReadOnlyList<TaxCodeDto>>>;

public sealed class ListTaxCodesHandler(IReadRepository<TaxCode> taxes) : IQueryHandler<ListTaxCodesQuery, Result<IReadOnlyList<TaxCodeDto>>>
{
    public async ValueTask<Result<IReadOnlyList<TaxCodeDto>>> Handle(ListTaxCodesQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<TaxCodeDto>>.Success([.. (await taxes.ListAsync(new TaxCodesSpec(), ct)).Select(TaxCodeDto.From)]);
}

public sealed record CreateTaxCodeCommand(string Code, string? NameEn, string? NameAr, string Kind, decimal Rate)
    : ICommand<Result<TaxCodeDto>>;

public sealed class CreateTaxCodeHandler(IRepository<TaxCode> taxes, IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<CreateTaxCodeCommand, Result<TaxCodeDto>>
{
    public async ValueTask<Result<TaxCodeDto>> Handle(CreateTaxCodeCommand command, CancellationToken ct)
    {
        if (!Enum.TryParse<TaxKind>(command.Kind, ignoreCase: true, out var kind) || !Enum.IsDefined(kind))
            return Result<TaxCodeDto>.Invalid(new ValidationError("kind", "The kind is Vat, Exempt or Withholding."));
        var tax = TaxCode.Create(command.Code, command.NameEn, command.NameAr, kind, command.Rate, access.UserId, clock.GetUtcNow());
        if (await taxes.FirstOrDefaultAsync(new TaxCodeByCodeSpec(tax.Code), ct) is not null)
            return Result<TaxCodeDto>.Conflict($"The tax code {tax.Code} already exists.");

        TaxCodeEvents.Publish(events, tax);
        await taxes.AddAsync(tax, ct);
        return TaxCodeDto.From(tax);
    }
}

public sealed record UpdateTaxCodeCommand(string Code, int Version, string? NameEn, string? NameAr, decimal Rate, bool IsActive)
    : ICommand<Result<TaxCodeDto>>;

public sealed class UpdateTaxCodeHandler(IRepository<TaxCode> taxes, IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<UpdateTaxCodeCommand, Result<TaxCodeDto>>
{
    public async ValueTask<Result<TaxCodeDto>> Handle(UpdateTaxCodeCommand command, CancellationToken ct)
    {
        var tax = await taxes.FirstOrDefaultAsync(new TaxCodeByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (tax is null) return Result<TaxCodeDto>.NotFound($"There is no tax code {command.Code}.");
        if (tax.Version != command.Version) return Result<TaxCodeDto>.Conflict(Stale.Message($"The tax code {tax.Code}"));

        tax.Update(command.NameEn, command.NameAr, command.Rate, command.IsActive, access.UserId, clock.GetUtcNow());
        TaxCodeEvents.Publish(events, tax);
        await taxes.UpdateAsync(tax, ct);
        return TaxCodeDto.From(tax);
    }
}

/// <summary>Adds the codes of the starting list that the tenant does not have yet.</summary>
public sealed record AddStandardTaxCodesCommand : ICommand<Result<IReadOnlyList<TaxCodeDto>>>;

public sealed class AddStandardTaxCodesHandler(IRepository<TaxCode> taxes, IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<AddStandardTaxCodesCommand, Result<IReadOnlyList<TaxCodeDto>>>
{
    public async ValueTask<Result<IReadOnlyList<TaxCodeDto>>> Handle(AddStandardTaxCodesCommand command, CancellationToken ct)
    {
        var have = (await taxes.ListAsync(new TaxCodesSpec(), ct)).Select(t => t.Code).ToHashSet();
        var added = StandardTaxCodes.All.Where(t => !have.Contains(t.Code))
            .Select(t => TaxCode.Create(t.Code, t.NameEn, t.NameAr, t.Kind, t.Rate, access.UserId, clock.GetUtcNow())).ToList();
        foreach (var tax in added) TaxCodeEvents.Publish(events, tax);
        if (added.Count > 0) await taxes.AddRangeAsync(added, ct);
        return Result<IReadOnlyList<TaxCodeDto>>.Success([.. added.Select(TaxCodeDto.From)]);
    }
}

internal static class TaxCodeEvents
{
    public static void Publish(IIntegrationEvents events, TaxCode t) => events.Publish(
        MasterDataEvents.TaxCodeChanged, new TaxCodeChanged(t.Code, t.NameEn, t.NameAr, t.Kind.ToString(), t.Rate, t.IsActive, t.Version),
        $"tax-code:{t.Code}");
}
