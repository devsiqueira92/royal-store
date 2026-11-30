using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Commands.SaveBillingProfile;

/// <summary>
/// Creates or replaces the store's billing profile. Shared by the account page and, later, the
/// optional onboarding step — the shape is the same in both.
/// </summary>
public sealed record SaveBillingProfileCommand(
    string LegalName,
    string Cnpj,
    string StateRegistration,
    string FinanceEmail,
    BillingAddressDto Address) : IRequest<Result<BillingProfileResponse>>;
