using System.Text.RegularExpressions;
using Encurtador.Application.Entities;
using Encurtador.Application.Exceptions;
using Encurtador.Application.Repositories;

namespace Encurtador.Application.Services;

/// <summary>
/// Dono das regras RN-1 a RN-5, inclusive as validações de URL e de código.
/// </summary>
public partial class LinkService(
    ILinkRepository repository,
    ICodeGenerator codeGenerator,
    ShortenerOptions options,
    TimeProvider timeProvider)
{
    public const int MaxUrlLength = 2048;

    private const int MaxGenerationAttempts = 5;

    [GeneratedRegex("^[A-Za-z0-9]{4,20}$")]
    private static partial Regex CustomCodePattern();

    public async Task<Link> CreateAsync(CreateLinkCommand command, CancellationToken cancellationToken = default)
    {
        var targetUrl = ValidateTargetUrl(command.TargetUrl);
        var now = timeProvider.GetUtcNow().UtcDateTime;
        var expiresAtUtc = ValidateExpiration(command.ExpiresAtUtc, now);

        if (command.Code is not null)
        {
            ValidateCustomCode(command.Code);
        }

        var link = new Link
        {
            Id = Guid.CreateVersion7(),
            TargetUrl = targetUrl,
            CreatedAtUtc = now,
            ExpiresAtUtc = expiresAtUtc,
        };

        if (command.Code is not null)
        {
            link.Code = command.Code;
            await EnsureCodeIsFreeAsync(link.Code, cancellationToken);
            await repository.AddAsync(link, cancellationToken);

            return link;
        }

        for (var attempt = 0; attempt < MaxGenerationAttempts; attempt++)
        {
            link.Code = codeGenerator.Generate();

            if (await repository.ExistsByCodeAsync(link.Code, cancellationToken))
            {
                continue;
            }

            try
            {
                await repository.AddAsync(link, cancellationToken);

                return link;
            }
            catch (CodeAlreadyInUseException)
            {
                // Corrida com outra criação (D-4): tenta outro código.
            }
        }

        throw new InvalidOperationException("Não foi possível gerar um código único para o link.");
    }

    /// <exception cref="LinkNotFoundException"/>
    /// <exception cref="LinkExpiredException"/>
    public async Task<string> ResolveAsync(string code, CancellationToken cancellationToken = default)
    {
        var link = await repository.GetByCodeAsync(code, cancellationToken)
            ?? throw new LinkNotFoundException();

        var now = timeProvider.GetUtcNow().UtcDateTime;

        if (link.IsExpiredAt(now))
        {
            throw new LinkExpiredException();
        }

        if (!await repository.TryIncrementAccessCountAsync(code, now, cancellationToken))
        {
            // Não incrementou: o link sumiu ou expirou entre a leitura e a atualização.
            throw await repository.ExistsByCodeAsync(code, cancellationToken)
                ? new LinkExpiredException()
                : new LinkNotFoundException();
        }

        return link.TargetUrl;
    }

    /// <exception cref="LinkNotFoundException"/>
    public async Task<LinkStats> GetStatsAsync(string code, CancellationToken cancellationToken = default)
    {
        var link = await repository.GetByCodeAsync(code, cancellationToken)
            ?? throw new LinkNotFoundException();

        return new LinkStats(link.Code, link.AccessCount);
    }

    private string ValidateTargetUrl(string? targetUrl)
    {
        if (string.IsNullOrWhiteSpace(targetUrl))
        {
            throw new LinkValidationException("A URL de destino é obrigatória.");
        }

        if (targetUrl.Length > MaxUrlLength)
        {
            throw new LinkValidationException($"A URL de destino não pode ter mais de {MaxUrlLength} caracteres.");
        }

        if (!Uri.TryCreate(targetUrl, UriKind.Absolute, out var uri)
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            throw new LinkValidationException("A URL de destino é inválida. Informe uma URL completa começando com http:// ou https://.");
        }

        if (Uri.TryCreate(options.BaseUrl, UriKind.Absolute, out var baseUri)
            && string.Equals(uri.Host, baseUri.Host, StringComparison.OrdinalIgnoreCase))
        {
            throw new LinkValidationException("A URL de destino não pode apontar para o próprio encurtador.");
        }

        return targetUrl;
    }

    private static DateTime? ValidateExpiration(DateTime? expiresAtUtc, DateTime now)
    {
        if (expiresAtUtc is null)
        {
            return null;
        }

        if (expiresAtUtc <= now)
        {
            throw new LinkValidationException("A data de expiração deve estar no futuro.");
        }

        return expiresAtUtc;
    }

    private static void ValidateCustomCode(string code)
    {
        if (!CustomCodePattern().IsMatch(code))
        {
            throw new LinkValidationException("O código deve ter de 4 a 20 caracteres, apenas letras e números.");
        }
    }

    private async Task EnsureCodeIsFreeAsync(string code, CancellationToken cancellationToken)
    {
        if (await repository.ExistsByCodeAsync(code, cancellationToken))
        {
            throw new CodeAlreadyInUseException(code);
        }
    }
}
