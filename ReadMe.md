# Final Project - Performance Optimization in ASP.NET Core Web API

## Overview
A professional mini-system for managing Employees, Departments, and Projects built with Clean Architecture and performance-first design principles.

## Tech Stack
- **.NET 9** - ASP.NET Core Web API
- **Clean Architecture** - Core / Infrastructure / API layers
- **Entity Framework Core** - Data access with SQL Server
- **JWT Authentication** - Secure API access
- **Serilog** - Structured logging
- **Redis / In-Memory Cache** - Distributed caching
- **Docker** - Containerized deployment

## Performance Features
- ✅ Response Compression (Brotli + GZip)
- ✅ Output Caching & Response Caching
- ✅ Distributed Caching with Redis
- ✅ Rate Limiting (Fixed Window + Sliding Window)
- ✅ Performance Monitoring Middleware
- ✅ Global Exception Handling
- ✅ AsNoTracking for read queries
- ✅ Structured Logging with timings

## How to Run

### 1. Local Development
```bash
cd src/Api/FinalProject.Api
dotnet restore
dotnet run --launch-profile https
```

### 2. Docker
```bash
docker-compose up -d
```

### 3. Docker (build no-cache)
```bash
docker-compose build --no-cache
docker-compose up -d
```

## API Endpoints

### Auth
- `POST /api/auth/login` - Get JWT token (admin / admin123)

### Employees
- `GET /api/employees?page=1&pageSize=10`
- `GET /api/employees/{id}`
- `POST /api/employees`
- `PUT /api/employees/{id}`
- `DELETE /api/employees/{id}`

### Departments
- `GET /api/departments?includeEmployees=false`
- `GET /api/departments/{id}`
- `POST /api/departments`
- `PUT /api/departments/{id}`
- `DELETE /api/departments/{id}`

### Projects
- `GET /api/projects?page=1&pageSize=10`
- `GET /api/projects/{id}`
- `POST /api/projects`
- `PUT /api/projects/{id}`
- `DELETE /api/projects/{id}`
- `POST /api/projects/{projectId}/assign/{employeeId}`
- `DELETE /api/projects/{projectId}/unassign/{employeeId}`

### Health
- `GET /health` - Health check

## Project Structure
```
src/
├── Core/                    # Domain layer
│   └── FinalProject.Core/
│       ├── Entities/        # Domain entities
│       └── Interfaces/      # Repository contracts
├── Infrastructure/          # Data & Services
│   └── FinalProject.Infrastructure/
│       ├── Data/            # DbContext, Configurations, Seed
│       ├── Extensions/      # DI registration
│       ├── Repositories/    # GenericRepository, UnitOfWork
│       └── Services/        # Auth, Cache services
└── Api/                     # Presentation layer
    └── FinalProject.Api/
        ├── Controllers/     # API endpoints
        ├── DTOs/            # Request/Response models
        └── Middleware/       # Exception, Performance
```