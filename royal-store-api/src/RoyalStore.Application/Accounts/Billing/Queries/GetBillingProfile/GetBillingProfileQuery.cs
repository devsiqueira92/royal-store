using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Queries.GetBillingProfile;

/// <summary>Subscription tab — FiscalData + InvoiceAddress. Null while the store has not filled them in.</summary>
public sealed record GetBillingProfileQuery : IRequest<Result<BillingProfileResponse?>>;
