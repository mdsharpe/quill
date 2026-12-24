# Build stage. The SDK image tag is pinned to the exact SDK version in
# global.json (which sets rollForward: disable), so bump the tag whenever
# global.json moves.
FROM mcr.microsoft.com/dotnet/sdk:11.0.101 AS build
WORKDIR /src

# Copy only the files restore needs, so the dependency layer is cached
# independently of source changes.
COPY global.json Directory.Build.props ./
COPY src/Quill.Domain/Quill.Domain.csproj src/Quill.Domain/
COPY src/Quill.Application/Quill.Application.csproj src/Quill.Application/
COPY src/Quill.Infrastructure/Quill.Infrastructure.csproj src/Quill.Infrastructure/
COPY src/Quill.Api/Quill.Api.csproj src/Quill.Api/
RUN dotnet restore src/Quill.Api/Quill.Api.csproj

COPY src/ src/
RUN dotnet publish src/Quill.Api/Quill.Api.csproj -c Release -o /app/publish --no-restore

# Runtime stage. The patch tag floats so runtime servicing fixes are picked up
# on rebuild (net11.0 apps roll forward across runtime patches). Runs as the
# non-root user baked into the base image.
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
USER app
EXPOSE 8080
ENTRYPOINT ["dotnet", "Quill.Api.dll"]
