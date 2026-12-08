# Distributed Drone Delivery System

A distributed system that simulates drones delivering packages across a virtual city. The idea is to have multiple drones operating independently while a central service handles delivery assignments, tracking and failure recovery.

Built with .NET 10, React, PostgreSQL, SQLite and RabbitMQ using AMQP and MQTT.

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

Use the credentials from your `.env` file to connect to either service.

To stop the containers:

```bash
docker compose down
```

Currently under development.