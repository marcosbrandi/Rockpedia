FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY src/Rockpedia.Web/Rockpedia.Web.csproj src/Rockpedia.Web/
COPY src/Rockpedia.Shared.UI/Rockpedia.Shared.UI.csproj src/Rockpedia.Shared.UI/
COPY src/Rockpedia.Shared.Models/Rockpedia.Shared.Models.csproj src/Rockpedia.Shared.Models/
RUN dotnet restore src/Rockpedia.Web/Rockpedia.Web.csproj

COPY src/Rockpedia.Web/ src/Rockpedia.Web/
COPY src/Rockpedia.Shared.UI/ src/Rockpedia.Shared.UI/
COPY src/Rockpedia.Shared.Models/ src/Rockpedia.Shared.Models/
ARG WASM_APPLICATION_ENVIRONMENT_NAME=Production
RUN dotnet publish src/Rockpedia.Web/Rockpedia.Web.csproj \
    --configuration Release \
    --no-restore \
    -p:WasmApplicationEnvironmentName=${WASM_APPLICATION_ENVIRONMENT_NAME} \
    --output /app/publish

FROM nginx:1.28.0-alpine AS runtime
COPY src/Rockpedia.Web/nginx.conf /etc/nginx/conf.d/default.conf
COPY --from=build /app/publish/wwwroot/ /usr/share/nginx/html/
EXPOSE 8080
