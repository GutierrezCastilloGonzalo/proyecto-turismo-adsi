#!/bin/bash
! ls src/app/\(dashboard\)/booking-services >/dev/null 2>&1 || { echo "FAIL: booking-services app exists"; exit 1; }
grep -rn "booking-services\|BookingService\|useBookingServices\|bookingServicePermissions" src/ --include="*.ts" --include="*.tsx" | grep -v "api-types\|api-schema\|resource-actions" && { echo "FAIL: booking-services references found"; exit 1; }
echo "OK: no booking-services app"
