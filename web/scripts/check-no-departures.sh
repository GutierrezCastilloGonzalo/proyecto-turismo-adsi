#!/bin/bash
# Falla si existe la app departures o referencias manuales (excluye generados api-types/api-schema/resource-actions)
! ls src/app/\(dashboard\)/departures >/dev/null 2>&1 || { echo "FAIL: departures app exists"; exit 1; }
grep -rn "TourDeparture\|useDepartureManifest\|departure-manifest" src/ --include="*.ts" --include="*.tsx" | grep -v "api-types\|api-schema\|resource-actions" && { echo "FAIL: departures references found"; exit 1; }
echo "OK: no departures app"
