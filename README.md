# SCM-4098 – Events Booking and Ticket Capacity System

## 1. Project Overview

This project implements an Events Booking System using two independent services:

- **BookingService (Service A):** Provides REST APIs for managing bookings, SOAP availability access, WebSocket notifications, and JWT-based authentication and authorization.
- **TicketCapacityService (Service B):** Manages ticket capacity and provides gRPC operations for checking availability, reserving tickets, and releasing tickets.

The services communicate through gRPC to ensure that booking operations correctly update ticket capacity.

## 2. Technologies Used

- .NET 10
- ASP.NET Core Web API
- REST API
- gRPC
- Protocol Buffers
- SOAP 1.1
- WebSockets
- JWT Authentication and Authorization
- Docker and Docker Compose
- Kubernetes
- PowerShell CI/CD Automation
- Git and GitHub

## 3. Project Structure

```text
SCM-4098/
│
├── BookingService/
│   ├── Controllers/
│   ├── Clients/
│   ├── Models/
│   ├── Services/
│   ├── Security/
│   ├── WebSockets/
│   ├── Protos/
│   └── Dockerfile
│
├── TicketCapacityService/
│   ├── Models/
│   ├── Services/
│   ├── Protos/
│   └── Dockerfile
│
├── config/
│   └── assignment-config.json
│
├── k8s/
│   ├── namespace.yaml
│   ├── booking.yaml
│   └── ticketcapacity.yaml
│
├── docker-compose.yml
├── deploy.ps1
└── SCM-4098.slnx
```

## 4. Business Rules

- Maximum of 3 tickets per booking.
- Each resource has an initial ticket capacity defined in the assignment configuration.
- A booking must not exceed the available capacity.
- Successful booking operations update the remaining capacity.
- Invalid operations must be rejected.

## 5. Initial Resource Configuration

| Resource ID | Initial Capacity |
|---|---:|
| 4098-R1 | 4118 |
| 4098-R2 | 4123 |
| 4098-R3 | 4128 |

## 6. Running the Project Locally

### Prerequisites

- .NET 10 SDK
- Docker Desktop
- Kubernetes enabled in Docker Desktop
- kubectl
- Git

### Run TicketCapacityService

```powershell
dotnet run --project TicketCapacityService
```

### Run BookingService

Open another terminal:

```powershell
dotnet run --project BookingService
```

The local development URLs are configured through the project's launch settings.

## 7. REST API

BookingService provides REST endpoints for:

- Retrieving bookings.
- Creating bookings.
- Updating bookings.
- Cancelling bookings.
- Checking resource availability.
- Authenticating users.

Swagger/OpenAPI is available in the Development environment when enabled by the application configuration.

## 8. gRPC Communication

BookingService communicates with TicketCapacityService using gRPC.

The gRPC service supports:

- Checking ticket availability.
- Reserving tickets.
- Releasing tickets.

The service contract is defined using Protocol Buffers.

## 9. SOAP Service

BookingService exposes a SOAP 1.1 endpoint for read-only availability queries.

WSDL endpoint:

```text
http://localhost:5192/AvailabilityService.svc?wsdl
```

Invalid resource identifiers return SOAP Fault responses.

## 10. WebSocket Notifications

The WebSocket endpoint is:

```text
/ws
```

Clients subscribe to resource updates by sending a resource ID.

Successful booking operations generate notifications containing:

- transactionId
- resourceId
- eventType
- remainingCapacity

## 11. Security

The project uses JWT authentication and role-based authorization.

- Valid JWT tokens are required for protected REST endpoints.
- WebSocket connections require a valid token.
- Admin users can update and delete bookings.
- Customer users cannot perform Admin-only operations.
- JWT configuration and demo credentials are supplied through runtime environment variables or secret storage.

Never commit actual passwords, JWT signing keys, or other secrets to GitHub.

## 12. Docker

Build and run both services using Docker Compose:

```powershell
docker compose build
docker compose up -d
```

Check running containers:

```powershell
docker compose ps
```

Stop the containers:

```powershell
docker compose down
```

## 13. Kubernetes

The project includes Kubernetes manifests for:

- Namespace creation.
- TicketCapacityService Deployment and Service.
- BookingService Deployment and Service.
- Runtime configuration and secret references.

Apply the manifests:

```powershell
kubectl apply -f .\k8s\namespace.yaml
kubectl apply -f .\k8s\ticketcapacity.yaml
kubectl apply -f .\k8s\booking.yaml
```

Check the Pods:

```powershell
kubectl get pods -n scm-4098
```

Check the Services:

```powershell
kubectl get services -n scm-4098
```

## 14. CI/CD Automation

The project includes a PowerShell automation script:

```powershell
.\deploy.ps1
```

The script performs the following steps:

1. Builds the .NET solution.
2. Runs the available automated tests.
3. Builds Docker images.
4. Tags and verifies Docker images.
5. Applies Kubernetes manifests.
6. Restarts Kubernetes deployments.
7. Verifies deployment rollouts.

The pipeline stops when a checked command fails.

## 15. GitHub Repository

Source code and project configuration:

https://github.com/sondoswahib/SCM-4098

## 16. Notes

- Configure required environment variables and Kubernetes Secrets before deployment.
- Do not commit real credentials or signing keys.
- Run the services using the documented local or containerized setup.
- Verify the required tests and deployment status before submission.
