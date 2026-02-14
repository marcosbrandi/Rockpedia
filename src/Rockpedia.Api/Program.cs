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

// Add CORS - Allow Blazor Web app to call API
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://localhost:7178", "http://localhost:7178")
              .AllowAnyMethod()
              .AllowAnyHeader()
              .AllowCredentials();
    });
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseCors();
app.UseHttpsRedirection();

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
