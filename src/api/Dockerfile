# Build on the machine's own processor, for the processor that will run it.
FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG TARGETARCH
WORKDIR /source

# Project files first, so packages are only downloaded again when they change.
COPY global.json Directory.Build.props ./
COPY src/api/BudgetHub.Domain/*.csproj src/api/BudgetHub.Domain/
COPY src/api/BudgetHub.Application/*.csproj src/api/BudgetHub.Application/
COPY src/api/BudgetHub.Infrastructure/*.csproj src/api/BudgetHub.Infrastructure/
COPY src/api/BudgetHub.Api/*.csproj src/api/BudgetHub.Api/
RUN dotnet restore src/api/BudgetHub.Api -a $TARGETARCH

COPY src/api/ src/api/
RUN dotnet publish src/api/BudgetHub.Api -a $TARGETARCH --no-restore -c Release -o /app

# A minimal image with no shell or package manager. "extra" adds the language data that SQL Server access needs.
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BudgetHub.Api.dll"]