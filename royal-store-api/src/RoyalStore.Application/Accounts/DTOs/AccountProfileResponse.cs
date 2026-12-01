using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Identity;
using ProfileEntity = RoyalStore.Domain.Profiles.Profile;

namespace RoyalStore.Application.Accounts.DTOs;

/// <summary>Profile tab: identity card + personal data. Mirrors the frontend's UserProfile.</summary>
public sealed record AccountProfileResponse(
    string Id,
    string FullName,
    string? DisplayName,
    string? Email,
    string? Document,
    string? Phone,
    DateOnly? BirthDate,
    string Role,
    string? AvatarUrl,
    DateOnly MemberSince)
{
    public static AccountProfileResponse From(UserEntity user, ProfileEntity? profile, string role) =>
        new(
            user.Id,
            profile?.FullName ?? string.Empty,
            profile?.DisplayName,
            profile?.Email ?? user.Email,
            profile?.Document,
            profile?.Phone,
            profile?.BirthDate,
            ApiNames.RoleOf(role),
            // Avatar storage is not implemented yet (068 out of scope): the frontend keeps its mock.
            AvatarUrl: null,
            DateOnly.FromDateTime((profile?.CreatedAt ?? DateTimeOffset.UtcNow).UtcDateTime));
}
