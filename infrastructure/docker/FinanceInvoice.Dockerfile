FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY backend/Directory.Build.props backend/
COPY backend/Directory.Packages.props backend/
COPY backend/Contracts/EFCP.Contracts/EFCP.Contracts.csproj backend/Contracts/EFCP.Contracts/
COPY backend/FinanceInvoice/EFCP.FinanceInvoice.Domain/EFCP.FinanceInvoice.Domain.csproj backend/FinanceInvoice/EFCP.FinanceInvoice.Domain/
COPY backend/FinanceInvoice/EFCP.FinanceInvoice.Application/EFCP.FinanceInvoice.Application.csproj backend/FinanceInvoice/EFCP.FinanceInvoice.Application/
COPY backend/FinanceInvoice/EFCP.FinanceInvoice.Infrastructure/EFCP.FinanceInvoice.Infrastructure.csproj backend/FinanceInvoice/EFCP.FinanceInvoice.Infrastructure/
COPY backend/FinanceInvoice/EFCP.FinanceInvoice.API/EFCP.FinanceInvoice.API.csproj backend/FinanceInvoice/EFCP.FinanceInvoice.API/

RUN dotnet restore backend/FinanceInvoice/EFCP.FinanceInvoice.API/EFCP.FinanceInvoice.API.csproj

COPY backend/Contracts/ backend/Contracts/
COPY backend/FinanceInvoice/ backend/FinanceInvoice/

RUN dotnet publish backend/FinanceInvoice/EFCP.FinanceInvoice.API/EFCP.FinanceInvoice.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
HEALTHCHECK --interval=15s --timeout=5s --retries=5 CMD curl -f http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "EFCP.FinanceInvoice.API.dll"]
