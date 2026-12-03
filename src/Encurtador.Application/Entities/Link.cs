namespace Encurtador.Application.Entities;

public class Link
{
    public Guid Id { get; set; }

    public string Code { get; set; } = string.Empty;

    public string TargetUrl { get; set; } = string.Empty;

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? ExpiresAtUtc { get; set; }

    public long AccessCount { get; set; }

    public bool IsExpiredAt(DateTime nowUtc)
    {
        return ExpiresAtUtc is not null && ExpiresAtUtc <= nowUtc;
    }
}
