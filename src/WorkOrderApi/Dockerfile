FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /build
COPY Directory.Build.props ./
COPY src/Contracts/ src/Contracts/
COPY src/Messaging/ src/Messaging/
COPY src/WorkOrderApi/ src/WorkOrderApi/
RUN dotnet publish src/WorkOrderApi/WorkOrderApi.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "WorkOrderApi.dll"]
