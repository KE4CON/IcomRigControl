#!/usr/bin/env python3
"""Render docs/internal/TESTING_CHECKLIST.md into a print-ready PDF.

The Markdown file is the single source of truth; this script only presents it as a
sheet you can print and write on — a tick box and a blank "Notes / result" column on
every check item. Pure-Python (reportlab + the stock Windows fonts), so it needs no
Word or LibreOffice.

    python docs/internal/build_testing_checklist.py

Writes docs/internal/TESTING_CHECKLIST.pdf next to the source.
"""
import os
import re
import sys

from reportlab.lib.pagesizes import letter
from reportlab.lib.units import inch
from reportlab.lib import colors
from reportlab.lib.enums import TA_LEFT
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (
    BaseDocTemplate, PageTemplate, Frame, Paragraph, Spacer, Table, TableStyle,
    KeepTogether,
)
from reportlab.lib.styles import ParagraphStyle

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "TESTING_CHECKLIST.md")
OUT = os.path.join(HERE, "TESTING_CHECKLIST.pdf")

# House-ish navy/gold so it reads as part of the project.
NAVY = colors.HexColor("#1B2A4A")
GOLD = colors.HexColor("#B8862B")
RULE = colors.HexColor("#C9D2DF")
NOTE_BG = colors.HexColor("#FBFCFE")
INTRO_BG = colors.HexColor("#F3F6FB")
GREY = colors.HexColor("#5A6678")

# Fonts: Arial (or a metric twin) on Windows, macOS and Linux. Looked up in this order:
# a folder named by CHECKLIST_FONT_DIR (holding the Windows file names), then each
# system's usual place. Tested on Linux (Liberation Sans + DejaVu Sans).
BALLOT_BOX = 0x2610
_FONT_DIR = os.environ.get("CHECKLIST_FONT_DIR", "")
_WIN = os.path.join(os.environ.get("WINDIR", r"C:\Windows"), "Fonts")
_MAC = "/System/Library/Fonts"
_MAC_SUP = "/System/Library/Fonts/Supplemental"
_LIB = "/usr/share/fonts/truetype/liberation"
_DEJAVU = "/usr/share/fonts/truetype/dejavu"
FONT_CANDIDATES = {
    "Body": ["arial.ttf", os.path.join(_MAC_SUP, "Arial.ttf"), os.path.join(_LIB, "LiberationSans-Regular.ttf"),
             os.path.join(_DEJAVU, "DejaVuSans.ttf")],
    "Body-B": ["arialbd.ttf", os.path.join(_MAC_SUP, "Arial Bold.ttf"), os.path.join(_LIB, "LiberationSans-Bold.ttf"),
               os.path.join(_DEJAVU, "DejaVuSans-Bold.ttf")],
    "Body-I": ["ariali.ttf", os.path.join(_MAC_SUP, "Arial Italic.ttf"), os.path.join(_LIB, "LiberationSans-Italic.ttf"),
               os.path.join(_DEJAVU, "DejaVuSans-Oblique.ttf")],
    # Needs the ballot box (U+2610); checked below.
    "Sym": ["seguisym.ttf", os.path.join(_MAC, "Apple Symbols.ttf"), os.path.join(_MAC_SUP, "Arial Unicode.ttf"),
            os.path.join(_DEJAVU, "DejaVuSans.ttf")],
}


def _paths(name):
    """Windows file names are tried in CHECKLIST_FONT_DIR and the Windows font folder."""
    if os.path.isabs(name):
        return [name]
    return [os.path.join(d, name) for d in (_FONT_DIR, _WIN) if d]


def _register(role, need_char=None):
    for candidate in FONT_CANDIDATES[role]:
        for path in _paths(candidate):
            if not os.path.isfile(path):
                continue
            try:
                font = TTFont(role, path)
            except Exception:
                continue  # unreadable or a collection reportlab can't open
            if need_char is not None and need_char not in font.face.charToGlyph:
                continue
            pdfmetrics.registerFont(font)
            return path
    return None


for _role in ("Body", "Body-B", "Body-I"):
    if _register(_role) is None:
        sys.exit(f"No font found for {_role}. Set CHECKLIST_FONT_DIR to a folder with arial.ttf, "
                 "arialbd.ttf and ariali.ttf.")
HAVE_SYM = _register("Sym", need_char=BALLOT_BOX) is not None

st_item = ParagraphStyle("item", fontName="Body", fontSize=9.3, leading=12,
                         alignment=TA_LEFT, textColor=colors.black)
st_note = ParagraphStyle("note", fontName="Body-I", fontSize=7.5, leading=10,
                         textColor=colors.HexColor("#9AA6B6"))
st_sec = ParagraphStyle("sec", fontName="Body-B", fontSize=12.5, leading=15,
                        textColor=NAVY, spaceBefore=10, spaceAfter=3)
st_secnote = ParagraphStyle("secnote", fontName="Body-I", fontSize=8.6, leading=11.5,
                            textColor=GREY, spaceAfter=4)
st_title = ParagraphStyle("title", fontName="Body-B", fontSize=19, leading=22,
                          textColor=NAVY, spaceAfter=2)
st_intro = ParagraphStyle("intro", fontName="Body", fontSize=9.2, leading=12.5,
                          textColor=colors.black, spaceAfter=4)
st_bullet = ParagraphStyle("bullet", fontName="Body", fontSize=9.2, leading=12.5,
                           textColor=colors.black, leftIndent=12, bulletIndent=2,
                           spaceAfter=1)


def inline(text):
    """Markdown inline -> reportlab markup."""
    text = text.replace("✎", "")  # the ✎ cue is rendered as the notes-column hint, never as a glyph
    text = text.replace("&", "&amp;").replace("<", "&lt;").replace(">", "&gt;")
    text = re.sub(r"\*\*(.+?)\*\*", r"<b>\1</b>", text)
    text = re.sub(r"`(.+?)`", r'<font face="Courier">\1</font>', text)
    text = re.sub(r"(?<!\*)\*(?!\*)(.+?)(?<!\*)\*(?!\*)", r"<i>\1</i>", text)
    return text


def parse(md):
    """Return (title, intro_blocks, sections) where each section is
    (heading, intro_text, items, bullets)."""
    lines = md.splitlines()
    title = ""
    intro_blocks = []          # list of paragraph strings (pre-first-section)
    sections = []
    cur = None                 # dict(head, note[], items[], bullets[])
    buf = []                   # blockquote / paragraph accumulator

    def flush_para(target):
        if buf:
            target.append(" ".join(buf).strip())
            buf.clear()

    in_intro = True
    for raw in lines:
        line = raw.rstrip()
        if line.startswith("# ") and not title:
            title = line[2:].strip()
            continue
        if line.startswith("## "):
            # starting a section
            if in_intro:
                flush_para(intro_blocks)
                in_intro = False
            if cur:
                flush_para(cur["note"])
                sections.append(cur)
            cur = dict(head=line[3:].strip(), note=[], items=[], bullets=[])
            continue
        if line.strip() == "---":
            if in_intro:
                flush_para(intro_blocks)
            elif cur:
                flush_para(cur["note"])
            continue
        if line.startswith("- [ ] "):
            if cur:
                flush_para(cur["note"])
                cur["items"].append(line[6:].strip())
            continue
        if line.startswith("- "):
            if cur:
                flush_para(cur["note"])
                cur["bullets"].append(line[2:].strip())
            continue
        if line.startswith("> "):
            buf.append(line[2:].strip())
            continue
        if not line.strip():
            flush_para(intro_blocks if in_intro else (cur["note"] if cur else intro_blocks))
            continue
        buf.append(line.strip())

    if in_intro:
        flush_para(intro_blocks)
    if cur:
        flush_para(cur["note"])
        sections.append(cur)
    return title, intro_blocks, sections


def build():
    with open(SRC, encoding="utf-8") as fh:
        title, intro_blocks, sections = parse(fh.read())

    page_w, page_h = letter
    lm = rm = 0.55 * inch
    tm = 0.95 * inch
    bm = 0.6 * inch
    content_w = page_w - lm - rm
    box_w, note_w = 0.30 * inch, 2.35 * inch
    item_w = content_w - box_w - note_w

    def header(canvas, doc):
        canvas.saveState()
        canvas.setFont("Body-B", 9)
        canvas.setFillColor(NAVY)
        canvas.drawString(lm, page_h - 0.6 * inch, "IcomRigControl — Hardware Testing Checklist")
        canvas.setFont("Body", 8)
        canvas.setFillColor(GREY)
        canvas.drawRightString(page_w - rm, page_h - 0.6 * inch,
                               "Radio: ______   Date: ______   Page %d" % doc.page)
        canvas.setStrokeColor(GOLD)
        canvas.setLineWidth(1.1)
        canvas.line(lm, page_h - 0.68 * inch, page_w - rm, page_h - 0.68 * inch)
        canvas.restoreState()

    doc = BaseDocTemplate(OUT, pagesize=letter,
                          leftMargin=lm, rightMargin=rm, topMargin=tm, bottomMargin=bm,
                          title="IcomRigControl Hardware Testing Checklist")
    frame = Frame(lm, bm, content_w, page_h - tm - bm, id="main",
                  leftPadding=0, rightPadding=0, topPadding=0, bottomPadding=0)
    doc.addPageTemplates([PageTemplate(id="p", frames=[frame], onPage=header)])

    flow = [Paragraph(title, st_title),
            Spacer(1, 2),
            Table([[""]], colWidths=[content_w], rowHeights=[1.4],
                  style=TableStyle([("LINEABOVE", (0, 0), (-1, -1), 1.1, GOLD)])),
            Spacer(1, 6)]

    for blk in intro_blocks:
        if blk.startswith("**In a nutshell") or "biggest unknowns" in blk:
            t = Table([[Paragraph(inline(blk), st_intro)]], colWidths=[content_w],
                      style=TableStyle([
                          ("BACKGROUND", (0, 0), (-1, -1), INTRO_BG),
                          ("BOX", (0, 0), (-1, -1), 0.6, RULE),
                          ("LEFTPADDING", (0, 0), (-1, -1), 8),
                          ("RIGHTPADDING", (0, 0), (-1, -1), 8),
                          ("TOPPADDING", (0, 0), (-1, -1), 5),
                          ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
                      ]))
            flow.append(t)
            flow.append(Spacer(1, 4))
        else:
            flow.append(Paragraph(inline(blk), st_intro))

    box = ('<font name="Sym" size="13">\u2610</font>' if HAVE_SYM  # ballot box
           else '<font name="Body" size="11">[&nbsp;&nbsp;]</font>')

    for sec in sections:
        chunk = [Paragraph(sec["head"], st_sec)]
        for n in sec["note"]:
            chunk.append(Paragraph(inline(n), st_secnote))
        if sec["items"]:
            rows = []
            for it in sec["items"]:
                record = "\u270e" in it
                clean = it.replace("\u270e", "").replace("  ", " ").strip()
                note_cell = Paragraph("value / reading:", st_note) if record else ""
                rows.append([Paragraph(box, st_item),
                             Paragraph(inline(clean), st_item),
                             note_cell])
            tbl = Table(rows, colWidths=[box_w, item_w, note_w])
            tbl.setStyle(TableStyle([
                ("FONT", (0, 0), (-1, -1), "Body", 9.3),
                ("VALIGN", (0, 0), (-1, -1), "TOP"),
                ("BACKGROUND", (2, 0), (2, -1), NOTE_BG),
                ("LINEBELOW", (0, 0), (-1, -1), 0.4, RULE),
                ("LINEBEFORE", (2, 0), (2, -1), 0.4, RULE),
                ("TOPPADDING", (0, 0), (-1, -1), 5),
                ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
                ("LEFTPADDING", (0, 0), (0, -1), 1),
                ("LEFTPADDING", (1, 0), (1, -1), 4),
                ("LEFTPADDING", (2, 0), (2, -1), 5),
            ]))
            # keep the heading with at least its first couple of rows
            chunk.append(tbl)
        for b in sec["bullets"]:
            chunk.append(Paragraph(inline(b), st_bullet, bulletText="\u2022"))
        flow.append(KeepTogether(chunk) if len(chunk) <= 6 else chunk[0])
        if len(chunk) > 6:
            flow.extend(chunk[1:])

    doc.build(flow)
    print("wrote", OUT)


if __name__ == "__main__":
    try:
        build()
    except Exception as e:
        print("ERROR:", e, file=sys.stderr)
        raise
