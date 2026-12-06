# User Manual — build pipeline

The User Manual is the second of the three core documents. It covers **every feature
to the house standard** — window by window, every field and button named exactly,
each feature chapter ending in a troubleshooting section, plus reference chapters
(Glossary, Keyboard Shortcuts, Troubleshooting & FAQ). It is a Word document **with
screenshot placeholders**.

This pipeline is the **single source of truth** for the end-user manual. The legacy
root `UserManual.md` was retired on 2026-12-06 (reconciled into these chapters) and
must not be recreated — edit the chapter JSON and regenerate.

This folder mirrors the Installation Guide pipeline:

```
user-manual/
  build.py          -> ../published/IcomRigControl_User_Manual.docx (+ .pdf on Windows)
                       and ./IcomRigControl_User_Manual.md (the drift-checked mirror)
  chapters/*.json   One JSON file per feature chapter (the living source of truth).
```

It imports the shared house style from `../docs_generators/style.py`. Regenerate every
published document with one command from the repo root: `python docs/build_all.py`.
