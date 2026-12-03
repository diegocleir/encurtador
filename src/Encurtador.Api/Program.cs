using Encurtador.Api.Endpoints;
using Encurtador.Application.Services;
using Encurtador.Infrastructure;
using Encurtador.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddProblemDetails();
builder.Services.AddSingleton(sp => sp.GetRequiredService<IConfiguration>()
    .GetSection(ShortenerOptions.SectionName).Get<ShortenerOptions>() ?? new ShortenerOptions());
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ICodeGenerator, CodeGenerator>();
builder.Services.AddScoped<LinkService>();
builder.Services.AddInfrastructure(builder.Configuration);

var app = builder.Build();

if (app.Configuration.GetValue("Database:MigrateOnStartup", true))
{
    using var scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<LinkDbContext>().Database.Migrate();
}

app.MapLinkEndpoints();

app.Run();

public partial class Program;
