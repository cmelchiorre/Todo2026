# Retrospective

## Milestone: v1.0 — MVP

**Shipped:** 2026-12-04
**Phases:** 6 | **Plans:** 89

### What Was Built
See MILESTONES.md.

### What Worked
- Specs as the source of truth, with write-backs collected per phase and approved by the USER
- Real-input smoke scenarios on the published exe, which found defects unit tests could not

### What Was Inefficient
- Phase 3 was left without security, review and UAT records until milestone close
- Many gap-closure plans after UAT and review (Phases 2 and 6)
- Verification reports went stale as later phases changed shared files

### Patterns Established
- One dialog host and one confirmation dialog; actions generated from the Action Registry

### Key Lessons
- Close each phase's gates before starting the next
- A smoke run that passed once can hide a position-dependent defect (calendar click, 285e817)
- Hit-test pointer input with `InputHitTest`, not visual hit testing

### Cost Observations
- Not measured

## Cross-Milestone Trends

| Milestone | Phases | Plans | Closeout |
|-----------|--------|-------|----------|
| v1.0 | 6 | 89 | override |
