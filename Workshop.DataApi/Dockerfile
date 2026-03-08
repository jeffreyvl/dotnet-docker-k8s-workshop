# =============================================================================
# Stage 2 - Professional Multi-stage Dockerfile.
#
# HOW IT WORKS:
#   Stage "build"   : Uses the heavy SDK image to compile and publish the app.
#   Stage "runtime" : Copies ONLY the published output into the slim ASP.NET
#                     runtime image (~230 MB vs ~900 MB for the SDK).
#
# BENEFITS vs Stage 1's single-stage approach:
#   - Drastically smaller final image (no build tools in production).
#   - Smaller attack surface.
#   - Faster image pulls in CI/CD pipelines.
#
# Build:  docker build -t workshop/data-api:v1 .
# Run:    (use docker compose - see docker-compose.yml in this folder)
# =============================================================================

# ---------- build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Workshop.DataApi.csproj ./
RUN dotnet restore

COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

# ---------- runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final

WORKDIR /app

# Create a non-root user for security
RUN groupadd --system appgroup && useradd --system --gid appgroup appuser
USER appuser

COPY --from=build /app/publish ./

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true

ENTRYPOINT ["dotnet", "Workshop.DataApi.dll"]
