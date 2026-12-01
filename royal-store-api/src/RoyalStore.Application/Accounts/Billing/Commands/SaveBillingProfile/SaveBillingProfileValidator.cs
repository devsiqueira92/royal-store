using FluentValidation;
using RoyalStore.Domain.Billing;
using RoyalStore.Domain.Common;

namespace RoyalStore.Application.Accounts.Billing.Commands.SaveBillingProfile;

public sealed class SaveBillingProfileValidator : AbstractValidator<SaveBillingProfileCommand>
{
    public SaveBillingProfileValidator()
    {
        RuleFor(x => x.LegalName)
            .NotEmpty().WithErrorCode("billing.legal_name_required").WithMessage("Legal name is required.")
            .MaximumLength(BillingProfile.LegalNameMaxLength).WithErrorCode("billing.legal_name_too_long")
            .WithMessage($"Legal name must not exceed {BillingProfile.LegalNameMaxLength} characters.");

        RuleFor(x => x.Cnpj)
            .NotEmpty().WithErrorCode("billing.cnpj_required").WithMessage("CNPJ is required.")
            .Must(cnpj => CnpjValidator.IsValid(cnpj)).WithErrorCode("billing.invalid_cnpj").WithMessage("CNPJ is invalid.");

        RuleFor(x => x.StateRegistration)
            .NotEmpty().WithErrorCode("billing.state_registration_required").WithMessage("State registration is required.")
            .MaximumLength(BillingProfile.StateRegistrationMaxLength).WithErrorCode("billing.invalid_state_registration")
            .WithMessage($"State registration must not exceed {BillingProfile.StateRegistrationMaxLength} characters.");

        RuleFor(x => x.FinanceEmail)
            .NotEmpty().WithErrorCode("billing.finance_email_required").WithMessage("Finance e-mail is required.")
            .EmailAddress().WithErrorCode("billing.invalid_finance_email").WithMessage("Finance e-mail is invalid.")
            .MaximumLength(BillingProfile.FinanceEmailMaxLength);

        RuleFor(x => x.Address)
            .NotNull().WithErrorCode("billing.address_required").WithMessage("Billing address is required.");

        When(x => x.Address is not null, () =>
        {
            RuleFor(x => x.Address.ZipCode)
                .Must(zip => zip is not null && zip.Count(char.IsAsciiDigit) == BillingAddress.ZipCodeLength)
                .WithErrorCode("billing.address_zip_code_invalid")
                .WithMessage($"Zip code must have exactly {BillingAddress.ZipCodeLength} digits.");

            RuleFor(x => x.Address.Street)
                .NotEmpty().WithErrorCode("billing.address_street_required").WithMessage("Street is required.")
                .MaximumLength(BillingAddress.StreetMaxLength);

            RuleFor(x => x.Address.Number)
                .NotEmpty().WithErrorCode("billing.address_number_required").WithMessage("Number is required.")
                .MaximumLength(BillingAddress.NumberMaxLength);

            RuleFor(x => x.Address.Complement)
                .MaximumLength(BillingAddress.ComplementMaxLength);

            RuleFor(x => x.Address.District)
                .NotEmpty().WithErrorCode("billing.address_district_required").WithMessage("District is required.")
                .MaximumLength(BillingAddress.DistrictMaxLength);

            RuleFor(x => x.Address.City)
                .NotEmpty().WithErrorCode("billing.address_city_required").WithMessage("City is required.")
                .MaximumLength(BillingAddress.CityMaxLength);

            RuleFor(x => x.Address.State)
                .NotEmpty().WithErrorCode("billing.address_state_required").WithMessage("State is required.")
                .Length(BillingAddress.StateLength);
        });
    }
}
