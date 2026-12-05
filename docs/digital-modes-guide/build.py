"""
IcomRigControl Digital Modes Operating Guide — builder.

Markdown is the living source of truth; a styled .docx (navy+gold, matching the Installation
Guide, User Manual, and Programming Guide) is generated from the same chapter JSON under
./chapters/*.json using the one shared house style (../docs_generators/style.py). Blocks reuse
the shared renderer (h1/h2/p/steps/bullets/callout/screenshot/code/table). This is a Word
document with screenshot placeholders, so real screenshots can be dropped in later.

Run:  python build.py    -> writes ../published/IcomRigControl_Digital_Modes_Guide.docx (+ .pdf on
                            Windows with Word) and ./IcomRigControl_Digital_Modes_Guide.md
Env:  DMG_OUT        overrides the .docx path (used when Word has the file locked).
      DMG_DOCX_ONLY=1  skips the PDF export (just regenerate the .docx).
"""
import os
import sys
import glob
import json
import re
import datetime
import subprocess

HERE = os.path.dirname(__file__)
sys.path.insert(0, os.path.abspath(os.path.join(HERE, "..", "docs_generators")))
import style as S  # noqa: E402

PUBLISHED = os.path.abspath(os.path.join(HERE, "..", "published"))
PDF_OUT = os.path.join(PUBLISHED, "IcomRigControl_Digital_Modes_Guide.pdf")


def load_chapters():
    out = []
    for path in sorted(glob.glob(os.path.join(HERE, "chapters", "*.json"))):
        with open(path, encoding="utf-8") as f:
            raw = json.load(f)
        ch = raw.get("chapter", raw)
        order = int(raw.get("order", ch.get("order", 999)))
        out.append((order, ch))
    out.sort(key=lambda x: x[0])
    return out


def _md_inline(text):
    return re.sub(r"__(.+?)__", r"*\1*", str(text))


def _md_blocks(blocks):
    lines = []
    for blk in blocks:
        if not isinstance(blk, dict):
            continue
        if "h1" in blk:
            lines.append(f"\n## {blk['h1']}\n")
        elif "h2" in blk:
            lines.append(f"\n### {blk['h2']}\n")
        elif "p" in blk:
            lines.append(_md_inline(blk["p"]) + "\n")
        elif "steps" in blk:
            lines += [f"{i}. {_md_inline(s)}" for i, s in enumerate(blk["steps"], 1)]
            lines.append("")
        elif "bullets" in blk:
            lines += [f"- {_md_inline(b)}" for b in blk["bullets"]]
            lines.append("")
        elif "callout" in blk:
            c = blk["callout"] if isinstance(blk["callout"], dict) else {}
            label = c.get("label", c.get("kind", "NOTE").upper())
            lines.append(f"> **{label}** — {_md_inline(c.get('text', ''))}\n")
        elif "screenshot" in blk:
            lines.append(f"> _[Figure: {blk['screenshot']}]_\n")
        elif "image" in blk:
            img = blk["image"] if isinstance(blk["image"], dict) else {}
            path, cap = img.get("path", ""), img.get("caption", "")
            lines.append(f"![{cap}]({path})\n" if path else f"> _[Figure: {cap}]_\n")
        elif "code" in blk:
            code = blk["code"]
            code = "\n".join(code) if isinstance(code, list) else str(code)
            lines.append("```\n" + code + "\n```\n")
        elif "table" in blk:
            t = blk["table"] if isinstance(blk["table"], dict) else {}
            headers = [str(h) for h in t.get("headers", [])]
            rows = t.get("rows", [])
            if headers:
                lines.append("| " + " | ".join(headers) + " |")
                lines.append("| " + " | ".join(["---"] * len(headers)) + " |")
                for r in rows:
                    lines.append("| " + " | ".join(_md_inline(c) for c in r) + " |")
                lines.append("")
    return "\n".join(lines)


def to_markdown(chapters):
    parts = [
        "# IcomRigControl Digital Modes Operating Guide\n",
        "*How to run every in-app digital mode — CW, RTTY, the PSK family, MT63, Feld-Hell, SSTV, and FT8 via the rig server — step by step, with a worked on-air example for each.*\n",
        f"*Generated {datetime.date.today().strftime('%B %d, %Y')} · Markdown is the living source of truth.*\n",
        "\n---\n",
    ]
    for number, (_order, ch) in enumerate(chapters, 1):
        parts.append(f"\n# {number}. {ch.get('title', 'Untitled')}\n")
        if ch.get("subtitle"):
            parts.append(f"*{_md_inline(ch['subtitle'])}*\n")
        parts.append(_md_blocks(ch.get("blocks", [])))
    return "\n".join(parts)


def build_docx(chapters):
    doc = S.new_document(
        header_title="IcomRigControl — Digital Modes Operating Guide",
        header_sub="Icom IC-7300 · IC-7300MK2 · IC-705  ·  CW · RTTY · PSK · MT63 · Feld-Hell · SSTV · FT8",
        footer_left="IcomRigControl  ·  KE4CON",
    )
    S.cover(
        doc,
        kicker="ICOM IC-7300 · IC-7300MK2 · IC-705",
        big_title="IcomRigControl",
        subtitle="Digital Modes — On-Air Operating Guide",
        doc_kind="DIGITAL MODES GUIDE",
        version="v1.0",
        tagline="Run CW, RTTY, PSK31/63/125/QPSK, MT63, Feld-Hell, SSTV, and FT8 — no extra software, no modem, straight off the radio's USB sound card.",
        author="Jim  ·  KE4CON",
        date_str=datetime.date.today().strftime("%B %d, %Y"),
    )
    S.section_title(doc, "Contents")
    S.toc(doc)
    for number, (_order, ch) in enumerate(chapters, 1):
        S.render_chapter(doc, ch, number, image_base=HERE)
    out = os.environ.get("DMG_OUT") or os.path.join(
        PUBLISHED, "IcomRigControl_Digital_Modes_Guide.docx")
    out = os.path.abspath(out)
    doc.save(out)
    return out


def export_pdf(docx_path):
    """Export the .docx to PDF via Word COM (Windows only). No-op elsewhere.
    Same approach as the change-log builder."""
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


def main():
    chapters = load_chapters()
    if not chapters:
        print("No chapters found in ./chapters/*.json — nothing to build yet.")
        return
    md = to_markdown(chapters)
    md_path = os.path.abspath(os.path.join(HERE, "IcomRigControl_Digital_Modes_Guide.md"))
    with open(md_path, "w", encoding="utf-8") as f:
        f.write(md)
    docx_path = build_docx(chapters)
    print(f"OK — {len(chapters)} chapter(s)")
    print(f"  Markdown: {md_path}")
    print(f"  Word:     {docx_path}")
    if os.environ.get("DMG_DOCX_ONLY") != "1":
        export_pdf(docx_path)


if __name__ == "__main__":
    main()
