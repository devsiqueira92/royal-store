using FluentValidation;

namespace RoyalStore.Application.Customers.DTOs;

/// <summary>What the customer said about being phoned with offers and gifts. Sent only when it changes: left out, the
/// customer stays as they are.</summary>
/// <param name="TermsVersion">The version of the text they were read. Required to accept.</param>
public sealed record ContactConsentRequest(bool Accepted, int? TermsVersion = null);

/// <summary>Plugged into the customer commands' validators with <c>SetValidator</c>.</summary>
public sealed class ContactConsentRequestValidator : AbstractValidator<ContactConsentRequest>
{
    public ContactConsentRequestValidator() =>
        RuleFor(x => x.TermsVersion)
            .NotNull().WithMessage("The version of the contact terms the customer accepted is required.")
            .When(x => x.Accepted);
}
