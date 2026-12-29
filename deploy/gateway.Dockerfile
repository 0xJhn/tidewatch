# The gateway also serves the built Angular app, so the browser talks to one address.
FROM node:24 AS web
WORKDIR /web
COPY web/package*.json ./
RUN npm ci
COPY web/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /repo
COPY global.json Directory.*.props ./
COPY src/ src/
RUN dotnet publish src/TideWatch.Gateway -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ENV URLS=http://+:8080
WORKDIR /app
COPY --from=build /app .
COPY --from=web /web/dist/web/browser wwwroot/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "TideWatch.Gateway.dll"]
