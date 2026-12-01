using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.DataExport.Queries.GetMyDataExport;

/// <summary>The signed-in user's personal data, for download (data subject access and portability).</summary>
public sealed record GetMyDataExportQuery : IRequest<Result<AccountDataExportResponse>>;
