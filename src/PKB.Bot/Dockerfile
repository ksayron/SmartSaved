FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/PKB.Bot/PKB.Bot.csproj src/PKB.Bot/
RUN dotnet restore src/PKB.Bot/PKB.Bot.csproj

COPY src/PKB.Bot/ src/PKB.Bot/
RUN dotnet publish src/PKB.Bot/PKB.Bot.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PKB.Bot.dll"]
