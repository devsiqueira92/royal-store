using MediatR;
using RoyalStore.Application.Accounts.DTOs;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Profile.Commands.UpdateMyPersonalData;

/// <summary>Profile tab — "Dados pessoais". <c>Document</c> is the CPF (digits); blank keeps the current one.</summary>
public sealed record UpdateMyPersonalDataCommand(
    string FullName,
    string? DisplayName,
    string? Document,
    string? Phone,
    DateOnly? BirthDate) : IRequest<Result<AccountProfileResponse>>;
