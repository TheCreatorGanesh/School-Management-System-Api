# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0@sha256:c0790639332692a0d56cdd81ed581cfd24d040d9839764c138994866df89a3b6 AS build
WORKDIR /app

# Copy project files for layer-cached restore
COPY Directory.Build.props ./
COPY src/SchoolAdmissions.Core/SchoolAdmissions.Core.csproj ./src/SchoolAdmissions.Core/
COPY src/SchoolAdmissions.Application/SchoolAdmissions.Application.csproj ./src/SchoolAdmissions.Application/
COPY src/SchoolAdmissions.Infrastructure/SchoolAdmissions.Infrastructure.csproj ./src/SchoolAdmissions.Infrastructure/
COPY src/SchoolAdmissions.API/SchoolAdmissions.API.csproj ./src/SchoolAdmissions.API/

# Restore dependencies
RUN dotnet restore src/SchoolAdmissions.API/SchoolAdmissions.API.csproj

# Copy all source files
COPY src/ ./src/

# Build the API project
RUN dotnet build src/SchoolAdmissions.API/SchoolAdmissions.API.csproj -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish src/SchoolAdmissions.API/SchoolAdmissions.API.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0@sha256:8c0b6857eab7b2aa57884c839bf4678414606bd7d17370f18a842ac5cf414711 AS runtime
WORKDIR /app

# Install curl for health checks
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*

# Copy published app
COPY --from=publish /app/publish .

# Expose API port
EXPOSE 8080
EXPOSE 8443

# Health check
HEALTHCHECK --interval=30s --timeout=10s --start-period=40s --retries=3 \
    CMD curl -f http://localhost:8080/health || exit 1

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Run the application
ENTRYPOINT ["dotnet", "SchoolAdmissions.API.dll"]
