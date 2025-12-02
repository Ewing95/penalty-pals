# Mirrors the TeamCity build configuration "PenaltyPals :: Main".
# A build is only promoted when every step passes. Run from anywhere: ./ci/build.ps1
$ErrorActionPreference = 'Stop'
Set-Location (Join-Path $PSScriptRoot '..')

function Step([string]$name, [scriptblock]$run) {
    Write-Host "`n==> $name"
    & $run
    if ($LASTEXITCODE -ne 0) { throw "Step failed: $name" }
}

Step 'Build backend and tools' { dotnet build backend/PenaltyPals.slnx -c Release }
Step 'Backend tests' { dotnet test backend/PenaltyPals.slnx -c Release --no-build }
Step 'Validate title data' { dotnet run --project tools/content-validator -c Release --no-build -- backend/title-data }

Write-Host "`nCI passed."
