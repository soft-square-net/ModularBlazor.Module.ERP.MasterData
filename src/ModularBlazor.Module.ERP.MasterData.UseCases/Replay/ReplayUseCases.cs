using Microsoft.Extensions.Options;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.ItemAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases.Companies;
using ModularBlazor.Module.ERP.MasterData.UseCases.Items;

namespace ModularBlazor.Module.ERP.MasterData.UseCases.Replay;

/// <summary>How many events of one type a replay wrote.</summary>
public sealed record ReplayCount(string Event, int Count);

public sealed record ReplayDto(IReadOnlyList<ReplayCount> Sent);

/// <summary>
/// Sends the companies and the items again, as they are now, for a module that joined after they were made (Reporting). The platform keeps sent events for seven days only,
/// so history cannot be read back: the events are built from what the module stores, with the same builders a normal change uses. Each carries the record's current version,
/// and a module that already holds that version ignores it, so a replay is safe to run twice. Nothing changes here.
/// </summary>
public sealed record ReplayCommand : ICommand<Result<ReplayDto>>;

public sealed class ReplayHandler(IRepository<Company> companies, IReadRepository<Item> items, IIntegrationEvents events, IOptions<MasterDataOptions> options)
    : ICommandHandler<ReplayCommand, Result<ReplayDto>>
{
    public async ValueTask<Result<ReplayDto>> Handle(ReplayCommand command, CancellationToken ct)
    {
        // Publishing writes an outbox row into the module's context; a replay changes no record, so it saves once itself, after the events of a batch.
        var sentCompanies = 0;
        foreach (var company in await companies.ListAsync(new CompaniesSpec(), ct))
        {
            CompanyEvents.Publish(events, company);
            sentCompanies++;
        }
        await companies.SaveChangesAsync(ct);

        var sentItems = 0;
        var size = Math.Clamp(options.Value.MaxPageSize, 1, 500);
        for (var page = 1; ; page++)
        {
            var batch = await items.ListAsync(new ItemsPageSpec(null, false, page, size), ct);
            foreach (var item in batch)
            {
                ItemEvents.Publish(events, item);
                sentItems++;
            }
            await companies.SaveChangesAsync(ct);
            if (batch.Count < size) break;
        }
        return new ReplayDto([new ReplayCount(MasterDataEvents.CompanyChanged, sentCompanies), new ReplayCount(MasterDataEvents.ItemChanged, sentItems)]);
    }
}
