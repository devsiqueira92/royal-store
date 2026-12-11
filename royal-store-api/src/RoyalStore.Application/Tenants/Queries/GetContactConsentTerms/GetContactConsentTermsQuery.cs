using MediatR;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Application.Tenants.Queries.GetContactConsentTerms;

/// <summary>The consent text the sign-up screen shows. Its version goes back with the sign-up.</summary>
public sealed record GetContactConsentTermsQuery : IRequest<Result<ContactConsentTermsResponse>>;

public sealed record ContactConsentTermsResponse(int Version, string Text);

public sealed class GetContactConsentTermsQueryHandler
    : IRequestHandler<GetContactConsentTermsQuery, Result<ContactConsentTermsResponse>>
{
    public Task<Result<ContactConsentTermsResponse>> Handle(
        GetContactConsentTermsQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(Result<ContactConsentTermsResponse>.Success(
            new ContactConsentTermsResponse(ContactConsentTerms.Current.Version, ContactConsentTerms.Current.Text)));
}
