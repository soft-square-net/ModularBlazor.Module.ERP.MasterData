using soft.square.net.ModularBlazor.Abstractions;
using soft.square.net.ModularBlazor.Abstractions.Shell;

// Default settings of this client module: read by the WebApi's client-modules core module when the file is uploaded.
// Open to every signed-in user: what each one may do is decided by the API (erp-masterdata.* permissions in the user's
// tenant), and the page shows its answer.
[assembly: ClientModule(Name = "MasterData", Layout = "default", RoutePrefixes = new[] { "erp-masterdata" },
    Dependencies = new[] { "ModularBlazor.Module.ERP.MasterData.Client" }, Styles = new[] { "erp-masterdata.css" })]

// Its entry in the main menu. The title is English; i18n/ar.json translates it.
[assembly: MenuLink("erp-masterdata", "Master data", "erp-masterdata", Icon = "building-2", Order = 50)]
