FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY backend/Directory.Build.props backend/
COPY backend/Directory.Packages.props backend/
COPY backend/Contracts/EFCP.Contracts/EFCP.Contracts.csproj backend/Contracts/EFCP.Contracts/
COPY backend/IdentityCompliance/EFCP.IdentityCompliance.Domain/EFCP.IdentityCompliance.Domain.csproj backend/IdentityCompliance/EFCP.IdentityCompliance.Domain/
COPY backend/IdentityCompliance/EFCP.IdentityCompliance.Application/EFCP.IdentityCompliance.Application.csproj backend/IdentityCompliance/EFCP.IdentityCompliance.Application/
COPY backend/IdentityCompliance/EFCP.IdentityCompliance.Infrastructure/EFCP.IdentityCompliance.Infrastructure.csproj backend/IdentityCompliance/EFCP.IdentityCompliance.Infrastructure/
COPY backend/IdentityCompliance/EFCP.IdentityCompliance.API/EFCP.IdentityCompliance.API.csproj backend/IdentityCompliance/EFCP.IdentityCompliance.API/

RUN dotnet restore backend/IdentityCompliance/EFCP.IdentityCompliance.API/EFCP.IdentityCompliance.API.csproj

COPY backend/Contracts/ backend/Contracts/
COPY backend/IdentityCompliance/ backend/IdentityCompliance/

RUN dotnet publish backend/IdentityCompliance/EFCP.IdentityCompliance.API/EFCP.IdentityCompliance.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
HEALTHCHECK --interval=15s --timeout=5s --retries=5 CMD curl -f http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "EFCP.IdentityCompliance.API.dll"]
