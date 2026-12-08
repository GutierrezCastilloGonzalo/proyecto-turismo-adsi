#!/usr/bin/env bash
# Gate sin deps: falla si reaparecen links de navegación a rutas legacy top-level.
# Canónico: /users/roles y /suppliers/categories.
# Legacy prohibido: "/roles..." y "/supplier-categories..." (cualquier sufijo).
# Solo cuenta como link si la línea usa un sink de navegación
# (href, redirect, push, replace, pathname, pattern, listHref, router, Link).
# Se ignoran líneas de comentario/doc y los shims legacy
# (path con "redirect" o bajo src/app/(dashboard)/roles/).
set -euo pipefail

ROOT="$(cd "$(dirname "${BASH_SOURCE[0]}")/.." && pwd)"
cd "$ROOT"

matches=$(grep -rn --include='*.ts' --include='*.tsx' \
  -e '"/roles' \
  -e "'/roles" \
  -e '`/roles' \
  -e '"/supplier-categories' \
  -e "'/supplier-categories" \
  -e '`/supplier-categories' \
  src || true)

if [ -z "$matches" ]; then
  echo "OK: no legacy route links."
  exit 0
fi

# Solo sinks de navegación reales.
with_sink=$(printf '%s\n' "$matches" | grep -E 'href|Href|redirect|push|replace|pathname|pattern|listHref|router|<Link|to=' || true)

if [ -z "$with_sink" ]; then
  echo "OK: no legacy route links."
  exit 0
fi

# Fuera líneas de comentario/doc ("file:línea:" + contenido que abre con *, //, /*, #).
no_comments=$(printf '%s\n' "$with_sink" | grep -v -E '^[^:]+:[0-9]+:\s*(\*|//|/\*|#)' || true)

if [ -z "$no_comments" ]; then
  echo "OK: no legacy route links."
  exit 0
fi

# Fuera shims legacy permitidos (solo por path de archivo, antes del primer ":línea:").
# Fuera shims legacy permitidos (por path de archivo).
filtered=$(printf '%s\n' "$no_comments" | grep -v -E '^[^:]*redirect' | grep -v -E '^src/app/\(dashboard\)/roles/' | grep -v -E '^src/app/\(dashboard\)/supplier-categories/' || true)

if [ -n "$filtered" ]; then
  echo "ERROR: links a rutas legacy fuera de shims permitidos:" >&2
  printf '%s\n' "$filtered" >&2
  exit 1
fi

echo "OK: no legacy route links."
