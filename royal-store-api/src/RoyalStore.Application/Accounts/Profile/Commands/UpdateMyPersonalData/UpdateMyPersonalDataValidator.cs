using FluentValidation;
using RoyalStore.Domain.Customers;
using ProfileEntity = RoyalStore.Domain.Profiles.Profile;

namespace RoyalStore.Application.Accounts.Profile.Commands.UpdateMyPersonalData;

public sealed class UpdateMyPersonalDataValidator : AbstractValidator<UpdateMyPersonalDataCommand>
{
    public UpdateMyPersonalDataValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithErrorCode("profile.full_name_required").WithMessage("Full name is required.")
            .MaximumLength(ProfileEntity.FullNameMaxLength).WithErrorCode("profile.full_name_too_long")
            .WithMessage($"Full name must not exceed {ProfileEntity.FullNameMaxLength} characters.");

        RuleFor(x => x.DisplayName)
            .MaximumLength(ProfileEntity.DisplayNameMaxLength).WithErrorCode("profile.display_name_too_long")
            .WithMessage($"Display name must not exceed {ProfileEntity.DisplayNameMaxLength} characters.");

        RuleFor(x => x.Document)
            .Must(document => DocumentValidator.IsValid(document!))
            .WithErrorCode("profile.invalid_document").WithMessage("CPF or CNPJ is invalid.")
            .When(x => !string.IsNullOrWhiteSpace(x.Document));

        RuleFor(x => x.Phone)
            .Must(phone => phone!.Count(char.IsAsciiDigit) is 10 or 11)
            .WithErrorCode("profile.invalid_phone")
            .WithMessage("Phone must have 10 or 11 digits, area code included.")
            .When(x => !string.IsNullOrWhiteSpace(x.Phone));

        RuleFor(x => x.BirthDate)
            .Must(date => date <= DateOnly.FromDateTime(DateTime.UtcNow))
            .WithErrorCode("profile.invalid_birth_date").WithMessage("Birth date cannot be in the future.")
            .When(x => x.BirthDate is not null);
    }
}
