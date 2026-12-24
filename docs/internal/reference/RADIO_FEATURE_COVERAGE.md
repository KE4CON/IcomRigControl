# Radio Feature-Coverage Matrix (the "Big-Screen Duplicate" audit)

**Status:** v1 — 2026-12-10 (reconciled after PRs #143–149). Living document; update as gaps are closed.
**Owner directive (North Star, 2026-12-08):** *"I want our software to be the big-screen
duplicate of what we can see on the smaller radio screen."* Every feature a user can reach
on the rig's own screen/menus should have a place in IcomRigControl — **per radio**, so a
705-only feature we lack is a real gap for the 705 even if it is irrelevant to the 7300,
and vice-versa.

## How this was built (grounding — never guess)

Every row is grounded in the **real Icom manufacturer manuals** (not our app's menus, not
memory), which the owner provided:

| Radio | Manuals used |
| --- | --- |
| IC-7300 | Full Manual (`IC-7300_ENG_FM_12b.pdf`) + CI-V table (§19 / rigreference copy) |
| IC-7300MK2 | Basic (`..Basic_2c`) + Advanced (`..Advanced_0`) + CI-V (`..CI-V_0`) |
| IC-705 | Basic (`..Basic_9`) + Advanced (`..Advanced_3`) + CI-V (`..CI-V_4b`) |

The **feature universe** was enumerated from each radio's Set-mode tree (705 Basic §8,
MK2 Basic §8, 7300 FM §12), the Panel Description / multi-function menus, and the Scope
sections. The **"On CI-V?"** column is grounded in the CI-V reference command tables
(705 CI-V ref pp.3-5, plus the `1A 05` Set-item tree pp.17-21, `21` RIT, `1C 01` tuner,
`27` scope). The cross-model CI-V audit (see `CLAUDE.md` → CROSS-MODEL CI-V AUDIT and
memory `cross-model-civ-audit`) already confirmed the shared command set is **byte-identical**
across all three radios, so a CI-V-exposed feature is mirrorable on every radio that has it.
The **"In app"** column is grounded in the real source (`RadioPanelViewModel.BuildControls()`,
Transceiver, CivCommands), not CLAUDE.md prose.

## The honest ceiling

We can mirror **what CI-V exposes** + **what we can derive from the USB RX audio**. Features
that are purely RF/analog or display-only and genuinely **not on CI-V** cannot be mirrored
directly — chief example: the radio's own **audio scope / oscilloscope** (no CI-V command;
to be rebuilt from the USB audio as wrap-up item #8). Such rows are labeled, never claimed
as "covered."

## Legend

- **DONE** — mirrored in the app today (column says where).
- **PARTIAL** — partly mirrored; a specific sub-capability is missing.
- **GAP** — CI-V exposes it, the radio has it, we do **not** mirror it yet → a build item.
- **LOCAL** — radio-local hardware/display/UX setting, **not on CI-V** and not meaningful for
  a PC duplicate (e.g. LCD backlight auto-sensor, touch-screen calibration). Not a gap.
- **AUDIO** — not on CI-V; only obtainable by processing the USB audio ourselves.
- **OURS** — the radio's version isn't mirrored because the app already provides its **own**,
  better version of the capability (e.g. our own remote server, our own recorder).
- Radio columns: **7**=IC-7300, **M**=IC-7300MK2, **5**=IC-705. `Y`=has it, `—`=not present.

---

## A. Frequency, mode, VFO, band

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Set/read frequency | Y | Y | Y | 00/03/05 | VFO head + entry + click-to-tune | DONE |
| Set/read mode | Y | Y | Y | 01/04/06/07 | mode buttons | DONE |
| Tuning step | Y | Y | Y | 10 | step selector + dial | DONE |
| VFO A/B select, A=B equalize, A/B exchange | Y | Y | Y | 07 (00/01/A0/B0) | VFO row in the VFO head (A / B / A=B / A⇄B) | DONE |
| Split on/off | Y | Y | Y | 0F | Split toggle | DONE |
| Duplex DUP−/DUP+ (FM) + offset | — | — | Y | 0F 10/11/12, 0C/0D (705 only: the 7300/MK2 0F knows split 00/01 only) | DUP row + offset box in the VFO head, IC-705 only | DONE (2026-12-21: was wrongly shown on 7300/MK2) |
| Quick split | Y | Y | Y | 0F + 25 01 | Split toggle + a direct **TX-frequency entry box** (writes 25 01 to the unselected VFO, reads back) in the VFO head | DONE (covers the capability; a one-touch copy-and-split combo key is a minor local convenience, not replicated) |
| RIT frequency + on/off | Y | Y | Y | 21 00 / 21 01 | RIT bar in the VFO head (offset ± / Clear + RIT toggle) | DONE |
| ΔTX (TX offset) + on/off | Y | Y | Y | 21 02 | ΔTX toggle in the VFO head RIT bar (shared offset) | DONE |
| Band-aware band buttons | Y | Y | Y | 00 | band buttons (radio-aware) | DONE |
| Band stacking register recall | Y | Y | Y | **1A 01** | Band-stacking row in the drawer (band + register 1/2/3 + Recall → tunes to the stored freq/mode); band codes are model-specific (GENE=11 on 7300/MK2, 15 on 705; 705 adds 2m/70cm) | DONE |
| Memo pad (store/recall VFO) | Y | Y | Y | local | — | LOCAL |
| 1/4 tuning / fine tune | Y | Y | Y | local toggle | — | GAP (minor) |

## B. Receive controls

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| AF / volume | Y | Y | Y | 14 01 | AF slider | DONE |
| RF gain | Y | Y | Y | 14 02 | RF gain slider | DONE |
| Squelch | Y | Y | Y | 14 03 | Squelch slider | DONE |
| PBT 1 / PBT 2 (twin passband) | Y | Y | Y | 14 07 / 14 08 | PBT 1/2 sliders | DONE |
| Preamp (OFF/AMP1/AMP2) | Y | Y | Y | 16 02 | stepped Preamp | DONE |
| Attenuator (20 dB) | Y | Y | Y | 11 | ATT toggle | DONE |
| AGC (FAST/MID/SLOW) | Y | Y | Y | 16 12 | stepped AGC | DONE |
| Noise Blanker on/off + level | Y | Y | Y | 16 22 / 14 16 | NB toggle + NB level | DONE |
| Noise Reduction on/off + level | Y | Y | Y | 16 40 / 14 06 | NR toggle + NR level | DONE |
| Auto Notch (ANF) | Y | Y | Y | 16 41 | ANF toggle | DONE |
| Manual Notch on/off + position | Y | Y | Y | 16 48 / 14 0D (grounded; on/off was mis-noted 16 50, which is Dial lock) | Notch toggle + Notch pos | DONE |
| Manual Notch **width** (WIDE/MID/NAR) | Y | Y | Y | **16 57** (grounded; was mis-noted 5D) | stepped Notch width (drawer) | DONE |
| Twin Peak Filter (TPF, RTTY) | Y | Y | Y | 16 4F (was mis-noted 16 58, which is the SSB TX bandwidth) | TPF toggle | DONE |
| DSP IF filter **shape** (SHARP/SOFT) | Y | Y | Y | **16 56** (grounded; was mis-noted 5C) | stepped Filter shape (drawer) | DONE |
| IF filter select (FIL1/2/3) | Y | Y | Y | 06 (mode+filter) | stepped Filter | DONE |
| IF filter **width** of the selected filter | Y | Y | Y | **1A 03** (1 BCD index: SSB/CW 0-40 = 50 Hz-3.6 kHz, RTTY 0-31 = to 2.7 kHz, AM 0-49 = 200 Hz-10 kHz; grounded 705 CI-V p.5 + p.19; 7300/MK2 via Hamlib + wfview, community) | Filter width list + − / + (Console strip and Classic drawer), 2026-12-21 | DONE (hardware pending) |
| RX **HPF/LPF** passband edit (per-mode) | Y | Y | Y | **1A 05 00 01/04/07/10/11** (HPF+LPF BCD pair, grounded 7300 FM p.19-9) | Radio Menu → Tone Control/TBW (SSB/AM/FM/CW/RTTY, active on 7300; MK2/705 pending their own grounding) | DONE (7300) |
| Tone squelch on/off | Y | Y | Y | 16 43 | TSQL toggle | DONE |
| CTCSS tone-squelch frequency | Y | Y | Y | 1B 01 | TSQL tone picker | DONE |
| **DTCS** (digital tone squelch) on + code | Y | Y | Y | **16 4B** (on/off, grounded; was mis-noted 16 5D) **/ 1B 02** (code+polarity) | DTCS toggle + code picker + TX/RX polarity in the FM-tones panel | DONE |
| Full tone-squelch **type** (OFF/TONE/TSQL/DTCS) | Y | Y | Y | 16 42 Tone / 16 43 TSQL / 16 4B DTCS (there is no single "type" function — the three are independent on/off functions, grounded 705 CI-V p.4) | Tone / TSQL / DTCS function toggles | DONE |

## C. Transmit controls

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| RF output power | Y | Y | Y | 14 0A | RF power slider | DONE |
| Mic gain | Y | Y | Y | 14 0B | Mic gain slider | DONE |
| Speech compressor on/off + level | Y | Y | Y | 16 44 / 14 0E | COMP toggle + Comp level | DONE |
| Monitor on/off + level | Y | Y | Y | 16 45 / 14 15 | MONI toggle + Monitor level | DONE |
| VOX on/off + gain | Y | Y | Y | 16 46 / 14 16 | VOX toggle + VOX gain | DONE |
| Anti-VOX gain | Y | Y | Y | 14 17 | Anti-VOX slider | DONE |
| VOX delay / voice delay | Y | Y | Y | 1A 05 | Radio Menu → Function (VOX delay, VOX voice delay) | DONE |
| Repeater (CTCSS) tone on/off + freq | Y | Y | Y | 16 42 / 1B 00 | Tone toggle + Repeater tone picker | DONE |
| SSB TX **bandwidth** (WIDE/MID/NAR) | Y | Y | Y | **1A 05 00 14/15/16 + 01 96** (higher+lower edge pair, grounded 7300 FM p.19-9) | Radio Menu → Tone Control/TBW (TBW WIDE/MID/NAR + SSB-D, active on 7300; 705 Bass/Treble active, MK2/705 TBW-edge pending grounding) | DONE (7300) |
| **Tone control** TX/RX bass & treble (TBW) | Y | Y | Y | **1A 05 00xx** | Radio Menu → Tone Control/TBW (per-mode RX/TX Bass & Treble) | DONE |
| SEND output level (per band) | Y | Y | Y | 1A 05 | Radio Menu → Connectors (USB SEND, SEND Relay Output) | DONE |
| PTT (keyed) + TX-inhibit + SWR guard | Y | Y | Y | 1C 00 | PTT + master Receive-Only + SWR guard | DONE |
| Power on/off (remote) | Y | Y | Y | 18 | Power On/Off buttons | DONE |

## D. CW

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Keying speed | Y | Y | Y | 14 0C | CW speed slider | DONE |
| CW pitch | Y | Y | Y | 14 09 | CW pitch slider | DONE |
| Break-in OFF/Semi/Full | Y | Y | Y | 16 47 | stepped BK-IN | DONE |
| Break-in delay | Y | Y | Y | 14 0F | BK-IN delay slider | DONE |
| Keyer memory send (M1-M8 macros) | Y | Y | Y | 17 | Keyer window (up to 30 char) | DONE |
| Radio's own memory keyer M1-M8 (read / write, 70 char) | Y | Y | Y | 1A 02 | Keyer window: Radio's Memory Keyer section (Write only after Read) | DONE (group 4) |
| Keyer memory **edit**, contest serial, paddle/CW-KEY Set | Y | Y | Y | 1A 05 (CW-KEY Set) / local | Radio Menu → CW-KEY Set (paddle/keyer-repeat/CW-KEY options); keyer **text** memories edited via the Keyer window | PARTIAL (Set DONE) |
| CW decode (read) + Zero Beat + CW Auto filter | Y | Y | Y | AUDIO (not on CI-V) | CW Decode window | DONE (ours) |

## E. RTTY / data

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| RTTY mark freq / shift / polarity | Y | Y | Y | 1A 05 | Radio Menu → Function (RTTY Mark Frequency, Shift Width, Keying Polarity) + our own SW decode | DONE |
| RTTY decode + TX + Auto (shift/baud) | Y | Y | Y | AUDIO | RTTY window | DONE (ours) |
| RTTY memory (RT1-RT4) send | Y | Y | Y | local / 1A 05 | our own RTTY TX | OURS |
| Data-mode MOD source (MIC/USB/WLAN) | Y | Y | Y | 1A 05 | Radio Menu → Connectors (DATA MOD, DATA OFF MOD) | DONE |

## F. Spectrum scope / waterfall

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Waterfall + spectrum display | Y | Y | Y | 27 00 | Waterfall hero + freq axis + click-to-tune | DONE |
| Scope on/off | Y | Y | Y | 27 10/11 | auto on connect | DONE |
| Center vs Fixed mode (axis) | Y | Y | Y | 27 14 / 27 00 | Fixed-mode axis correct (just shipped) | DONE |
| Span (read + sync) | Y | Y | Y | 27 15 | span synced live | DONE |
| Span **set from app** | Y | Y | Y | 27 15 | Span box in the scope control strip (snaps to the nearest supported width) | DONE |
| Reference level (read) | Y | Y | Y | 27 19 | read back + synced | DONE |
| Reference level **set from app** | Y | Y | Y | **27 19** | Ref slider (−20..+20 dB, 0.5 dB) in the scope control strip | DONE |
| Fixed-edge frequencies set from app | Y | Y | Y | **27 1E** | In Fixed mode, an Edges setter in the scope strip (slot 1-4 + lower/higher MHz → stores via 27 1E and activates via 27 16); the range code is derived per-model from the lower frequency (codes 01-13 shared, 705 adds 14-17 for VHF/UHF) | DONE |
| Waveform type / FFT averaging / waterfall speed | Y | Y | Y | 1A 05 (scope set) | Radio Menu → Display (Waveform Type, Waterfall Speed/Size, FFT Averaging) | DONE |
| Scope-during-TX on/off | Y | Y | Y | 1A 05 0173 | Radio Menu → Display (Scope during Tx) | DONE |
| Markers / peak-hold | Y | Y | Y | local render | markers + click-to-tune | DONE (ours) |
| Radio's own **audio** scope/oscilloscope | — | — | — | **not on CI-V** | — | AUDIO (wrap-up #8) |

## G. Memory & scan

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Memory channels (read/write/edit, 1-99) | Y | Y | Y | 08 / 1A 00 | Memory editor: Read-all-from-radio + ICS-205 import + write-back (RX freq + mode); channel fields are shown **read-only** (no in-grid editing) | PARTIAL — read / import / write work, but a channel's freq/mode/name/tone **cannot be hand-edited in the grid** (read-only TextBlocks over an immutable `MemoryChannel` record); the "Add Channel" button makes a blank row with no way to fill it. Same class as the fixed split-TX bug → **GAP** |
| Memory tone + split write | Y | Y | Y | 1B/0F/25 | memory editor (pending HW confirm) | DONE |
| Memory groups / names | Y | Y | Y | 08 (group) | 705 groups: MEMORY line Group box (08 A0); names in the editor | DONE (group 3) |
| Select-memory flag (SEL1-3) | Y | Y | Y | 0E B0/B1/B2 | MEMORY line select-channel button + SEL scan button | DONE (group 3) |
| Memory write / M→VFO / clear, go to channel, P1/P2 | Y | Y | Y | 09 / 0A / 0B / 08 / 08 01 | MEMORY line (Write and Clear ask twice) | DONE (group 3) |
| **Scan** (programmed / memory / fine / select / mode) | Y | Y | Y | **0E / 0C / 0D** | SCAN row (Scan=0E 01 start, Stop=0E 00) + ∂F-scan span picker in the VFO head | DONE (group 3: every scan type via the scan type box, resume, SEL scan) |
| F-scan span | Y | Y | Y | **0E Ax** | ∂F scan control in the SCAN row (span ±5 kHz … ±1 MHz picker + ∂F Scan button; 0E Ax then 0E 03) | DONE |
| User band edges | Y | Y | Y | 1A 05 | — | **GAP** |

## H. Antenna tuner

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Internal/external tuner on/off, start tune | Y | Y | Y | **1C 01** (00/01/02) | ATU row (Tuner toggle + Tune) in the VFO head + a prominent Tune button on the controls line | DONE |
| Tuner select / auto-tune-on-band | Y | Y | Y | 1A 05 0365 | — | GAP (minor) |

## I. Meters

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| S-meter | Y | Y | Y | 15 02 | meter strip | DONE |
| Po / SWR / ALC / COMP | Y | Y | Y | 15 11-14 | meter strip (scaling corrected) | DONE |
| Supply V (Vd) / Current (Id) | Y | Y | Y | 15 15 / 15 16 | meter strip (model-aware scale) | DONE |
| Meter peak hold | Y | Y | Y | local display | — | LOCAL |

## J. Clock / time

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Set date / time / UTC offset | Y | Y | Y | 1A 05 (Time Set) | Set Radio Clock (just shipped, #1) | DONE |
| NTP time sync (radio) | — | Y | Y | 1A 05 | — (we offer PC/NTP/GPS source) | OURS |

## K. Voice recorder / voice TX memory / radio SD log

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Voice TX memory playback (T1-T8) | Y | Y | Y | 28 | Keyer window | DONE |
| Voice recorder to radio SD | Y | Y | Y | local SD | — (we have Band DVR + per-QSO audio) | OURS |
| QSO/RX log to radio SD | Y | Y | Y | local SD | — (we have our own QSO logger) | OURS |
| Screen capture to SD | Y | Y | Y | local | — | LOCAL |

## L. Display / UX (mostly radio-local)

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| LCD backlight brightness | Y | Y | Y | 14 19 | Backlight slider | DONE |
| Screen saver / screen-off / RX LED | Y | Y | Y | local | — | LOCAL |
| Display type/units, filter-width popup, meter style | Y | Y | Y | some 1A 05 | — | LOCAL/GAP |
| Display + system language, opening picture | Y | Y | Y | local | — | LOCAL |
| Touch-screen calibration | — | Y | Y | local | — | LOCAL |
| Speech synthesizer (announce freq/mode/S) | Y | Y | Y | 13 | — (we have our own TTS) | OURS |
| Keyboard type / layout, screen capture switch | — | — | Y | local | — | LOCAL |

## M. Connectors / interfacing

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| USB/WLAN AF-IF output select + levels + AF-SQL | Y | Y | Y | 1A 05 | Radio Menu → Connectors (AF/ACC/USB AF Output Level, AF SQL, MOD levels) | DONE |
| MOD input source + levels (DATA ON/OFF) | Y | Y | Y | 1A 05 0121 | Radio Menu → Connectors (DATA MOD / DATA OFF MOD + USB/ACC/LAN MOD Level) | DONE |
| SEND output (HF/50M/144M/430M low-level) | Y | Y | Y | 1A 05 | Radio Menu → Connectors (SEND Relay Output, USB SEND) | DONE |
| CI-V address / baud / transceive / USB-echo | Y | Y | Y | 1A 05 | Radio Menu → Connectors (CI-V Transceive, CI-V USB Echo Back, USB-B function) + model picker (address) | PARTIAL (most DONE) |
| External keypad assignments | Y | Y | Y | 1A 05 | — | LOCAL/GAP |

## N. IC-705-only (DV, GPS, Bluetooth, WLAN, battery, bands)

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| D-STAR DV: MY/UR/R1/R2 call, TX msg, RX call/msg, auto-RX | — | — | Y | 1F / 20 | D-STAR window | DONE |
| DV Set (fast data, digital monitor, repeater set, BK, EMR, auto-detect) | — | — | Y | 1A 05 / local | Radio Menu → DV Set (Fast Data, Digital Monitor, Digital Repeater Set, BK, EMR, DV Auto Detect, …) — 705 | DONE |
| GPS/D-PRS receive (own fix + stations) | — | — | Y | 23 / 20 03 | GPS/D-PRS window | DONE |
| D-PRS position TX setup (symbol/SSID/comment/mode) | — | — | Y | 1A 05 02xx / 23 | GPS/D-PRS window | DONE |
| GPS memory / GPS alarm | — | — | Y | 1A 05 | — | **GAP** |
| Repeater list / DR screen | — | — | Y | local | — | **GAP** |
| Bluetooth (headset, pairing, custom keys) | — | — | Y | mostly local | — | LOCAL |
| Internal battery telemetry / charge / pack select | — | — | Y | 1A 0B + 15 15 | IC-705 battery window | DONE |
| Wi-Fi / WLAN config + radio's own remote | — | — | Y | 1A 05 / local | — (we have our own remote) | OURS |
| 2 m / 70 cm + wide RX coverage, FM repeater/auto-repeater | — | — | Y | 00 / 0F | band buttons cover ranges | PARTIAL |
| Weather alert (USA) | — | — | Y | local RX | — | LOCAL |
| Power save | — | — | Y | local | — | LOCAL |

## O. Networking / remote (MK2 + 705)

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Radio's own network remote (user/pw, radio name) | — | Y | Y | local + 1A 05 | — (we provide rigctld + web + remote-audio) | OURS |

## P. Maintenance / system

| Feature | 7 | M | 5 | On CI-V? | In app | Status |
| --- | :-: | :-: | :-: | --- | --- | --- |
| Partial reset / all reset | Y | Y | Y | local | — | LOCAL |
| Clone (CS-xxx) to/from PC | Y | Y | Y | local/SD | — (our Backup/Restore for app data) | LOCAL |
| Firmware version / MAC / voltage info | Y | Y | Y | 19 / 1A 05 | address verify; voltage via meter | PARTIAL |
| Firmware update | Y | Y | Y | local/SD | — | LOCAL |

---

## Full-control pass — 2026-12-21 (Jim: "everything Icom gives a command for")

Every row of the main command tables of the IC-705 CI-V Reference (2020-07-21, pp. 3-15) and the IC-7300MK2
CI-V Reference was read against the code (CivCommands / CivFrameBuilder / Transceiver / the UI). The IC-7300 was
checked against its full manual §19 and Hamlib (community). Commands the program did not use, grouped and in
build order (findings ledger, 2026-12-21):

| Group | Commands | Radios | Status |
| --- | --- | --- | --- |
| 1 Everyday RX/TX | 16 58 SSB TX bandwidth; 1A 04 AGC time constant; 10 tuning step; 0C/0D duplex offset (705); split offset 1A 05 0046 (705) / 0034-0035 (MK2); 1C 02 XFC; 15 01 / 15 05 / 15 07 squelch + OVF lights; 16 32 + 14 05 APF, 16 65 IP+, 16 66 TX inhibit, 12 00 RX ANT (MK2) | all / as noted | DONE 2026-12-21 (7300 FM split offset still deferred: format page not read) |
| 2 Scope extras | 27 17 hold, 27 1A sweep speed, 27 1B scope during TX, 27 1C center type, 27 1D VBW; MK2: 27 14 SCROLL-C/F, 27 20 marker position | all / MK2 | DONE 2026-12-23 (27 1B left off the IC-7300: not confirmed in its manual; 7300 scroll modes not confirmed either) |
| 3 Memory & scan | 09 write, 0A mem→VFO, 0B clear; 08 A0 groups (705); 08 0100/0101 scan edges (MK2); 0E 02/12/13/22/23/24, B0/B1/B2 SEL, D0/D3 resume | all | DONE (group 3) |
| 4 Radio keyer memories | 1A 02 M1-M8 read/edit | all | DONE (group 4) |
| 5 Band edges | 1E 00-03 TX band edges + user band edges | all | DONE (group 5) |
| 6 IC-705 only | 16 5B DSQL/CSQL, 1B 07 CSQL code, 16 5D cross-tone types, 22 02-05 DV Set, 1A 0A Share Pictures | 705 | DONE (group 6). Left out: 24 00 00/01 "TX output power setting" (the reference does not say what it switches, and no second source uses it; to be tried on Jim's IC-705 first), 22 00 DV TX data (would send data over the air, and with DV data TX = Auto on its own) and 22 01 auto DV RX data output (changes what the radio sends us unasked). |
| 7 Odds and ends | 13 announce; 1A 07/08 NTP (MK2, 705); 1C 04 CI-V output for ANT (MK2); deferred Radio Menu items (colors, front-key customize, opening message, network address info, quick RIT clear, PTT tune) | as noted | PART DONE (group 7a: 13 announce, 1A 07/08, 1C 04, MK2 0057-0062 + 0264 and 705 0074-0077 key settings, plus the enum/signed BCD fix). Group 7b: colors (705, MK2), the 705 catalog to 0362, complete pick-lists. Left deferred on purpose: MK2 IP/port items (could cut off the network link). IC-7300 rebuilt from manual 11a: 216 of 217 items (to 0217); scope edges ("edges") on all three radios. Not shown: IC-7300 0091 opening message (text), IC-705 manual GPS position items |

Not on CI-V at all (stays LOCAL): language, touch calibration, screen capture, Bluetooth pairing, reset, firmware.

## Reconciliation audit — 2026-12-10 (after #143–149 + a docs-and-code wiring audit)

Since the 2026-12-09 reconcile, PRs #143–149 closed the remaining high-value operating-control
gaps: **Duplex −/+** (#143), **∂F-scan span** (#144), **DTCS code + polarity** (#145), **RX
HPF/LPF + SSB TX bandwidth edges for the IC-7300** (#146), the **VFO-head layout + split
two-frequency display** (#147), the **selectable scope background + one combined scope control**
(#148), and a **direct split transmit-frequency entry box** (#149) — which also fixed a real
"shown but not settable" bug: the split TX frequency was displayed with no way to enter it.

**A full docs + code wiring audit was then run** — main-panel bindings vs. `RadioPanelViewModel`;
every `CivFrameBuilder` `Set*`/action method vs. its `Transceiver` wrapper; every `Transceiver`
setter vs. a reachable control; and a sweep of the Radio Menu, Memory editor, D-STAR, GPS/D-PRS,
Set-Clock and Keyer windows. Result:

- **Core chain fully wired.** Every builder `Set*`/action method is surfaced through a `Transceiver`
  method, and every `Transceiver` setter reaches a control. Avalonia compiled bindings (`x:DataType`)
  already fail the build on any unresolved binding path, so broken bindings are structurally ruled
  out. No other "settable value shown with no input" case exists on the main panel or in five of the
  six feature windows (the only input-less readouts — meters, the passband graphic, received-data
  panels, decoded text, clocks, version/voltage — are correctly read-only).
- **One real gap found — the Memory Channel Editor** (see the Memory row above): its grid shows
  RX/TX freq, mode, tone and name read-only with no input control, yet offers an "Add Channel"
  button; channels can only be populated by Read-all or ICS-205 import, not hand-typed. Same class
  as the split-TX bug. Root cause: `MemoryChannel` is an immutable positional record.
- **Minor dead code (not user-facing; optional cleanup):** `ToggleControlsExpanded()` is unused
  (the drawer toggles via the `ControlsExpanded` property directly); builder methods
  `ReadScopeFixedEdges`, `ReadFixedEdgeNumber`, `ReadPtt` have no callers (dead read-backs — their
  setters work); `SwitchToMemoryMode` / `ReadMemoryContent` are tested-only `1A 00` fallbacks.

**Genuine remaining build gaps (CI-V-settable, not local, after #143–149), ranked:**
1. **Memory Channel Editor — in-grid editing** (make freq/mode/name/tone hand-editable) and finish
   the split/tone WRITE to the radio (currently RX freq + mode only). *The audit's one real wiring gap.*
2. **MK2 + 705 RX HPF/LPF + SSB TX bandwidth (TBW) edge "pair" items** — #146 grounded & activated
   these for the IC-7300 only; ground the MK2/705 item numbers byte-for-byte and un-defer them.
3. **User band edges** (`1A 05`); **tuner select / auto-tune-on-band** (`1A 05 0365`).
4. **Scan types beyond start/stop + ∂F**: fine, select-memory, mode-select (`0E`/`0C`/`0D`).
5. **Memory groups / names + SEL-memory flags** (`08`) — part of the memory-editor work above.
6. **Firmware / version read** (`19`) — read-only info.
7. **IC-705:** GPS memory / GPS alarm (`1A 05`); Repeater list / DR screen (on-radio list, low CI-V value).

Everything the 2026-12-09 backlog below listed as a high/medium-value gap is now **DONE** (RIT/ΔTX,
VFO A/B, tuner, scan core, scope set-from-app incl. Fixed edges, DTCS, filter shape / notch width,
band-stacking, the `1A 05` Radio Menu, passband graphic, duplex, ∂F-scan). The numbered backlog in
the 2026-12-09 section is kept below for history; the list above supersedes it.

---

## Reconciliation audit — 2026-12-09

The operating-control gap list (RIT/ΔTX, VFO A/B, tuner, scan, RX filter shape/notch width,
scope set-from-app, band-stacking, Fixed-mode edges, the passband graphic) is **done**, and the
**Radio Menu** (the data-driven `1A 05` Set-menu mirror — 161 items on the IC-705, 210 on the
IC-7300, 223 on the MK2) landed in PRs #127–#131. A full pass over this matrix against the three
`set-items.*.json` catalogs reclassified the stale rows: **gap/partial rows fell from 28 to 16**,
because the Radio Menu quietly closed most of the `1A 05` items the matrix still listed as GAP —
Tone control (bass/treble), VOX delay, SSB TX bandwidth/TBW, SEND output, RTTY mark/shift/polarity,
data MOD source + MOD/AF levels, waveform type / FFT averaging / waterfall speed, scope-during-TX,
CI-V transceive/echo, the CW-KEY Set group, and (705) the whole DV Set group.

**What genuinely remains** (ground each byte-for-byte before coding; gate anything that keys):

- *CI-V-settable, worth building:* **Duplex −/+ (FM offset)** `0F` (small); **F-scan span** `0E`
  (scan refinement); **DTCS + full tone-squelch type** `16 5D` / `1B 02` (FM follow-up);
  **IF passband width / shift edit** (per-mode) `1A 05`.
- *Mostly covered — polish only:* **SSB TBW** (active on 705; the 7300 TBW items are catalogued
  but `deferred` — un-defer to finish); **CI-V baud** (transceive/echo already in the menu);
  **memory groups/names + SEL flags** (memory-editor work); **Auto-Repeater / wide-RX labeling**
  (705); **firmware/MAC version read** `19`.
- *Local-only / low value (no clean CI-V path):* quick split, 1/4-tuning / fine-tune, the 705
  **GPS-memory** and **DR/repeater-list** editors (on-radio lists), keyer **text**-memory edit
  (already done via the Keyer window). Label honestly; do not claim as CI-V mirrors.

Note: the catalog's `deferred` Display "scope edge N frequencies" items overlap the Fixed-mode
scope-edge setter already shipped via `27 1E` (#140), so they are redundant, not a gap.

## Gap / Build backlog (the actionable output)

CI-V exposes these and the radio has them, but we do **not** mirror them yet. Ranked roughly
by operator value. Each must be grounded byte-for-byte against the CI-V reference before coding
(never-guess), and gated by the TX-Inhibit + SWR guard where it keys.

**High value (core operating):**
1. **RIT + ΔTX** (21 00/01/02) — a standard operating control, currently absent.
2. **Antenna tuner** on/off + start-tune (1C 01) — everyday HF control.
3. **Scan** engine (0E / 0C / 0D): programmed, memory, fine, select-memory, mode-select, F-scan span.
4. **Scope set-from-app**: reference level (27 19), span (27 15 set), and the **fixed-edge frequencies** (27 1E) are all now SETTABLE from the scope control strip (ref level + span DONE 2026-12-09; the Fixed-mode edge setter DONE 2026-12-09 — slot 1-4 + lower/higher MHz, grounded per-model range codes). Scope set-from-app is now complete.
5. **VFO/duplex controls**: VFO A/B select, A=B equalize, A/B exchange (07), DUP−/DUP+ (0F).
6. **Full tone-squelch**: DTCS on + code (16 57 / 1B 02) and tone-squelch **type** (16 5B: TONE/TSQL/DTCS combos).

**Medium value (refinement / fidelity):**
7. **Manual-notch width** (16 57) and **DSP IF filter shape** SHARP/SOFT (16 56) — DONE
   2026-12-09 (the dropdowns) AND the **visual filter-shape display** the owner asked for
   is DONE 2026-12-09: a live PassbandControl in the RECEIVE panel draws the passband shape
   (twin-PBT edges from 14 07/14 08, the manual notch at 14 0D with its 16 57 width, and the
   SHARP-vs-SOFT skirt from 16 56), updating as the PBT/notch sliders move — a schematic of
   the rig's own FILTER graphic (clearly a shape, not calibrated Hz). Only EDITING the IF
   passband *width* from the app (per-mode 1A 05, row below) is still a GAP.
8. **SSB TX bandwidth** WIDE/MID/NAR + **Tone control** (bass/treble, TBW) via 1A 05 00xx.
9. **Band stacking register** recall (1A 01); **user band edges** (1A 05).
10. **Scope set-mode options**: waveform type, FFT averaging, waterfall speed, scope-during-TX (1A 05).
11. **The `1A 05` Set-menu tree broadly** — this is the bulk of the radio's Set menu and the
    heart of "big-screen duplicate." A generic Set-item panel driven by the grounded 1A 05
    item table would mirror dozens of items at once (connectors, SPEECH, RTTY mark/shift/polarity,
    VOX/voice delay, SEND output, data MOD source, CW-KEY Set, etc.). Design this as one
    data-driven screen rather than N one-off controls.

**IC-705-specific gaps:**
12. **DV Set** group (fast data, digital monitor, repeater set, BK, EMR, auto-detect).
13. **Repeater list / DR screen** and **GPS memory / GPS alarm**.

## Explicitly NOT mirrorable (label honestly, do not claim)

- Radio's own **audio scope / oscilloscope** — no CI-V command; rebuild from USB audio (wrap-up #8).
- **LOCAL** rows above: LCD/screen-saver/RX-LED, language, opening picture, touch calibration,
  screen capture, keyboard layout, Bluetooth, power save, weather alert, meter peak-hold,
  reset/clone/firmware, memo pad, radio-SD recording/logging. These are radio-hardware or
  display/UX settings with no CI-V hook (or no meaning for a PC duplicate). Where the app
  already provides a **better** equivalent (its own remote, recorder, logger, TTS, backup),
  the row is **OURS**, not a gap.

## Per-radio summary

- **IC-7300** (HF/6m, AC): shares the entire core CI-V set. Gaps = the shared gaps above
  (RIT, tuner, scan, scope-set, DTCS, filter shape/notch width, tone control, band-stacking,
  the 1A 05 tree). No DV/GPS/Bluetooth/WLAN/battery; no network remote.
- **IC-7300MK2**: same as the 7300 **plus a wired Network remote** (we cover remote our own way).
  Same shared gaps. Meter Vd/Id scaling differs (already handled, model-aware).
- **IC-705**: the superset — all shared gaps **plus** the 705-only gaps (DV Set group, repeater
  list / DR, GPS memory/alarm). DV, GPS/D-PRS, and battery are already DONE; Bluetooth/WLAN are
  LOCAL/OURS.
