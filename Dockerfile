# Imágenes de la API con los paquetes del agente de impresión (etapa por defecto), de las migraciones (--target migrations) y de Caddy con la
# aplicación web (--target web).

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Los paquetes se restauran aparte, para reutilizar la caché cuando solo cambia el código.
COPY global.json Directory.Build.props Directory.Packages.props dotnet-tools.json .editorconfig ./
COPY src/BuenaOnda.Domain/BuenaOnda.Domain.csproj src/BuenaOnda.Domain/
COPY src/BuenaOnda.Application/BuenaOnda.Application.csproj src/BuenaOnda.Application/
COPY src/BuenaOnda.Infrastructure/BuenaOnda.Infrastructure.csproj src/BuenaOnda.Infrastructure/
COPY src/BuenaOnda.Api/BuenaOnda.Api.csproj src/BuenaOnda.Api/
RUN dotnet restore src/BuenaOnda.Api/BuenaOnda.Api.csproj

COPY src/ src/
RUN dotnet publish src/BuenaOnda.Api -c Release --no-restore -o /app -p:UseAppHost=false

# Agente de impresión autónomo para Windows y Linux; la API arma con él los paquetes descargables.
FROM build AS print-agent
RUN sh src/BuenaOnda.PrintAgent/publish.sh /print-agent

FROM build AS migration-script
RUN dotnet tool restore \
    && dotnet ef migrations script --idempotent --configuration Release --no-build \
        --project src/BuenaOnda.Infrastructure --startup-project src/BuenaOnda.Api \
        --output /out/migrate.sql \
    && sed -i '1s/^\xEF\xBB\xBF//' /out/migrate.sql

# Aplica el script idempotente con psql; la conexión llega en las variables PG*.
FROM docker.io/library/postgres:17 AS migrations
COPY --from=migration-script /out/migrate.sql /migrate.sql
USER postgres
ENTRYPOINT ["psql", "--set", "ON_ERROR_STOP=1", "--file", "/migrate.sql"]

FROM docker.io/library/node:24 AS web-build
WORKDIR /web
RUN npm install --global pnpm@10.28.0
COPY web/package.json web/pnpm-lock.yaml ./
RUN pnpm install --frozen-lockfile
COPY web/ ./
RUN NG_CLI_ANALYTICS=false pnpm build

# Caddy con los archivos estáticos; el Caddyfile se monta desde deploy/.
FROM docker.io/library/caddy:2 AS web
COPY --from=web-build /web/dist/buena-onda-web/browser /srv

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /app .
COPY --from=print-agent /print-agent ./print-agent
# Usuario sin privilegios que trae la imagen.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "BuenaOnda.Api.dll"]
