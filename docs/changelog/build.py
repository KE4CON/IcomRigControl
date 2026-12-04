"""
IcomRigControl Change Log / Diary — builder.

The change log is a running diary (newest first). Its living source of truth is
`docs/CHANGELOG.md`; this script renders that Markdown into the same navy+gold house
style as the three core guides (shared `docs/docs_generators/style.py`) so it can sit
beside them in `docs/published/`.

Unlike the guides (whose source is per-chapter JSON), the changelog's source is the
Markdown file itself — so this builder parses that Markdown directly. It understands the
small subset the diary actually uses: `#` title, `## date`, `### entry heading`,
paragraphs, `- ` bullets (with wrapped continuation lines), `> ` block quotes, and `---`
rules. Inline `**bold**`, `*italic*`, and `` `code` `` are rendered.

Run:  python build.py
        -> writes ../published/IcomRigControl_Changelog.docx
        -> then, on Windows with Word available, exports ../published/IcomRigControl_Changelog.pdf
Env:  CHANGELOG_DOCX_OUT  overrides the .docx path (use when Word has the file locked).
      CHANGELOG_DOCX_ONLY=1  skips the PDF export (just regenerate the .docx).
"""
import os
import re
import sys
import datetime
import subprocess

HERE = os.path.dirname(__file__)
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "docs_generators")))
import style as S  # noqa: E402

SRC = os.path.abspath(os.path.join(HERE, "..", "CHANGELOG.md"))
PUBLISHED = os.path.abspath(os.path.join(HERE, "..", "published"))
DOCX_OUT = os.environ.get("CHANGELOG_DOCX_OUT",
                          os.path.join(PUBLISHED, "IcomRigControl_Changelog.docx"))
PDF_OUT = os.path.join(PUBLISHED, "IcomRigControl_Changelog.pdf")

# --- inline markdown -> style.add_runs parts -------------------------------
# The diary uses single-asterisk *italic*, which style.parse_inline (meant for the
# JSON guides) does not handle, so we parse inline markup here instead.
_INLINE = re.compile(r'(\*\*.+?\*\*|\*[^*]+?\*|`[^`]+?`)')


def inline(text):
    """Turn one line of diary Markdown into add_runs parts (str / (text, 'bic') tuples)."""
    parts = []
    for tok in _INLINE.split(text):
        if not tok:
            continue
        if tok.startswith('**') and tok.endswith('**'):
            parts.append((tok[2:-2], 'b'))
        elif tok.startswith('`') and tok.endswith('`'):
            parts.append((tok[1:-1], 'c'))
        elif tok.startswith('*') and tok.endswith('*'):
            parts.append((tok[1:-1], 'i'))
        else:
            parts.append(tok)
    return parts or [text]


def build_docx():
    doc = S.new_document(
        header_title="IcomRigControl — Change Log",
        header_sub="A running diary of what changed and when  ·  newest first",
        footer_left="IcomRigControl  ·  Open-source  ·  73 de KE4CON",
    )

    today = datetime.date.today().isoformat()
    S.cover(
        doc,
        kicker="ICOMRIGCONTROL",
        big_title="Change Log",
        subtitle="Developer Diary",
        doc_kind="Running History",
        version="",
        tagline="Every change, newest first — traceable back to its pull request and commit.",
        author="KE4CON",
        date_str="Generated " + today,
    )
    S.page_break(doc)

    lines = open(SRC, encoding="utf-8").read().split("\n")
    i, n = 0, len(lines)
    first_h1_seen = False

    while i < n:
        line = lines[i].rstrip()
        stripped = line.strip()

        if stripped == "---":
            i += 1
            continue

        if line.startswith("# "):
            # The document title is already on the cover; render the first H1's
            # following intro paragraph but not the title text itself.
            first_h1_seen = True
            i += 1
            continue

        if line.startswith("## "):
            S.section_title(doc, line[3:].strip())
            i += 1
            continue

        if line.startswith("### "):
            S.h2(doc, line[4:].strip())
            i += 1
            continue

        if stripped.startswith(">"):
            buf = []
            while i < n and lines[i].strip().startswith(">"):
                buf.append(lines[i].strip().lstrip(">").strip())
                i += 1
            S.callout(doc, "note", "Note", inline(" ".join(buf).strip()))
            continue

        m = re.match(r'^(\s*)-\s+(.*)$', line)
        if m:
            buf = [m.group(2)]
            i += 1
            while i < n:
                nxt = lines[i]
                if re.match(r'^\s{2,}\S', nxt) and not re.match(r'^\s*-\s+', nxt):
                    buf.append(nxt.strip())
                    i += 1
                else:
                    break
            S.bullet(doc, inline(" ".join(buf)))
            continue

        if stripped == "":
            i += 1
            continue

        # plain paragraph: gather consecutive non-special lines
        buf = [stripped]
        i += 1
        while i < n:
            nxt = lines[i].strip()
            if nxt == "" or nxt.startswith(("#", "- ", ">", "---")):
                break
            buf.append(nxt)
            i += 1
        S.body(doc, inline(" ".join(buf)))

    os.makedirs(PUBLISHED, exist_ok=True)
    doc.save(DOCX_OUT)
    print("wrote", DOCX_OUT)
    return DOCX_OUT


def export_pdf(docx_path):
    """Export the .docx to PDF via Word COM (Windows only). No-op elsewhere."""
    if sys.platform != "win32":
        print("PDF export skipped (not Windows); .docx is ready to convert with Word/LibreOffice.")
        return
    ps = (
        "$w = New-Object -ComObject Word.Application; $w.Visible=$false; "
        "try { $d = $w.Documents.Open('%s',$false,$true); "
        "$d.ExportAsFixedFormat('%s',17); $d.Close($false); "
        "if (Test-Path '%s') { 'PDF OK' } else { 'PDF FAILED' } } "
        "finally { $w.Quit() }"
    ) % (docx_path.replace("'", "''"), PDF_OUT.replace("'", "''"), PDF_OUT.replace("'", "''"))
    try:
        out = subprocess.run(["pwsh", "-NoProfile", "-Command", ps],
                             capture_output=True, text=True, timeout=180)
        if out.returncode != 0:
            out = subprocess.run(["powershell", "-NoProfile", "-Command", ps],
                                 capture_output=True, text=True, timeout=180)
        print((out.stdout or out.stderr).strip() or "(no output from Word)")
        if "PDF OK" in (out.stdout or ""):
            print("wrote", PDF_OUT)
    except Exception as e:  # Word not installed, etc. — the .docx is still the deliverable.
        print("PDF export failed (%s); the .docx was still written." % e)


if __name__ == "__main__":
    path = build_docx()
    if os.environ.get("CHANGELOG_DOCX_ONLY") != "1":
        export_pdf(path)
