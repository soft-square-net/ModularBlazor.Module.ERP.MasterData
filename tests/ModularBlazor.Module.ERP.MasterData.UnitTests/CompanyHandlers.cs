using NSubstitute.ExceptionExtensions;
using soft.square.net.WebApi.Contracts.Messaging;
using ModularBlazor.Module.ERP.MasterData.Core.CompanyAggregate;
using ModularBlazor.Module.ERP.MasterData.Core.CurrencyAggregate;
using ModularBlazor.Module.ERP.MasterData.UseCases;
using ModularBlazor.Module.ERP.MasterData.UseCases.Companies;

namespace ModularBlazor.Module.ERP.MasterData.UnitTests;

public sealed class CompanyHandlers
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly Guid UnitId = Guid.NewGuid();

    private readonly IRepository<Company> _companies = Substitute.For<IRepository<Company>>();
    private readonly IReadRepository<Currency> _currencies = Substitute.For<IReadRepository<Currency>>();
    private readonly IUnitLookup _units = Substitute.For<IUnitLookup>();
    private readonly IIntegrationEvents _events = Substitute.For<IIntegrationEvents>();

    public CompanyHandlers() =>
        _currencies.FirstOrDefaultAsync(Arg.Any<CurrencyByCodeSpec>(), Arg.Any<CancellationToken>())
            .Returns(Currency.Create("EGP", "Egyptian pound", null));

    private ValueTask<Result<CompanyDto>> CreateAsync(Guid? unit) =>
        new CreateCompanyHandler(_companies, _currencies, _units, _events).Handle(
            new CreateCompanyCommand("A", "EGP", new CompanyDetails("Name", null, "EG", null, null, 1), unit), Ct);

    [Fact]
    public async Task TakesTheUnitsPathFromOrganization()
    {
        _units.FindAsync(UnitId, Arg.Any<CancellationToken>()).Returns(new UnitInfo(UnitId, "/r/u"));

        (await CreateAsync(UnitId)).Value.UnitPath.ShouldBe("/r/u");
        await _companies.Received(1).AddAsync(Arg.Any<Company>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task RefusesAUnitItCannotSeeOrCheck()
    {
        (await CreateAsync(UnitId)).Status.ShouldBe(ResultStatus.Invalid);

        _units.FindAsync(UnitId, Arg.Any<CancellationToken>()).ThrowsAsync(new UnitLookupUnavailableException("away"));
        (await CreateAsync(UnitId)).Status.ShouldBe(ResultStatus.Unavailable);

        await _companies.DidNotReceive().AddAsync(Arg.Any<Company>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task NeedsNoUnit()
    {
        (await CreateAsync(null)).IsSuccess.ShouldBeTrue();
        await _units.DidNotReceive().FindAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>());
    }
}
