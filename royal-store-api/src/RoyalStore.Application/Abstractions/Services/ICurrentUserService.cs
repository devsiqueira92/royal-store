namespace RoyalStore.Application.Abstractions.Services;

public interface ICurrentUserService
{
    string? CurrentUserId { get; }

    /// <summary>The token's <c>sid</c> claim: the <c>UserSession</c> this request belongs to.
    /// Null for tokens issued before sessions existed.</summary>
    Guid? SessionId => null;
}
