# Event Contracts Registry (RabbitMQ)

Exchange: `efcp.events` (type: `topic`, durable: `true`)  
Dead-Letter Exchange: `efcp.events.dlx` → Queue: `efcp.events.dlq`

All messages use `IntegrationEventEnvelope<T>` defined in `backend/Contracts/EFCP.Contracts/Common/IntegrationEventEnvelope.cs`.

Naming convention: `<producer-service>.<aggregate>.<past-tense-action>.v<version>`
