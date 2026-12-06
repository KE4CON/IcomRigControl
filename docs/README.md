# IcomRigControl — Documentation

This folder holds all of the project's documentation and the pipeline that builds
the styled Word/PDF deliverables. It is organized into **public** material (things
end users and contributors are meant to see) and an **internal** area (engineering
notes end users don't need).

## Layout

```
docs/
  docs_generators/          Shared house style (style.py — navy + gold python-docx).
                            Every guide's build.py imports it, so the three core
                            documents look and read the same.

  installation-guide/       Installation Guide — build pipeline.
    build.py                  Builds ../published/IcomRigControl_Installation_Guide.docx
    chapters/*.json           One JSON file per chapter (the living source of truth).
    *.md                      Markdown mirror, regenerated on every build.

  user-manual/              User Manual — build pipeline (per-feature depth). PLANNED.
    chapters/                 One JSON file per feature chapter.

  programming-guide/        Programming Guide — build pipeline (the code book, NO
    chapters/               screenshots). PLANNED.

  digital-modes-guide/      Digital Modes Operating Guide — build pipeline. Covers every
    build.py                  in-app digital mode (CW, RTTY, PSK31/63/125/QPSK31, MT63,
    chapters/*.json           Feld-Hell, SSTV) plus FT8 via the rig server, with a worked
    *.md                      on-air operating example per mode. Builds ../published/
                              IcomRigControl_Digital_Modes_Guide.{docx,pdf}.

  changelog/                Change-log / diary builder.
    build.py                  Renders ../CHANGELOG.md to the same navy+gold house
                              style as the guides, writing ../published/
                              IcomRigControl_Changelog.{docx,pdf}. Source is the
                              Markdown diary itself (not per-chapter JSON).

  published/                The finished, shareable deliverables (.docx / .pdf).
                            This is what you hand to a user.
    archive/                Dated snapshots of past versions (archive/<date>/),
                            with VERSIONS.md logging each. Made by
                            scripts/archive-docs.sh. Git also keeps full history;
                            this is the easy-to-open copy.

  internal/                 Engineering docs end users don't need to see.
    audit/                    AUDIT_METHODS.md and audit findings ledgers.
    reference/                CI-V reference PDFs, the CAPABILITIES inventory.
    TESTING_CHECKLIST.md      The manual test checklist.
```

## The three core documents (house standard)

Every project ships three: **Installation Guide**, **User Manual**, and
**Programming Guide**. Each is built by the same pipeline — Markdown/JSON is the
living source of truth, and the styled `.docx` (and PDF) is generated from
per-chapter JSON by that guide's `build.py` using the shared `docs_generators/style.py`.

- The **Installation Guide** and **User Manual** are Word documents **with screenshot
  placeholders**, so real screenshots can be dropped in.
- The **Programming Guide** is a code book with **no screenshots**.

This project also ships a **fourth** core document specific to it — the **Digital Modes
Operating Guide** (`digital-modes-guide/`) — built by the same shared pipeline. It is a
standalone, on-air operating book for every in-app digital mode (CW, RTTY, the PSK family,
MT63, Feld-Hell, and SSTV) plus FT8 via the rig server, with a worked example per mode, and
uses the same screenshot-placeholder mechanism as the Installation Guide and User Manual.

## Building a guide

```bash
cd docs/installation-guide
python build.py
```

Requires Python 3 with `python-docx` (`pip install python-docx`). Output lands in
`docs/published/`.

The change-log PDF is built the same way (`cd docs/changelog && python build.py`); on
Windows with Word installed it also exports the PDF via Word COM, otherwise it writes
just the `.docx` for you to convert. Regenerate it whenever `docs/CHANGELOG.md` changes.

## What stays at the repository root

- `CLAUDE.md` — the project rules and phase status (developer/AI facing).
- `README.md` — the repository README.

The end-user manual is generated from the `docs/user-manual/` pipeline (per-chapter
JSON → `docs/published/IcomRigControl_User_Manual.docx`/`.pdf` + the Markdown mirror);
the legacy root `UserManual.md` was retired on 2026-12-06 and must not be recreated.
