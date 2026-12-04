FROM mcr.microsoft.com/dotnet/sdk:8.0.428 AS build
WORKDIR /repo

# Restore trước để Docker dùng lại thư viện đã tải khi chỉ code thay đổi.
COPY Directory.Build.props ./
COPY src/Shop.Api/Shop.Api.csproj src/Shop.Api/
RUN dotnet restore src/Shop.Api

COPY src/Shop.Api/ src/Shop.Api/
RUN dotnet publish src/Shop.Api --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:8.0.34
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Shop.Api.dll"]
