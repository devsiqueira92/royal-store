using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using RoyalStore.Domain.Common;
using RoyalStore.Infrastructure.Addresses;

namespace RoyalStore.Infrastructure.Tests.Addresses;

public sealed class ViaCepZipCodeLookupServiceTests
{
    private static ViaCepZipCodeLookupService Service(Func<HttpRequestMessage, HttpResponseMessage> answer) =>
        new(new HttpClient(new StubHandler(answer)) { BaseAddress = new Uri("https://viacep.test/") },
            NullLogger<ViaCepZipCodeLookupService>.Instance);

    private static HttpResponseMessage Json(string body, HttpStatusCode status = HttpStatusCode.OK) =>
        new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    [Fact]
    public async Task Known_zip_code_maps_the_address()
    {
        string? path = null;
        var service = Service(req =>
        {
            path = req.RequestUri!.AbsolutePath;
            return Json("""{"cep":"01001-000","logradouro":"Praça da Sé","bairro":"Sé","localidade":"São Paulo","uf":"SP","ibge":"3550308"}""");
        });

        var result = await service.LookupAsync("01001000", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("/ws/01001000/json/", path);
        Assert.Equal("Praça da Sé", result.Value.Street);
        Assert.Equal("Sé", result.Value.Neighborhood);
        Assert.Equal("São Paulo", result.Value.City);
        Assert.Equal("SP", result.Value.State);
        Assert.Equal("3550308", result.Value.IbgeCode);
    }

    [Theory]
    [InlineData("""{"erro":true}""")]
    [InlineData("""{"erro":"true"}""")]
    public async Task Unknown_zip_code_is_not_found(string body)
    {
        var result = await Service(_ => Json(body)).LookupAsync("99999999", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }

    [Fact]
    public async Task Provider_down_is_unexpected()
    {
        var result = await Service(_ => throw new HttpRequestException("down"))
            .LookupAsync("01001000", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Unexpected, result.Error.Type);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> answer) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct) =>
            Task.FromResult(answer(request));
    }
}
