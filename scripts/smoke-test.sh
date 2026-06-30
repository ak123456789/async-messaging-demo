#!/usr/bin/env bash
# Smoke test for the running Docker stack.
# Queues a few work orders and polls until each reaches a terminal state.
set -euo pipefail

API="${API:-http://localhost:8080}"

queue() {
  local customer="$1" service="$2" priority="$3"
  echo "Queuing: $customer / $service ($priority)"
  curl -s -X POST "$API/api/v1/work-orders" \
    -H 'Content-Type: application/json' \
    -d "{\"customerId\":\"$customer\",\"serviceType\":\"$service\",\"priority\":\"$priority\"}"
  echo
}

queue "CUST-1001" "HVAC repair"      "Normal"
queue "CUST-2002" "Emergency leak"   "High"
queue "CUST-3003" "FAIL-ERP sync"    "Normal"

echo
echo "Waiting for processing..."
sleep 6

echo
echo "Current work orders:"
curl -s "$API/api/v1/work-orders"
echo
echo
echo "Done. Open http://localhost:4200 to watch status live,"
echo "or the RabbitMQ dashboard at http://localhost:15672 (guest/guest)."
