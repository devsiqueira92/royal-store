using RoyalStore.Application.Abstractions.Billing;
using RoyalStore.Application.Accounts.Common;
using RoyalStore.Domain.Billing;

namespace RoyalStore.Application.Accounts.DTOs;

public sealed record BillingAddressDto(
    string ZipCode,
    string Street,
    string Number,
    string? Complement,
    string District,
    string City,
    string State);

/// <summary>Fiscal data + invoice address. Mirrors the frontend's BillingDetails.</summary>
public sealed record BillingProfileResponse(
    string LegalName,
    string Cnpj,
    string StateRegistration,
    string FinanceEmail,
    BillingAddressDto Address)
{
    public static BillingProfileResponse From(BillingProfile profile) =>
        new(profile.LegalName, profile.Cnpj, profile.StateRegistration, profile.FinanceEmail,
            new BillingAddressDto(profile.Address.ZipCode, profile.Address.Street, profile.Address.Number,
                profile.Address.Complement, profile.Address.District, profile.Address.City, profile.Address.State));
}

/// <summary>Mirrors the frontend's Invoice, plus the provider's document links.</summary>
public sealed record InvoiceResponse(
    string Id,
    string Number,
    DateOnly IssuedAt,
    DateOnly DueDate,
    decimal Amount,
    string Currency,
    string Status,
    string Description,
    string? PdfUrl,
    string? HostedInvoiceUrl)
{
    public static InvoiceResponse From(ProviderInvoice invoice) =>
        new(invoice.ExternalId,
            invoice.Number,
            DateOnly.FromDateTime(invoice.IssuedAt.UtcDateTime),
            DateOnly.FromDateTime((invoice.DueDate ?? invoice.IssuedAt).UtcDateTime),
            invoice.AmountInCents / 100m,
            invoice.Currency.ToUpperInvariant(),
            ApiNames.Of(invoice.Status),
            invoice.Description,
            invoice.PdfUrl,
            invoice.HostedInvoiceUrl);
}
