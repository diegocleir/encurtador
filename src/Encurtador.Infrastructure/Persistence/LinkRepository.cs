using Encurtador.Application.Entities;
using Encurtador.Application.Exceptions;
using Encurtador.Application.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Encurtador.Infrastructure.Persistence;

public class LinkRepository(LinkDbContext context) : ILinkRepository
{
    public Task<bool> ExistsByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return context.Links.AnyAsync(l => l.Code == code, cancellationToken);
    }

    public Task<Link?> GetByCodeAsync(string code, CancellationToken cancellationToken = default)
    {
        return context.Links.AsNoTracking().FirstOrDefaultAsync(l => l.Code == code, cancellationToken);
    }

    public async Task AddAsync(Link link, CancellationToken cancellationToken = default)
    {
        context.Links.Add(link);

        try
        {
            await context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            context.Entry(link).State = EntityState.Detached;

            if (await ExistsOutsideTrackingAsync(link, cancellationToken))
            {
                throw new CodeAlreadyInUseException(link.Code);
            }

            throw;
        }
    }

    public async Task<bool> TryIncrementAccessCountAsync(string code, DateTime nowUtc, CancellationToken cancellationToken = default)
    {
        var affected = await context.Links
            .Where(l => l.Code == code && (l.ExpiresAtUtc == null || l.ExpiresAtUtc > nowUtc))
            .ExecuteUpdateAsync(s => s.SetProperty(l => l.AccessCount, l => l.AccessCount + 1), cancellationToken);

        return affected > 0;
    }

    private Task<bool> ExistsOutsideTrackingAsync(Link link, CancellationToken cancellationToken)
    {
        return context.Links.AsNoTracking().AnyAsync(l => l.Code == link.Code && l.Id != link.Id, cancellationToken);
    }
}
