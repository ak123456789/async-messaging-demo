# Asynchronous Messaging / Message Queue Demo

A production-style sample for this integration pattern:

```text
Work Order System → Queue → Integration Service → ERP / Billing System
```

A technician creates a work order. The Work Order API drops a message on a queue
and returns **immediately** — it does not wait for ERP, billing, reporting, or
notifications. The Integration Service consumes the message later, fans the work
out to the downstream subsystems, and publishes a status event that flows back to
the API. This is the right pattern when you need **reliability, decoupling, high
volume, or processing that does not need an immediate response**.

## What is included

- **Angular 18 standalone client** that queues work orders and shows their status
  moving from Queued → Processing → Completed/Failed in real time.
- **.NET 8 Work Order API** (producer) that validates input, publishes a
  `work-order.created` event, and returns `202 Accepted`.
- **.NET 8 Integration Service** (consumer/worker) that processes each message,
  simulates fan-out to ERP/Reporting/Notifications/Asset systems, and publishes a
  `work-order.processed` status event.
- **RabbitMQ** as the message broker, with durable queues, persistent messages,
  manual acknowledgements, and a **dead-letter queue** for poison messages.
- **Correlation IDs** carried end to end for tracing.
- **Automated tests** for the processing logic and a smoke-test script.
- **Docker Compose** and a GitHub Actions CI workflow.

> RabbitMQ stands in for a managed broker. The same shape applies to Azure Service
> Bus, IBM MQ, or Kafka — only the client library changes.

## Architecture

```text
Browser (Angular @ http://localhost:4200)
  └── POST /api/v1/work-orders
             │
             ▼
Work Order API (.NET @ http://localhost:8080)
  ├── validates input + attaches correlation ID
  ├── publishes "work-order.created" (persistent)  ──────────────┐
  └── returns 202 Accepted immediately                           │
                                                                 ▼
                                            RabbitMQ exchange "workorders"
                                                                 │
                                          queue: work-order-created
                                                                 │
                                                                 ▼
                                        Integration Service (.NET worker)
                                          ├── ERP / Reporting / Notifications / Assets
                                          ├── on failure → dead-letter queue
                                          └── publishes "work-order.processed"
                                                                 │
                                          queue: work-order-processed
                                                                 ▼
                                        Work Order API updates status
                                        (Angular polls and shows it)
```

## Quick start with Docker

Prerequisites: Docker Desktop and Docker Compose.

```bash
cp .env.example .env
docker compose up --build
```

Open **http://localhost:4200** and queue a work order. Watch its status change as
the Integration Service processes it.

You can also inspect the broker directly at the **RabbitMQ dashboard**
(http://localhost:15672, default `guest` / `guest`) to see the queues, message
rates, and the dead-letter queue.

Call the API directly if you prefer:

```bash
# Queue a work order (returns 202 immediately)
curl -X POST http://localhost:8080/api/v1/work-orders \
  -H 'Content-Type: application/json' \
  -d '{"customerId":"CUST-1001","serviceType":"HVAC repair","priority":"Normal"}'

# List work orders and their current status
curl http://localhost:8080/api/v1/work-orders
```

Stop the stack:

```bash
docker compose down --volumes
```

## Demo presets

| Service type        | Priority | Expected behavior                                              |
|---------------------|----------|----------------------------------------------------------------|
| `HVAC repair`       | Normal   | Processed after ~3s, status **Completed**, fanned out to all 4 subsystems |
| `Emergency leak`    | High     | Processed faster (~1s), status **Completed**                   |
| `FAIL-ERP sync`     | Normal   | ERP rejects it → status **Failed** and the message is **dead-lettered** |

Any service type containing `FAIL` triggers the failure path, so you can see both
the failure status in the UI and the message landing in the `work-order-dead`
queue in the RabbitMQ dashboard.

## Run tests

### Processing logic unit tests

```bash
dotnet test tests/IntegrationService.Tests/IntegrationService.Tests.csproj
```

### Browser build

```bash
cd src/AngularClient
npm install
npm run build
```

### Deployed smoke test

After `docker compose up --build` is healthy:

```bash
./scripts/smoke-test.sh
```

On Windows, run it through Git Bash/WSL, or use the `curl` commands above.

## API contract

### Queue a work order

```http
POST /api/v1/work-orders
Content-Type: application/json
X-Correlation-ID: optional-client-generated-id

{
  "customerId": "CUST-1001",
  "serviceType": "HVAC repair",
  "description": "No cooling from upstairs unit",
  "priority": "Normal"
}
```

Returns `202 Accepted`:

```json
{
  "workOrderId": "WO-1A2B3C4D",
  "status": "Queued",
  "correlationId": "...",
  "message": "Work order accepted and queued for processing."
}
```

### List work orders

```http
GET /api/v1/work-orders
```

Each item reports `status` (Queued, Processing, Completed, Failed), `processedBy`,
and timestamps.

## Local development without Docker

Prerequisites: .NET 8 SDK, Node.js 20+, and a local RabbitMQ
(`docker run -p 5672:5672 -p 15672:15672 rabbitmq:3.13-management`).

```bash
# Terminal 1 — broker
docker run -p 5672:5672 -p 15672:15672 rabbitmq:3.13-management

# Terminal 2 — Integration Service (consumer)
cd src/IntegrationService
dotnet run

# Terminal 3 — Work Order API (producer)
cd src/WorkOrderApi
dotnet run --urls http://localhost:8080

# Terminal 4 — Angular
cd src/AngularClient
npm install
npm start
```

Open **http://localhost:4200**. The dev server proxies `/api` to the API via
`proxy.conf.json`.

## Why asynchronous messaging

- **Decoupling** — the producer does not know or care who consumes the message.
  You can add reporting, notification, or analytics consumers without touching the
  Work Order API.
- **Reliability** — durable queues and persistent messages survive restarts;
  manual acks mean a message is only removed once it is successfully handled.
- **Back-pressure / high volume** — the queue absorbs spikes; consumers process at
  their own pace (`prefetch` controls concurrency).
- **Failure isolation** — poison messages are dead-lettered for inspection instead
  of being lost or blocking the queue.

## Notes for a real deployment

- Use a managed broker (Azure Service Bus, Amazon MQ/SQS, Confluent Kafka) with
  TLS and proper credentials in a secret store — never `guest`/`guest`.
- Replace the in-memory work-order store with a database.
- Add idempotency / de-duplication on the consumer; messaging is at-least-once.
- Add retry-with-backoff before dead-lettering, and alerting on the dead-letter
  queue depth.
- Consider the outbox pattern so publishing and your own state change commit
  atomically.

## GitHub publication

Create the empty repository on GitHub first (no README, `.gitignore`, or license),
then:

```bash
git init
git add .
git commit -m "Initial asynchronous messaging demo"
git branch -M main
git remote add origin https://github.com/YOUR-GITHUB-USER/async-messaging-demo.git
git push -u origin main
```

The included CI workflow runs the API tests and the Angular production build on
every push and pull request.
