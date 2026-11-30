using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Profile.Queries.GetMyAccountProfile;

/// <summary>Profile tab — Identity + UserData of the signed-in user.</summary>
public sealed record GetMyAccountProfileQuery : IRequest<Result<AccountProfileResponse>>;
