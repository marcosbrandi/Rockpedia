using Microsoft.EntityFrameworkCore;
using Rockpedia.Api.Data;
using Rockpedia.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddOpenApi();

// Add DbContext
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (!string.IsNullOrEmpty(connectionString))
{
    builder.Services.AddDbContext<RockpediaDbContext>(options =>
        options.UseNpgsql(connectionString));
}

// Add CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyMethod()
              .AllowAnyHeader();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseCors();

// Check for seed command
var commandLineArgs = Environment.GetCommandLineArgs();
if (commandLineArgs.Contains("seed") || commandLineArgs.Contains("--seed"))
{
    using var scope = app.Services.CreateScope();
    var context = scope.ServiceProvider.GetRequiredService<RockpediaDbContext>();
    await DataSeeder.SeedAsync(context);
    Console.WriteLine("Database seeded successfully.");
    return;
}

// Map API endpoints
ApiEndpoints.MapEndpoints(app);

app.Run();
