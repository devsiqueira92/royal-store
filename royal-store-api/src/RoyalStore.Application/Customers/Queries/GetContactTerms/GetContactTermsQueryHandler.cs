using MediatR;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Application.Customers.Queries.GetContactTerms;

public sealed class GetContactTermsQueryHandler
    : IRequestHandler<GetContactTermsQuery, Result<IReadOnlyList<ContactTerms>>>
{
    public Task<Result<IReadOnlyList<ContactTerms>>> Handle(
        GetContactTermsQuery request, CancellationToken cancellationToken) =>
        Task.FromResult(Result<IReadOnlyList<ContactTerms>>.Success(ContactTerms.Published));
}
