# Build context: src/backend
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY AiEngineeringLab.slnx ./
COPY AiEngineeringLab.Api/AiEngineeringLab.Api.csproj AiEngineeringLab.Api/
COPY AiEngineeringLab.Application/AiEngineeringLab.Application.csproj AiEngineeringLab.Application/
COPY AiEngineeringLab.Domain/AiEngineeringLab.Domain.csproj AiEngineeringLab.Domain/
COPY AiEngineeringLab.Infrastructure/AiEngineeringLab.Infrastructure.csproj AiEngineeringLab.Infrastructure/
RUN dotnet restore AiEngineeringLab.Api/AiEngineeringLab.Api.csproj

COPY AiEngineeringLab.Api/ AiEngineeringLab.Api/
COPY AiEngineeringLab.Application/ AiEngineeringLab.Application/
COPY AiEngineeringLab.Domain/ AiEngineeringLab.Domain/
COPY AiEngineeringLab.Infrastructure/ AiEngineeringLab.Infrastructure/
RUN dotnet publish AiEngineeringLab.Api/AiEngineeringLab.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
# The base image runs as the non-root "app" user and listens on port 8080 inside the container.
ENV ASPNETCORE_HTTP_PORTS=8080
COPY --from=build /app/publish ./
EXPOSE 8080
ENTRYPOINT ["dotnet", "AiEngineeringLab.Api.dll"]
