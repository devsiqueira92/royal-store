using RoyalStore.Domain.Common;
using RoyalStore.Domain.Identity;

namespace RoyalStore.Application.Abstractions.Authentication;

public interface IIdentityService
{
    Task<UserEntity?> FindByEmailAsync(string email);
    Task<bool> CheckPasswordAsync(UserEntity user, string password);

    /// <summary>
    /// Sign-in check with lockout: a locked account is refused without checking the password, a
    /// failure counts towards the lockout and a success resets the count (LGPD Art. 46).
    /// </summary>
    Task<PasswordCheckResult> CheckPasswordForSignInAsync(UserEntity user, string password);
    Task<IList<string>> GetRolesAsync(UserEntity user);
    Task<UserEntity?> FindByIdAsync(string userId);
    Task<UserEntity?> FindByNameAsync(string userName);
    Task<Result<UserEntity>> CreateAsync(UserEntity user, string password);
    Task<Result> ChangePasswordAsync(UserEntity user, string currentPassword, string newPassword);
    Task<Result> ClearPasswordChangeFlagAsync(UserEntity user);
    Task<Result> AddToRoleAsync(UserEntity user, string role);
    Task<string> GenerateEmailConfirmationTokenAsync(UserEntity user);
    Task<Result> ConfirmEmailAsync(UserEntity user, string token);
    Task<UserEntity?> FindByEmailAndTenantAsync(string email, Guid tenantId);
    Task<string> GeneratePasswordResetTokenAsync(UserEntity user);
    Task<Result> ResetPasswordAsync(UserEntity user, string token, string newPassword);
    Task<Result> UpdateSecurityStampAsync(UserEntity user);
    Task<bool> UserNameExistsInTenantAsync(string userName, Guid tenantId, CancellationToken ct = default);
    Task<Result> ChangeEmailAsync(UserEntity user, string newEmail);
}
