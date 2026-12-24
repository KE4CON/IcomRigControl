# IC-7300 ONLY: the full-manual CI-V table is a FLAT list (no category headers, unlike the
# 705/MK2 references), so category is DERIVED, not read from the source. We cross-reference the
# already-correct, hardware-grounded IC-705 catalog by setting-name (most precise), then fall back
# to keyword rules for 7300-only items. The ITEMS (code/type/options) are fully grounded by the
# two-tool extraction; only the GROUPING is this derived convenience layer.
# Also applies the IMAGE-VERIFIED values for the two multi-row-option items the tools under-captured
# (0024 Band Edge Beep, 0155 contest Number Style) -- read by a human off the rendered page 162/164.
import sys, re, json
sys.stdout.reconfigure(encoding="utf-8", errors="replace")
CAT, REF705 = sys.argv[1], sys.argv[2]
cat = json.load(open(CAT, encoding="utf-8"))
ref = json.load(open(REF705, encoding="utf-8"))["items"]
# Match only against IC-705 items 0001-0238: items 0239-0362 (added 2026-12-24) would move about half
# of the 7300's keyer / decode / scan settings into new groups and leave the rest in Function. A
# regroup of the 7300 by its own menus (KEYER, DECODE, SCAN ...) is its own change.
ref = [i for i in ref if int(i["item"]) <= 238]

def norm(s): return re.sub(r"[^a-z0-9]", "", (s or "").lower())
MODES = ("ssb-d","ssb","am","fm","dv","wfm","cw","rtty","d-star","psk")
def core(name):           # strip a leading mode + RX/TX so "SSB RX HPF/LPF" ~ "HPF/LPF"
    n = (name or "").lower()
    for m in MODES: n = re.sub(rf"\b{re.escape(m)}\b", " ", n)
    n = re.sub(r"\b(rx|tx)\b", " ", n)
    return norm(n)
ref_name = {norm(i["name"]): i.get("category") for i in ref}
ref_core = {}
for i in ref: ref_core.setdefault(core(i["name"]), i.get("category"))

# keyword fallback for items the 705 has no equivalent of (ordered; first hit wins)
KW = [(("hpf","lpf","bass","treble","tbw","bandwidth"),             "Tone Control/TBW"),
      (("scope","waterfall","spectrum","fft","oscilloscope","sweep","marker","edge"), "SCOPE"),
      (("acc","usb","ci-v","civ","mod input","keypad","data transfer","data mode",
        "transmission control","keying line","output to","ptt port","ip+"),          "Connectors"),
      (("display","screen","backlight","opening message","font","language","lcd","keyboard"), "Display"),
      # NB: no date/time keyword -- "time" is too greedy (Time-Out Timer, rise time, time stamp);
      # true clock items are routed to Time Set by their TYPE (date/time/utcoffset) instead.
      (("utc offset","station clock"),                               "Time Set"),
      (("qso record","recorder","rx audio recording","log","voice","play","skip time"), "QSO/RX Log")]
def keyword_cat(name):
    nl = (name or "").lower()
    for keys, c in KW:
        if any(k in nl for k in keys): return c
    return "Function"

# ---- image-verified overrides (read off rendered page 162 / 164) ----
OVERRIDE = {
 "0024": dict(name="Band Edge Beep", type="enum", range=[0,3], deferred=False, dataRaw="00 ~ 03",
              options={"0":"OFF","1":"ON (default amateur band)","2":"ON (user setting)",
                       "3":"ON (user setting/TX limit)"}),
 "0155": dict(name="Number Style", type="enum", range=[0,4], deferred=False, dataRaw="00 ~ 04",
              options={"0":"Normal","1":"190→ANO","2":"190→ANT","3":"90→NO","4":"90→NT"}),
}
# Assignment order (keyword-primary avoids 705 name-collisions like a "date" item in the 705's
# SD Card section shadowing the clock): (1) clock TYPES are unambiguous -> Time Set; (2) a confident
# keyword wins; (3) only the ambiguous "Function" default is refined by a 705 name/core match.
by_type = matched = keyword = 0
for it in cat["items"]:
    if it["item"] in OVERRIDE:
        it.update(OVERRIDE[it["item"]])
    if it["type"] in ("date", "time", "utcoffset"):
        it["category"] = "Time Set"; by_type += 1; continue
    kc = keyword_cat(it["name"])
    if kc != "Function":
        it["category"] = kc; keyword += 1; continue
    nm, co = norm(it["name"]), core(it["name"])
    it["category"] = ref_name.get(nm) or ref_core.get(co) or "Function"
    if ref_name.get(nm) or ref_core.get(co): matched += 1
    else: keyword += 1
cat["activeCount"] = sum(1 for i in cat["items"] if not i["deferred"])
cat["note"] = (cat["note"] + " Categories DERIVED (flat full-manual table has no headers): "
               "cross-referenced to the IC-705 catalog by setting name, keyword fallback for 7300-only items. "
               "0024/0155 values are image-verified off the rendered page.")
json.dump(cat, open(CAT, "w", encoding="utf-8"), indent=1, ensure_ascii=False)
print(f"7300 categories derived: {by_type} by clock-type, {keyword} by keyword, {matched} refined by 705 name/core")
