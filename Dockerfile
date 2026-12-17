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
WORKDIR /app/backend

RUN useradd --system --uid 10001 --create-home app \
    && mkdir -p /app/backend/uploads \
    && chown -R app:app /app

COPY --from=build --chown=app:app /publish/ ./
COPY --chown=app:app html/ /app/html/
COPY --chown=app:app scripts/ /app/scripts/
COPY --chown=app:app CSS/ /app/CSS/
COPY --chown=app:app docker-entrypoint.sh /app/docker-entrypoint.sh

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER app
ENTRYPOINT ["sh", "/app/docker-entrypoint.sh"]
