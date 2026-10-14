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

Step 'Unity EditMode tests' {
    $version = (Select-String -Path client/ProjectSettings/ProjectVersion.txt -Pattern '^m_EditorVersion: (.+)$').Matches[0].Groups[1].Value
    $unity = $env:UNITY_PATH
    if (-not $unity) { $unity = "C:\Program Files\Unity\Hub\Editor\$version\Editor\Unity.exe" }
    if (-not (Test-Path $unity)) { throw "Unity $version not found. Install it with Unity Hub or set UNITY_PATH." }
    New-Item -ItemType Directory -Force ci/results | Out-Null
    # Fails if the project is open in the Unity Editor. Close it first.
    # Start-Process joins arguments with spaces, so paths are quoted for folders like "C:\Users\First Last".
    $process = Start-Process -FilePath $unity -Wait -PassThru -ArgumentList @(
        '-batchmode', '-nographics', '-projectPath', "`"$PWD/client`"", '-runTests', '-testPlatform', 'EditMode',
        '-testResults', "`"$PWD/ci/results/editmode.xml`"", '-logFile', "`"$PWD/ci/results/unity.log`"")
    $global:LASTEXITCODE = $process.ExitCode
    if ($LASTEXITCODE -ne 0) { Write-Host 'EditMode tests failed. See ci/results/editmode.xml and ci/results/unity.log' }
}

Write-Host "`nCI passed."
