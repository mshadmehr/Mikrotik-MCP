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
RUN dotnet publish src/MikroTik.Mcp/MikroTik.Mcp.csproj -c Release -o /app --no-restore

# Runtime stage (Ubuntu-based)
FROM mcr.microsoft.com/dotnet/runtime:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENTRYPOINT ["dotnet", "MikroTik.Mcp.dll"]
