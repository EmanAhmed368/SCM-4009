
## Build and Test

Run the following commands from the repository root on Ubuntu:

```bash
dotnet restore SCM-4009.slnx
dotnet build SCM-4009.slnx -c Release
dotnet test SCM-4009.slnx
```

The xUnit test project contains 15 test cases covering credit initialization, reservation, validation, insufficient capacity, reservation updates, and release behavior.

## Local Docker Deployment

Docker Engine and Docker Compose are installed on the Ubuntu VMware virtual machine.

Run from the repository root:

```bash
docker compose config --quiet
docker compose build
docker compose up -d
docker compose ps
```

## Kubernetes Deployment

The Kubernetes manifests are located in the `k8s` directory.

The deployment uses:
- Namespace: `scm-4009`
- RentalService Deployment and Service.
- RentalCreditsService Deployment and Service.
- Kubernetes Secret: `rental-jwt-secret`.

Apply the manifests on Ubuntu:

```bash
sudo microk8s kubectl apply -f k8s/namespace.yaml
sudo microk8s kubectl apply -f k8s/rental-credits-service.yaml
sudo microk8s kubectl apply -f k8s/rental-service.yaml
sudo microk8s kubectl get pods,services -n scm-4009
```

For local API testing from Windows, use Kubernetes port forwarding on Ubuntu:

```bash
sudo microk8s kubectl port-forward --address 0.0.0.0 service/rental-service 5047:8080 -n scm-4009
```

Access the API using the Ubuntu VM IP address on port `5047`.

## API and Service Endpoints

- Authentication: `POST /api/auth/login`
- Rental collection: `/api/rentals`
- Rental item: `/api/rentals/{id}`
- SOAP service: `/RentalService.svc`
- SOAP WSDL: `/RentalService.svc?wsdl`
- WebSocket: `/ws`
- gRPC: Internal RentalCreditsService endpoint.

REST endpoints require JWT authentication. Rental updates and deletions require the Admin role. WebSocket connections also require a valid JWT.

## Workstation and Virtualization Setup

The project development environment was divided between the Windows host machine and an Ubuntu virtual machine running on VMware Workstation.

### 1. Windows Host Machine
Windows was used for:
- Writing and editing the source code.
- Managing the project files and GitHub repository.
- Testing REST APIs using Postman.
- Managing the development workflow.

### 2. Ubuntu Virtual Machine (VMware Guest)
Ubuntu was used for:
- Running Docker Engine and Docker Compose.
- Building and running the microservice containers.
- Hosting the local Kubernetes cluster using MicroK8s.
- Executing the CI/CD deployment script.
- Managing Kubernetes Deployments, Services, and Secrets.

### 3. Microservices Responsibilities
The application is separated into two independently deployed services:

- **RentalService:** Responsible for rental transactions and exposes REST, SOAP 1.1, and WebSocket interfaces.
- **RentalCreditsService:** Responsible for resource credit management and exposes the gRPC interface.

RentalService communicates with RentalCreditsService through gRPC using Kubernetes internal service discovery.

The Windows host accesses the deployed RentalService through Kubernetes port forwarding to the Ubuntu virtual machine.

## CI/CD Automation

The project includes a manually triggered automation script:

```bash
chmod +x scripts/deploy.sh
./scripts/deploy.sh
```

The script restores dependencies, builds the solution, runs automated tests, validates Docker Compose, builds Docker images, imports images into MicroK8s, applies Kubernetes configuration, and waits for deployment rollout completion.

Execution logs are generated in the `logs` directory.

## External Code and Dependencies

The project uses dependencies referenced in its project files, including gRPC, SoapCore, and xUnit. No external application source files are required to run the project.