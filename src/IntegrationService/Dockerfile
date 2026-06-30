FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /build
COPY Directory.Build.props ./
COPY src/Contracts/ src/Contracts/
COPY src/Messaging/ src/Messaging/
COPY src/IntegrationService/ src/IntegrationService/
RUN dotnet publish src/IntegrationService/IntegrationService.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/runtime:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "IntegrationService.dll"]
