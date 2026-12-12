#!/usr/bin/env python3
"""
Retake the guide pictures from the real IcomRigControl program (KE4CON Engineering Standard 1.3.2,
DOCUMENTATION.md "Screenshots").

    python docs/screenshots/capture.py            # retake every AUTO picture
    python docs/screenshots/capture.py --report   # list missing pictures and the owner's PHOTO pictures
    python docs/screenshots/capture.py --list     # write docs/internal/SCREENSHOT_SHOTLIST.md

The list of pictures is docs/internal/screenshots/shotlist.json (the one source). The program's own
developer-only harness (`--capture-shots <folder>`, IcomRigControl.UI/Capture/ShotCapture.cs) opens every
window in DEMO mode and saves one PNG per window; this script then copies each window's PNG to every guide
picture that shows it ("source" in the shot list) and, for the two labeled dashboard figures, draws the
numbered callouts with docs/tools/annotate_dashboard.py ("annotate").

LINUX ONLY (WSL on Windows works): the program runs with HOME and the XDG folders pointed at a throw-away
folder, so it starts in demo mode with default settings and cannot see your real logs, settings, radios or
recordings — a picture can never contain your own data. Windows and macOS do not allow that redirection,
so the command refuses to run there. Without a display it uses Xvfb (xvfb-run).
Needs the .NET 10 SDK and Pillow (pip install pillow) for the callouts.
"""
import json
import os
import platform
import shutil
import subprocess
import sys
import tempfile

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
SHOTLIST = os.path.join(REPO, "docs", "internal", "screenshots", "shotlist.json")
SHOTLIST_MD = os.path.join(REPO, "docs", "internal", "SCREENSHOT_SHOTLIST.md")
UI = os.path.join(REPO, "IcomRigControl.UI")
DLL = os.path.join(UI, "bin", "Release", "net10.0", "IcomRigControl.UI.dll")
ANNOTATE = os.path.join(REPO, "docs", "tools", "annotate_dashboard.py")


def load():
    with open(SHOTLIST, encoding="utf-8") as f:
        return json.load(f)


def target(row):
    return os.path.join(REPO, "docs", row["guide"], *row["file"].split("/"))


def require_linux():
    if platform.system() != "Linux":
        sys.exit("capture.py runs on Linux only (WSL on Windows works), so that the program can be fully cut off "
                 "from your own logs, settings and radios. See the comment at the top of this file.")


def run_harness(out_dir, home):
    # The folders must exist: on Linux .NET returns an EMPTY path for a special folder that does not exist,
    # and the program would then write its logs relative to the current folder. It also runs from inside
    # the throw-away folder, so even then nothing lands in the repository.
    for sub in ("Documents", ".config", os.path.join(".local", "share"), ".cache"):
        os.makedirs(os.path.join(home, sub), exist_ok=True)
    env = dict(os.environ, HOME=home, XDG_CONFIG_HOME=os.path.join(home, ".config"),
               XDG_DATA_HOME=os.path.join(home, ".local", "share"), XDG_CACHE_HOME=os.path.join(home, ".cache"),
               XDG_DOCUMENTS_DIR=os.path.join(home, "Documents"))
    cmd = ["dotnet", DLL, "--capture-shots", out_dir]
    if not os.environ.get("DISPLAY"):
        if not shutil.which("xvfb-run"):
            sys.exit("No display and no xvfb-run. Install it (Debian/Ubuntu: sudo apt install xvfb) and try again.")
        cmd = ["xvfb-run", "-a", "-s", "-screen 0 1920x1200x24"] + cmd
    subprocess.run(cmd, env=env, cwd=home, capture_output=True, timeout=600)
    log = os.path.join(out_dir, "_log.txt")
    text = open(log, encoding="utf-8").read() if os.path.isfile(log) else ""
    if "DONE OK" not in text:
        sys.exit("The capture harness did not finish:\n" + text[-2000:])


def capture(doc):
    require_linux()
    print("Building IcomRigControl.UI (Release)…")
    if subprocess.run(["dotnet", "build", UI, "-c", "Release", "-v", "q", "-nologo"]).returncode != 0:
        sys.exit("Build failed — fix it, then run capture.py again.")
    with tempfile.TemporaryDirectory(prefix="irc-shots-") as tmp:
        out_dir, home = os.path.join(tmp, "out"), os.path.join(tmp, "home")
        os.makedirs(home)
        print("Running the program's screenshot harness in demo mode…")
        run_harness(out_dir, home)
        failed = []
        for row in doc["shots"]:
            if row["kind"] != "AUTO" or row.get("scripted") is False:
                continue
            src, dst = os.path.join(out_dir, row["source"]), target(row)
            if not os.path.isfile(src):
                failed.append(f"{row['file']} (the harness made no {row['source']})")
                continue
            os.makedirs(os.path.dirname(dst), exist_ok=True)
            if row.get("annotate"):
                r = subprocess.run([sys.executable, ANNOTATE, src, dst, row["annotate"]], capture_output=True, text=True)
                if r.returncode != 0:
                    failed.append(f"{row['file']} (callouts: {r.stderr.strip()[-200:]})")
                    continue
            else:
                shutil.copyfile(src, dst)
            print(f"  ✓ {row['guide']}/{row['file']}  ← {row['source']}")
    return failed


def report(doc):
    missing = [r for r in doc["shots"] if not os.path.isfile(target(r))]
    owner = [r for r in doc["shots"] if r["kind"] in ("LIVE", "PHOTO")]
    held = [r for r in doc["shots"] if r["kind"] == "AUTO" and r.get("scripted") is False]
    made = sum(1 for r in doc["shots"] if r["kind"] == "AUTO") - len(held)
    print(f"Screenshots: {len(doc['shots'])} in the shot list — {made} made by capture.py, {len(held)} AUTO kept "
          f"until re-scripted, {len(owner)} for the owner (LIVE/PHOTO), {len(missing)} missing.")
    for r in held:
        print(f"    kept: {r['guide']}/{r['file']} — {r.get('note', '')}")
    if missing:
        print("  Missing (the guide shows a placeholder):")
        for r in missing:
            print(f"    - {r['guide']}/{r['file']} ({r['kind']})")


def write_markdown(doc):
    lines = ["# IcomRigControl — screenshot shot list", "",
             "*Generated from `docs/internal/screenshots/shotlist.json` by `python docs/screenshots/capture.py --list`. "
             "Do not edit by hand.*", "",
             "**AUTO** pictures are retaken by `python docs/screenshots/capture.py` (Linux). **PHOTO** and **LIVE** "
             "pictures are taken by the owner.", "",
             "## For the owner (PHOTO / LIVE)", "",
             "| Guide | File | What to show | Chapter |", "|---|---|---|---|"]
    for r in doc["shots"]:
        if r["kind"] != "AUTO":
            have = "" if os.path.isfile(target(r)) else " (missing)"
            lines.append(f"| {r['guide']} | `{r['file']}`{have} | {r['shows']} | {r['used_by']} |")
    lines += ["", "## Made by capture.py (AUTO)", "", "| Guide | File | Window | Chapter |", "|---|---|---|---|"]
    for r in doc["shots"]:
        if r["kind"] == "AUTO":
            how = r["source"] + (f" + callouts ({r['annotate']})" if r.get("annotate") else "")
            if r.get("scripted") is False:
                how += " — kept until re-scripted"
            lines.append(f"| {r['guide']} | `{r['file']}` | {how} | {r['used_by']} |")
    with open(SHOTLIST_MD, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines) + "\n")
    print(f"Wrote {os.path.relpath(SHOTLIST_MD, REPO)}")


def main(argv):
    doc = load()
    if "--report" in argv:
        report(doc)
        return 0
    if "--list" in argv:
        write_markdown(doc)
        return 0
    failed = capture(doc)
    write_markdown(doc)
    report(doc)
    if failed:
        print("Failed:\n  " + "\n  ".join(failed))
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
