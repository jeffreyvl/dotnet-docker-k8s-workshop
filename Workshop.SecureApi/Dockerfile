# =============================================================================
# Stage 3 - Secure API Dockerfile (multi-stage, non-root user).
#
# This image is intended to be deployed to Kubernetes where the VAULT_TOKEN
# value is injected at runtime via a Kubernetes Secret (see k8s/secret.yaml).
#
# Build:  docker build -t workshop/secure-api:v1 .
# Run:    docker run -d -p 8080:8080 -e VAULT_TOKEN=my-secret workshop/secure-api:v1
# K8s:    kubectl apply -f k8s/
# =============================================================================

# ---------- build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build

WORKDIR /src

COPY Workshop.SecureApi.csproj ./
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
# VAULT_TOKEN is intentionally NOT set here.
# It must be provided at runtime via a Kubernetes Secret or -e flag.

ENTRYPOINT ["dotnet", "Workshop.SecureApi.dll"]
