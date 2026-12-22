using soft.square.net.WebApi.Contracts.Messaging;
using soft.square.net.WebApi.Contracts.Security;
using ModularBlazor.Module.ERP.MasterData.Core.UnitAggregate;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Units;

public sealed record UnitDto(string Code, string NameEn, string NameAr, bool IsActive, int Version, string? EtaUnitCode = null)
{
    public static UnitDto From(UnitOfMeasure u) => new(u.Code, u.NameEn, u.NameAr, u.IsActive, u.Version, u.EtaUnitCode);
}

public sealed record ListUnitsQuery : IQuery<Result<IReadOnlyList<UnitDto>>>;

public sealed class ListUnitsHandler(IReadRepository<UnitOfMeasure> units) : IQueryHandler<ListUnitsQuery, Result<IReadOnlyList<UnitDto>>>
{
    public async ValueTask<Result<IReadOnlyList<UnitDto>>> Handle(ListUnitsQuery query, CancellationToken ct) =>
        Result<IReadOnlyList<UnitDto>>.Success([.. (await units.ListAsync(new UnitsSpec(), ct)).Select(UnitDto.From)]);
}

public sealed record CreateUnitCommand(string Code, string? NameEn, string? NameAr, string? EtaUnitCode = null) : ICommand<Result<UnitDto>>;

public sealed class CreateUnitHandler(IRepository<UnitOfMeasure> units, IIntegrationEvents events) : ICommandHandler<CreateUnitCommand, Result<UnitDto>>
{
    public async ValueTask<Result<UnitDto>> Handle(CreateUnitCommand command, CancellationToken ct)
    {
        var unit = UnitOfMeasure.Create(command.Code, command.NameEn, command.NameAr, command.EtaUnitCode);
        if (await units.FirstOrDefaultAsync(new UnitByCodeSpec(unit.Code), ct) is not null)
            return Result<UnitDto>.Conflict($"The unit {unit.Code} already exists.");

        UnitEvents.Publish(events, unit);
        await units.AddAsync(unit, ct);
        return UnitDto.From(unit);
    }
}

public sealed record UpdateUnitCommand(string Code, int Version, string? NameEn, string? NameAr, bool IsActive, string? EtaUnitCode = null) : ICommand<Result<UnitDto>>;

public sealed class UpdateUnitHandler(IRepository<UnitOfMeasure> units, IIntegrationEvents events) : ICommandHandler<UpdateUnitCommand, Result<UnitDto>>
{
    public async ValueTask<Result<UnitDto>> Handle(UpdateUnitCommand command, CancellationToken ct)
    {
        var unit = await units.FirstOrDefaultAsync(new UnitByCodeSpec(command.Code.ToUpperInvariant()), ct);
        if (unit is null) return Result<UnitDto>.NotFound($"There is no unit {command.Code}.");
        if (unit.Version != command.Version) return Result<UnitDto>.Conflict(Stale.Message($"The unit {unit.Code}"));

        unit.Update(command.NameEn, command.NameAr, command.IsActive, command.EtaUnitCode);
        UnitEvents.Publish(events, unit);
        await units.UpdateAsync(unit, ct);
        return UnitDto.From(unit);
    }
}

/// <summary>Adds the units of the starting list that the tenant does not have yet.</summary>
public sealed record AddStandardUnitsCommand : ICommand<Result<IReadOnlyList<UnitDto>>>;

public sealed class AddStandardUnitsHandler(IRepository<UnitOfMeasure> units, IIntegrationEvents events)
    : ICommandHandler<AddStandardUnitsCommand, Result<IReadOnlyList<UnitDto>>>
{
    public async ValueTask<Result<IReadOnlyList<UnitDto>>> Handle(AddStandardUnitsCommand command, CancellationToken ct)
    {
        var have = (await units.ListAsync(new UnitsSpec(), ct)).Select(u => u.Code).ToHashSet();
        var added = StandardUnits.All.Where(u => !have.Contains(u.Code)).Select(u => UnitOfMeasure.Create(u.Code, u.NameEn, u.NameAr, u.EtaCode)).ToList();
        foreach (var unit in added) UnitEvents.Publish(events, unit);
        if (added.Count > 0) await units.AddRangeAsync(added, ct);
        return Result<IReadOnlyList<UnitDto>>.Success([.. added.Select(UnitDto.From)]);
    }
}

internal static class UnitEvents
{
    public static void Publish(IIntegrationEvents events, UnitOfMeasure u) => events.Publish(
        MasterDataEvents.UnitChanged, new UnitChanged(u.Code, u.NameEn, u.NameAr, u.IsActive, u.Version, u.EtaUnitCode), $"unit:{u.Code}");
}
