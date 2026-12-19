var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("17.5")
    .WithDataVolume();

// The legacy Api stays on the existing "rockpedia" database; the new
// catalog model uses its own "rockpedia-db" database so same-named
// tables never collide (owner decision 2026-12-12).
var rockpediaDatabase = postgres.AddDatabase("rockpedia");
var catalogDatabase = postgres.AddDatabase("rockpedia-db");

var api = builder.AddDockerfile(
        "rockpedia-api",
        contextPath: "../..",
        dockerfilePath: "src/Rockpedia.Api/Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    // Cursor protection keys must survive API container replacement so
    // previously issued continuation tokens remain valid in local dev.
    .WithEnvironment("DataProtection__KeysPath", "/var/lib/rockpedia/data-protection-keys")
    .WithVolume("rockpedia-api-data-protection-keys", "/var/lib/rockpedia/data-protection-keys")
    // Dev-only scaffold: Development is forced here so the local
    // scaffold runs without Auth-Gateway. Unauthenticated mutations
    // are reachable in this mode; never promote this to HML/PRD.
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(rockpediaDatabase, "DefaultConnection")
    .WithReference(catalogDatabase, "rockpedia-db")
    .WaitFor(rockpediaDatabase)
    .WaitFor(catalogDatabase);

builder.AddDockerfile(
        "rockpedia-web",
        contextPath: "../..",
        dockerfilePath: "src/Rockpedia.Web/Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WaitFor(api);

builder.Build().Run();
