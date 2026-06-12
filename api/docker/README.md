# Docker Support for School Admissions API

This folder contains all Docker-related files for containerizing the School Admissions API project.

## Files

- **Dockerfile** - Multi-stage Docker build for the .NET 10 API
- **docker-compose.yml** - Orchestration of API and PostgreSQL services
- **.dockerignore** - Files/folders to exclude from Docker builds

## Prerequisites

- Docker Desktop (or Docker Engine)
- Docker Compose v2.0+

## Quick Start

### Option 1: Using Docker Compose (Recommended)

```bash
# From the project root directory
docker-compose -f api/docker/docker-compose.yml up -d
```

This will:
1. Build the API image
2. Start PostgreSQL database (port 5432)
3. Start the API server (port 8080)
4. Run database migrations automatically

### Option 2: Local development with API on host and PostgreSQL in Docker

```bash
# Start only the database service in Docker
docker compose -f api/docker/docker-compose.local.yml up -d
```

Then run the API locally from the project root:

```bash
cd api/src/SchoolAdmissions.API
export ASPNETCORE_ENVIRONMENT=Development
export ConnectionStrings__PostgreSQL="Host=localhost;Port=5432;Database=SchoolAdmissionDb;Username=postgres;Password=YourSecurePassword123!"

dotnet run
```

If you use PowerShell on Windows, set the connection string with:

```powershell
$env:ConnectionStrings__PostgreSQL = "Host=localhost;Port=5432;Database=SchoolAdmissionDb;Username=postgres;Password=YourSecurePassword123!"
```

### Persisting environment values

If you do not want to export the variables every time, use one of these methods:

- Add them to your shell startup file (`~/.zshrc` or `~/.bashrc`):
  ```bash
  export ASPNETCORE_ENVIRONMENT=Development
  export ConnectionStrings__PostgreSQL="Host=localhost;Port=5432;Database=SchoolAdmissionDb;Username=postgres;Password=YourSecurePassword123!"
  ```
  After restarting your terminal, `dotnet run` will inherit these values automatically.

- Create a local `.env` file and source it once:
  ```bash
  cd api/docker
  source .env
  cd ../src/SchoolAdmissions.API
  dotnet run
  ```
  The project root `.env` file is ignored by Git, so you can keep secret values locally.

- Use a directory-specific loader such as `direnv` or a shell plugin that loads `.env` automatically when you `cd` into the folder.

- For VS Code or debugger runs, you can also configure environment variables in a `launch.json` file.

> Note: `dotnet run` does not automatically read a `.env` file unless your shell loads it first, so either source it or set the values in `~/.zshrc`.

### Option 3: Manual Build and Run

```bash
# Build the image
docker build -f api/docker/Dockerfile -t schooladmissions-api:latest .

# Run with PostgreSQL
docker run -d \
  --name schooladmissions-db \
  -e POSTGRES_PASSWORD=YourSecurePassword123! \
  -e POSTGRES_DB=SchoolAdmissionDb \
  -p 5432:5432 \
  postgres:16-alpine

docker run -d \
  --name schooladmissions-api \
  -e ConnectionStrings__PostgreSQL="Host=host.docker.internal;Port=5432;Database=SchoolAdmissionDb;Username=postgres;Password=YourSecurePassword123!" \
  -p 8080:8080 \
  schooladmissions-api:latest
```

## Accessing the Application

### API
- **URL**: http://localhost:8080
- **Swagger/Scalar UI**: http://localhost:8080/scalar/v1

### Database
- **Host**: localhost
- **Port**: 5432
- **Database**: SchoolAdmissionDb
- **Username**: postgres
- **Password**: YourSecurePassword123!

## Common Commands

```bash
# View logs
docker-compose -f api/docker/docker-compose.yml logs -f api

# Stop services
docker-compose -f api/docker/docker-compose.yml down

# Stop and remove volumes (clears database)
docker-compose -f api/docker/docker-compose.yml down -v

# Rebuild the image
docker-compose -f api/docker/docker-compose.yml build --no-cache

# Execute command in running container
docker exec schooladmissions-api dotnet SchoolAdmissions.API.dll
```

## Environment Configuration

The `docker-compose.yml` uses development environment settings. For production:

1. Update environment variables in `docker-compose.yml`:
   - Set `ASPNETCORE_ENVIRONMENT: Production`
   - Change database password to a strong, unique password
   - Update connection strings accordingly

2. Use secrets management:
   - Docker Secrets (for Swarm)
   - Environment files (.env with .env.* pattern)
   - Cloud provider secrets (AWS, Azure, etc.)

## Database Persistence

- PostgreSQL data is stored in a Docker volume (`postgres_data`)
- To preserve data across restarts, the volume is persistent
- To reset the database, run: `docker-compose -f api/docker/docker-compose.yml down -v`

## Troubleshooting

### Container exits immediately
```
docker logs schooladmissions-api
```

### Database connection issues
- Ensure PostgreSQL container is healthy: `docker ps`
- Check container logs: `docker logs schooladmissions-db`
- Verify connection string matches environment variables

### Port already in use
Change ports in `docker-compose.yml`:
```yaml
ports:
  - "8081:8080"  # API on 8081
  - "5433:5432"  # Database on 5433
```

## Security Notes

⚠️ **Important**: The default credentials are for development only.

- **Never** use `YourSecurePassword123!` in production
- Use environment files or secret management systems
- Always run `docker-compose down` when not in use
- Keep Docker images updated

## Advanced Usage

### Building for production
```bash
docker build -f api/docker/Dockerfile \
  --build-arg ASPNETCORE_ENVIRONMENT=Production \
  -t schooladmissions-api:1.0.0 .
```

### Using .env file
Create a `.env` file in the api/docker folder:
```
POSTGRES_PASSWORD=your-secure-password
API_PORT=8080
DB_PORT=5432
```

Then update `docker-compose.yml` to reference it:
```yaml
env_file:
  - .env
```

## Networking

- Services communicate via the `schooladmissions-network` bridge network
- The API can reach PostgreSQL using hostname: `postgres`
- External access is available via `localhost` (or your Docker host IP)
