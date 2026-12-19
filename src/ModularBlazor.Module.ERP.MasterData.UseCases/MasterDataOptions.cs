namespace ModularBlazor.Module.ERP.MasterData.UseCases;

/// <summary>Module settings (section <c>MasterData</c>; defaults in the manifest, changed on the Host Modules page).</summary>
public sealed class MasterDataOptions
{
    /// <summary>The largest page of rates.</summary>
    public int MaxPageSize { get; set; } = 100;

    /// <summary>The gateway's base address, for asking Organization about a unit as the caller.</summary>
    public string ApiBaseUrl { get; set; } = "";
}
