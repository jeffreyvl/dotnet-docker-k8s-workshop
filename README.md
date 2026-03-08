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

### 1a - Docker run


### 1b — Kubernetes: Deploy and scale to 5 pods (Rancher Desktop)

The `k8s/` folder in this project contains two manifests that deploy the same image to Kubernetes so you can see **container isolation** and **scaling** in action with the simple `/whoami` endpoint.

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

### 2b — Docker Compose

### 2c — Inspect the custom bridge network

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

### 3b — Create the Kubernetes Secret

### 3c — Deploy to Kubernetes

### 3d — Demonstrate Secrets

### 3e — Observe Self-healing

### 3f — Cleanup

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
