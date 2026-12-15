using MediatR;
using RoyalStore.Application.Dashboard.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Dashboard.Queries.GetSetupChecklist;

public sealed record GetSetupChecklistQuery : IRequest<Result<SetupChecklistResponse>>;
