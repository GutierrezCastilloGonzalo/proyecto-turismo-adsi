#!/usr/bin/env bash
# Gate sin deps: falla si el banner pierde el estado de error
# o si el form vuelve a fecha UTC en vez de día local Lima.
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

fail=0

if ! grep -q "isError" "src/app/(dashboard)/exchange-rates/_components/exchange-rate-latest-banner.tsx"; then
  echo "ERROR: banner perdió el estado isError." >&2
  fail=1
fi

if ! grep -q "todayLocalISO" "src/app/(dashboard)/exchange-rates/_components/exchange-rate-form.tsx"; then
  echo "ERROR: form volvió a UTC (falta todayLocalISO)." >&2
  fail=1
fi

if [ "$fail" -ne 0 ]; then
  exit 1
fi

echo "OK: FX guards present."
