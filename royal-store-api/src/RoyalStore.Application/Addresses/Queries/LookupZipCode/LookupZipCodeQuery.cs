using MediatR;
using RoyalStore.Application.Abstractions.Addresses;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Addresses.Queries.LookupZipCode;

public sealed record LookupZipCodeQuery(string ZipCode) : IRequest<Result<ZipCodeAddress>>;
