# One recipe for every .NET service: docker build -f deploy/service.Dockerfile --build-arg PROJECT=TideWatch.Radar .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG PROJECT
WORKDIR /repo
COPY global.json Directory.*.props ./
COPY src/ src/
RUN dotnet publish "src/$PROJECT" -c Release -o /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG PROJECT
ENV ENTRY=$PROJECT.dll URLS=http://+:8080
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet $ENTRY"]
