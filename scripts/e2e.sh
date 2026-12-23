#!/usr/bin/env bash
# Browser end-to-end tests: the whole stack started from the Aspire AppHost (Postgres, API, BFF and
# the Angular dev server), driven by Playwright's Chromium. Needs Docker, Node and the
# Aspire CLI (https://aspire.dev); the tests download Chromium on their first local run.
# Usage: scripts/e2e.sh   (CONFIGURATION=Debug scripts/e2e.sh to reuse a Debug build)
set -euo pipefail
cd "$(dirname "$0")/.."
configuration="${CONFIGURATION:-Release}"
project=ui/tests/EndToEnd.Tests/EndToEnd.Tests.csproj

# The AppHost runs `npm install` before starting Angular. In CI, or with no packages yet, install from
# the lock file first, so that install has nothing to change. Locally, node_modules stays as it is:
# `npm ci` would delete it under a running `ng serve`.
if [ "${CI:-}" = "true" ] || [ ! -d ui/web/node_modules ]; then
  (cd ui/web && npm ci)
fi

dotnet build "$project" -c "$configuration"

# CI: Chromium and the Linux libraries it needs (sudo on the runner).
if [ "${CI:-}" = "true" ]; then
  pwsh "ui/tests/EndToEnd.Tests/bin/$configuration/net10.0/playwright.ps1" install --with-deps chromium
fi

dotnet test "$project" --no-build -c "$configuration"
