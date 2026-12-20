using ModularBlazor.Module.ERP.MasterData.UseCases.PaymentTerms;

namespace ModularBlazor.Module.ERP.MasterData.Web.Endpoints;

public static class PaymentTermEndpoints
{
    public sealed record NewPaymentTerm(string Code, string? NameEn, string? NameAr, int DueDays, bool FromEndOfMonth);
    public sealed record PaymentTermEdit(int Version, string? NameEn, string? NameAr, int DueDays, bool FromEndOfMonth, bool IsActive);

    public static void Map(IEndpointRouteBuilder group)
    {
        group.MapGet("/", ListAsync).RequirePermission(MasterDataPermissions.Read).WithName("MasterData_ListPaymentTerms");
        group.MapPost("/", CreateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_CreatePaymentTerm");
        group.MapPost("/standard", AddStandardAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_AddStandardPaymentTerms");
        group.MapPut("/{code}", UpdateAsync).RequirePermission(MasterDataPermissions.Write).WithName("MasterData_UpdatePaymentTerm");
    }

    private static async Task<Results<Ok<IReadOnlyList<PaymentTermDto>>, ProblemHttpResult>> ListAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new ListPaymentTermsQuery(), ct)).ToOkResult();

    private static async Task<Results<Created<PaymentTermDto>, ProblemHttpResult>> CreateAsync(NewPaymentTerm b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new CreatePaymentTermCommand(b.Code, b.NameEn, b.NameAr, b.DueDays, b.FromEndOfMonth), ct))
            .ToCreatedResult(t => $"payment-terms/{t.Code}");

    private static async Task<Results<Ok<IReadOnlyList<PaymentTermDto>>, ProblemHttpResult>> AddStandardAsync(ISender sender, CancellationToken ct) =>
        (await sender.Send(new AddStandardPaymentTermsCommand(), ct)).ToOkResult();

    private static async Task<Results<Ok<PaymentTermDto>, ProblemHttpResult>> UpdateAsync(string code, PaymentTermEdit b, ISender sender, CancellationToken ct) =>
        (await sender.Send(new UpdatePaymentTermCommand(code, b.Version, b.NameEn, b.NameAr, b.DueDays, b.FromEndOfMonth, b.IsActive), ct)).ToOkResult();
}
