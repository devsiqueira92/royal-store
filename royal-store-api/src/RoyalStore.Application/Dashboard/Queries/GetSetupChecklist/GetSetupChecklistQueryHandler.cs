using MediatR;
using RoyalStore.Application.Abstractions.Data;
using RoyalStore.Application.Abstractions.Services;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetSetupChecklist;

public sealed class GetSetupChecklistQueryHandler(ICurrentUserService currentUserService, ISetupChecklistReader reader)
    : IRequestHandler<GetSetupChecklistQuery, Result<SetupChecklistResponse>>
{
    public async Task<Result<SetupChecklistResponse>> Handle(
        GetSetupChecklistQuery query, CancellationToken cancellationToken)
    {
        var userId = currentUserService.CurrentUserId;
        if (string.IsNullOrWhiteSpace(userId))
            return Error.Unauthorized("auth.not_authenticated", "No authenticated user.");

        return await reader.GetAsync(userId, cancellationToken);
    }
}
