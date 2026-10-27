FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy solution structure
COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/MikroTik.RouterOs.Api/MikroTik.RouterOs.Api.csproj src/MikroTik.RouterOs.Api/
COPY src/MikroTik.Mcp/MikroTik.Mcp.csproj src/MikroTik.Mcp/

# Restore
RUN dotnet restore src/MikroTik.Mcp/MikroTik.Mcp.csproj

# Copy source and publish
COPY src/ src/
RUN dotnet publish src/MikroTik.Mcp/MikroTik.Mcp.csproj -c Release -o /app

# Runtime stage (Ubuntu-based)
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

# Optional router definitions kept on the host and mounted here (same shape as appsettings.json), e.g.
#   docker run -i --rm -v "$HOME/mikrotik/routers.json:/config/routers.json:ro" mikrotik-mcp
# Ignored when absent; environment variables (MIKROTIK__Routers__0__...) still override it.
ENV MIKROTIK_ROUTERS_FILE=/config/routers.json

ENTRYPOINT ["dotnet", "MikroTik.Mcp.dll"]
