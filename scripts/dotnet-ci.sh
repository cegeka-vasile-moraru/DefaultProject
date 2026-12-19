#!/usr/bin/env bash
# The .NET checks, exactly as CI runs them: locked restore, format, build, tests, EF model.
# Usage: scripts/dotnet-ci.sh   (CONFIGURATION=Debug scripts/dotnet-ci.sh to reuse a Debug build)
set -euo pipefail
cd "$(dirname "$0")/.."
configuration="${CONFIGURATION:-Release}"

# Locked mode (Directory.Build.props, CI=true): fails on a stale packages.lock.json.
# After changing a package or project reference, refresh the lock files with: dotnet restore --force-evaluate
CI=true dotnet restore Csiusa.slnx
dotnet tool restore

# Style, import order and whitespace. Fix with: dotnet format Csiusa.slnx
dotnet format Csiusa.slnx --verify-no-changes --no-restore
dotnet build Csiusa.slnx --no-restore -c "$configuration"
# Api.Tests start a Postgres container through Testcontainers, so Docker must be running.
# The browser end-to-end tests need Node, Chromium and the Aspire CLI too: scripts/e2e.sh runs them.
# Skipped by namespace, so a new test class there is skipped without remembering a trait.
dotnet test Csiusa.slnx --no-build -c "$configuration" --filter "FullyQualifiedName!~Csiusa.EndToEnd.Tests"

# Every module DbContext matches its last migration. Fix with: dotnet ef migrations add <Name> (see the module's DAL/).
for migrations in api/src/Modules/*/*.Infra/DAL/Migrations; do
  [ -d "$migrations" ] || continue
  project="${migrations%/DAL/Migrations}"
  echo "EF model: $project"
  # --configuration, not -c: in dotnet ef, -c is --context.
  dotnet ef migrations has-pending-model-changes --no-build --configuration "$configuration" \
    --project "$project" --startup-project api/src/Api
done
