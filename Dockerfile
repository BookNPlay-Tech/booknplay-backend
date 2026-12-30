
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src
COPY src/BookNPlay.API/BookNPlay.API.csproj src/BookNPlay.API/
COPY src/BookNPlay.Application/BookNPlay.Application.csproj src/BookNPlay.Application/
COPY src/BookNPlay.Domain/BookNPlay.Domain.csproj src/BookNPlay.Domain/
COPY src/BookNPlay.Infrastructure/BookNplay.Infrastructure.csproj src/BookNPlay.Infrastructure/
RUN dotnet restore src/BookNPlay.API/BookNPlay.API.csproj

FROM restore AS build
COPY src/ src/
RUN dotnet build src/BookNPlay.API/BookNPlay.API.csproj -c Release --no-restore

FROM build AS publish
RUN dotnet publish src/BookNPlay.API/BookNPlay.API.csproj -c Release --no-build -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

# Install the missing Kerberos/GSSAPI library
RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

COPY --from=publish /app/publish .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

USER $APP_UID
ENTRYPOINT ["dotnet", "BookNPlay.API.dll"]
