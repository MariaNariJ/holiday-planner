
# Build the .NET 10 API
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY server/Core/Core.csproj server/Core/
COPY server/Infrastructure/Infrastructure.csproj server/Infrastructure/
COPY server/Api/Api.csproj server/Api/

RUN dotnet restore server/Api/Api.csproj

COPY server/Core/ server/Core/
COPY server/Infrastructure/ server/Infrastructure/
COPY server/Api/ server/Api/

RUN dotnet publish server/Api/Api.csproj -c Release -o /app/publish

# Run the API
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://0.0.0.0:10000
EXPOSE 10000

ENTRYPOINT ["dotnet", "Api.dll"]
