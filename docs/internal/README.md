# Internal documentation

Engineering and project-maintenance docs that **end users don't need to see**. None
of this ships to users; it supports developing, testing, and releasing the app.

- `audit/` — `FINDINGS.md`, the findings ledger. The audit methods (M0–M12) are in
  `standards/QA.md` (KE4CON Engineering Standard).
- `reference/` — reference material used while building the app: the Icom CI-V
  reference PDFs, and `CAPABILITIES.md` (the full radio/feature inventory and the
  tier analysis behind the three-radio scope decision).
- `planning/` — design notes and plans: `BUILD_HISTORY.md` (every phase and feature entry, moved verbatim
  from CLAUDE.md on 2026-12-12 — read a feature's entry before changing it), `BACKLOG.md` (the Version 2
  list and parked ideas — nothing there is scheduled), the Winlink design, and future-enhancement notes.
- `TESTING_CHECKLIST.md` — the manual, hands-on test checklist.

Public, user-facing material lives one level up: the build pipelines
(`installation-guide/`, `user-manual/`, `programming-guide/`) and the finished
deliverables in `published/`.
