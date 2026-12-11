# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the layer is cached until the csproj changes
COPY MasterLookup.Api.csproj ./
RUN dotnet restore MasterLookup.Api.csproj

COPY . ./
RUN dotnet publish MasterLookup.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production

COPY --from=build --chown=$APP_UID:$APP_UID /app/publish ./

# JsonLookupStore writes to /app/Data, so the non-root user must own it
RUN mkdir -p /app/Data && chown -R $APP_UID:$APP_UID /app/Data
USER $APP_UID

EXPOSE 8080
VOLUME ["/app/Data"]

ENTRYPOINT ["dotnet", "MasterLookup.Api.dll"]
