using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Preferences.Queries.GetMyPreferences;

/// <summary>Preferences of the signed-in user. Null until they save them once (the page shows defaults).</summary>
public sealed record GetMyPreferencesQuery : IRequest<Result<PreferencesResponse?>>;
