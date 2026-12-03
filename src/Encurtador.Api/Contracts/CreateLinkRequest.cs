namespace Encurtador.Api.Contracts;

public record CreateLinkRequest(string? TargetUrl, string? Code, DateTimeOffset? ExpiresAtUtc);
