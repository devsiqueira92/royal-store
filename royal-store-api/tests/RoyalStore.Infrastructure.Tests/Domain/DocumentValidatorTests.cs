using RoyalStore.Domain.Customers;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>Customer and supplier documents: CPF, or CNPJ in the alphanumeric format (IN RFB 2.229/2024).</summary>
public sealed class DocumentValidatorTests
{
    [Theory]
    [InlineData("123.456.789-09")]      // CPF
    [InlineData("11.222.333/0001-81")]  // numeric CNPJ
    [InlineData("12.abc.345/01de-35")]  // alphanumeric CNPJ, lower-case
    public void Accepts_cpf_and_both_cnpj_formats(string document) =>
        Assert.True(DocumentValidator.IsValid(document));

    [Theory]
    [InlineData("1234567890A")]     // letters never go in a CPF
    [InlineData("12ABC34501DE36")]  // wrong check digit
    [InlineData("123456789")]       // neither length
    public void Rejects_invalid_documents(string document) =>
        Assert.False(DocumentValidator.IsValid(document));

    [Theory]
    [InlineData("123.456.789-09", "12345678909")]
    [InlineData("12.abc.345/01de-35", "12ABC34501DE35")]
    public void Normalizes_to_upper_case_letters_and_digits(string document, string expected) =>
        Assert.Equal(expected, DocumentValidator.Normalize(document));
}
