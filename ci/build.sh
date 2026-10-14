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

step "Unity EditMode tests"
UNITY_VERSION="$(sed -n 's/^m_EditorVersion: //p' client/ProjectSettings/ProjectVersion.txt)"
UNITY="${UNITY_PATH:-}"
if [ -z "$UNITY" ]; then
  for candidate in \
    "/Applications/Unity/Hub/Editor/$UNITY_VERSION/Unity.app/Contents/MacOS/Unity" \
    "$HOME/Unity/Hub/Editor/$UNITY_VERSION/Editor/Unity"; do
    if [ -x "$candidate" ]; then UNITY="$candidate"; break; fi
  done
fi
if [ ! -x "$UNITY" ]; then
  echo "Unity $UNITY_VERSION not found. Install it with Unity Hub or set UNITY_PATH."
  exit 1
fi
mkdir -p ci/results
# Fails if the project is open in the Unity Editor. Close it first.
"$UNITY" -batchmode -nographics -projectPath client -runTests -testPlatform EditMode \
  -testResults "$PWD/ci/results/editmode.xml" -logFile ci/results/unity.log \
  || { echo "EditMode tests failed. See ci/results/editmode.xml and ci/results/unity.log"; exit 1; }

printf '\nCI passed.\n'
