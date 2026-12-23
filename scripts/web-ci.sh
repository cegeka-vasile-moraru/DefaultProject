#!/usr/bin/env bash
# The Angular checks, exactly as CI runs them: ESLint, Prettier, build, unit tests. Needs Node.
# Usage: scripts/web-ci.sh
set -euo pipefail
cd "$(dirname "$0")/../ui/web"

# Locally, node_modules stays as it is: `npm ci` would delete it under a running `ng serve`.
if [ "${CI:-}" = "true" ] || [ ! -d node_modules ]; then
  npm ci
fi

# angular-eslint and typescript-eslint, template accessibility included. Fix with: npm run lint -- --fix
npm run lint
# Prettier also applies ui/web/.editorconfig (indent) and the root one (final newline, whitespace).
# Fix with: npm run format
npm run format:check
npm run build
npm test -- --watch=false
