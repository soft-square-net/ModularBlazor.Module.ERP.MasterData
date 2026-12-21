namespace ModularBlazor.Module.ERP.MasterData.UseCases;

/// <summary>The module's permissions. Admins grant them per tenant.</summary>
public static class MasterDataPermissions
{
    public const string Read = "erp-masterdata.read";
    public const string Write = "erp-masterdata.write";

    public static IReadOnlyList<PermissionDefinition> All { get; } =
    [
        new(Read, "Read companies, currencies, exchange rates, parties, payment terms, tax codes, units and items."),
        new(Write, "Create and change companies, currencies, exchange rates, parties, payment terms, tax codes, units and items.")
    ];
}
