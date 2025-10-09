# Architecture Decision Records (ADRs)

This directory contains Architecture Decision Records (ADRs) for the Access MCP Server project.

## What is an ADR?

An Architecture Decision Record (ADR) captures an important architectural decision made along with its context and consequences.

## Format

Each ADR follows this structure:
- **Title:** Short noun phrase
- **Status:** Proposed, Accepted, Deprecated, Superseded
- **Context:** The issue motivating this decision
- **Decision:** The change being proposed or decided
- **Consequences:** The resulting context after applying the decision

## ADR Index

| ADR | Title | Status | Date |
|-----|-------|--------|------|
| [ADR-001](ADR-001-adox-for-ddl.md) | Use ADOX for DDL Operations | Accepted | 2025-10-08 |
| [ADR-002](ADR-002-com-without-pia.md) | COM Interop Without PIAs | Accepted | 2025-10-08 |
| [ADR-003](ADR-003-service-layer-design.md) | Service Layer Design | Accepted | 2025-10-08 |
| [ADR-004](ADR-004-stdio-transport.md) | stdio Transport for MCP Protocol | Accepted | 2025-10-07 |

## Creating New ADRs

1. Copy `template.md` to `ADR-XXX-title.md`
2. Fill in all sections
3. Update this README with the new entry
4. Commit and reference in code/documentation

## Superseded ADRs

Superseded ADRs are not deleted but marked as such, with a reference to the superseding ADR.

---

**Last Updated:** 2025-10-09
