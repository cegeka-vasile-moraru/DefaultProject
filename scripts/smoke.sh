#!/usr/bin/env bash
# The whole stack in containers, as docker-compose.yml builds it: Postgres, API, BFF.
# Confirms a booking, rejects an invalid one, reads the first back, then tears everything down.
set -euo pipefail
cd "$(dirname "$0")/.."
base="http://localhost:8080/api"
trap 'docker compose down -v >/dev/null 2>&1' EXIT

docker compose up -d --build

for _ in $(seq 1 60); do
  [ "$(curl -s -o /dev/null -w '%{http_code}' "$base/identity")" = 200 ] && break
  sleep 2
done

expect() { # expect <name> <wanted status> <actual status>
  if [ "$2" = "$3" ]; then echo "ok   $1: $3"; else echo "FAIL $1: expected $2, got $3"; exit 1; fi
}

booking() { # booking <id> <startsAt> <endsAt>: prints the response body, then the status on the last line
  curl -s -w '\n%{http_code}' -X POST "$base/bookings" -H 'Content-Type: application/json' -d "{
    \"bookingId\": \"$1\", \"customerId\": \"11111111-1111-1111-1111-111111111111\",
    \"specialistId\": \"22222222-2222-2222-2222-222222222222\", \"serviceId\": \"33333333-3333-3333-3333-333333333333\",
    \"startsAt\": \"$2\", \"endsAt\": \"$3\" }"
}

expect "API up" 200 "$(curl -s -o /dev/null -w '%{http_code}' "$base/identity")"

id=aaaaaaaa-0000-4000-8000-000000000001
expect "valid booking" 201 "$(booking "$id" 2099-01-05T10:00:00Z 2099-01-05T10:30:00Z | tail -1)"
expect "read it back" 200 "$(curl -s -o /dev/null -w '%{http_code}' "$base/bookings/$id")"

# In the past and 10 hours long: two broken rules, both reported.
invalid="$(booking aaaaaaaa-0000-4000-8000-000000000002 2020-01-05T10:00:00Z 2020-01-05T20:00:00Z)"
expect "invalid booking" 400 "$(tail -1 <<<"$invalid")"
for code in Booking.StartsInThePast Booking.TimeSlot.TooLong; do
  grep -q "$code" <<<"$invalid" && echo "ok   reports $code" || { echo "FAIL missing $code"; exit 1; }
done

# The confirmation email went out through the Outbox (logging sender until a provider is chosen).
for _ in $(seq 1 10); do
  docker compose logs api 2>&1 | grep -q "Email to customer" && break
  sleep 1
done
docker compose logs api 2>&1 | grep -q "Email to customer" && echo "ok   confirmation email sent" \
  || { echo "FAIL no confirmation email in the API log"; exit 1; }
