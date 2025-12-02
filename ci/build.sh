#!/usr/bin/env bash
# Mirrors the TeamCity build configuration "PenaltyPals :: Main".
# A build is only promoted when every step passes. Run from anywhere: ./ci/build.sh
set -euo pipefail
cd "$(dirname "$0")/.."

step() { printf '\n==> %s\n' "$1"; }

step "Build backend and tools"
dotnet build backend/PenaltyPals.slnx -c Release

step "Backend tests"
dotnet test backend/PenaltyPals.slnx -c Release --no-build

step "Validate title data"
dotnet run --project tools/content-validator -c Release --no-build -- backend/title-data

printf '\nCI passed.\n'
