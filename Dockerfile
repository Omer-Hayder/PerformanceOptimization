FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS base
WORKDIR /app
EXPOSE 80
EXPOSE 443

FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY FinalProject.slnx .
COPY src/Core/FinalProject.Core/*.csproj src/Core/FinalProject.Core/
COPY src/Infrastructure/FinalProject.Infrastructure/*.csproj src/Infrastructure/FinalProject.Infrastructure/
COPY src/Api/FinalProject.Api/*.csproj src/Api/FinalProject.Api/

# Restore dependencies
RUN dotnet restore FinalProject.slnx

# Copy all source code
COPY . .

# Build
WORKDIR /src/src/Api/FinalProject.Api
RUN dotnet build -c Release -o /app/build

# Publish
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish --no-restore

# Runtime
FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .

# Create logs directory
RUN mkdir -p /app/logs

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:80

ENTRYPOINT ["dotnet", "FinalProject.Api.dll"]