namespace ModularBlazor.Module.ERP.MasterData.UseCases;

/// <summary>The module's permissions. Admins grant them per tenant.</summary>
public static class MasterDataPermissions
{
    public const string Read = "erp-masterdata.read";
    public const string Write = "erp-masterdata.write";
    public const string Replay = "erp-masterdata.replay";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "Read companies, currencies, exchange rates, parties, payment terms, tax codes, units and items."),
        new(Write, "Create and change companies, currencies, exchange rates, parties, payment terms, tax codes, units and items."),
        new(Replay, "Send the companies and items again to the modules that listen to them (for a module added later)") { BlockedWhileActing = true }
    ];
}
