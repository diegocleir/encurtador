using Encurtador.Application.Entities;
using Microsoft.EntityFrameworkCore;

namespace Encurtador.Infrastructure.Persistence;

public class LinkDbContext(DbContextOptions<LinkDbContext> options) : DbContext(options)
{
    public DbSet<Link> Links => Set<Link>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Link>(entity =>
        {
            entity.ToTable("links");
            entity.HasKey(l => l.Id);

            var code = entity.Property(l => l.Code).HasMaxLength(20).IsRequired();

            // D-6: collation sensível a maiúsculas e minúsculas ("Promo" e "promo" coexistem).
            // No SQLite (testes) o padrão BINARY já distingue maiúsculas de minúsculas.
            if (Database.IsNpgsql())
            {
                code.UseCollation("C");
            }

            // D-4: unicidade garantida pelo banco, além da checagem no serviço.
            entity.HasIndex(l => l.Code).IsUnique();

            entity.Property(l => l.TargetUrl).HasMaxLength(2048).IsRequired();

            entity.Property(l => l.CreatedAtUtc).HasConversion(UtcConverters.Required);
            entity.Property(l => l.ExpiresAtUtc).HasConversion(UtcConverters.Optional);
        });
    }
}
