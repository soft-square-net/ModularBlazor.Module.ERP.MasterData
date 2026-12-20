using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.PaymentTerms;

public sealed record PaymentTermDto(string Code, string NameEn, string NameAr, int DueDays, bool FromEndOfMonth, bool IsActive, int Version)
{
    public static PaymentTermDto From(PaymentTerm t) => new(t.Code, t.NameEn, t.NameAr, t.DueDays, t.FromEndOfMonth, t.IsActive, t.Version);
}

public sealed record ListPaymentTermsQuery : IQuery<Result<IReadOnlyList<PaymentTermDto>>>;

public sealed class ListPaymentTermsHandler(IReadRepository<PaymentTerm> terms)
    : IQueryHandler<ListPaymentTermsQuery, Result<IReadOnlyList<PaymentTermDto>>>
{
    public async ValueTask<Result<IReadOnlyList<PaymentTermDto>>> Handle(ListPaymentTermsQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<PaymentTermDto>>.Success([.. (await terms.ListAsync(new PaymentTermsSpec(), ct)).Select(PaymentTermDto.From)]);
}

public sealed record CreatePaymentTermCommand(string Code, string? NameEn, string? NameAr, int DueDays, bool FromEndOfMonth)
    : ICommand<Result<PaymentTermDto>>;

public sealed class CreatePaymentTermHandler(IRepository<PaymentTerm> terms, IIntegrationEvents events)
    : ICommandHandler<CreatePaymentTermCommand, Result<PaymentTermDto>>
{
    public async ValueTask<Result<PaymentTermDto>> Handle(CreatePaymentTermCommand command, CancellationToken ct)
    {
        var term = PaymentTerm.Create(command.Code, command.NameEn, command.NameAr, command.DueDays, command.FromEndOfMonth);
        if (await terms.FirstOrDefaultAsync(new PaymentTermByCodeSpec(term.Code), ct) is not null)
            return Result<PaymentTermDto>.Conflict($"The payment term {term.Code} already exists.");

        PaymentTermEvents.Publish(events, term);
        await terms.AddAsync(term, ct);
        return PaymentTermDto.From(term);
    }
}

public sealed record UpdatePaymentTermCommand(
    string Code, int Version, string? NameEn, string? NameAr, int DueDays, bool FromEndOfMonth, bool IsActive)
    : ICommand<Result<PaymentTermDto>>;

public sealed class UpdatePaymentTermHandler(IRepository<PaymentTerm> terms, IIntegrationEvents events)
    : ICommandHandler<UpdatePaymentTermCommand, Result<PaymentTermDto>>
{
    public async ValueTask<Result<PaymentTermDto>> Handle(UpdatePaymentTermCommand command, CancellationToken ct)
    {
        var term = await terms.FirstOrDefaultAsync(new PaymentTermByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (term is null) return Result<PaymentTermDto>.NotFound($"There is no payment term {command.Code}.");
        if (term.Version != command.Version) return Result<PaymentTermDto>.Conflict(Stale.Message($"The payment term {term.Code}"));

        term.Update(command.NameEn, command.NameAr, command.DueDays, command.FromEndOfMonth, command.IsActive);
        PaymentTermEvents.Publish(events, term);
        await terms.UpdateAsync(term, ct);
        return PaymentTermDto.From(term);
    }
}

/// <summary>Adds the terms of the starting list that the tenant does not have yet.</summary>
public sealed record AddStandardPaymentTermsCommand : ICommand<Result<IReadOnlyList<PaymentTermDto>>>;

public sealed class AddStandardPaymentTermsHandler(IRepository<PaymentTerm> terms, IIntegrationEvents events)
    : ICommandHandler<AddStandardPaymentTermsCommand, Result<IReadOnlyList<PaymentTermDto>>>
{
    public async ValueTask<Result<IReadOnlyList<PaymentTermDto>>> Handle(AddStandardPaymentTermsCommand command, CancellationToken ct)
    {
        var have = (await terms.ListAsync(new PaymentTermsSpec(), ct)).Select(t => t.Code).ToHashSet();
        var added = StandardPaymentTerms.All.Where(t => !have.Contains(t.Code))
            .Select(t => PaymentTerm.Create(t.Code, t.NameEn, t.NameAr, t.Days, t.EndOfMonth)).ToList();
        foreach (var term in added) PaymentTermEvents.Publish(events, term);
        if (added.Count > 0) await terms.AddRangeAsync(added, ct);
        return Result<IReadOnlyList<PaymentTermDto>>.Success([.. added.Select(PaymentTermDto.From)]);
    }
}

internal static class PaymentTermEvents
{
    public static void Publish(IIntegrationEvents events, PaymentTerm t) => events.Publish(
        MasterDataEvents.PaymentTermChanged,
        new PaymentTermChanged(t.Code, t.NameEn, t.NameAr, t.DueDays, t.FromEndOfMonth, t.IsActive, t.Version),
        $"payment-term:{t.Code}");
}
