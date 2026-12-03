using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace Encurtador.Tests.Integration;

public class LinkEndpointsTests : IDisposable
{
    private readonly EncurtadorApiFactory factory = new();
    private readonly HttpClient client;

    public LinkEndpointsTests()
    {
        client = factory.CreateNoRedirectClient();
    }

    public void Dispose()
    {
        client.Dispose();
        factory.Dispose();
    }

    private static object NewLink(string? targetUrl = "https://exemplo.com/pagina", string? code = null, DateTimeOffset? expiresAtUtc = null)
    {
        return new { targetUrl, code, expiresAtUtc };
    }

    private async Task<string> CreateLinkAsync(string? targetUrl = "https://exemplo.com/pagina", string? code = null, DateTimeOffset? expiresAtUtc = null)
    {
        var response = await client.PostAsJsonAsync("/api/links", NewLink(targetUrl, code, expiresAtUtc));
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);

        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString()!;
    }

    private static async Task<JsonElement> ReadProblemAsync(HttpResponseMessage response)
    {
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private async Task<long> GetAccessCountAsync(string code)
    {
        var stats = await client.GetFromJsonAsync<JsonElement>($"/api/links/{code}/stats");

        return stats.GetProperty("accessCount").GetInt64();
    }

    // ---- T-5 ----

    [Fact]
    public async Task Post_CreatesLinkWithAutomaticCode_Returns201()
    {
        var response = await client.PostAsJsonAsync("/api/links", NewLink());

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var code = body.GetProperty("code").GetString()!;
        Assert.Equal(7, code.Length);
        Assert.Equal($"{EncurtadorApiFactory.BaseUrl}/{code}", body.GetProperty("shortUrl").GetString());
    }

    [Fact]
    public async Task Post_SameUrlTwice_CreatesTwoLinksWithDistinctCodes()
    {
        var first = await CreateLinkAsync("https://exemplo.com/igual");
        var second = await CreateLinkAsync("https://exemplo.com/igual");

        Assert.NotEqual(first, second);
        Assert.Equal(0, await GetAccessCountAsync(first));
        Assert.Equal(0, await GetAccessCountAsync(second));
    }

    // ---- T-6 / T-10 ----

    [Fact]
    public async Task Post_WithCustomCode_CreatesLinkWithThatCode()
    {
        var code = await CreateLinkAsync(code: "MeuLink1");

        Assert.Equal("MeuLink1", code);
    }

    [Fact]
    public async Task Post_WithDuplicateCode_Returns409WithProblemDetails()
    {
        await CreateLinkAsync(code: "duplicado");

        var response = await client.PostAsJsonAsync("/api/links", NewLink(code: "duplicado"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Contains("já está em uso", problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Post_CodesDifferingOnlyByCase_CoexistAsDifferentLinks()
    {
        await CreateLinkAsync("https://exemplo.com/maiuscula", "Promo");
        await CreateLinkAsync("https://exemplo.com/minuscula", "promo");

        var upper = await client.GetAsync("/Promo");
        var lower = await client.GetAsync("/promo");

        Assert.Equal("https://exemplo.com/maiuscula", upper.Headers.Location?.ToString());
        Assert.Equal("https://exemplo.com/minuscula", lower.Headers.Location?.ToString());
    }

    // ---- T-7 / T-8 ----

    [Fact]
    public async Task Get_Code_RedirectsWith302ToTarget()
    {
        var code = await CreateLinkAsync("https://exemplo.com/destino?x=1");

        var response = await client.GetAsync($"/{code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://exemplo.com/destino?x=1", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task Get_Code_ConcurrentAccesses_DoNotLoseCounts()
    {
        var code = await CreateLinkAsync();

        var responses = await Task.WhenAll(Enumerable.Range(0, 50).Select(_ => client.GetAsync($"/{code}")));

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Found, r.StatusCode));
        Assert.Equal(50, await GetAccessCountAsync(code));
    }

    // ---- T-9 ----

    [Fact]
    public async Task Stats_ReturnsTotalAccessesPublicly()
    {
        var code = await CreateLinkAsync();
        await client.GetAsync($"/{code}");
        await client.GetAsync($"/{code}");

        var response = await client.GetAsync($"/api/links/{code}/stats");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, body.GetProperty("accessCount").GetInt64());
        Assert.Equal(code, body.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Stats_UnknownCode_Returns404()
    {
        var response = await client.GetAsync("/api/links/naoexiste/stats");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    // ---- T-11 / T-12 / T-13 ----

    [Fact]
    public async Task Post_WithFutureExpiration_Returns201()
    {
        var response = await client.PostAsJsonAsync("/api/links", NewLink(expiresAtUtc: factory.Time.GetUtcNow().AddHours(1)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Get_ExpiredLink_Returns410_DoesNotRedirectNorCount()
    {
        var code = await CreateLinkAsync(expiresAtUtc: factory.Time.GetUtcNow().AddMinutes(10));
        await client.GetAsync($"/{code}");

        factory.Time.Advance(TimeSpan.FromMinutes(10));
        var response = await client.GetAsync($"/{code}");

        Assert.Equal(HttpStatusCode.Gone, response.StatusCode);
        Assert.Null(response.Headers.Location);
        Assert.Equal(1, await GetAccessCountAsync(code));
    }

    [Fact]
    public async Task Get_LinkJustBeforeExpiration_StillRedirects()
    {
        var code = await CreateLinkAsync(expiresAtUtc: factory.Time.GetUtcNow().AddMinutes(10));

        factory.Time.Advance(TimeSpan.FromMinutes(10) - TimeSpan.FromMilliseconds(1));
        var response = await client.GetAsync($"/{code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task Post_WithCodeOfExpiredLink_Returns409()
    {
        await CreateLinkAsync(code: "reservado", expiresAtUtc: factory.Time.GetUtcNow().AddMinutes(1));
        factory.Time.Advance(TimeSpan.FromMinutes(5));

        var response = await client.PostAsJsonAsync("/api/links", NewLink(code: "reservado"));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    // ---- T-14 ----

    [Fact]
    public async Task Get_UnknownAndExpired_ReturnDifferentReadableMessagesInPortuguese()
    {
        var expiredCode = await CreateLinkAsync(expiresAtUtc: factory.Time.GetUtcNow().AddMinutes(1));
        factory.Time.Advance(TimeSpan.FromMinutes(2));

        var notFound = await client.GetAsync("/naoexiste");
        var expired = await client.GetAsync($"/{expiredCode}");

        Assert.Equal(HttpStatusCode.NotFound, notFound.StatusCode);
        Assert.Equal(HttpStatusCode.Gone, expired.StatusCode);
        var notFoundDetail = (await ReadProblemAsync(notFound)).GetProperty("detail").GetString();
        var expiredDetail = (await ReadProblemAsync(expired)).GetProperty("detail").GetString();
        Assert.Contains("não existe", notFoundDetail);
        Assert.Contains("expirou", expiredDetail);
        Assert.NotEqual(notFoundDetail, expiredDetail);
    }

    // ---- T-15 ----

    [Theory]
    [InlineData("isso nao e url", null, false, "inválida")]
    [InlineData("ftp://exemplo.com/a", null, false, "inválida")]
    [InlineData(null, null, false, "obrigatória")]
    [InlineData("https://enc.test/abc", null, false, "próprio encurtador")]
    [InlineData("https://exemplo.com", "abc", false, "4 a 20")]
    [InlineData("https://exemplo.com", "com-hifen", false, "4 a 20")]
    [InlineData("https://exemplo.com", null, true, "futuro")]
    public async Task Post_InvalidInput_Returns400WithProblemDetailsInPortuguese(string? url, string? code, bool pastExpiration, string expectedFragment)
    {
        DateTimeOffset? expiresAt = pastExpiration ? factory.Time.GetUtcNow().AddMinutes(-1) : null;

        var response = await client.PostAsJsonAsync("/api/links", NewLink(url, code, expiresAt));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await ReadProblemAsync(response);
        Assert.Equal(400, problem.GetProperty("status").GetInt32());
        Assert.Contains(expectedFragment, problem.GetProperty("detail").GetString());
    }

    [Fact]
    public async Task Post_UrlLongerThan2048_Returns400()
    {
        var url = "https://exemplo.com/" + new string('a', 2049);

        var response = await client.PostAsJsonAsync("/api/links", NewLink(url));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        await ReadProblemAsync(response);
    }

    // ---- T-16 ----

    [Fact]
    public async Task Link_SurvivesApplicationRestart()
    {
        var code = await CreateLinkAsync("https://exemplo.com/persistente");

        using var restarted = new EncurtadorApiFactory(factory.DatabasePath);
        using var restartedClient = restarted.CreateNoRedirectClient();
        var response = await restartedClient.GetAsync($"/{code}");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        Assert.Equal("https://exemplo.com/persistente", response.Headers.Location?.ToString());
    }
}
