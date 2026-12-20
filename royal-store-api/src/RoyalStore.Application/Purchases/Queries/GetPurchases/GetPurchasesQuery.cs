using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Application.Purchases.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Purchases.Queries.GetPurchases;

/// <summary>Keyset key of the purchases list: newest purchase date first, then by number.</summary>
public sealed record PurchasesCursor(DateOnly PurchaseDate, int Number);

/// <summary>The store's purchases, one cursor page at a time (074).</summary>
public sealed record GetPurchasesQuery(PurchasesListFilter Filter, PageRequest? Page = null)
    : IRequest<Result<CursorPageResponse<PurchaseListItemResponse>>>;

public sealed class GetPurchasesQueryValidator : AbstractValidator<GetPurchasesQuery>
{
    public GetPurchasesQueryValidator()
    {
        RuleFor(x => x.Page!)
            .SetValidator(new PageRequestValidator())
            .When(x => x.Page is not null);

        RuleFor(x => x.Filter)
            .Must(f => f.From is null || f.To is null || f.From <= f.To)
            .WithMessage("The start date must not be after the end date.");
    }
}

public sealed class GetPurchasesQueryHandler(IPurchaseRepository purchaseRepository)
    : IRequestHandler<GetPurchasesQuery, Result<CursorPageResponse<PurchaseListItemResponse>>>
{
    public async Task<Result<CursorPageResponse<PurchaseListItemResponse>>> Handle(
        GetPurchasesQuery request, CancellationToken cancellationToken)
    {
        var page = request.Page ?? new PageRequest();
        var after = CursorCodec.Decode<PurchasesCursor>(page.Cursor);
        if (after.IsFailure)
            return after.Error;

        var rows = await purchaseRepository.GetPageAsync(request.Filter, after.Value, page.Size + 1, cancellationToken);

        return CursorPage.Create(rows, page.Size, r => new PurchasesCursor(r.PurchaseDate, r.Number),
            PurchaseListItemResponse.From);
    }
}
