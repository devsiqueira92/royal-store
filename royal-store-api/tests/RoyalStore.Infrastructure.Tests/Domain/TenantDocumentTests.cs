using RoyalStore.Domain.Common;
using RoyalStore.Domain.Tenants;

namespace RoyalStore.Infrastructure.Tests.Domain;

/// <summary>Registration document rules, alphanumeric CNPJ included (IN RFB 2.229/2024).</summary>
public sealed class TenantDocumentTests
{
    [Theory]
    [InlineData("12ABC34501DE35")]      // Receita Federal example
    [InlineData("12.abc.345/01de-35")]  // masked, lower-case
    [InlineData("11.222.333/0001-81")]  // numeric CNPJs stay valid
    public void Cnpj_accepts_the_alphanumeric_format(string cnpj) =>
        Assert.True(CnpjValidator.IsValid(cnpj));

    [Theory]
    [InlineData("12ABC34501DE36")]  // wrong check digit
    [InlineData("12ABC34501DEA5")]  // letter in the check digits
    [InlineData("12ABC34501DE3")]   // too short
    [InlineData("AAAAAAAAAAAAAA")]  // repeated character
    public void Cnpj_rejects_invalid_values(string cnpj) =>
        Assert.False(CnpjValidator.IsValid(cnpj));

    [Fact]
    public void Register_with_an_alphanumeric_cnpj_stores_it_normalized()
    {
        var result = Tenant.Create("Loja Teste", "12.abc.345/01de-35", DocumentType.CNPJ);

        Assert.True(result.IsSuccess);
        Assert.Equal("12ABC34501DE35", result.Value.Document);
    }

    [Fact]
    public void Register_with_a_cpf_stays_digits_only()
    {
        Assert.True(Tenant.Create("Loja Teste", "123.456.789-09", DocumentType.CPF).IsSuccess);
        Assert.False(Tenant.Create("Loja Teste", "1234567890A", DocumentType.CPF).IsSuccess);
    }
}
