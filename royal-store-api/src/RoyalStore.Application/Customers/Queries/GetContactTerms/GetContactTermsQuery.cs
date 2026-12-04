using MediatR;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Customers;

namespace RoyalStore.Application.Customers.Queries.GetContactTerms;

/// <summary>Every published version, the current one last: a customer who accepted an older one still shows what they
/// accepted.</summary>
public sealed record GetContactTermsQuery : IRequest<Result<IReadOnlyList<ContactTerms>>>;
