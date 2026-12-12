FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/Rockpedia.Api/Rockpedia.Api.csproj src/Rockpedia.Api/
COPY src/Rockpedia.Shared.Models/Rockpedia.Shared.Models.csproj src/Rockpedia.Shared.Models/
COPY src/Rockpedia.Application/Rockpedia.Application.csproj src/Rockpedia.Application/
COPY src/Rockpedia.Infrastructure/Rockpedia.Infrastructure.csproj src/Rockpedia.Infrastructure/
COPY src/Rockpedia.Domain/Rockpedia.Domain.csproj src/Rockpedia.Domain/
RUN dotnet restore src/Rockpedia.Api/Rockpedia.Api.csproj

COPY src/Rockpedia.Api/ src/Rockpedia.Api/
COPY src/Rockpedia.Shared.Models/ src/Rockpedia.Shared.Models/
COPY src/Rockpedia.Application/ src/Rockpedia.Application/
COPY src/Rockpedia.Infrastructure/ src/Rockpedia.Infrastructure/
COPY src/Rockpedia.Domain/ src/Rockpedia.Domain/
RUN dotnet publish src/Rockpedia.Api/Rockpedia.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish/ ./
ENTRYPOINT ["dotnet", "Rockpedia.Api.dll"]
