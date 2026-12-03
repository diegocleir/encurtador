using Encurtador.Application.Exceptions;
using Encurtador.Application.Services;
using Encurtador.Tests.Fakes;

namespace Encurtador.Tests.Services;

public class LinkServiceTests
{
    private const string BaseUrl = "https://enc.test";

    private readonly InMemoryLinkRepository repository = new();
    private readonly FakeTimeProvider time = new();

    private LinkService CreateService(ICodeGenerator? generator = null)
    {
        return new LinkService(
            repository,
            generator ?? (ICodeGenerator)new CodeGenerator(),
            new ShortenerOptions { BaseUrl = BaseUrl },
            time);
    }

    private static CreateLinkCommand Command(string? url = "https://exemplo.com/pagina", string? code = null, DateTime? expiresAtUtc = null)
    {
        return new CreateLinkCommand(url, code, expiresAtUtc);
    }

    // ---- T-4: validação da URL de destino ----

    [Theory]
    [InlineData("http://exemplo.com")]
    [InlineData("https://exemplo.com/a?b=c#d")]
    public async Task Create_AcceptsHttpAndHttpsUrls(string url)
    {
        var link = await CreateService().CreateAsync(Command(url));

        Assert.Equal(url, link.TargetUrl);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("isso nao e url")]
    [InlineData("/caminho/relativo")]
    [InlineData("ftp://exemplo.com/arquivo")]
    [InlineData("javascript:alert(1)")]
    [InlineData("mailto:a@b.com")]
    public async Task Create_RejectsInvalidUrls(string? url)
    {
        await Assert.ThrowsAsync<LinkValidationException>(() => CreateService().CreateAsync(Command(url)));
    }

    [Fact]
    public async Task Create_RejectsUrlLongerThan2048Characters()
    {
        var url = "https://exemplo.com/" + new string('a', 2048 - "https://exemplo.com/".Length + 1);
        Assert.Equal(2049, url.Length);

        await Assert.ThrowsAsync<LinkValidationException>(() => CreateService().CreateAsync(Command(url)));
    }

    [Fact]
    public async Task Create_AcceptsUrlWithExactly2048Characters()
    {
        var url = "https://exemplo.com/" + new string('a', 2048 - "https://exemplo.com/".Length);
        Assert.Equal(2048, url.Length);

        var link = await CreateService().CreateAsync(Command(url));

        Assert.Equal(url, link.TargetUrl);
    }

    [Theory]
    [InlineData("https://enc.test/abc")]
    [InlineData("http://enc.test")]
    [InlineData("https://ENC.TEST/abc")]
    public async Task Create_RejectsUrlPointingToTheShortenerHost(string url)
    {
        var ex = await Assert.ThrowsAsync<LinkValidationException>(() => CreateService().CreateAsync(Command(url)));

        Assert.Contains("encurtador", ex.Message);
    }

    [Fact]
    public async Task Create_ComparesAgainstConfiguredBaseUrlHost_NotOtherHosts()
    {
        var link = await CreateService().CreateAsync(Command("https://outro.enc.test/abc"));

        Assert.Equal("https://outro.enc.test/abc", link.TargetUrl);
    }

    // ---- T-10: validação do código próprio ----

    [Theory]
    [InlineData("abcd")]
    [InlineData("Promo")]
    [InlineData("promo")]
    [InlineData("abc123XYZ")]
    [InlineData("12345678901234567890")]
    public async Task Create_AcceptsValidCustomCode(string code)
    {
        var link = await CreateService().CreateAsync(Command(code: code));

        Assert.Equal(code, link.Code);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("123456789012345678901")]
    [InlineData("com-hifen")]
    [InlineData("com_underscore")]
    [InlineData("com espaco")]
    [InlineData("açaí12")]
    [InlineData("abc!")]
    [InlineData("    ")]
    public async Task Create_RejectsCustomCodeOutsideTheFormat(string code)
    {
        await Assert.ThrowsAsync<LinkValidationException>(() => CreateService().CreateAsync(Command(code: code)));
    }

    [Fact]
    public async Task Create_AllowsCodesDifferingOnlyByCaseToCoexist()
    {
        var service = CreateService();

        var upper = await service.CreateAsync(Command(code: "Promo"));
        var lower = await service.CreateAsync(Command(code: "promo"));

        Assert.NotEqual(upper.Id, lower.Id);
        Assert.Equal(2, repository.Links.Count);
    }

    // ---- T-5: código automático / mesma URL duas vezes ----

    [Fact]
    public async Task Create_WithoutCode_GeneratesSevenCharacterCode()
    {
        var link = await CreateService().CreateAsync(Command());

        Assert.Equal(7, link.Code.Length);
        Assert.Equal(0, link.AccessCount);
        Assert.Equal(time.GetUtcNow().UtcDateTime, link.CreatedAtUtc);
    }

    [Fact]
    public async Task Create_SameUrlTwice_CreatesTwoLinksWithDistinctCodes()
    {
        var service = CreateService();

        var first = await service.CreateAsync(Command("https://exemplo.com/x"));
        var second = await service.CreateAsync(Command("https://exemplo.com/x"));

        Assert.NotEqual(first.Code, second.Code);
        Assert.Equal(2, repository.Links.Count);
    }

    [Fact]
    public async Task Create_WithoutCode_RetriesWhenGeneratedCodeIsTaken()
    {
        await CreateService().CreateAsync(Command(code: "Taken12"));
        var service = CreateService(new SequenceCodeGenerator("Taken12", "Taken12", "Free345"));

        var link = await service.CreateAsync(Command());

        Assert.Equal("Free345", link.Code);
    }

    // ---- T-6: unicidade do código próprio ----

    [Fact]
    public async Task Create_WithCodeAlreadyInUse_ThrowsCodeAlreadyInUse()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "meucodigo"));

        var ex = await Assert.ThrowsAsync<CodeAlreadyInUseException>(() => service.CreateAsync(Command(code: "meucodigo")));

        Assert.Contains("meucodigo", ex.Message);
        Assert.Single(repository.Links);
    }

    // ---- T-11: expiração na criação ----

    [Fact]
    public async Task Create_RejectsExpirationInThePast()
    {
        var past = time.GetUtcNow().UtcDateTime.AddSeconds(-1);

        await Assert.ThrowsAsync<LinkValidationException>(() => CreateService().CreateAsync(Command(expiresAtUtc: past)));
    }

    [Fact]
    public async Task Create_RejectsExpirationExactlyNow()
    {
        var now = time.GetUtcNow().UtcDateTime;

        await Assert.ThrowsAsync<LinkValidationException>(() => CreateService().CreateAsync(Command(expiresAtUtc: now)));
    }

    [Fact]
    public async Task Create_AcceptsFutureExpiration()
    {
        var future = time.GetUtcNow().UtcDateTime.AddHours(1);

        var link = await CreateService().CreateAsync(Command(expiresAtUtc: future));

        Assert.Equal(future, link.ExpiresAtUtc);
    }

    // ---- T-7 / T-8 / T-12: resolução e contagem ----

    [Fact]
    public async Task Resolve_ReturnsTargetUrlAndIncrementsCounter()
    {
        var service = CreateService();
        await service.CreateAsync(Command("https://exemplo.com/destino", "acesso1"));

        var target = await service.ResolveAsync("acesso1");
        await service.ResolveAsync("acesso1");

        Assert.Equal("https://exemplo.com/destino", target);
        Assert.Equal(2, (await service.GetStatsAsync("acesso1")).AccessCount);
    }

    [Fact]
    public async Task Resolve_UnknownCode_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<LinkNotFoundException>(() => CreateService().ResolveAsync("naoexiste"));
    }

    [Fact]
    public async Task Resolve_IsCaseSensitive()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "Promo"));

        await Assert.ThrowsAsync<LinkNotFoundException>(() => service.ResolveAsync("promo"));
    }

    [Fact]
    public async Task Resolve_ExpiredLink_ThrowsExpiredAndDoesNotCount()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "expira1", expiresAtUtc: time.GetUtcNow().UtcDateTime.AddMinutes(5)));
        await service.ResolveAsync("expira1");

        time.Advance(TimeSpan.FromMinutes(10));

        await Assert.ThrowsAsync<LinkExpiredException>(() => service.ResolveAsync("expira1"));
        Assert.Equal(1, (await service.GetStatsAsync("expira1")).AccessCount);
    }

    [Fact]
    public async Task Resolve_WorksUntilTheExactInstantOfExpiration()
    {
        var service = CreateService();
        var expiresAt = time.GetUtcNow().UtcDateTime.AddMinutes(5);
        await service.CreateAsync(Command(code: "limite1", expiresAtUtc: expiresAt));

        time.SetUtcNow(new DateTimeOffset(expiresAt, TimeSpan.Zero) - TimeSpan.FromTicks(1));
        await service.ResolveAsync("limite1");

        time.SetUtcNow(new DateTimeOffset(expiresAt, TimeSpan.Zero));
        await Assert.ThrowsAsync<LinkExpiredException>(() => service.ResolveAsync("limite1"));
    }

    [Fact]
    public async Task Resolve_ConcurrentAccesses_DoNotLoseCounts()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "paralelo"));

        await Task.WhenAll(Enumerable.Range(0, 100).Select(_ => Task.Run(() => service.ResolveAsync("paralelo"))));

        Assert.Equal(100, (await service.GetStatsAsync("paralelo")).AccessCount);
    }

    // ---- T-13: código de link expirado continua reservado ----

    [Fact]
    public async Task Create_WithCodeOfExpiredLink_ThrowsCodeAlreadyInUse()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "reservado", expiresAtUtc: time.GetUtcNow().UtcDateTime.AddMinutes(1)));
        time.Advance(TimeSpan.FromMinutes(2));

        await Assert.ThrowsAsync<CodeAlreadyInUseException>(() => service.CreateAsync(Command(code: "reservado")));
    }

    // ---- T-9: estatísticas ----

    [Fact]
    public async Task GetStats_UnknownCode_ThrowsNotFound()
    {
        await Assert.ThrowsAsync<LinkNotFoundException>(() => CreateService().GetStatsAsync("naoexiste"));
    }

    [Fact]
    public async Task GetStats_ExpiredLink_StillReturnsTotal()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "expstat", expiresAtUtc: time.GetUtcNow().UtcDateTime.AddMinutes(1)));
        await service.ResolveAsync("expstat");
        time.Advance(TimeSpan.FromMinutes(2));

        Assert.Equal(1, (await service.GetStatsAsync("expstat")).AccessCount);
    }

    // ---- T-14: mensagens legíveis ----

    [Fact]
    public async Task NotFoundAndExpiredMessages_AreInPortugueseAndDifferent()
    {
        var service = CreateService();
        await service.CreateAsync(Command(code: "msgexp", expiresAtUtc: time.GetUtcNow().UtcDateTime.AddMinutes(1)));
        time.Advance(TimeSpan.FromMinutes(2));

        var notFound = await Assert.ThrowsAsync<LinkNotFoundException>(() => service.ResolveAsync("xyzxyz"));
        var expired = await Assert.ThrowsAsync<LinkExpiredException>(() => service.ResolveAsync("msgexp"));

        Assert.Contains("não existe", notFound.Message);
        Assert.Contains("expirou", expired.Message);
        Assert.NotEqual(notFound.Message, expired.Message);
    }
}
