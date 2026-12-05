using FluentValidation;
using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Common.Pagination;
using RoyalStore.Application.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Launch;

public sealed record GetLaunchStatsQuery : IRequest<Result<LaunchStatsResponse>>;

public sealed record GetLaunchSignupsQuery(PageRequest Page)
    : IRequest<Result<CursorPageResponse<LaunchSignupResponse>>>;

/// <summary>Someone took the consent back or asked to be erased (LGPD, Art. 8, § 5 and Art. 18, VI).</summary>
public sealed record DeleteLaunchSignupCommand(Guid Id) : IRequest<Result>;

public sealed class GetLaunchSignupsQueryValidator : AbstractValidator<GetLaunchSignupsQuery>
{
    public GetLaunchSignupsQueryValidator() => RuleFor(x => x.Page).SetValidator(new PageRequestValidator());
}

/// <summary>What the platform's own team does with the launch list (SuperAdmin).</summary>
public sealed class LaunchAdminRequestsHandler(ILaunchRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<GetLaunchStatsQuery, Result<LaunchStatsResponse>>,
        IRequestHandler<GetLaunchSignupsQuery, Result<CursorPageResponse<LaunchSignupResponse>>>,
        IRequestHandler<DeleteLaunchSignupCommand, Result>
{
    public async Task<Result<LaunchStatsResponse>> Handle(
        GetLaunchStatsQuery query, CancellationToken cancellationToken) =>
        Result<LaunchStatsResponse>.Success(await repository.GetStatsAsync(cancellationToken));

    public async Task<Result<CursorPageResponse<LaunchSignupResponse>>> Handle(
        GetLaunchSignupsQuery query, CancellationToken cancellationToken)
    {
        var after = CursorCodec.Decode<LaunchSignupsCursor>(query.Page.Cursor);
        if (after.IsFailure)
            return after.Error;

        // One extra row tells whether another page exists.
        var rows = await repository.GetSignupsPageAsync(after.Value, query.Page.Size + 1, cancellationToken);

        return CursorPage.Create(
            rows, query.Page.Size, s => new LaunchSignupsCursor(s.AcceptedAt, s.Id), LaunchSignupResponse.From);
    }

    public async Task<Result> Handle(DeleteLaunchSignupCommand command, CancellationToken cancellationToken)
    {
        var signup = await repository.GetSignupAsync(command.Id, cancellationToken);
        if (signup is null)
            return Result.Failure(Error.NotFound("launch.signup_not_found", "Signup not found."));

        repository.RemoveSignup(signup);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return Result.Success();
    }
}
