# Distributed Drone Delivery System

A distributed system that simulates drones delivering packages across a virtual city. The idea is to have multiple drones operating independently while a central service handles delivery assignments, tracking and failure recovery.

Built with .NET 10, React, PostgreSQL, SQLite and RabbitMQ using AMQP and MQTT.

## Prerequisites

- .NET 10 SDK
- Visual Studio
- Docker Desktop
- pgAdmin (optional)

## Running the infrastructure

Make sure Docker Desktop is running before starting.

```bash
cd infrastructure
```

Copy `.env.example` to `.env` and change the passwords.

```bash
docker compose up -d
```

To check if everything is running:

```bash
docker compose ps
```

| Service | Port |
|---|---|
| PostgreSQL | 5432 |
| RabbitMQ (AMQP) | 5672 |
| RabbitMQ (MQTT) | 1883 |
| RabbitMQ Management | 15672 |

The PostgreSQL database is `drone_delivery`.

RabbitMQ Management: http://localhost:15672

Use the credentials configured for your Docker services.

## Setting up PostgreSQL

Open the solution in Visual Studio, right-click `ControlService.Api` and select Manage User Secrets.

Add the following connection string:

```json
{
  "ConnectionStrings": {
    "ControlService": "Host=127.0.0.1;Port=5432;Database=drone_delivery;Username=drone_admin;Password=YOUR_PASSWORD"
  }
}
```

Replace `YOUR_PASSWORD` with your PostgreSQL password. If you changed the database name or username in `.env`, update those values as well.

Open the Package Manager Console and apply the migrations:

```powershell
Update-Database -Project ControlService.Infrastructure -StartupProject ControlService.Api -Args '--environment Development'
```

## Running the API

Set `ControlService.Api` as the startup project in Visual Studio and run it using the Development environment.

## Running tests

To run all tests, execute the following from the repository root:

```bash
dotnet test
```

To run only the PostgreSQL integration tests:

```bash
dotnet test tests/ControlService.IntegrationTests/ControlService.IntegrationTests.csproj
```

The integration tests require Docker to be running. Testcontainers creates a temporary PostgreSQL container, applies the migrations and removes the container when the tests finish.

The development database is not affected.

## Stopping the infrastructure

```bash
cd infrastructure
docker compose down
```

Currently under development.