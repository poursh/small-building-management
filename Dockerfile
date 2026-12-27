FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /source

# Restore first, so that packages are cached until the project file changes.
COPY src/BuildingApp/BuildingApp.csproj src/BuildingApp/
RUN dotnet restore src/BuildingApp/BuildingApp.csproj

COPY src/ src/
RUN dotnet publish src/BuildingApp/BuildingApp.csproj --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app .

# The database and the bill images live here. Mount a volume to keep them.
ENV DataFolder=/data
RUN mkdir /data && chown $APP_UID /data
VOLUME /data

USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BuildingApp.dll"]
