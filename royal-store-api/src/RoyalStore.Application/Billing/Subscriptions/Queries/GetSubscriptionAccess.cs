using MediatR;
using RoyalStore.Application.Abstractions.Billing;

namespace RoyalStore.Application.Billing.Subscriptions.Queries;

/// <summary>What the current store may do with the platform. Any of its users may ask: every screen shows it.</summary>
public sealed record GetSubscriptionAccessQuery : IRequest<SubscriptionAccessInfo>;

public sealed class GetSubscriptionAccessQueryHandler(ISubscriptionAccessService access)
    : IRequestHandler<GetSubscriptionAccessQuery, SubscriptionAccessInfo>
{
    public Task<SubscriptionAccessInfo> Handle(GetSubscriptionAccessQuery request, CancellationToken ct) =>
        access.GetCurrentAsync(ct);
}
