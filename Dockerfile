# ---------- Этап 1: сборка ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Сначала только файл проекта — так Docker кэширует восстановление пакетов NuGet
COPY src/TojTech.Web/TojTech.Web.csproj src/TojTech.Web/
RUN dotnet restore src/TojTech.Web/TojTech.Web.csproj

COPY src/ src/
RUN dotnet publish src/TojTech.Web/TojTech.Web.csproj -c Release -o /app/publish --no-restore

# ---------- Этап 2: запуск ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production
EXPOSE 8080

COPY --from=build /app/publish .

# Папки для загруженных картинок и ключей защиты cookie; приложение работает не от root
RUN mkdir -p /app/wwwroot/uploads /keys && chown -R app:app /app/wwwroot/uploads /keys
USER app

ENTRYPOINT ["dotnet", "TojTech.Web.dll"]
