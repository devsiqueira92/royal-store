using MediatR;
using RoyalStore.Application.Abstractions.Addresses;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Addresses.Queries.LookupZipCode;

public sealed class LookupZipCodeQueryHandler(IZipCodeLookupService lookupService)
    : IRequestHandler<LookupZipCodeQuery, Result<ZipCodeAddress>>
{
    private const int ZipCodeLength = 8;

    public Task<Result<ZipCodeAddress>> Handle(LookupZipCodeQuery request, CancellationToken cancellationToken)
    {
        var digits = new string(request.ZipCode.Where(char.IsAsciiDigit).ToArray());

        if (digits.Length != ZipCodeLength)
            return Task.FromResult(Result<ZipCodeAddress>.Failure(
                Error.Validation("zip_code.invalid", "Zip code must have 8 digits.")));

        return lookupService.LookupAsync(digits, cancellationToken);
    }
}
