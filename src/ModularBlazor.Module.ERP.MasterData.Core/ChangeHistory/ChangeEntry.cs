namespace ModularBlazor.Module.ERP.MasterData.Core.ChangeHistory;

/// <summary>
/// How a record stood after a change, and who made it. Kept with the records where a change moves money (tax rates,
/// bank details), so an auditor can see what was in force when. Never edited.
/// </summary>
public sealed record ChangeEntry(string? ChangedBy, DateTimeOffset ChangedAt, string Details)
{
    public const int DetailsMaxLength = 4000;
    public const int UserMaxLength = 200;

    public static ChangeEntry Of(string? user, DateTimeOffset at, string details) =>
        new(user, at, details.Length <= DetailsMaxLength ? details : details[..DetailsMaxLength]);
}
