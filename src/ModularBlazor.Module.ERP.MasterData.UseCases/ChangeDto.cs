using ModularBlazor.Module.ERP.MasterData.Core.ChangeHistory;

namespace ModularBlazor.Module.ERP.MasterData.UseCases;

/// <summary>One entry of a record's history, newest first in the lists that carry it.</summary>
public sealed record ChangeDto(string? ChangedBy, DateTimeOffset ChangedAt, string Details)
{
    public static IReadOnlyList<ChangeDto> From(IReadOnlyList<ChangeEntry> history) =>
        [.. history.OrderByDescending(c => c.ChangedAt).Select(c => new ChangeDto(c.ChangedBy, c.ChangedAt, c.Details))];
}
