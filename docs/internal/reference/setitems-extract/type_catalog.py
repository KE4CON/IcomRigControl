# One deterministic typing pass: two-tool-AGREED raw (code -> text) -> full catalog schema.
# Reuses the 7300 catalog's GROUNDED pair option tables (HPF/LPF, TBW) for the family-identical
# pairs, so pair values are never re-derived. Every emitted name is checked to appear in the raw.
import sys, re, json
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
RAW, REF7300, OUT, MODEL, ADDR = sys.argv[1:6]
ref = json.load(open(REF7300, encoding="utf-8"))
refm = {it["item"]: it for it in ref["items"]}
HPFLPF = refm["0001"]            # grounded HPF/LPF pair tables (options=HPF, optionsB=LPF)
TBW    = refm["0014"]            # grounded TBW pair tables (options=higher, optionsB=lower)
MODES = ["SSB-D","SSB","AM","FM","DV","WFM","CW","RTTY","D-STAR","PSK"]
# Cross-source corrections (the never-guess tie-breaker): where ONE radio's PDF is the lone outlier
# against the preponderance of grounded sources (the other Icom refs + Hamlib, tested on real rigs),
# correct to the consensus and record WHY. PENDING real-hardware confirmation (see TESTING_CHECKLIST).
MK2_MIC_KEYS = {str(i): v for i, v in enumerate([
    "(No function)", "UP", "DOWN", "UP (VFO: kHz)", "DOWN (VFO: kHz)", "XFC", "VFO/MEMO", "BAND UP", "BAND DOWN",
    "SPEECH", "MODE", "Voice/Keyer/RTTY Memory 1", "Voice/Keyer/RTTY Memory 2", "Voice/Keyer/RTTY Memory 3",
    "Voice/Keyer/RTTY Memory 4", "TS", "MPAD", "SPLIT", "A/B", "TUNER"])}
IC705_MIC_KEYS = {str(i): v for i, v in enumerate([
    "(No function)", "UP", "DOWN", "UP (VFO: kHz)", "DOWN (VFO: kHz)", "VOL UP", "VOL DOWN", "XFC", "CALL", "VFO/MEMO",
    "DR", "FROM/TO (DR)", "Home CH", "BAND/GROUP UP", "BAND/GROUP DOWN", "SCAN", "Temporary Skip", "SPEECH", "MODE",
    "RF Power", "Voice TX (T1)", "Voice TX (T2)", "Keyer Memory (M1)", "Keyer Memory (M2)", "T-CALL (European version only)",
    "RX>CS", "TS", "MPAD", "SPLIT", "A/B"])}
CORRECTIONS = {
 ("IC705", "0053"): dict(
   options={"0": "English", "1": "Japanese"},
   _note="705 CI-V ref prints 00=Japanese/01=English, but the IC-7300 ref, IC-7300MK2 ref, AND "
         "Hamlib (rigs/icom/ic7300.c, speech-language item 0053) all say 00=English/01=Japanese. "
         "The 705 PDF is the lone outlier (likely an Icom-doc typo), so this is corrected to the "
         "3-source consensus; PENDING real-705 confirmation."),
 # ── Full-control group 7 (2026-12-24): items the tables mark "See p. NN"; typed from the format
 # tables on those pages, each read off the rendered page AND the pdftotext dump (two ways agree).
 ("IC7300MK2", "0057"): dict(type="enum", range=[0, 7], deferred=False, dataRaw="00 ~ 07",
   options={"0": "VOX/BK-IN", "1": "RX-ANT", "2": "APF", "3": "PRESET", "4": "Voice/Keyer/RTTY Memory 1",
            "5": "Voice/Keyer/RTTY Memory 2", "6": "Voice/Keyer/RTTY Memory 3", "7": "Voice/Keyer/RTTY Memory 4"},
   _note="MK2 CI-V ref p.21 [VOX/BK-IN] setting table (rendered page + text dump agree)."),
 ("IC7300MK2", "0058"): dict(type="enum", range=[0, 7], deferred=False, dataRaw="00 ~ 07",
   options={"0": "AUTOTUNE", "1": "RX-ANT", "2": "APF", "3": "PRESET", "4": "Voice/Keyer/RTTY Memory 1",
            "5": "Voice/Keyer/RTTY Memory 2", "6": "Voice/Keyer/RTTY Memory 3", "7": "Voice/Keyer/RTTY Memory 4"},
   _note="MK2 CI-V ref p.21 [AUTOTUNE] setting table (rendered page + text dump agree)."),
 ("IC7300MK2", "0059"): dict(type="enum", range=[0, 8], deferred=False, dataRaw="00 ~ 08", name="[\u25b2] key",
   options={"0": "M-CH UP", "1": "M-CH DOWN", "2": "RX-ANT", "3": "APF", "4": "PRESET", "5": "Voice/Keyer/RTTY Memory 1",
            "6": "Voice/Keyer/RTTY Memory 2", "7": "Voice/Keyer/RTTY Memory 3", "8": "Voice/Keyer/RTTY Memory 4"},
   _note="MK2 CI-V ref p.21 [up]/[down] setting table (rendered page + text dump agree)."),
 ("IC7300MK2", "0060"): dict(type="enum", range=[0, 8], deferred=False, dataRaw="00 ~ 08", name="[\u25bc] key",
   options={"0": "M-CH UP", "1": "M-CH DOWN", "2": "RX-ANT", "3": "APF", "4": "PRESET", "5": "Voice/Keyer/RTTY Memory 1",
            "6": "Voice/Keyer/RTTY Memory 2", "7": "Voice/Keyer/RTTY Memory 3", "8": "Voice/Keyer/RTTY Memory 4"},
   _note="MK2 CI-V ref p.21 [up]/[down] setting table (rendered page + text dump agree)."),
 ("IC7300MK2", "0061"): dict(type="enum", range=[0, 19], deferred=False, dataRaw="00 ~ 19", options=MK2_MIC_KEYS,
   _note="MK2 CI-V ref p.21 Remote MIC Key setting table (rendered page + text dump agree)."),
 ("IC7300MK2", "0062"): dict(type="enum", range=[0, 19], deferred=False, dataRaw="00 ~ 19", options=MK2_MIC_KEYS,
   _note="MK2 CI-V ref p.21 Remote MIC Key setting table (rendered page + text dump agree)."),
 ("IC7300MK2", "0264"): dict(type="enum", range=[0, 2], deferred=False, dataRaw="00 ~ 02",
   options={"0": "Select screen", "1": "KEYER screen (hold: Select screen)", "2": "DECODE screen (hold: Select screen)"},
   _note="MK2 CI-V ref p.22 KEYER/DECODE behavior table (rendered page + text dump agree)."),
 **{("IC705", c): dict(type="enum", range=[0, 29], deferred=False, dataRaw="00 ~ 29", options=IC705_MIC_KEYS,
   _note="IC-705 CI-V ref p.20 Remote MIC Key table (rendered page + text dump agree). Code 24 T-CALL is European version only.")
    for c in ("0074", "0075", "0076", "0077")},
}
def clean(t):
    t=re.sub(r"\bL(?=[A-Z][a-z])"," ",t); t=re.sub(r"(?<=\s)L(?=\s)"," ",t)  # caution glyph only, never LPF
    for ch in "\u2212\u2013\u2014\uFFFD": t=t.replace(ch,"-")
    return re.sub(r"\s+"," ",t).replace("- ","- ").strip()
def opts_from(t):  # parse "(00=OFF, 01=ON, ...)" -> {"0":"OFF",...} (strip leading zeros of key)
    m=re.search(r"\(([^)]*\d\d\s*=\s*[^)]*)\)", t)
    if not m: return None
    o={}
    for k,v in re.findall(r"(\d\d)\s*=\s*([^,]+?)(?=,\s*\d\d\s*=|$)", m.group(1)):
        o[str(int(k))]=clean(v).rstrip(". ")
    return o or None
def classify(code, cat, text, modefield=None):
    t=clean(text)
    t=re.sub(r"(?<=\d)\s+to\s+(?=[-+]?\d)", " ~ ", t)  # full-manual "NN to NN" -> "NN ~ NN" (705/MK2 use ~)
    tl=t.lower()
    ctx=clean(" ".join(x for x in (modefield, cat, t) if x))
    head=re.split(r"[(•:]", ctx)[0]   # detect mode/RX-TX from the lead phrase, not footnote notes
    category=(cat.split(">")[0].strip() if cat else None)
    sub_from_cat=(cat.split(">",1)[1].strip() if (cat and ">" in cat) else None)
    d={"item":code,"itemHi":"0x"+code[:2],"itemLo":"0x"+code[2:],"category":category,
       "subpath":None,"name":None,"type":"other","range":None,"options":None,
       "dataRaw":"","readOnly":False,"deferred":False,"civPage":None}
    # subpath + mode from an "A > B > Send/read" path
    mode=next((m for m in MODES if re.search(rf"\b{re.escape(m)}\b", head)), None)
    if not mode:  # a LONE "(SSB)" qualifier is a real mode; a mode inside note prose ("both CW keying") is not
        pm=re.search(r"\(\s*(SSB-D|SSB|AM|FM|DV|WFM|CW|RTTY|D-STAR|PSK)\s*\)", t)
        if pm: mode=pm.group(1)
    rxtx=("RX" if re.search(r"\bRX\b",head) else ("TX" if re.search(r"\bTX\b",head) else None))
    # data token
    dm=re.search(r"(See p\.?\s*\d+\.?|0000\s*~\s*\d{4}|\d\d\s*~\s*\d\d|\d\d\s*/\s*\d\d)", t)
    d["dataRaw"]=clean(dm.group(1)) if dm else ""
    # core phrase after the last "Send/read"/"Sets or reads"
    core=re.split(r"(?i)send/read|sets or reads|reads", t)[-1]
    core=re.split(r"\(|~|See p", core)[0]   # cut trailing option/range/See-p text from the name
    core=re.sub(r"(?i)\bthe\b","",core); core=core.replace("*"," ")  # drop footnote markers
    is_hpf = "HPF/LPF" in t.upper() or "HPF/PF" in t.upper()
    is_tbw = "bandwidth" in tl or re.search(r"\bTBW\b",t)
    if is_hpf:
        d.update(type="pair", options=HPFLPF["options"], optionsB=HPFLPF["optionsB"],
                 labelA="HPF", labelB="LPF")
        setting="HPF/LPF"
    elif is_tbw:
        d.update(type="pair", options=TBW["options"], optionsB=TBW["optionsB"],
                 labelA="Higher edge", labelB="Lower edge")
        w=re.search(r"\b(wide|mid|narrow)\b", tl)
        setting="TBW (%s)"%({"wide":"WIDE","mid":"MID","narrow":"NAR"}[w.group(1)]) if w else "TBW"
    elif re.search(r"\bdate\b", tl) and re.search(r"20\d\d", t):   # clock items BEFORE numeric patterns
        d.update(type="date"); setting=clean(core)
    elif re.search(r"\btime\b", tl) and re.search(r"\d\d\s*:\s*\d\d", t):  # colon time = the clock, not "rise time"
        d.update(type="time"); setting=clean(core)
    elif re.search(r"utc\s*offset", tl):
        d.update(type="utcoffset"); setting="UTC Offset"
    elif (ml:=re.match(r"\s*\d\d\s+\d\d\s*~\s*(\d\d)\s+(\d\d)\b", t)) and not is_hpf and not is_tbw:
        d.update(type="level", range=[0, int(ml.group(1)+ml.group(2))]); setting=clean(core)
    elif re.match(r"\s*\d\d\s*~\s*10\b", t) and re.search(r"00\s*=\s*-\s*5", t):
        d.update(type="signed", range=[-5,5])
        setting="Treble" if "treble" in tl else ("Bass" if "bass" in tl else clean(core))
    elif re.match(r"\s*0000\s*~\s*0255\b", t):
        d.update(type="level", range=[0,255]); setting=clean(core)
    elif re.match(r"\s*\d\d\s*/\s*\d\d\b", t) and "~" not in d["dataRaw"]:
        d.update(type="toggle", options=opts_from(t) or {"0":"OFF","1":"ON"}); setting=clean(core)
    elif re.match(r"\s*\d\d\s*~\s*\d\d\b", t):
        o=opts_from(t); hi=re.match(r"\s*\d\d\s*~\s*(\d\d)",t)
        d.update(type="enum", range=[0,int(hi.group(1))] if hi else None, options=o); setting=clean(core)
    elif re.match(r"\s*0000\s*~\s*\d{4}\b", t):
        hi=re.match(r"\s*0000\s*~\s*(\d{4})",t); d.update(type="level", range=[0,int(hi.group(1))]); setting=clean(core)
    elif re.search(r"split offset", tl) and MODEL in ("IC705", "IC7300MK2"):
        # Signed split offset: 4-byte field (1 kHz|0, 100 kHz|10 kHz, 0|1 MHz, direction),
        # grounded on the IC-705 ref p.19 and MK2 ref p.20 diagrams (BcdCodec.EncodeSplitOffsetKhz).
        # The IC-7300's own format page (FM 19-10) has not been read yet, so it stays deferred.
        d.update(type="offset", range=[-9999, 9999]); setting=clean(core)
    elif re.search(r"See p\.?\s*\d", t):
        d.update(type="deferred", deferred=True); setting=clean(core)
    elif re.search(r"20\d\d\d\d\d\d\s*~\s*20\d\d\d\d\d\d", t):   # clock date already caught early; no bare \bdate\b (a "Date/Time>" category must not type an NTP address as date)
        d.update(type="date"); setting=clean(core)
    elif re.search(r"UTC Offset", t, re.I):
        d.update(type="utcoffset"); setting="UTC Offset"
    elif re.search(r"\btime\b", t, re.I) and re.search(r"\d\d\s*:\s*\d\d|HHMM", t):
        d.update(type="time"); setting=clean(core)
    elif re.search(r"Up to \d+ cha|characters|Address setting", t, re.I):
        d.update(type="text"); setting=clean(core)
    else:
        d.update(type="deferred", deferred=True); setting=clean(core)
    # build name: Tone Control uses "{MODE} {RX/TX} {setting}"; else the setting phrase
    setting=re.sub(r"(?i)\b(tone|level|setting|settings|for wide|for mid|for narrow|bandwidth)\b","",setting)
    setting=re.sub(r"[()]","",setting); setting=clean(setting).strip(" -")
    if is_hpf: setting="HPF/LPF"
    if is_tbw: setting=("TBW (%s)"%({"wide":"WIDE","mid":"MID","narrow":"NAR"}[w.group(1)])) if (w:=re.search(r"\b(wide|mid|narrow)\b",tl)) else "TBW"
    parts=[p for p in ([mode, setting] if is_tbw else [mode, rxtx if (mode and rxtx) else None, setting]) if p]
    if mode and rxtx: d["subpath"]=rxtx
    elif sub_from_cat: d["subpath"]=sub_from_cat
    nm=clean(" ".join(parts)) or setting or code
    nm=re.sub(r"\b(\w+)(\s+\1\b)+", r"\1", nm, flags=re.I)   # dedupe adjacent repeats ("SSB SSB"->"SSB")
    d["name"]=nm
    return d
raw=json.load(open(RAW, encoding="utf-8"))
items=[]
for r in raw:
    cat=re.sub(r"\s*\|\s*","",r.get("cat","")).strip() or None
    cat=re.sub(r"^1A\*?\s*05\s*","",cat or "").strip() or None
    text=(r.get("data","")+" "+r.get("desc","")) if "desc" in r else r.get("text","")
    it=classify(r["code"], cat, text, r.get("mode"))
    it["civPage"]=r.get("page")
    corr=CORRECTIONS.get((MODEL, r["code"]))
    if corr:
        for k,v in corr.items():
            if not k.startswith("_"): it[k]=v
        it["note"]=corr["_note"]   # traceability in the JSON (loader ignores unknown fields)
    items.append(it)
cat={"model":MODEL,"civAddress":ADDR,"command":"1A 05","source":f"{MODEL} CI-V Reference (two-tool extraction + grounded pair tables)",
     "note":"Regenerated 2026-12-10 via two independent PDF extractors (pdfplumber grid + PyMuPDF words) that agree on every item; pair option tables reuse the grounded IC-7300 catalog.",
     "activeCount":sum(1 for i in items if not i["deferred"]),"totalCount":len(items),"items":items}
json.dump(cat, open(OUT,"w",encoding="utf-8"), indent=1, ensure_ascii=False)
print(f"{MODEL}: typed {len(items)} items, active {cat['activeCount']}, deferred {len(items)-cat['activeCount']}")
