FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/PKB.Domain/PKB.Domain.csproj src/PKB.Domain/
COPY src/PKB.Application/PKB.Application.csproj src/PKB.Application/
COPY src/PKB.Infrastructure/PKB.Infrastructure.csproj src/PKB.Infrastructure/
COPY src/PKB.Workers/PKB.Workers.csproj src/PKB.Workers/
COPY src/PKB.Api/PKB.Api.csproj src/PKB.Api/
RUN dotnet restore src/PKB.Api/PKB.Api.csproj

COPY src/ src/
RUN dotnet publish src/PKB.Api/PKB.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "PKB.Api.dll"]
