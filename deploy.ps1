
$ErrorActionPreference = "Stop"

function Check-ExitCode($Step) {
    if ($LASTEXITCODE -ne 0) {
        throw "$Step failed. Pipeline stopped."
    }
}

Write-Host "Starting SCM-4098 CI/CD Pipeline..."

# 1. Build solution
Write-Host "Building solution..."
dotnet build .\SCM-4098.slnx -c Release
Check-ExitCode "Build"

# 2. Run tests
Write-Host "Running tests..."
dotnet test .\SCM-4098.slnx -c Release --no-build
Check-ExitCode "Tests"

# 3. Build Docker images
Write-Host "Building Docker images..."
docker compose build
Check-ExitCode "Docker build"

# 4. Tag images
Write-Host "Tagging Docker images..."

docker tag scm-4098-bookingservice:latest scm-4098-bookingservice:4098
Check-ExitCode "Booking image tagging"

docker tag scm-4098-ticketcapacityservice:latest scm-4098-ticketcapacityservice:4098
Check-ExitCode "Ticket capacity image tagging"

# 5. Verify images
Write-Host "Verifying Docker images..."

docker image inspect scm-4098-bookingservice:4098
Check-ExitCode "Booking image verification"

docker image inspect scm-4098-ticketcapacityservice:4098
Check-ExitCode "Ticket capacity image verification"

Write-Host "Both Docker images are ready!"
# 6. Restart deployments
Write-Host "Restarting deployments..."
kubectl rollout restart deployment/ticketcapacityservice -n scm-4098
Check-ExitCode "Ticket capacity restart"

kubectl rollout restart deployment/bookingservice -n scm-4098
Check-ExitCode "Booking restart"

# 7. Verify rollout
kubectl rollout status deployment/ticketcapacityservice -n scm-4098
Check-ExitCode "Ticket capacity rollout"

kubectl rollout status deployment/bookingservice -n scm-4098
Check-ExitCode "Booking rollout"

Write-Host "CI/CD Pipeline completed successfully!"
