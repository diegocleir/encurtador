namespace Encurtador.Application.Services;

public record CreateLinkCommand(string? TargetUrl, string? Code, DateTime? ExpiresAtUtc);
