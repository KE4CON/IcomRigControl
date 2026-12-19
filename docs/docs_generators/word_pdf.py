"""Export a built .docx to PDF with Microsoft Word — on Windows or macOS.

Shared by every guide builder (docs/<guide>/build.py). Word is what makes the PDFs
match the .docx exactly (fonts, headers, page breaks), so no other converter is used.

- Windows: Word through COM, driven from PowerShell (the original builders' method).
- macOS: Word for Mac through its scripting interface (`osascript -l JavaScript`).
  The open / saveAs({fileFormat: "format PDF"}) / close calls follow docx2pdf's
  convert.jxa (MIT, (c) 2020 Al Johri, github.com/AlJohri/docx2pdf), which uses the
  same Word object model as the Windows path (Microsoft's Word VBA object model:
  Documents.Open, SaveAs with the PDF format, Close without saving).
  The first time, macOS may ask to let Terminal control Microsoft Word, and Word
  may ask to "Grant File Access" to the docs/published folder: click OK / Grant.
- Anywhere else (Linux, CI): skipped. The .docx is still the deliverable.

Never raises: a missing Word or a refused permission prints a message and returns False.
"""
import os
import subprocess
import sys

TIMEOUT_S = 180

# Word for Mac, as a JavaScript for Automation script. argv: <docx> <pdf>.
_MAC_JXA = r"""
function run(argv) {
  const word = Application("Microsoft Word");
  const wasRunning = word.running();
  word.open(Path(argv[0]));
  const doc = word.activeDocument;
  try {
    doc.saveAs({ fileName: argv[1], fileFormat: "format PDF" });
  } finally {
    doc.close({ saving: "no" });
    if (!wasRunning) word.quit();
  }
  return "PDF OK";
}
"""


def _windows(docx_path, pdf_out):
    ps = (
        "$w = New-Object -ComObject Word.Application; $w.Visible=$false; "
        "try { $d = $w.Documents.Open('%s',$false,$true); "
        "$d.ExportAsFixedFormat('%s',17); $d.Close($false); "
        "if (Test-Path '%s') { 'PDF OK' } else { 'PDF FAILED' } } "
        "finally { $w.Quit() }"
    ) % (docx_path.replace("'", "''"), pdf_out.replace("'", "''"), pdf_out.replace("'", "''"))
    out = subprocess.run(["pwsh", "-NoProfile", "-Command", ps],
                         capture_output=True, text=True, timeout=TIMEOUT_S)
    if out.returncode != 0:
        out = subprocess.run(["powershell", "-NoProfile", "-Command", ps],
                             capture_output=True, text=True, timeout=TIMEOUT_S)
    return out


def _macos(docx_path, pdf_out):
    if not os.path.isdir("/Applications/Microsoft Word.app"):
        raise FileNotFoundError("Microsoft Word is not in /Applications")
    return subprocess.run(["/usr/bin/osascript", "-l", "JavaScript", "-e", _MAC_JXA,
                           os.path.abspath(docx_path), os.path.abspath(pdf_out)],
                          capture_output=True, text=True, timeout=TIMEOUT_S)


def export_pdf(docx_path, pdf_out):
    """Write pdf_out from docx_path with Microsoft Word. Returns True if the PDF was written."""
    if sys.platform == "win32":
        runner = _windows
    elif sys.platform == "darwin":
        runner = _macos
    else:
        print("PDF export skipped (needs Microsoft Word on Windows or macOS); the .docx is ready.")
        return False
    before = os.path.getmtime(pdf_out) if os.path.exists(pdf_out) else None
    try:
        out = runner(docx_path, pdf_out)
        print((out.stdout or out.stderr).strip() or "(no output from Word)")
    except Exception as e:  # Word not installed, permission refused, timeout
        print("PDF export failed (%s); the .docx was still written." % e)
        return False
    written = os.path.exists(pdf_out) and os.path.getmtime(pdf_out) != before
    if written and "PDF OK" in (out.stdout or ""):
        print("wrote", pdf_out)
        return True
    print("PDF export failed; the .docx was still written.")
    return False
