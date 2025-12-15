# Configuration Guide

This document explains how to configure Clarity for development and production environments.

## Overview

Clarity uses a hierarchical configuration system with:
- **Base configuration** (`appsettings.json`) - Default values
- **Environment-specific** (`appsettings.Development.json`, `appsettings.Production.json`) - Overrides for specific environments

## API Configuration (Clarity.API)

### appsettings.json
Base configuration template with empty values for production deployment.

### appsettings.Development.json
Development-specific settings:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Host=localhost;Port=5432;Database=clarity_dev;Username=postgres;Password=postgres"
  },
  "Auth0": {
    "Domain": "YOUR_AUTH0_DOMAIN.auth0.com",
    "Audience": "https://clarity-api"
  },
  "Jwt": {
    "Secret": "dev-secret-key-minimum-32-characters-required-for-security",
    "Issuer": "https://localhost:5001",
    "Audience": "clarity-mobile-app",
    "ExpirationHours": 168
  },
  "Cors": {
    "AllowedOrigins": [
      "http://localhost:5000",
      "https://localhost:5001"
    ]
  }
}
```

### Configuration Sections

#### ConnectionStrings
- `DefaultConnection`: PostgreSQL connection string for the API database

#### Auth0
- `Domain`: Your Auth0 tenant domain
- `Audience`: API identifier registered in Auth0

#### JWT
- `Secret`: Secret key for JWT signing (minimum 32 characters)
- `Issuer`: Token issuer (typically your API URL)
- `Audience`: Token audience (your mobile app identifier)
- `ExpirationHours`: Token expiration time (168 hours = 1 week for development)

#### CORS
- `AllowedOrigins`: Array of allowed origins for CORS

#### Sync
- `MaxBatchSize`: Maximum events per batch (default: 50)
- `MaxRetryAttempts`: Maximum sync retry attempts (default: 5)
- `RetryDelays`: Array of retry delays in seconds [0, 30, 60, 120, 300]

## Mobile App Configuration (Clarity.UI)

### appsettings.json
Base configuration for the mobile app.

### appsettings.Development.json
Development-specific settings:

```json
{
  "Api": {
    "BaseUrl": "https://localhost:5001",
    "Timeout": 60
  },
  "Auth0": {
    "Domain": "YOUR_AUTH0_DOMAIN.auth0.com",
    "ClientId": "YOUR_CLIENT_ID",
    "RedirectUri": "clarityapp://callback",
    "Audience": "https://clarity-api",
    "Scope": "openid profile email offline_access"
  },
  "Database": {
    "DatabaseName": "clarity_dev.db",
    "EnableAutoMigration": true
  },
  "Sync": {
    "AutoSyncEnabled": true,
    "SyncIntervalMinutes": 5,
    "SyncOnStartup": true,
    "SyncOnBackground": true
  },
  "Notifications": {
    "Enabled": true,
    "PomodoroCompleted": true,
    "SyncFailed": true
  }
}
```

### Configuration Sections

#### Api
- `BaseUrl`: API base URL
- `Timeout`: HTTP request timeout in seconds

#### Auth0
- `Domain`: Your Auth0 tenant domain
- `ClientId`: Native app client ID from Auth0
- `RedirectUri`: Callback URI (registered in Auth0)
- `Audience`: API identifier
- `Scope`: Requested OAuth scopes

#### Database
- `DatabaseName`: SQLite database filename
- `EnableAutoMigration`: Auto-run EF Core migrations on startup

#### Sync
- `AutoSyncEnabled`: Enable automatic sync
- `SyncIntervalMinutes`: Interval between sync attempts
- `SyncOnStartup`: Sync immediately on app startup
- `SyncOnBackground`: Sync when app goes to background

#### Notifications
- `Enabled`: Enable local notifications
- `PomodoroCompleted`: Notify when pomodoro completes
- `SyncFailed`: Notify when sync fails after max retries

## Using Configuration in Code

### API (Clarity.API)
Configuration is automatically loaded by ASP.NET Core:

```csharp
// In Program.cs or controllers
var jwtSecret = builder.Configuration["Jwt:Secret"];
var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>();
```

### Mobile App (Clarity.UI)
Configuration is loaded in `MauiProgram.cs` and bound to strongly-typed models:

```csharp
// Access in ViewModels or Services via DI
public class MyViewModel
{
    private readonly AppConfiguration _config;

    public MyViewModel(AppConfiguration config)
    {
        _config = config;
        var apiUrl = _config.Api.BaseUrl;
        var syncInterval = _config.Sync.SyncIntervalMinutes;
    }
}
```

### Configuration Models (Clarity.Core)
Strongly-typed configuration classes in `Clarity.Core/Models/AppConfiguration.cs`:

- `AppConfiguration` - Root configuration
- `ApiSettings` - API connection settings
- `Auth0Settings` - Auth0 configuration
- `DatabaseSettings` - Database configuration
- `SyncSettings` - Sync behavior configuration
- `NotificationSettings` - Notification preferences

## Environment Detection

The mobile app automatically detects the environment:
- **DEBUG** builds → `appsettings.Development.json`
- **RELEASE** builds → `appsettings.Production.json`

## Setup Instructions

### 1. API Setup
1. Copy `appsettings.Development.json` to create your local version
2. Update `ConnectionStrings:DefaultConnection` with your PostgreSQL credentials
3. Configure Auth0:
   - Create an API in Auth0 dashboard
   - Set `Auth0:Domain` to your Auth0 tenant
   - Set `Auth0:Audience` to your API identifier
4. Update `Jwt:Secret` with a secure random string (minimum 32 characters)
5. Run: `dotnet ef database update` to create the database

### 2. Mobile App Setup
1. Copy `appsettings.Development.json` to create your local version
2. Update `Api:BaseUrl` to point to your API (use `10.0.2.2:5001` for Android emulator)
3. Configure Auth0:
   - Create a Native application in Auth0 dashboard
   - Set `Auth0:Domain` to your Auth0 tenant
   - Set `Auth0:ClientId` to your native app client ID
   - Register `clarityapp://callback` as an allowed callback URL
4. Adjust sync and notification settings as needed

## Security Notes

⚠️ **Never commit sensitive values to source control:**
- Keep `appsettings.Development.json` in `.gitignore` for local development
- Use environment variables or secret management for production
- Rotate secrets regularly
- Use different secrets for each environment

## Production Deployment

For production:
1. Create `appsettings.Production.json` (not committed to source control)
2. Use secure secret management (Azure Key Vault, AWS Secrets Manager, etc.)
3. Set `Jwt:ExpirationHours` to a reasonable value (24-72 hours)
4. Disable `Database:EnableAutoMigration` in production
5. Configure proper CORS origins
6. Use strong, randomly generated JWT secrets
