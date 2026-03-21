# micro-orders

A basic **.NET 8 microservices demo** built for teaching the core ideas behind service-based backend systems.

This repository contains four main parts:

- **products.api** – manages products
- **customers.api** – manages customers
- **orders.api** – manages orders
- **gateway** – a YARP reverse proxy that forwards requests to the internal services

The project is intentionally simple so students can focus on:

- how microservices are split by responsibility
- how a gateway can sit in front of multiple services
- how internal service authentication can work with JWT
- how each service can have its own database
- how to run multiple services together during development

---

## Architecture overview

```text
Client
  |
  v
Gateway (YARP reverse proxy)
  |----> Products API  ----> ProductsDb
  |----> Customers API ----> CustomersDb
  |----> Orders API    ----> OrdersDb

All databases are hosted in SQL Server.
```

### How it works

- The **gateway** receives incoming requests and routes them to the correct microservice.
- The gateway also creates a short-lived **JWT token** for internal communication.
- Each API validates that token and requires the internal `svc` claim.
- Each service uses **Entity Framework Core** with SQL Server.
- The **products** service also demonstrates **output caching** for read endpoints.

---

## Technologies used

- .NET 8
- ASP.NET Core Minimal APIs
- YARP Reverse Proxy
- JWT Bearer Authentication
- Entity Framework Core
- SQL Server
- Docker / Docker Compose

---

## Project structure

```text
micro-orders/
├── customers.api/
│   ├── Data/
│   ├── Models/
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
├── gateway/
│   ├── Program.cs
│   ├── TokenIssuer.cs
│   ├── appsettings.json
│   └── Dockerfile
├── orders.api/
│   ├── Data/
│   ├── Models/
│   ├── Services/
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
├── products.api/
│   ├── Data/
│   ├── Models/
│   ├── Program.cs
│   ├── appsettings.json
│   └── Dockerfile
├── Microservices.sln
├── docker-compose.yml
└── docker-compose.override.yml
```

---

## Services and endpoints

### Products API
Base route: `/products`

Example operations:

- `GET /products`
- `GET /products/{id}`
- `POST /products`
- `PUT /products/{id}`
- `DELETE /products/{id}`

Example product model:

```json
{
  "id": 1,
  "sku": "LAP-001",
  "name": "Laptop",
  "price": 1499.99
}
```

### Customers API
Base route: `/customers`

Example operations:

- `GET /customers`
- `GET /customers/{id}`
- `POST /customers`
- `PUT /customers/{id}`
- `DELETE /customers/{id}`

Example customer model:

```json
{
  "id": 1,
  "email": "student@example.com",
  "name": "John Student"
}
```

### Orders API
Base route: `/orders`

Example operations:

- `GET /orders`
- `GET /orders/{id}`
- `POST /orders`
- `PUT /orders/{id}`
- `DELETE /orders/{id}`

Example order model:

```json
{
  "id": 1,
  "customerId": 1,
  "productId": 1,
  "quantity": 2
}
```

### Gateway
Useful endpoints:

- `GET /`
- `GET /healthz`

The gateway forwards these route groups:

- `/products/**` -> products.api
- `/customers/**` -> customers.api
- `/orders/**` -> orders.api

---

## Local development setup

### Prerequisites

Install the following first:

- .NET 8 SDK
- Docker Desktop
- Visual Studio, Rider, or VS Code

### 1. Start SQL Server

For local development, the simplest first step is to start only SQL Server with Docker:

```bash
docker compose up -d sqlserver
```

The development appsettings for the APIs use **localhost:1433**, so this works well for running the .NET projects directly from your machine.

### 2. Run the services

Open four terminals and start each project:

```bash
dotnet run --project products.api/Products.Api.csproj
```

```bash
dotnet run --project customers.api/Customers.Api.csproj
```

```bash
dotnet run --project orders.api/Orders.Api.csproj
```

```bash
dotnet run --project gateway/Gateway.csproj
```

### 3. Default local ports

When running locally, the projects are configured to use these HTTP ports:

- **gateway** -> `http://localhost:5040`
- **products.api** -> `http://localhost:5010`
- **customers.api** -> `http://localhost:5020`
- **orders.api** -> `http://localhost:5030`

---

## Important note about authentication

The microservices are protected with internal JWT authentication.

That means:

- requests sent **through the gateway** will work because the gateway adds a bearer token
- requests sent **directly to the APIs** may return **401 Unauthorized** unless you provide a valid token yourself

For students, the easiest way to test the system is to call the **gateway** instead of calling the internal services directly.

Example:

```bash
curl http://localhost:5040/products
```

---

## Example requests

### Create a product

```bash
curl -X POST http://localhost:5040/products \
  -H "Content-Type: application/json" \
  -d '{
    "sku": "BOOK-001",
    "name": "Distributed Systems Book",
    "price": 39.90
  }'
```

### Create a customer

```bash
curl -X POST http://localhost:5040/customers \
  -H "Content-Type: application/json" \
  -d '{
    "email": "student@example.com",
    "name": "Alice"
  }'
```

### Create an order

```bash
curl -X POST http://localhost:5040/orders \
  -H "Content-Type: application/json" \
  -d '{
    "customerId": 1,
    "productId": 1,
    "quantity": 3
  }'
```

---

## Docker support

The repository includes:

- a `docker-compose.yml`
- a `docker-compose.override.yml`
- Dockerfiles for each API and the gateway

This makes the project useful for demonstrating containerized services.

### Classroom note

For **local development**, the current setup is easiest when:

- SQL Server runs in Docker
- the .NET services run locally with `dotnet run`

If you want to run **everything** inside Docker, you may need to adjust the gateway destination addresses so they point to Docker service names instead of local host addresses.

---

## What students can learn from this project

This repository is a good starting point for practicing:

- separating a system into small services
- building CRUD APIs with Minimal APIs
- using a gateway for routing
- protecting internal APIs with JWT
- using EF Core with SQL Server
- applying caching to read-heavy endpoints
- orchestrating services with Docker Compose

---

## Possible improvement tasks for students

Here are some good follow-up exercises:

1. Add validation for request models.
2. Add Swagger/OpenAPI.
3. Add logging and exception handling.
4. Make `orders.api` call `products.api` and `customers.api` to validate references.
5. Add asynchronous communication with a message broker.
6. Replace `EnsureCreated()` with EF Core migrations.
7. Move secrets and signing keys into secure configuration.
8. Add unit and integration tests.

---

## Educational warnings

This project is excellent for learning, but a few parts are intentionally simplified:

- the JWT signing key is hard-coded for development/demo purposes
- the services use `EnsureCreated()` instead of production-grade migrations
- there is no API documentation UI yet
- there is no centralized logging, tracing, or service discovery

That is normal for a classroom project. The goal is to understand the basics first.

---

## License

This repository is intended for educational use.
