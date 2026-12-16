#!/usr/bin/env bash
set -Eeuo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

mkdir -p logs test-results
LOG_FILE="$ROOT/logs/ci-cd-$(date +%Y%m%d-%H%M%S).log"
exec > >(tee -a "$LOG_FILE") 2>&1

echo "===== SCM-4009 CI/CD started: $(date) ====="

if [[ ! -f .env ]]; then
    echo "ERROR: .env file is missing."
    exit 1
fi

echo "Step 1: Checking required tools..."
command -v dotnet
command -v docker
sudo microk8s status --wait-ready

echo "Step 2: Restoring dependencies..."
dotnet restore SCM-4009.slnx

echo "Step 3: Building solution..."
dotnet build SCM-4009.slnx -c Release --no-restore

echo "Step 4: Running automated tests..."
dotnet test SCM-4009.slnx -c Release --no-build \
    --logger "trx;LogFileName=SCM4009-CI.trx" \
    --results-directory "$ROOT/test-results"

echo "Step 5: Validating Docker Compose..."
docker compose config --quiet

echo "Step 6: Building Docker images..."
docker compose build

echo "Step 7: Importing images into MicroK8s..."
IMAGE_ARCHIVE="/tmp/scm-4009-images.tar"

docker save \
    scm-4009-rental-credits-service:v1 \
    scm-4009-rental-service:v1 \
    -o "$IMAGE_ARCHIVE"

sudo microk8s images import "$IMAGE_ARCHIVE"
rm -f "$IMAGE_ARCHIVE"

echo "Step 8: Applying Kubernetes namespace and secret..."
sudo microk8s kubectl apply -f k8s/namespace.yaml

sudo microk8s kubectl create secret generic rental-jwt-secret \
    --namespace scm-4009 \
    --from-env-file=.env \
    --dry-run=client -o yaml | sudo microk8s kubectl apply -f -

echo "Step 9: Deploying services..."
sudo microk8s kubectl apply -f k8s/rental-credits-service.yaml
sudo microk8s kubectl apply -f k8s/rental-service.yaml

echo "Step 10: Restarting deployments to use the new images..."
sudo microk8s kubectl rollout restart deployment/rental-credits-service -n scm-4009
sudo microk8s kubectl rollout restart deployment/rental-service -n scm-4009

echo "Step 11: Waiting for deployments..."
sudo microk8s kubectl rollout status deployment/rental-credits-service -n scm-4009 --timeout=180s
sudo microk8s kubectl rollout status deployment/rental-service -n scm-4009 --timeout=180s

echo "Step 12: Deployment status..."
sudo microk8s kubectl get pods,services -n scm-4009

echo "===== CI/CD SUCCESS: $(date) ====="
echo "Execution log: $LOG_FILE"
echo "Test reports: $ROOT/test-results"
