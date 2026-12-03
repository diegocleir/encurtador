using Encurtador.Application.Entities;

namespace Encurtador.Application.Repositories;

public interface ILinkRepository
{
    Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default);

    Task<Link?> GetByCodeAsync(string code, CancellationToken cancellationToken = default);

    /// <exception cref="Exceptions.CodeAlreadyInUseException">Quando o código já existe (índice único, D-4).</exception>
    Task AddAsync(Link link, CancellationToken cancellationToken = default);

    /// <summary>
    /// Incrementa o contador de forma atômica (D-2) apenas se o link existe e não expirou em <paramref name="nowUtc"/>.
    /// </summary>
    Task<bool> TryIncrementAccessCountAsync(string code, DateTime nowUtc, CancellationToken cancellationToken = default);
}
