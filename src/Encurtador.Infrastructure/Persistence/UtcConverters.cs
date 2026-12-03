using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Encurtador.Infrastructure.Persistence;

internal static class UtcConverters
{
    public static readonly ValueConverter<DateTime, DateTime> Required = new(
        value => value.ToUniversalTime(),
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public static readonly ValueConverter<DateTime?, DateTime?> Optional = new(
        value => value.HasValue ? value.Value.ToUniversalTime() : value,
        value => value.HasValue ? DateTime.SpecifyKind(value.Value, DateTimeKind.Utc) : value);
}
