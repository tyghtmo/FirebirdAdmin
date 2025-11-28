# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy project files
COPY FirebirdAdmin/FirebirdAdmin.csproj FirebirdAdmin/
COPY FirebirdAdmin.Domain/FirebirdAdmin.Domain.csproj FirebirdAdmin.Domain/
COPY FirebirdAdmin.Persistence/FirebirdAdmin.Persistence.csproj FirebirdAdmin.Persistence/
COPY FirebirdAdmin.Services/FirebirdAdmin.Services.csproj FirebirdAdmin.Services/

# Restore dependencies
RUN dotnet restore FirebirdAdmin/FirebirdAdmin.csproj

# Copy all source files
COPY FirebirdAdmin/ FirebirdAdmin/
COPY FirebirdAdmin.Domain/ FirebirdAdmin.Domain/
COPY FirebirdAdmin.Persistence/ FirebirdAdmin.Persistence/
COPY FirebirdAdmin.Services/ FirebirdAdmin.Services/

# Build the application
WORKDIR /src/FirebirdAdmin
RUN dotnet build -c Release -o /app/build

# Publish stage
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage - using chiseled Ubuntu image for minimal attack surface
FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled AS final
WORKDIR /app

# Copy published files
COPY --from=publish /app/publish .

# Expose ports
EXPOSE 8080
EXPOSE 8081

# Set environment variables
ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

# Chiseled images run as non-root by default (app user)
# Run the application
ENTRYPOINT ["dotnet", "FirebirdAdmin.dll"]
