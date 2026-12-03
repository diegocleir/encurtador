namespace Encurtador.Application.Services;

public class ShortenerOptions
{
    public const string SectionName = "Shortener";

    public string BaseUrl { get; set; } = "http://localhost:5000";
}
