using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var connectionString =
    builder.Configuration.GetConnectionString("rockpedia") ??
    builder.Configuration.GetConnectionString("DefaultConnection") ??
    throw new InvalidOperationException(
        "The Rockpedia database connection string was not provided.");

builder.Services.AddDbContext<RockpediaDbContext>(options =>
    options.UseNpgsql(connectionString));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthEndpoints();
ApiEndpoints.MapEndpoints(app);

app.Run();
