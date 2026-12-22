using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using ModularBlazor.Module.ERP.MasterData.Core.PartyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.PaymentTermAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Parties;

public sealed record PartyDto(
    string Code, string NameEn, string NameAr, bool IsCustomer, bool IsSupplier, string? TaxRegistrationNumber, string Country,
    string? Address, string? Email, string? Phone, string? PaymentTermCode, decimal? CreditLimit, bool IsActive, int Version,
    IReadOnlyList<PartyContact> Contacts, IReadOnlyList<PartyBankAccount> BankAccounts, IReadOnlyList<ChangeDto> History)
{
    public static PartyDto From(Party p) => new(p.Code, p.NameEn, p.NameAr, p.IsCustomer, p.IsSupplier, p.TaxRegistrationNumber, p.Country,
        p.Address, p.Email, p.Phone, p.PaymentTermCode, p.CreditLimit, p.IsActive, p.Version, [.. p.Contacts], [.. p.BankAccounts], ChangeDto.From(p.History));
}

public sealed record PartyPage(IReadOnlyList<PartyDto> Items, int Page, int PageSize, int Total);

/// <param name="Role">"customer", "supplier", or nothing for both.</param>
public sealed record ListPartiesQuery(string? Search, string? Role, int Page = 1, int PageSize = 20) : IQuery<Result<PartyPage>>;

public sealed class ListPartiesHandler(IReadRepository<Party> parties, IOptions<MasterDataOptions> options)
    : IQueryHandler<ListPartiesQuery, Result<PartyPage>>
{
    public async ValueTask<Result<PartyPage>> Handle(ListPartiesQuery query, CancellationToken ct)
    {
        if (query.Page is < 1 or > 1_000_000 || query.PageSize < 1 || query.PageSize > options.Value.MaxPageSize)
            return Result<PartyPage>.Invalid(new ValidationError("page", $"The page starts at 1 and holds 1 to {options.Value.MaxPageSize} parties."));
        if (query.Role is not (null or "" or "customer" or "supplier"))
            return Result<PartyPage>.Invalid(new ValidationError("role", "The role is customer or supplier."));

        var spec = new PartiesPageSpec(query.Search, query.Role == "customer", query.Role == "supplier", query.Page, query.PageSize);
        var items = await parties.ListAsync(spec, ct);
        return new PartyPage([.. items.Select(PartyDto.From)], query.Page, query.PageSize, await parties.CountAsync(spec, ct));
    }
}

public sealed record GetPartyQuery(string Code) : IQuery<Result<PartyDto>>;

public sealed class GetPartyHandler(IReadRepository<Party> parties) : IQueryHandler<GetPartyQuery, Result<PartyDto>>
{
    public async ValueTask<Result<PartyDto>> Handle(GetPartyQuery query, CancellationToken ct) =>
        await parties.FirstOrDefaultAsync(new PartyByCodeSpec(query.Code.ToUpperInvariant()), ct) is { } party
            ? PartyDto.From(party)
            : Result<PartyDto>.NotFound($"There is no party {query.Code}.");
}

public sealed record CreatePartyCommand(string Code, PartyDetails Details) : ICommand<Result<PartyDto>>;

public sealed class CreatePartyHandler(
    IRepository<Party> parties, IReadRepository<PaymentTerm> terms, IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<CreatePartyCommand, Result<PartyDto>>
{
    public async ValueTask<Result<PartyDto>> Handle(CreatePartyCommand command, CancellationToken ct)
    {
        var party = Party.Create(command.Code, command.Details, access.UserId, clock.GetUtcNow());
        if (await parties.FirstOrDefaultAsync(new PartyByCodeSpec(party.Code), ct) is not null)
            return Result<PartyDto>.Conflict($"The party {party.Code} already exists.");
        if (await PartyTerms.CheckAsync(party.PaymentTermCode, terms, ct) is { } problem) return Result<PartyDto>.Invalid(problem);

        PartyEvents.Publish(events, party);
        await parties.AddAsync(party, ct);
        return PartyDto.From(party);
    }
}

public sealed record UpdatePartyCommand(string Code, int Version, PartyDetails Details, bool IsActive) : ICommand<Result<PartyDto>>;

public sealed class UpdatePartyHandler(
    IRepository<Party> parties, IReadRepository<PaymentTerm> terms, IIntegrationEvents events, IAccessScopes access, TimeProvider clock)
    : ICommandHandler<UpdatePartyCommand, Result<PartyDto>>
{
    public async ValueTask<Result<PartyDto>> Handle(UpdatePartyCommand command, CancellationToken ct)
    {
        var party = await parties.FirstOrDefaultAsync(new PartyByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (party is null) return Result<PartyDto>.NotFound($"There is no party {command.Code}.");
        if (party.Version != command.Version) return Result<PartyDto>.Conflict(Stale.Message($"The party {party.Code}"));

        var term = party.PaymentTermCode;
        party.Update(command.Details, command.IsActive, access.UserId, clock.GetUtcNow());
        // A term made inactive since stays on the parties that have it.
        if (party.PaymentTermCode != term && await PartyTerms.CheckAsync(party.PaymentTermCode, terms, ct) is { } problem)
            return Result<PartyDto>.Invalid(problem);

        PartyEvents.Publish(events, party);
        await parties.UpdateAsync(party, ct);
        return PartyDto.From(party);
    }
}

internal static class PartyTerms
{
    public static async Task<ValidationError?> CheckAsync(string? code, IReadRepository<PaymentTerm> terms, CancellationToken ct) =>
        code is null || await terms.FirstOrDefaultAsync(new PaymentTermByCodeSpec(code), ct) is { IsActive: true }
            ? null
            : new ValidationError("paymentTermCode", $"Add the payment term {code}, or make it active, first.");
}

/// <summary>Contacts and bank accounts stay here: a module that needs them asks for the party.</summary>
internal static class PartyEvents
{
    public static void Publish(IIntegrationEvents events, Party p) => events.Publish(
        MasterDataEvents.PartyChanged,
        new PartyChanged(p.Code, p.NameEn, p.NameAr, p.IsCustomer, p.IsSupplier, p.TaxRegistrationNumber, p.Country, p.PaymentTermCode, p.IsActive, p.Version, p.CreditLimit),
        $"party:{p.Code}");
}
