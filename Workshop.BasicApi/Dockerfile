# =============================================================================
# Stage 1 - Beginner Dockerfile: Single-stage using the full SDK image.
#
# WHY THIS IS INSTRUCTIVE (not production-ready):
#   - The SDK image (~900 MB) is much larger than the runtime image (~230 MB).
#   - Build tools (MSBuild, Roslyn, etc.) are present in the final image.
#   - Great for learning the basics; Stage 2 shows the professional approach.
#
# Build:  docker build -t workshop/basic-api:v1 .
# Run:    docker run -d -p 8080:8080 --name basic-api workshop/basic-api:v1
# Test:   curl http://localhost:8080/whoami
# =============================================================================

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS final

WORKDIR /app

# Copy project file and restore dependencies
COPY Workshop.BasicApi.csproj ./
RUN dotnet restore

# Copy source and publish
COPY . ./
RUN dotnet publish -c Release -o /app/publish --no-restore

EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080
ENV DOTNET_RUNNING_IN_CONTAINER=true

ENTRYPOINT ["dotnet", "/app/publish/Workshop.BasicApi.dll"]
