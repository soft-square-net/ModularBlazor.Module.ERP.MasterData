namespace ModularBlazor.Module.ERP.MasterData.UseCases;

/// <summary>An Organization unit of the caller's tenant.</summary>
public sealed record UnitInfo(Guid Id, string Path);

public interface IUnitLookup
{
    /// <summary>Null: there is no such unit in the tenant, or the caller may not see it.</summary>
    /// <exception cref="UnitLookupUnavailableException">Organization could not be asked.</exception>
    Task<UnitInfo?> FindAsync(Guid unitId, CancellationToken ct);
}

public sealed class UnitLookupUnavailableException(string message, Exception? inner = null) : Exception(message, inner);

internal static class Stale
{
    public static string Message(string what) => $"{what} was changed by someone else; reload it and try again.";
}
