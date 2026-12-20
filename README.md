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
- xUnit
- Moq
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
├── SCM4098.Tests/
│   ├── BookingsControllerTests.cs
│   ├── CapacityManagerTests.cs
│   ├── SoapServiceTests.cs
│   ├── WebSocketTests.cs
│   └── UnitTest1.cs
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
├── SCM-4098.slnx
└── README.md
```

## 4. Business Rules

- Maximum of 3 tickets per booking.
- Each resource has an initial ticket capacity defined in the assignment configuration.
- A booking must not exceed the available capacity.
- Successful booking operations update the remaining capacity.
- Invalid operations must be rejected.
- Each reservation is identified by a unique reservation ID.
- A reservation cannot release more tickets than it has reserved.
- A reservation cannot be released more than once.
- Failed operations must not modify the available capacity.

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

Reservation IDs are passed through gRPC requests to identify individual reservations and prevent duplicate releases.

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

The service sends subscription acknowledgements and error responses when applicable.

## 11. Security

The project uses JWT authentication and role-based authorization.

- Valid JWT tokens are required for protected REST endpoints.
- WebSocket connections require a valid token.
- Admin users can update and delete bookings.
- Customer users cannot perform Admin-only operations.
- JWT configuration and demo credentials are supplied through runtime environment variables or secret storage.

Never commit actual passwords, JWT signing keys, or other secrets to GitHub.

## 12. Automated Testing

The project includes an automated test project:

```text
SCM4098.Tests
```

The tests use:

- xUnit
- Moq

### Run the tests

```powershell
dotnet test .\SCM-4098.slnx
```

### Test Coverage

The automated tests cover:

- BookingStore operations.
- Capacity availability.
- Successful and rejected ticket reservations.
- Invalid quantities and unknown resources.
- Ticket release validation.
- Prevention of duplicate reservation releases.
- Booking creation and validation.
- Booking updates and cancellation.
- Insufficient capacity and gRPC failures.
- SOAP availability responses and SOAP Faults.
- WebSocket notification broadcasting.

### Latest Test Results

| Result | Count |
|---|---:|
| Total Tests | 34 |
| Passed | 34 |
| Failed | 0 |
| Skipped | 0 |

All 34 automated tests passed successfully.

## 13. Docker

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

## 14. Kubernetes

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

The Kubernetes deployment supports pod replacement and rolling restart demonstrations.

## 15. CI/CD Automation

The project includes a PowerShell automation script:

```powershell
.\deploy.ps1
```

The script performs the following steps:

1. Builds the .NET solution.
2. Runs the automated tests.
3. Builds Docker images.
4. Tags and verifies Docker images.
5. Applies Kubernetes manifests.
6. Restarts Kubernetes deployments.
7. Verifies deployment rollouts.

The script checks command results and stops when a required step fails.

This is a local PowerShell-based automation workflow.

## 16. GitHub Repository

Source code and project configuration:

https://github.com/sondoswahib/SCM-4098

## 17. Notes

- Configure required environment variables and Kubernetes Secrets before deployment.
- Do not commit real credentials or signing keys.
- Run the services using the documented local or containerized setup.
- Run the automated tests before deployment.
- Verify deployment status and application behavior before submission.
