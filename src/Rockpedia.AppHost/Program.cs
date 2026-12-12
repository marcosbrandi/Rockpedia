var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithImageTag("17.5")
    .WithDataVolume();

var rockpediaDatabase = postgres.AddDatabase("rockpedia");

var api = builder.AddDockerfile(
        "rockpedia-api",
        contextPath: "../..",
        dockerfilePath: "src/Rockpedia.Api/Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    // Dev-only scaffold: Development is forced here so the local
    // scaffold runs without Auth-Gateway. Unauthenticated mutations
    // are reachable in this mode; never promote this to HML/PRD.
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(rockpediaDatabase, "DefaultConnection")
    .WaitFor(rockpediaDatabase);

builder.AddDockerfile(
        "rockpedia-web",
        contextPath: "../..",
        dockerfilePath: "src/Rockpedia.Web/Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WaitFor(api);

builder.Build().Run();
