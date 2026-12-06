## Agent skills

### Issue tracker

Issues and specs live as GitHub issues in `athendat/firmath` (use the `gh` CLI). Earlier work stays under `.scratch/<feature>/`. See `docs/agents/issue-tracker.md`.

### Triage labels

Default vocabulary: `needs-triage`, `needs-info`, `ready-for-agent`, `ready-for-human`, `wontfix`, applied as GitHub labels. See `docs/agents/triage-labels.md`.

### Domain docs

Single-context: one `GLOSSARY.md` and `docs/adr/` at the repo root. See `docs/agents/domain.md`.

### Code language

New code is written in English (files, identifiers, test names, resource keys); comments and XML docs stay in Spanish, and user-facing text stays in Spanish. Existing Spanish identifiers are not renamed in passing: migrating them is known improvement MC-2. See `docs/adr/0009-codigo-nuevo-en-ingles.md`.
