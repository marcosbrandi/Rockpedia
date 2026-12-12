using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

// Forwarded headers (Q10): trust no proxy by default. KnownProxies and
// KnownNetworks stay empty until the HML/PRD topology defines the
// trusted-proxy CIDRs, so X-Forwarded-For/Proto from untrusted peers are
// ignored and Development behavior is unchanged.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders =
        ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.KnownProxies.Clear();
    options.KnownNetworks.Clear();
});

var connectionString =
    builder.Configuration.GetConnectionString("rockpedia") ??
    builder.Configuration.GetConnectionString("DefaultConnection") ??
    throw new InvalidOperationException(
        "The Rockpedia database connection string was not provided.");

builder.Services.AddDbContext<RockpediaDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

app.UseForwardedHeaders();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}
else
{
    // Until Auth-Gateway integration and local authorization are implemented,
    // fail closed for catalog mutations and user-specific data endpoints.
    app.Use(async (context, next) =>
    {
        var path = context.Request.Path;
        var isMutation =
            HttpMethods.IsPost(context.Request.Method) ||
            HttpMethods.IsPut(context.Request.Method) ||
            HttpMethods.IsPatch(context.Request.Method) ||
            HttpMethods.IsDelete(context.Request.Method);

        var isUserDataEndpoint =
            path.StartsWithSegments("/api/ratings") ||
            path.StartsWithSegments("/api/usercollection");

        if ((isMutation && path.StartsWithSegments("/api")) || isUserDataEndpoint)
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        await next();
    });
}

app.MapHealthEndpoints();
ApiEndpoints.MapEndpoints(app);

app.Run();
