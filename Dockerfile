FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
# Uruchom jako non-root dla ograniczenia uprawnień (OWASP Docker Best Practices)
RUN adduser --disabled-password --gecos '' appuser
# Instalacja curl do healthcheck Docker (aspnet:10 image nie zawiera curl domyślnie)
RUN apt-get update && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY ["GastroSpot.Web/GastroSpot.Web.csproj", "GastroSpot.Web/"]
COPY ["GastroSpot.Shared/GastroSpot.Shared.csproj", "GastroSpot.Shared/"]
RUN dotnet restore "GastroSpot.Web/GastroSpot.Web.csproj"
COPY . .
WORKDIR "/src/GastroSpot.Web"
RUN dotnet publish "GastroSpot.Web.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN chown -R appuser:appuser /app
USER appuser
ENTRYPOINT ["dotnet", "GastroSpot.Web.dll"]
