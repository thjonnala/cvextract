# ---- Build stage ----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore (cached layer) then build/publish the API.
COPY src/CvExtract.Api/CvExtract.Api.csproj src/CvExtract.Api/
RUN dotnet restore src/CvExtract.Api/CvExtract.Api.csproj
COPY src/ src/
RUN dotnet publish src/CvExtract.Api/CvExtract.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

# ---- Runtime stage ----
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

ENV ASPNETCORE_ENVIRONMENT=Production
# Render injects $PORT at runtime; bind to it (fallback 8080 for local docker run).
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "ASPNETCORE_URLS=http://0.0.0.0:${PORT:-8080} dotnet CvExtract.Api.dll"]
