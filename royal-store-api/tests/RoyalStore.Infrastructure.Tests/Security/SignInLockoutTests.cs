using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using RoyalStore.Application.Abstractions.Authentication;
using RoyalStore.Domain.Identity;
using RoyalStore.Infrastructure.Identity;

namespace RoyalStore.Infrastructure.Tests.Security;

/// <summary>Brute-force protection on sign-in (LGPD Art. 46): lockout after repeated wrong passwords.</summary>
public sealed class SignInLockoutTests
{
    private const string Password = "Correct#123";

    private static async Task<(IdentityService Service, UserEntity User)> SetupAsync(int maxFailedAttempts = 3)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddIdentityCore<UserEntity>(options =>
        {
            options.Lockout.AllowedForNewUsers = true;
            options.Lockout.MaxFailedAccessAttempts = maxFailedAttempts;
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        });
        services.AddSingleton<IUserStore<UserEntity>, InMemoryUserStore>();

        var userManager = services.BuildServiceProvider().GetRequiredService<UserManager<UserEntity>>();
        var user = UserEntity.Create("ana@loja.com", Guid.NewGuid()).Value;
        var created = await userManager.CreateAsync(user, Password);
        Assert.True(created.Succeeded);

        return (new IdentityService(userManager), user);
    }

    [Fact]
    public async Task Locks_the_account_after_the_maximum_failed_attempts()
    {
        var (service, user) = await SetupAsync(maxFailedAttempts: 3);

        Assert.Equal(PasswordCheckResult.Failed, await service.CheckPasswordForSignInAsync(user, "wrong-1"));
        Assert.Equal(PasswordCheckResult.Failed, await service.CheckPasswordForSignInAsync(user, "wrong-2"));
        Assert.Equal(PasswordCheckResult.LockedOut, await service.CheckPasswordForSignInAsync(user, "wrong-3"));
    }

    [Fact]
    public async Task Refuses_the_right_password_while_locked()
    {
        var (service, user) = await SetupAsync(maxFailedAttempts: 2);
        await service.CheckPasswordForSignInAsync(user, "wrong-1");
        await service.CheckPasswordForSignInAsync(user, "wrong-2");

        Assert.Equal(PasswordCheckResult.LockedOut, await service.CheckPasswordForSignInAsync(user, Password));
    }

    [Fact]
    public async Task A_successful_sign_in_resets_the_failure_count()
    {
        var (service, user) = await SetupAsync(maxFailedAttempts: 3);
        await service.CheckPasswordForSignInAsync(user, "wrong-1");
        await service.CheckPasswordForSignInAsync(user, "wrong-2");

        Assert.Equal(PasswordCheckResult.Succeeded, await service.CheckPasswordForSignInAsync(user, Password));

        // Count restarted: two more failures are not enough to lock.
        Assert.Equal(PasswordCheckResult.Failed, await service.CheckPasswordForSignInAsync(user, "wrong-3"));
        Assert.Equal(PasswordCheckResult.Failed, await service.CheckPasswordForSignInAsync(user, "wrong-4"));
    }

    /// <summary>Just enough of an Identity store for passwords and lockout, kept in memory.</summary>
    private sealed class InMemoryUserStore :
        IUserPasswordStore<UserEntity>,
        IUserLockoutStore<UserEntity>
    {
        private readonly Dictionary<string, UserEntity> _users = [];

        public Task<IdentityResult> CreateAsync(UserEntity user, CancellationToken ct)
        {
            _users[user.Id] = user;
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<IdentityResult> UpdateAsync(UserEntity user, CancellationToken ct)
        {
            _users[user.Id] = user;
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<IdentityResult> DeleteAsync(UserEntity user, CancellationToken ct)
        {
            _users.Remove(user.Id);
            return Task.FromResult(IdentityResult.Success);
        }

        public Task<UserEntity?> FindByIdAsync(string userId, CancellationToken ct) =>
            Task.FromResult(_users.GetValueOrDefault(userId));

        public Task<UserEntity?> FindByNameAsync(string normalizedUserName, CancellationToken ct) =>
            Task.FromResult(_users.Values.FirstOrDefault(u => u.NormalizedUserName == normalizedUserName));

        public Task<string> GetUserIdAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.Id);
        public Task<string?> GetUserNameAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.UserName);
        public Task<string?> GetNormalizedUserNameAsync(UserEntity user, CancellationToken ct) =>
            Task.FromResult(user.NormalizedUserName);

        public Task SetUserNameAsync(UserEntity user, string? userName, CancellationToken ct)
        {
            user.UserName = userName;
            return Task.CompletedTask;
        }

        public Task SetNormalizedUserNameAsync(UserEntity user, string? normalizedName, CancellationToken ct)
        {
            user.NormalizedUserName = normalizedName;
            return Task.CompletedTask;
        }

        public Task SetPasswordHashAsync(UserEntity user, string? passwordHash, CancellationToken ct)
        {
            user.PasswordHash = passwordHash;
            return Task.CompletedTask;
        }

        public Task<string?> GetPasswordHashAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.PasswordHash);
        public Task<bool> HasPasswordAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.PasswordHash is not null);

        public Task<DateTimeOffset?> GetLockoutEndDateAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.LockoutEnd);

        public Task SetLockoutEndDateAsync(UserEntity user, DateTimeOffset? lockoutEnd, CancellationToken ct)
        {
            user.LockoutEnd = lockoutEnd;
            return Task.CompletedTask;
        }

        public Task<int> IncrementAccessFailedCountAsync(UserEntity user, CancellationToken ct) =>
            Task.FromResult(++user.AccessFailedCount);

        public Task ResetAccessFailedCountAsync(UserEntity user, CancellationToken ct)
        {
            user.AccessFailedCount = 0;
            return Task.CompletedTask;
        }

        public Task<int> GetAccessFailedCountAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.AccessFailedCount);
        public Task<bool> GetLockoutEnabledAsync(UserEntity user, CancellationToken ct) => Task.FromResult(user.LockoutEnabled);

        public Task SetLockoutEnabledAsync(UserEntity user, bool enabled, CancellationToken ct)
        {
            user.LockoutEnabled = enabled;
            return Task.CompletedTask;
        }

        public void Dispose() { }
    }
}
