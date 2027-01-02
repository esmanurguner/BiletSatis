FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY SahneBilet.sln ./
COPY src/SahneBilet.Domain/SahneBilet.Domain.csproj src/SahneBilet.Domain/
COPY src/SahneBilet.Application/SahneBilet.Application.csproj src/SahneBilet.Application/
COPY src/SahneBilet.Infrastructure/SahneBilet.Infrastructure.csproj src/SahneBilet.Infrastructure/
COPY src/SahneBilet.Migrations.Postgres/SahneBilet.Migrations.Postgres.csproj src/SahneBilet.Migrations.Postgres/
COPY src/SahneBilet.API/SahneBilet.API.csproj src/SahneBilet.API/

RUN dotnet restore src/SahneBilet.API/SahneBilet.API.csproj

COPY src/ src/
WORKDIR /src/src/SahneBilet.API
RUN dotnet publish SahneBilet.API.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "SahneBilet.API.dll"]
