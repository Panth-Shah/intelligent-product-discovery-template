# Security, Observability, and NFRs

## Security Architecture

### Identity and Access

- Use managed identity for the chat API, orchestrator, activity functions, and MCP servers.
- Enforce least privilege on Cosmos DB, search provider, and secrets access.
- Scope every read and write by tenant and user identity where applicable.

### Data Protection

- Encrypt data in transit with TLS.
- Encrypt Cosmos DB and search data at rest.
- Avoid storing secrets in code or local configuration.
- Mask sensitive user attributes in logs and traces.

### Privacy Controls

- Support user data deletion and retention enforcement.
- Separate explicit preferences from inferred preferences.
- Record consent or policy basis if inferred preference storage is enabled.

## Observability Architecture

### Required Telemetry

- request count and latency
- workflow stage duration
- search provider latency
- MCP tool invocation latency
- token usage per agent
- failure and retry count
- recommendation confidence distribution
- degraded-mode frequency

### Trace Correlation

Every request should carry request ID, session ID, user ID surrogate or hashed identifier, workflow instance ID, and MCP call correlation IDs.

### Logging Rules

- Log structured outputs between workflow stages.
- Log provider selection and fallback events.
- Log ranking policy version and prompt version.
- Do not log raw PII unless explicitly permitted and protected.

## Reliability Controls

- Use timeout budgets per stage.
- Use retries only for transient errors.
- Use circuit breaking for unstable providers.
- Provide degraded search path when semantic retrieval fails.

## Performance Controls

- Cache stable user preference profiles where safe.
- Cache schema and taxonomy lookups.
- Keep session context windows compact through summarization.
- Fetch only candidate pool size needed for ranking.

## Quality Metrics

- recommendation relevance
- click-through rate or selection rate
- explanation helpfulness
- clarification rate
- session recovery success rate
- provider fallback rate
