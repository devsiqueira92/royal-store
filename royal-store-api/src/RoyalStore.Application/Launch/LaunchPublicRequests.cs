using MediatR;
using Microsoft.EntityFrameworkCore;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Domain.Common;
using RoyalStore.Domain.Launch;

namespace RoyalStore.Application.Launch;

public sealed record GetLaunchTermsQuery : IRequest<Result<LaunchTermsResponse>>;

/// <summary>Counts one visit. Carries nothing about the visitor.</summary>
public sealed record RegisterLaunchVisitCommand : IRequest<Result>;

/// <summary>At least one of <paramref name="Email"/> and <paramref name="Phone"/> is required.</summary>
/// <param name="TermsVersion">The version of the text accepted; null when it was not.</param>
public sealed record SignUpForLaunchCommand(string? StoreName, string? Email, string? Phone, int? TermsVersion)
    : IRequest<Result>;

/// <summary>What anyone can do on the launch page, without an account.</summary>
public sealed class LaunchPublicRequestsHandler(
    ILaunchRepository repository,
    IUnitOfWork unitOfWork,
    IUniqueConstraintDetector uniqueConstraintDetector,
    TimeProvider timeProvider)
    : IRequestHandler<GetLaunchTermsQuery, Result<LaunchTermsResponse>>,
        IRequestHandler<RegisterLaunchVisitCommand, Result>,
        IRequestHandler<SignUpForLaunchCommand, Result>
{
    public Task<Result<LaunchTermsResponse>> Handle(GetLaunchTermsQuery query, CancellationToken cancellationToken) =>
        Task.FromResult(Result<LaunchTermsResponse>.Success(
            new LaunchTermsResponse(LaunchTerms.Current.Version, LaunchTerms.Current.Text)));

    public async Task<Result> Handle(RegisterLaunchVisitCommand command, CancellationToken cancellationToken)
    {
        await repository.AddVisitAsync(LaunchVisit.Create(timeProvider.GetUtcNow()), cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }

    public async Task<Result> Handle(SignUpForLaunchCommand command, CancellationToken cancellationToken)
    {
        var signup = LaunchSignup.Create(
            command.StoreName, command.Email, command.Phone, command.TermsVersion, timeProvider.GetUtcNow());
        if (signup.IsFailure)
            return Result.Failure(signup.Error);

        // Same answer as a new signup: the page must not tell a stranger who is on the list. The first one stays.
        if (await repository.IsSignedUpAsync(signup.Value.Email, signup.Value.Phone, cancellationToken))
            return Result.Success();

        await repository.AddSignupAsync(signup.Value, cancellationToken);
        try
        {
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (uniqueConstraintDetector.IsUniqueViolation(ex))
        {
            // The same contact was sent twice at once: it is on the list either way.
        }

        return Result.Success();
    }
}
