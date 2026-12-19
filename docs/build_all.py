#!/usr/bin/env python3
"""
Regenerate EVERY published IcomRigControl document from its single source of truth.

This is the ONE command to rebuild the docs. Each document is generated — never hand-edited:

    Document                 Source of truth                         Builder
    ------------------------ --------------------------------------- -----------------------------
    User Manual              docs/user-manual/chapters/*.json        docs/user-manual/build.py
    Programming Guide        docs/programming-guide/chapters/*.json  docs/programming-guide/build.py
    Installation Guide       docs/installation-guide/chapters/*.json docs/installation-guide/build.py
    Digital Modes Guide      docs/digital-modes-guide/chapters/*.json docs/digital-modes-guide/build.py
    Change Log               docs/CHANGELOG.md (hand-written diary)   docs/changelog/build.py

Each builder writes, into docs/published/, a .docx and (with Microsoft Word on Windows or macOS) a .pdf.
The four JSON-sourced guides ALSO write a deterministic Markdown mirror next to their build.py
(docs/<doc>/IcomRigControl_*.md). That Markdown is the drift-guard intermediate: it is pure text,
rebuilds identically on any platform, and is what CI diffs. The .docx/.pdf are byte-non-deterministic
(and the .pdf needs Word), so they are NOT drift-checked — they are locally-built release artifacts.

Usage:
    python docs/build_all.py            # rebuild everything (incl. PDF with Word on Windows or macOS)
    python docs/build_all.py --no-pdf   # rebuild .md + .docx only (skip Word/PDF)
    python docs/build_all.py --check    # rebuild .md (+.docx), then FAIL if any committed
                                        #   generated Markdown differs from the fresh rebuild.
                                        #   This is the CI drift guard. Implies --no-pdf.
"""
import os
import sys
import subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, ".."))

# (folder under docs/, env var that makes its builder skip the Word/PDF step)
BUILDERS = [
    ("user-manual", "MANUAL_DOCX_ONLY"),
    ("programming-guide", "GUIDE_DOCX_ONLY"),
    ("installation-guide", "INSTALL_DOCX_ONLY"),
    ("digital-modes-guide", "DMG_DOCX_ONLY"),
    ("changelog", "CHANGELOG_DOCX_ONLY"),
]

# The deterministic text intermediates the drift guard compares (generated Markdown mirrors).
# The changelog has no generated mirror — its source IS docs/CHANGELOG.md — so it is not listed.
GENERATED_MD = [
    "docs/user-manual/IcomRigControl_User_Manual.md",
    "docs/programming-guide/IcomRigControl_Programming_Guide.md",
    "docs/installation-guide/IcomRigControl_Installation_Guide.md",
    "docs/digital-modes-guide/IcomRigControl_Digital_Modes_Guide.md",
]


def run_all(skip_pdf):
    env = dict(os.environ)
    if skip_pdf:
        for _folder, var in BUILDERS:
            env[var] = "1"
    failed = []
    for folder, _var in BUILDERS:
        d = os.path.join(HERE, folder)
        print(f"\n=== building {folder} ===", flush=True)
        r = subprocess.run([sys.executable, "build.py"], cwd=d, env=env)
        if r.returncode != 0:
            failed.append(folder)
    if failed:
        print("\nBUILD FAILED for: " + ", ".join(failed), file=sys.stderr)
        sys.exit(1)
    print("\nAll documents built.")


def _changed_published():
    out = subprocess.run(["git", "status", "--porcelain", "--", "docs/published"],
                         cwd=REPO, capture_output=True, text=True).stdout
    return {line[3:] for line in out.splitlines() if line.strip()}


def check_drift():
    # Rebuild the Markdown mirrors (no PDF), then ask git whether any changed.
    # The rebuild also rewrites every .docx in docs/published/; a check must not leave files
    # changed (KE4CON Engineering Standard, templates/build_all.py), so afterwards every
    # published file that was clean before the check is put back.
    clean_before = _changed_published()
    try:
        run_all(skip_pdf=True)
    finally:
        touched = sorted(_changed_published() - clean_before)
        if touched:
            subprocess.run(["git", "checkout", "--"] + touched, cwd=REPO)
    r = subprocess.run(
        ["git", "diff", "--exit-code", "--"] + GENERATED_MD,
        cwd=REPO,
    )
    if r.returncode != 0:
        print(
            "\n*** DOCS DRIFT DETECTED ***\n"
            "A committed generated Markdown mirror does not match a fresh rebuild from its\n"
            "source of truth. Do NOT hand-edit the generated docs. Instead edit the source\n"
            "(docs/<doc>/chapters/*.json or docs/CHANGELOG.md), then run:\n"
            "    python docs/build_all.py\n"
            "and commit the regenerated docs/published/* and docs/<doc>/IcomRigControl_*.md\n"
            "in the SAME commit as the source change.",
            file=sys.stderr,
        )
        sys.exit(1)
    print("\nNo docs drift: every generated Markdown mirror matches its source.")


def build_reader():
    # The Manuals web reader is a pure build output (git-ignored); refresh the local copy so
    # `python docs/build_all.py` also updates docs/reader/ for preview. CI builds it separately
    # for the GitHub Pages deploy (.github/workflows/pages.yml), so it is skipped under --check.
    print("\n=== building manuals web reader ===", flush=True)
    r = subprocess.run([sys.executable, os.path.join(HERE, "build_reader.py")])
    if r.returncode != 0:
        print("\nReader build FAILED.", file=sys.stderr)
        sys.exit(1)


def screenshot_report():
    """Missing and owner (PHOTO/LIVE) pictures — information, never a failure (KE4CON Engineering Standard
    1.3.2, "Screenshots"). Retake the AUTO pictures with docs/screenshots/capture.py (Linux)."""
    print()
    subprocess.run([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "screenshots",
                                                  "capture.py"), "--report"])


def main():
    args = set(sys.argv[1:])
    if "--check" in args:
        check_drift()
    else:
        run_all(skip_pdf="--no-pdf" in args)
        build_reader()
    screenshot_report()


if __name__ == "__main__":
    main()
