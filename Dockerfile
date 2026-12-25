FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY backend/Gorinich.csproj backend/
RUN dotnet restore backend/Gorinich.csproj

COPY backend/ backend/
RUN dotnet publish backend/Gorinich.csproj \
    --configuration Release \
    --no-restore \
    --output /publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
USER root
WORKDIR /app/backend

RUN apt-get update \
    && apt-get install -y --no-install-recommends gosu \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /publish/ ./
COPY html/ /app/html/
COPY scripts/ /app/scripts/
COPY CSS/ /app/CSS/
COPY docker-entrypoint.sh /app/docker-entrypoint.sh

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

ENTRYPOINT ["sh", "/app/docker-entrypoint.sh"]
