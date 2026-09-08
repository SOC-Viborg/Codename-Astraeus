# Codename Astraeus

A modern, full-stack database management application built with .NET 10, Blazor, and Docker. Astraeus provides a comprehensive web-based interface for managing and orchestrating database containers with support for multiple database engines.

## 🎯 Features

- **Multi-Database Support**: Manage MySQL, MariaDB, and PostgreSQL databases
- **Container Orchestration**: Automated Docker container management for database instances
- **Project-Based Organization**: Organize and manage multiple database projects
- **Secure Authentication**: OpenID Connect (OIDC) integration for enterprise authentication
- **Data Encryption**: Built-in encryption for sensitive connection strings and credentials
- **User Management**: Role-based access control and database user management
- **Connection Strings**: Easy management and retrieval of database connection strings
- **Responsive UI**: Modern Bootstrap-based user interface with Blazor components
- **API-First Design**: RESTful API backend for all operations
- **Docker Deployment**: Full containerization support for easy deployment

## 🏗️ Architecture

Astraeus follows a modern distributed architecture with three primary components:

### Backend Services

- **Astraeus.Api** - ASP.NET Core REST API
  - Database management and project operations
  - Docker container orchestration
  - User authentication and authorization
  - Connection string and encryption management
  - Support for multiple database interpreters

### Frontend

- **Astraeus.Blazor** - Interactive Blazor Server web application
  - Project management interface
  - Database operations UI
  - User authentication flows
  - Bootstrap-based responsive design

### Infrastructure

- **Astraeus.AppHost** - .NET Aspire configuration
  - Orchestration of services during development
  - PostgreSQL database provisioning

- **Astraeus.ServiceDefaults** - Shared service configuration
  - Common service setup and defaults

- **Astraeus.Shared** - Shared utilities and models
  - Common models across frontend and backend

## 📋 Prerequisites

- **.NET 10 SDK** - [Download from microsoft.com](https://dotnet.microsoft.com/download/dotnet)
- **Docker** - [Install Docker Desktop](https://www.docker.com/products/docker-desktop)
- **Docker Compose** - Included with Docker Desktop
- **Visual Studio 2026** or later (recommended) or VS Code with C# Dev Kit

## 🚀 Getting Started

### Local Development with Aspire

The easiest way to run the entire application stack locally:

```bash
# Navigate to the AppHost directory
cd src/Astraeus.AppHost

# Run the application with Aspire
dotnet run
```

This will:
- Start the PostgreSQL database
- Launch the API service on `http://astraeus-api.dev.localhost:5072` & `https://astraeus-api.dev.localhost:7176`
- Launch the Blazor frontend on `http://astraeus-blazor.dev.localhost:5198` & `https://astraeus-blazor.dev.localhost:7166`
- Provide a dashboard for monitoring services

### Docker Compose Deployment

For production or standalone deployment:

```bash
# Build and start all services
docker-compose -f docker/docker-compose.yml up -d

# View logs
docker-compose -f docker/docker-compose.yml logs -f

# Stop services
docker-compose -f docker/docker-compose.yml down
```

#### Environment Configuration

Create a copy of the `.example.env` file & rename it to `.env` in the `docker/` directory and update the following variables:

```env
# ASP.NET Core environment
ASPNETCORE_ENVIRONMENT=Production

# PostgreSQL Configuration
POSTGRES_DB=astraeus
POSTGRES_USER=postgres
POSTGRES_PASSWORD=your_secure_password

# Security
SECURITY_MASTERKEY=your_master_encryption_key
SECURITY_HASHPEPPER=your_hash_pepper

# OIDC Authentication
OIDC_AUTHORITY=https://your-oidc-provider.com
OIDC_BLAZOR_CLIENTID=your_client_id
OIDC_BLAZOR_CLIENTSECRET=your_client_secret

# Networking
HOSTNAME=your-hostname
API_PORT=6080
```

### Direct Build and Run

```bash
# Restore dependencies
dotnet restore

# Build solution
dotnet build

# Run API
cd src/Astraeus.Api
dotnet run

# In another terminal, run Blazor app
cd src/Astraeus.Blazor
dotnet run
```

## 📚 Project Structure

```
CodenameAstraeus/
├── src/
│   ├── Astraeus.Api/                    # REST API Backend
│   │   ├── Controllers/                 # API endpoints
│   │   ├── Data/                        # Entity Framework context and migrations
│   │   ├── Models/                      # Database models and entities
│   │   ├── Services/                    # Business logic
│   │   │   ├── Database/               # Database interpreter implementations
│   │   │   ├── Docker/                 # Docker orchestration services
│   │   ├── Repositories/                # Data access layer
│   │   └── Extensions/                  # DI and configuration extensions
│   │
│   ├── Astraeus.Blazor/                 # Frontend Application
│   │   ├── Components/                  # Blazor components and pages
│   │   │   ├── Layout/                 # Layout components
│   │   │   ├── Pages/                  # Application pages
│   │   │   └── Bootstrap/              # Bootstrap utility components
│   │   ├── Services/                    # Frontend services
│   │   ├── Configuration/               # OIDC configuration
│   │   ├── wwwroot/                     # Static assets
│   │   └── Extensions/                  # Service extensions
│   │
│   ├── Astraeus.AppHost/                # .NET Aspire App Host
│   ├── Astraeus.ServiceDefaults/        # Shared service defaults
│   └── Astraeus.Shared/                 # Shared models and utilities
│
├── docker/
│   ├── docker-compose.yml               # Production compose configuration
│   └── docker-compose.override.yml      # Development overrides
│
└── README.md
```

## 🔧 Configuration

### API Configuration (`secrets.json`)

- **Database Connection**: PostgreSQL connection string
- **Security**: Master key and hash pepper for encryption
- **OIDC**: OpenID Connect provider settings
- **Docker**: Docker host and network configuration

### Blazor Configuration (`secrets.json`)

- **API URL**: Base URL for API communication
- **OIDC**: OpenID Connect client settings
- **Authentication**: OIDC scheme and scopes

## 🔐 Security Features

- **Encrypted Storage**: Sensitive data (connection strings, credentials) encrypted at rest
- **OIDC Integration**: Enterprise-grade authentication
- **Authorization**: Role-based access control
- **HTTPS**: Automatic HTTPS enforcement in production
- **CORS**: Configurable cross-origin request handling

The `SECURITY:MASTERKEY` and `SECURITY:HASHPEPPER` values should be generated securely. You can use the following PowerShell command to generate a random 32-byte key:

```powershell
[Convert]::ToBase64String(([Runtime.InteropServices.Marshal]::AllocHGlobal(32) | % { $b = New-Object byte[] 32; [System.Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($b); $b }))
```

## 🐳 Docker Support

### Building Images

```bash
# Build API image
docker build -f src/Astraeus.Api/Dockerfile -t astraeus-api .

# Build Blazor image
docker build -f src/Astraeus.Blazor/Dockerfile -t astraeus-blazor .
```

### Networking

- Containers communicate on a dedicated Docker network
- API accessible on port 6080 (configurable)
- Blazor accessible on port 5080 (configurable)
- Docker socket mounted for container orchestration
- The PostgreSQL database is exposed on port 5432 (Only during the testing phase)

## 📡 API Endpoints

### Projects
- `GET /api/projects` - List all projects
- `POST /api/projects` - Create new project
- `GET /api/projects/{codename}` - Get project details
- `PUT /api/projects/{codename}` - Update project
- `DELETE /api/projects/{codename}` - Delete project

### Databases
- `GET /api/databases` - List databases
- `POST /api/databases` - Create database
- `GET /api/databases/{id}` - Get database details
- `DELETE /api/databases/{id}` - Delete database

### Database Users
- `GET /api/dbusers` - List database users
- `POST /api/dbusers` - Create user
- `DELETE /api/dbusers/{id}` - Delete user

Full API documentation available at `/swagger` when running the API.

## 🧪 Development

### Building

```bash
dotnet build
```

### Running Tests

```bash
dotnet test
```

### Database Migrations

```bash
cd src/Astraeus.Api
dotnet ef migrations add MigrationName
dotnet ef database update
```

## 📦 Dependencies

- **ASP.NET Core 10**: Web framework
- **Entity Framework Core**: ORM
- **Blazor**: Interactive web UI
- **Docker.DotNet**: Docker API client
- **Microsoft.Identity.Web**: OIDC authentication
- **Serilog**: Structured logging
- **PostgreSQL**: Database engine

## 🤝 Contributing

1. Create a feature branch: `git checkout -b feature/your-feature`
2. Commit changes: `git commit -am 'Add feature'`
3. Push to branch: `git push origin feature/your-feature`
4. Submit a pull request

## 📝 License

This project is part of the SOC Viborg organization.

## 🆘 Support

For issues, questions, or suggestions:
- Check existing GitHub issues
- Create a new issue with detailed information
- Review the documentation and configuration examples above

## 🔄 Development Status

**Project Name**: Codename Astraeus  
**Status**: In Development (WIP)  
**Target Framework**: .NET 10  
**Repository**: https://github.com/SOC-Viborg/Codename-Astraeus
