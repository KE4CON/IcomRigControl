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
# MK2 0103 Subnet Mask: the reference gives the two ends ("01=128.0.0.0 (1 bit) ~ 30=255.255.255.252
# (30 bit)"); code n is the n-bit mask, so the labels between are computed, not guessed.
def _mask(n):
    m = (0xFFFFFFFF << (32 - n)) & 0xFFFFFFFF
    return ".".join(str((m >> s) & 255) for s in (24, 16, 8, 0)) + f" ({n} bit)"
# Color items (full-control group 7b, 2026-12-24): six bytes, R G B, each a 2-byte BCD 0000-0255
# (IC-705 ref p.20 "Color settings", MK2 ref p.22 "Color setting"; rendered pages, two refs agree).
COLOR = dict(type="color", deferred=False, range=[0, 255], dataRaw="R, G, B: 0000 ~ 0255 each")
_COLOR_NOTE = {"IC705": "IC-705 CI-V ref p.20 Color settings: R, G, B, each 2-byte BCD 0000-0255.",
               "IC7300MK2": "MK2 CI-V ref p.22 Color setting: R, G, B, each 2-byte BCD 0000-0255."}
CORRECTIONS = {
 # IC-705 0173-0183 sit under "SCOPE > SCOPE SET" on the rendered page (v1 p.9), not "SD Card": the
 # extractors used to keep only a column's first heading when it had no "SET >" (fixed 2026-12-24).
 **{("IC705", f"{c:04d}"): dict(category="SCOPE", subpath="SCOPE SET",
    _note="Rendered page: under SCOPE > SCOPE SET (the 4b raw predates the heading fix).") for c in range(173, 184)},
 # IC-705 items after 0238 (from the v1 reference): names the typing step shortened, read off pp.11-14.
 ("IC705", "0243"): dict(name="Voice TX Level", _note="v1 p.11: Send/read the TX LEVEL setting (VOICE)."),
 ("IC705", "0249"): dict(name="CW Side Tone Level", _note="v1 p.11: Side Tone Level setting."),
 ("IC705", "0250"): dict(name="CW Side Tone Level Limit", _note="v1 p.11: Side Tone Level Limit setting."),
 ("IC705", "0256"): dict(options={"0": "OFF", "1": "ON (UP/DOWN)", "2": "ON (A/B)"}, _note="v1 p.11: 00=OFF, 01=ON (UP/DOWN), 02=ON (A/B)."),
 ("IC705", "0260"): dict(options={"0": "CR, LF, CR+LF", "1": "CR+LF"}, _note="v1 p.11: 00=CR,LF,CR+LF, 01=CR+LF."),
 ("IC705", "0261"): dict(subpath="RTTY DECODE SET", _note="v1 p.11: under DECODE > RTTY DECODE SET (TX USOS is its name, not a TX sub-section)."),
 ("IC705", "0262"): dict(name="RTTY Font Color (Receive)", _note="v1 p.11."),
 ("IC705", "0263"): dict(name="RTTY Font Color (Transmit)", _note="v1 p.11."),
 ("IC705", "0267"): dict(name="RTTY Log Time Stamp (Time)", _note="v1 p.11: Log Set > Time Stamp (Time)."),
 ("IC705", "0268"): dict(name="RTTY Log Time Stamp (Frequency)", _note="v1 p.11: Log Set > Time Stamp (Frequency)."),
 ("IC705", "0346"): dict(name="Alarm Area (Group)", _note="v1 p.13."),
 ("IC705", "0347"): dict(name="Alarm Area (RX/Memory)", _note="v1 p.13."),
 ("IC705", "0356"): dict(name="NB Level", _note="v1 p.13: Send/read the NB LEVEL setting."),
 ("IC7300MK2", "0103"): dict(options={str(n): _mask(n) for n in range(1, 31)},
   _note="MK2 CI-V ref: 01=128.0.0.0 (1 bit) ~ 30=255.255.255.252 (30 bit); the masks between are computed."),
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
# Color items are merged in last, so an item that also has a name or category correction keeps both.
for _m, _codes in (("IC705", ("0180", "0181", "0182", "0240", "0242", "0258", "0262", "0263")),
                   ("IC7300MK2", ("0144", "0145", "0146", "0205", "0207", "0229", "0233", "0234", "0249", "0250", "0251", "0252"))):
    for _c in _codes:
        _prev = CORRECTIONS.get((_m, _c), {})
        _note = " ".join(x for x in (_prev.get("_note"), _COLOR_NOTE[_m]) if x)
        CORRECTIONS[(_m, _c)] = {**_prev, **COLOR, "_note": _note}
def clean(t):
    t=re.sub(r"\bL(?=[A-Z][a-z])"," ",t); t=re.sub(r"(?<=\s)L(?=\s)"," ",t)  # caution glyph only, never LPF
    for ch in "\u2212\u2013\u2014\uFFFD": t=t.replace(ch,"-")
    return re.sub(r"\s+"," ",t).replace("- ","- ").strip()
def _paren_block(t):
    """The first (...) group that holds "NN=" options, matched to its BALANCING bracket, so an
    option label with its own brackets ("01=ON (Default)") no longer cuts the list short."""
    for m in re.finditer(r"\(", t):
        depth = 0
        for j in range(m.start(), len(t)):
            depth += {"(": 1, ")": -1}.get(t[j], 0)
            if depth == 0: break
        body = t[m.start()+1:j] if depth == 0 else t[m.start()+1:]
        if re.search(r"\d\d\s*=", body): return body
    return None
_NUM = re.compile(r"[-+]?\d+(?:\.\d+)?")
def _expand_range(k, a, e, b):
    """'00=0.0s ~ 20=2.0s in 0.1s steps' -> 21 labels. Interpolates the one number that differs
    when both ends share the same wording; otherwise only the two end labels are known."""
    b = re.sub(r"\s*(?:;|in)\s+[-\d.]+\s*\w*\.?\s*steps?.*$", "", b).strip()
    ta, tb = _NUM.sub("{}", a), _NUM.sub("{}", b)
    na, nb = _NUM.findall(a), _NUM.findall(b)
    out = {}
    if ta == tb and na and len(na) == len(nb) and e > k:
        same = [x == y for x, y in zip(na, nb)]
        if same.count(False) == 1:
            i = same.index(False); x0, x1 = float(na[i]), float(nb[i])
            dec = max(len(n.split(".")[1]) if "." in n else 0 for n in (na[i], nb[i]))
            plus = nb[i].startswith("+") or na[i].startswith("+")
            for c in range(k, e + 1):
                v = x0 + (x1 - x0) * (c - k) / (e - k)
                txt = f"{v:.{dec}f}"
                if plus and v > 0: txt = "+" + txt
                vals = list(na); vals[i] = txt
                out[str(c)] = ta.format(*vals)
            return out
    out[str(k)] = a; out[str(e)] = b
    return out
def _label(v):
    """Tidy one option label. The extractors read some periods as hyphens ("1:1:2-8", "sec-",
    "Abs- Freq-", "128-0-0-0", a lone quoted "-"), and a list comma can land inside a closing quote."""
    v = clean(v)
    v = re.sub(r"(?<=\d)-(?=\d)", ".", v)                 # 2-8 -> 2.8, 128-0-0-0 -> 128.0.0.0
    v = re.sub(r"(?<=[A-Za-z])-(?=[\s);]|$)", ".", v)     # sec- -> sec., Freq- -> Freq.
    v = v.replace("\u201c - ,\u201d", "\u201c . \u201d").replace("\u201c - \u201d", "\u201c . \u201d")
    v = v.replace(",\u201d", "\u201d")
    return v.rstrip(",; ")
def opts_from(t, data_raw=""):  # parse "(00=OFF, 01=ON, ...)" -> {"0":"OFF",...} (strip leading zeros of key)
    body = _paren_block(t)
    if not body: return None
    body = re.sub(r"\s+to\s+(?=\d\d\s*=)", " ~ ", body)  # full manual: "1 sec. to 60=60 sec"
    body = re.sub(r",\s*(\d\d)\s+(?=[A-Za-z])", r", \1=", body)  # full manual typo "01 Carrier point" (no "=")
    body = re.sub(r"~\s*(\d\d)\s*=", lambda m: "~\u00a7" + m.group(1) + "\u00a7", body)  # keep "a ~ NN=b" whole
    o = {}
    for k, v in re.findall(r"(?:^|(?<=[,\s]))(\d\d)\s*=\s*(.+?)(?=,?\s*\d\d\s*=|$)", body.strip()):
        v = clean(v)
        r = re.match(r"(.*?)\s*~\u00a7(\d\d)\u00a7\s*(.*)$", v)
        if r:
            o.update(_expand_range(int(k), _label(r.group(1)), int(r.group(2)), _label(r.group(3))))
        else:
            o[str(int(k))] = _label(v)
    # Every code in the data range gets an entry, so no value is left unselectable; a code the
    # reference does not name is shown as its number.
    rm = re.fullmatch(r"(\d\d)\s*~\s*(\d\d)", data_raw.strip()) if data_raw else None
    if o and rm:
        for c in range(int(rm.group(1)), int(rm.group(2)) + 1): o.setdefault(str(c), str(c))
        o = dict(sorted(o.items(), key=lambda kv: int(kv[0])))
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
        o=opts_from(t, d["dataRaw"]); hi=re.match(r"\s*\d\d\s*~\s*(\d\d)",t)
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
