using Encurtador.Application.Entities;
using Encurtador.Application.Exceptions;
using Encurtador.Application.Repositories;

namespace Encurtador.Tests.Fakes;

public class InMemoryLinkRepository : ILinkRepository
{
    private readonly object gate = new();
    private readonly List<Link> links = [];

    public IReadOnlyList<Link> Links
    {
        get
        {
            lock (gate)
            {
                return links.ToList();
            }
        }
    }

    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            return Task.FromResult(links.Any(l => l.Code == code));
        }
    }

    public Task<Link?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            return Task.FromResult(links.FirstOrDefault(l => l.Code == code));
        }
    }

    public Task AddAsync(Link link, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            if (links.Any(l => l.Code == link.Code))
            {
                throw new CodeAlreadyInUseException(link.Code);
            }

            links.Add(link);
        }

        return Task.CompletedTask;
    }

    public Task<bool> TryIncrementAccessCountAsync(string code, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        lock (gate)
        {
            var link = links.FirstOrDefault(l => l.Code == code);
            if (link is null || (link.ExpiresAtUtc is not null && link.ExpiresAtUtc <= nowUtc))
            {
                return Task.FromResult(false);
            }

            link.AccessCount++;
            return Task.FromResult(true);
        }
    }
}
