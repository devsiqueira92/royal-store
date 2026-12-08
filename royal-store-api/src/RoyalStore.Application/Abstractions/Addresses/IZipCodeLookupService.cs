using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Abstractions.Addresses;

/// <summary>Resolves a Brazilian zip code (CEP) to its address.</summary>
public interface IZipCodeLookupService
{
    /// <param name="zipCode">The 8 digits, no separator.</param>
    /// <returns>NotFound when the zip code is unknown; Unexpected when the provider can't be reached.</returns>
    Task<Result<ZipCodeAddress>> LookupAsync(string zipCode, CancellationToken ct);
}

/// <summary>Zip codes covering a whole town come with blank street and neighborhood.</summary>
public sealed record ZipCodeAddress(
    string ZipCode,
    string Street,
    string Neighborhood,
    string City,
    string State,
    string IbgeCode);
