# DotNetDockerWorkshop

A hands-on, 3-stage workshop that takes a .NET 10 developer from zero Docker knowledge to deploying containerised microservices on Kubernetes with Rancher Desktop.

---

## Prerequisites

| Tool | Version | Notes |
|---|---|---|
| .NET SDK | 10.0+ | `dotnet --version` |
| Docker Desktop **or** Rancher Desktop | latest | Rancher Desktop required for Stage 3 |
| `kubectl` | 1.28+ | bundled with Rancher Desktop |

---

## Solution Structure

```
DotNetDockerWorkshop/
├── DotNetDockerWorkshop.slnx
├── README.md
├── Workshop.BasicApi/            ← Stage 1
│   ├── Program.cs
│   ├── Workshop.BasicApi.csproj
│   ├── Dockerfile                ← single-stage (SDK image)
│   └── k8s/
│       ├── deployment.yaml       ← 3 replicas, scales to 5 for scaling demo
│       └── service.yaml          ← LoadBalancer on :8080
├── Workshop.DataApi/             ← Stage 2
│   ├── Program.cs
│   ├── appsettings.json
│   ├── Workshop.DataApi.csproj
│   ├── Dockerfile                ← multi-stage (SDK → ASP.NET runtime)
│   └── docker-compose.yml        ← Stage 2 orchestration (API + SQL Server)
└── Workshop.SecureApi/           ← Stage 3
    ├── Program.cs
    ├── Workshop.SecureApi.csproj
    ├── Dockerfile                ← multi-stage, non-root user
    └── k8s/
        ├── deployment.yaml       ← 3 replicas of SecureApi
        ├── service.yaml          ← LoadBalancer on :80
        └── secret.yaml           ← VAULT_TOKEN template
```

---

## Demo 1: Who Am I? (`Workshop.BasicApi`)

**Goal:** Understand `docker build`, `docker run`, port mapping, and a first taste of Kubernetes scaling.

### What it does

Exposes a single endpoint that returns the container's hostname (machine name):

```
GET /whoami
→ { "machineName": "a3f1b2c9d4e5", "timestamp": "..." }
```

### Lab Commands

```bash
# 1. Navigate to the project
cd Workshop.BasicApi

# 2. Build the Docker image
#    -t  tags the image as  workshop/basic-api:v1
#    .   uses the Dockerfile in the current directory
docker build -t workshop/basic-api:v1 .

# 3. Verify the image was created
docker images workshop/basic-api

# 4. Run the container
#    -d            run in detached (background) mode
#    -p 8080:8080  map host port 8080 → container port 8080
#    --name        give the container a friendly name
docker run -d -p 8080:8080 --name basic-api workshop/basic-api:v1

# 5. Test the endpoint
curl http://localhost:8080/whoami

# 6. Explore the running container
docker logs basic-api
docker exec -it basic-api sh

    # See where your app is
    ls /app

    # Check environment variables
    env

    # See running processes
    ps aux

    # Exit the container shell
    exit

# See all containers including stopped ones
docker ps -a
docker ps -a --format "table {{.ID}}\t{{.Names}}"

# 7. Stop and remove the container
docker stop basic-api && docker rm basic-api
```

### 1b — Kubernetes: Deploy and scale to 5 pods (Rancher Desktop)

The `k8s/` folder in this project contains two manifests that deploy the same image to Kubernetes so you can see **container isolation** and **scaling** in action with the simple `/whoami` endpoint.

```bash
cd Workshop.BasicApi/k8s

# Load the image into Rancher Desktop's containerd node
# (skip if using Docker Desktop with Kubernetes enabled)
docker save workshop/basic-api:v1 | nerdctl --namespace=k8s.io image load

# Deploy 3 replicas + the LoadBalancer service
# kubectl apply -f . applies ALL .yaml files in the current directory:
#   deployment.yaml  → creates the basic-api-deployment (3 pods)
#   service.yaml     → creates the basic-api-service (LoadBalancer on :8080)
kubectl apply -f .

# Watch the 3 pods become Ready
kubectl get pods -w

# Test — machineName changes between requests as the load balancer distributes traffic
curl http://localhost:8080/whoami
curl http://localhost:8080/whoami
curl http://localhost:8080/whoami

# Scale up to 5 replicas — watch new pods spin up instantly
kubectl scale deployment basic-api-deployment --replicas=5
kubectl get pods -w

# Refresh again — now 5 different pod IDs may appear
curl http://localhost:8080/whoami

# Scale back down and clean up
kubectl scale deployment basic-api-deployment --replicas=3
# kubectl delete -f . removes all resources defined by the .yaml files in this directory
kubectl delete -f .

# Remove the image (don't do this yet)
docker rmi workshop/basic-api:v1
```

### Key Takeaways

- The SDK image (`mcr.microsoft.com/dotnet/sdk:10.0`) is intentionally used as the **final** runner here to illustrate **why** multi-stage builds matter (see Stage 2).
- Each container gets a unique hostname — this is the foundation of container isolation.
- Port mapping (`-p host:container`) is how the outside world reaches a container.
- **Kubernetes scaling** with `kubectl scale` lets you go from 3 to 5 pods in seconds. Each hit to `/whoami` may return a different `machineName` — proof that traffic is spread across multiple pods.

---

## Demo 2: API + SQL Server (`Workshop.DataApi`)

**Goal:** Understand multi-stage builds, environment variables, networking, and multi-container orchestration with Docker Compose.

### What it does

Exposes a health endpoint that opens a real SQL Server connection and returns the server version:

```
GET /status
→ { "status": "Connected", "database": "WorkshopDb", "serverVersion": "...", "timestamp": "..." }
```

### 2a — Multi-stage build deep-dive

```bash
cd Workshop.DataApi

# Build and observe the image size difference
docker build -t workshop/data-api:v1 .
docker images | grep workshop
# workshop/basic-api   v1   ~900 MB  ← full SDK
# workshop/data-api    v1   ~230 MB  ← only ASP.NET runtime
```

### 2b — Docker Compose

```bash
# Still inside Workshop.DataApi — docker-compose.yml lives here
docker compose up --build

# Or run in background
docker compose up -d --build

# Watch container startup
docker compose ps
docker compose logs -f data-api

docker compose exec -it data-api sh

    # See where your app is
    ls /app

    # Check environment variables
    env

    # See running processes
    ps aux

    # Exit the container shell
    exit

# Test the /status endpoint (SQL Server takes ~20 s to be ready)
curl http://localhost:8081/status

# Tear down (add -v to also delete the SQL Server data volume)
docker compose down
docker compose down -v
```

### 2c — Inspect the custom bridge network

```bash
# List networks
docker network ls

# Inspect the workshop network to see connected containers and their IPs
docker network inspect workshop-net
```

### Key Takeaways

- **Multi-stage builds** keep production images lean — the `SDK` stage compiles the app, the `aspnet` stage only carries the published output.
- **docker-compose services** find each other by **service name** (`sqlserver`) via Docker's embedded DNS — no IP addresses needed.
- **Environment variables** (`ConnectionStrings__SqlServer`) override `appsettings.json` at runtime using ASP.NET Core's double-underscore convention for nested keys.
- **Health checks** (`depends_on` with `condition: service_healthy`) prevent the API from starting before SQL Server is actually ready.

---

## Demo 3: K8s Secrets (`Workshop.SecureApi`)

**Goal:** Understand Kubernetes Secrets, Deployments, Services, and self-healing with Rancher Desktop.

### What it does

Exposes two endpoints:

```
GET /healthz
→ 200 OK  (used by Kubernetes liveness and readiness probes)

GET /secret
→ { "message": "Secret successfully retrieved.", "vaultToken": "...", "machineName": "...", "timestamp": "..." }
```

### 3a — Build and load the image into Rancher Desktop

```bash
cd Workshop.SecureApi

# Build the image
docker build -t workshop/secure-api:v1 .

# Rancher Desktop uses containerd - import the image into the k8s node
# (skip if using Docker Desktop with Kubernetes enabled)
docker save workshop/secure-api:v1 | nerdctl --namespace=k8s.io image load
```

### 3b — Create the Kubernetes Secret

```bash
cd k8s

# Generate a base64-encoded token value
#   Linux/Mac:
echo -n "my-super-secret-token" | base64
#   PowerShell:
[Convert]::ToBase64String([Text.Encoding]::UTF8.GetBytes("my-super-secret-token"))

# Edit secret.yaml and replace the VAULT_TOKEN value with your base64 output,
# then apply:
kubectl apply -f secret.yaml

# Verify (shows the base64-encoded value)
kubectl get secret vault-secret -o yaml

# Decode to confirm the raw value
#   Linux/Mac:
kubectl get secret vault-secret -o jsonpath="{.data.VAULT_TOKEN}" | base64 --decode
#   PowerShell:
$encoded = kubectl get secret vault-secret -o jsonpath="{.data.VAULT_TOKEN}"
[Text.Encoding]::UTF8.GetString([Convert]::FromBase64String($encoded))

# Remove a specific secret
kubectl delete secret vault-secret

# Or remove using the yaml file
kubectl delete -f secret.yaml

# Verify it's gone
kubectl get secrets
```

### 3c — Deploy to Kubernetes

```bash
# Apply all manifests — kubectl apply -f . picks up ALL .yaml files in the current directory:
#   secret.yaml      → creates the vault-secret (already applied in 3b, this is idempotent)
#   deployment.yaml  → creates the secure-api-deployment (3 pods)
#   service.yaml     → creates the secure-api-service (LoadBalancer on :80)
kubectl apply -f .

# Watch the 3 pods come up
kubectl get pods -w

# Check the service
kubectl get svc secure-api-service
```

### 3d — Demonstrate Secrets

```bash
# Call /secret — VAULT_TOKEN is injected by Kubernetes, never hard-coded
curl http://localhost:8080/secret

# Each pod returns the same token but a different machineName
curl http://localhost:8080/secret
curl http://localhost:8080/secret
```

### 3e — Observe Self-healing

```bash
# List running pods
kubectl get pods

# Delete one pod — Kubernetes will immediately schedule a replacement
kubectl delete pod <pod-name-from-above>

# Watch the replacement spin up
kubectl get pods -w
```

### 3f — Cleanup

```bash
# Remove all resources created by the manifests
kubectl delete -f .
```

### Key Takeaways

- **Kubernetes Secrets** keep sensitive values out of `Dockerfile` and application code. The `envFrom.secretRef` pattern injects all keys from the Secret as environment variables into every pod.
- **Kubernetes Deployments** declare *desired state*. The controller loop continuously reconciles reality with that state — if a pod crashes, Kubernetes replaces it automatically (self-healing).
- **LoadBalancer Services** are the bridge between external traffic and a set of replica pods. The `selector` field ties the Service to the Deployment.
- **`imagePullPolicy: IfNotPresent`** tells Kubernetes to use a locally loaded image instead of trying to pull from a remote registry — essential when iterating locally with Rancher Desktop.

---

## Quick Reference

| Goal | Command |
|---|---|
| Build an image | `docker build -t <name>:<tag> <path>` |
| Run a container | `docker run -d -p <host>:<ctr> <image>` |
| Tag an image | `docker tag <src> <registry>/<name>:<tag>` |
| Push an image | `docker push <registry>/<name>:<tag>` |
| Start Compose stack | `docker compose up -d --build` |
| Stop Compose stack | `docker compose down` |
| Apply K8s manifests | `kubectl apply -f <file or dir>` |
| Delete K8s manifests | `kubectl delete -f <file or dir>` |
| Watch pods | `kubectl get pods -w` |
| View pod logs | `kubectl logs <pod-name> -f` |
| Exec into pod | `kubectl exec -it <pod-name> -- sh` |
