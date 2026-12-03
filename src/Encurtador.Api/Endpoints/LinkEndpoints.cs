using Encurtador.Api.Contracts;
using Encurtador.Application.Exceptions;
using Encurtador.Application.Services;

namespace Encurtador.Api.Endpoints;

public static class LinkEndpoints
{
    public static IEndpointRouteBuilder MapLinkEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapPost("/api/links", CreateAsync);
        app.MapGet("/api/links/{code}/stats", GetStatsAsync);
        app.MapGet("/{code}", RedirectAsync);

        return app;
    }

    private static async Task<IResult> CreateAsync(
        CreateLinkRequest? request,
        LinkService service,
        ShortenerOptions options,
        CancellationToken cancellationToken)
    {
        try
        {
            var command = new CreateLinkCommand(request?.TargetUrl, request?.Code, request?.ExpiresAtUtc?.UtcDateTime);
            var link = await service.CreateAsync(command, cancellationToken);
            var shortUrl = $"{options.BaseUrl.TrimEnd('/')}/{link.Code}";

            return Results.Created(shortUrl, new CreateLinkResponse(shortUrl, link.Code));
        }
        catch (LinkValidationException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Dados inválidos",
                detail: ex.Message);
        }
        catch (CodeAlreadyInUseException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Código já em uso",
                detail: ex.Message);
        }
    }

    private static async Task<IResult> RedirectAsync(string code, LinkService service, CancellationToken cancellationToken)
    {
        try
        {
            var targetUrl = await service.ResolveAsync(code, cancellationToken);

            return Results.Redirect(targetUrl);
        }
        catch (LinkNotFoundException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Link inexistente",
                detail: ex.Message);
        }
        catch (LinkExpiredException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status410Gone,
                title: "Link expirado",
                detail: ex.Message);
        }
    }

    private static async Task<IResult> GetStatsAsync(string code, LinkService service, CancellationToken cancellationToken)
    {
        try
        {
            var stats = await service.GetStatsAsync(code, cancellationToken);

            return Results.Ok(new LinkStatsResponse(stats.Code, stats.AccessCount));
        }
        catch (LinkNotFoundException ex)
        {
            return Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Link inexistente",
                detail: ex.Message);
        }
    }
}
