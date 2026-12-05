var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder.AddPostgres("postgres")
    .WithDataVolume();

var rockpediaDatabase = postgres.AddDatabase("rockpedia");

var api = builder.AddDockerfile(
        "rockpedia-api",
        contextPath: "../..",
        dockerfilePath: "src/Rockpedia.Api/Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithEnvironment("ASPNETCORE_ENVIRONMENT", "Development")
    .WithReference(rockpediaDatabase, "DefaultConnection")
    .WaitFor(rockpediaDatabase);

builder.AddDockerfile(
        "rockpedia-web",
        contextPath: "../..",
        dockerfilePath: "src/Rockpedia.Web/Dockerfile")
    .WithHttpEndpoint(targetPort: 8080, name: "http")
    .WithHttpHealthCheck("/health/live")
    .WithReference(api)
    .WaitFor(api);

builder.Build().Run();
