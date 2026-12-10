FROM mcr.microsoft.com/dotnet/sdk:10.0 AS restore
WORKDIR /src
COPY src/BookNPlay.API/BookNPlay.API.csproj src/BookNPlay.API/
COPY src/BookNPlay.Application/BookNPlay.Application.csproj src/BookNPlay.Application/
COPY src/BookNPlay.Domain/BookNPlay.Domain.csproj src/BookNPlay.Domain/
COPY src/BookNPlay.Infrastructure/BookNplay.Infrastructure.csproj src/BookNPlay.Infrastructure/
RUN dotnet restore src/BookNPlay.API/BookNPlay.API.csproj

# Build the API in Release mode.
FROM restore AS build
COPY src/ src/
RUN dotnet build src/BookNPlay.API/BookNPlay.API.csproj -c Release --no-restore

# Publish the compiled application for the runtime image.
FROM build AS publish
RUN dotnet publish src/BookNPlay.API/BookNPlay.API.csproj -c Release --no-build -o /app/publish

# Run the published API as the non-root user provided by the .NET 10 image.
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "BookNPlay.API.dll"]
