FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY CarbonInventory.Api/CarbonInventory.Api.csproj CarbonInventory.Api/
RUN dotnet restore CarbonInventory.Api/CarbonInventory.Api.csproj
COPY CarbonInventory.Api/ CarbonInventory.Api/
RUN dotnet publish CarbonInventory.Api/CarbonInventory.Api.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "CarbonInventory.Api.dll"]
