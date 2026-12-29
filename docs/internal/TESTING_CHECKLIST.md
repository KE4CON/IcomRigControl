# IcomRigControl — Hardware Testing Checklist

Everything the app does, laid out so you can confirm each function against **real hardware**
(your IC-7300, IC-705, and the IC-7300MK2 when it arrives), plus a Raspberry Pi / Linux box for
the remote-server pieces. The unit-test suite (1,600+ tests) covers the logic; this sheet is the
stuff only a real radio, real audio, and a real network can confirm.

> **In a nutshell:** connect a real radio, work down each section, and tick each item that does
> what it says. Write what you saw in the **Notes / result** column next to anything that
> misbehaves (what you expected vs. what happened), then bring the sheet back and we'll fix it.
> The biggest unknowns are **meter scaling on each real radio**, **remote-audio latency/quality**,
> and the handful of **"pending hardware confirmation"** writes (tones, split-into-memory, D-PRS
> TX, Radio-Menu less-common items).

**How to use the printed sheet:** each line has a box to tick and room to write in the Notes
column. Rows that want a specific reading — a meter count, a measured latency, a drive setting —
come with a faint *value / reading:* cue in that column, so write the number there. Items tagged
**[705]**, **[7300]**, **[MK2]** are per-radio — repeat them on each radio you have. Everything
untagged applies to all three.

---

## 1. Connection & pre-flight (do first, on each radio)

- [ ] **Build is intact** — the app launches to the main window with no error dialog.
- [ ] **[705] Connect** — Settings → Radio Model → **IC705**, Serial, correct COM port, Save, restart. Confirm it connects and reads frequency/mode. (705 CI-V address `0xA4`.)
- [ ] **[7300] Connect** — Radio Model → **IC7300**, correct COM port. Reads frequency/mode. (address `0x94`.)
- [ ] **[MK2] Connect** — Radio Model → **IC7300MK2**, correct COM port. Reads frequency/mode. (address `0xB6`.) ✎ *(first real MK2 test — note anything that differs from the 7300.)*
- [ ] **Model badge** — the selected model name shows at the top of the main window and matches the real radio.
- [ ] **CI-V transceive survives echo** — turn the radio's dial; the app keeps updating and does not freeze (the old echoed-read crash).
- [ ] **No crash under live streaming** — let meters + scope stream while you spin the dial; the dashboard updates smoothly.

## 2. Frequency, mode, VFO, split, bands

- [ ] **Set frequency** — type a frequency in the app; the radio QSYs there exactly.
- [ ] **Forgiving frequency entry** — try a few shorthand forms (e.g. `14074`, `14.074`, `14.074.000`); each lands on the right frequency.
- [ ] **Tuning dial** — drag the rotary dial; the radio tunes. Try the ◄/► nudge and the 10/100/1k step selector; clamps at band edges.
- [ ] **Set mode** — switch LSB/USB/CW/CW-R/RTTY/RTTY-R/AM/FM; the radio follows. **[705]** also DV.
- [ ] **Band buttons** — one-click band buttons jump to the right band for the connected radio (per-radio coverage: **[705]** adds 2 m / 70 cm).
- [ ] **Split — type TX freq** — set split and type a transmit frequency directly; TX is on the entered frequency, RX unchanged. Two-frequency display reads correctly.
- [ ] **Duplex (FM)** — Simplex / DUP− / DUP+ set the repeater direction (command 0F). ✎
- [ ] **Band-stacking recall** — jump to a band and confirm it recalls that band's last-used freq/mode (command 1A 01).

## 3. Meters — scaling on each real radio (IMPORTANT)

The breakpoints are grounded on the CI-V references + Hamlib; confirm the real readings. For any
meter that looks wrong, write the **raw count vs. what it should be** so we can adjust.

- [ ] **S-meter** — on a known signal, S9 ≈ −73 dBm; the CSV log's dBm looks sane. ✎
- [ ] **Po (power out)** — key a carrier at a known power. **[705]** e.g. 5 W / 10 W; **[7300]/[MK2]** e.g. 50 W / 100 W. Reads right at 50 % (raw 143) and 100 % (raw 213)? ✎
- [ ] **SWR** — into a known load / mismatch. 1.0 at match; the published points are 1.5 / 2.0 / 3.0. Note the reading at a real high SWR (we ground >3.0 on Hamlib = 6.0 at full scale). ✎
- [ ] **ALC** — drive it up; reads 0 at no-ALC and full at the ALC line (raw 120). ✎
- [ ] **[705] Vd / Id** — supply volts ≈ battery/PSU voltage; drain current sane for QRP (0–4 A range). ✎
- [ ] **[7300]/[MK2] Vd / Id** — supply ≈ 13.8 V reads correctly (not ~10 V); drain current in the 0–25 A range. ✎
- [ ] **COMP meter** — if shown, moves with speech compression.

### 3a. Antenna Tuning (SWR) window — do into a DUMMY LOAD first, then a real antenna

- [ ] **Fast readings** — open TOOLS & SETUP → Antenna Tuning (SWR); key the radio yourself at low power. The SWR number updates about 10 times a second and the main window's SWR tile follows with no visible lag. Close the window: the main window's six meters come back. ✎ *readings per second:*
- [ ] **Tune carrier mode** — Key tune carrier at 10% in **RTTY**: does the radio put out a steady carrier (power meter shows RF)? Repeat in **AM** and **FM**. Note which modes give a carrier. **[705]** **[7300]** **[MK2]** ✎ *RTTY / AM / FM:*
- [ ] **Put back** — start from USB-D (FT8 preset) at 100 W: after the carrier and after a sweep, the radio is back in USB-D, same filter, same power, same frequency.
- [ ] **Safety** — the carrier unkeys at its time limit; Esc and Stop unkey at once; with Receive-Only on, nothing keys; turning the power knob up during the carrier unkeys it (over-power). ✎
- [ ] **Sweep** — 21 steps ±50 kHz around a resonant antenna: the dip lands where an analyzer (or the radio's own meter) says. Each step is a short key-up. ✎ *dip at:*
- [ ] **Screwdriver antenna** — tune with the tone on; the dip is easy to find and the best-SWR marker matches the radio's meter. ✎
- [ ] **Magnetic loop (Chameleon F-Loop)** — tune the capacitor slowly; the narrow dip shows on the bar and the time graph; a ±20 kHz sweep shows its width. ✎
- [ ] **Network** — repeat Fast readings over the IC-7300MK2's Ethernet and the IC-705's Wi-Fi. ✎ *readings per second:*

## 4. Spectrum scope & waterfall

- [ ] **Waterfall runs** — the scope streams and the waterfall scrolls; it's the hero of the window.
- [ ] **Center mode axis** — the frequency-axis labels match the radio; click-to-tune on the waterfall QSYs to where you clicked.
- [ ] **Span sync** — change the span **on the radio**; the app's axis labels + click-to-tune re-scale to match (no stale axis). ✎
- [ ] **Set span from app** — change span in the app; radio + axis follow.
- [ ] **Reference level** — set the scope ref level from the app; trace brightness/scaling follows.
- [ ] **Fixed mode axis** — switch the radio to Fixed/Scroll-F; the axis + click-to-tune stay correct (edge-to-edge), width matches. ✎
- [ ] **Set Fixed edges from app** — set the Fixed band edges from the app (command 27 1E); radio follows.
- [ ] **Scope background color** — the selectable scope background applies.
- [ ] **Radio's own scope settings (group 2)** — on each radio, click each button after **Radio** in the scope strip and check the radio's scope menu follows: Radio hold (picture freezes), Speed FAST/MID/SLOW, Center type, VBW NAR/WIDE, Scope in TX (705, MK2), Marker (MK2). Then change each on the radio; the button follows after reconnect or within the next refresh. ✎
- [ ] **MK2 Scroll** — on the IC-7300MK2, Scroll on in Center mode gives SCROLL-C, in Fixed mode SCROLL-F; the axis stays correct. ✎
- [ ] **IC-7300 Scope in TX** — check whether the original IC-7300 answers `27 1B` (it is left off there until confirmed). ✎
- [ ] **Scan types (group 3)** — with scan edges set, pick each scan type in the scan type box and click **Scan**; the radio starts that scan (programmed, fine programmed, ∂F, fine ∂F, memory, select memory, and mode select on the 705). **Resume** OFF stops on a signal, ON carries on. **SEL scan** SEL1 covers only SEL1 channels. ✎
- [ ] **Memory line (group 3)** — first save the memories with the Memory Editor. Go to channel 5, then P1/P2 (7300, MK2) or group 1 and 100 (705). **M→VFO** copies the channel to the VFO. **Write** once shows "Sure? Click again" and does nothing; twice stores into the channel. **Clear** the same. The select-channel button marks the channel SEL1-3 on the radio. Restore the memories afterward. ✎
- [ ] **Radio's memory keyer (group 4)** — on each radio, note what M1-M8 hold on the radio's KEYER screen. In the Keyer window click **Read from radio**: the boxes match. Change M8, **Write**, and check the radio shows it; send it from the radio. Put * in two channels: the second is refused. Clear M8 and check it is empty on the radio. Put the old text back. ✎
- [ ] **IC-705 D-STAR and tone settings (group 6)** — on the IC-705, connect and check DSQL, Tone type, Share pictures, DV data TX, Fast data, GPS data speed, DV TX delay and the CSQL code all show what the radio's own menus show. Change each from the program and check the radio follows (put each back afterwards). With Tone type, check the Tone / TSQL / DTCS switches follow too. On an IC-7300 none of these appear. Also try command 24 00 00 ("TX output power setting") once by hand and note what it does. ✎
- [ ] **Voice announce, internet time, CI-V out (group 7a)** — on each radio click **Say all**, **Say frequency** and **Say mode**: the radio speaks each. On the IC-705 (Wi-Fi on) and MK2 (network cable in), Set Radio Clock > **Radio gets internet time itself**: the window says it worked and the radio's clock is right; unplug the network and try again: it says it failed. On the MK2 turn **CI-V out (ANT)** on and off and check the radio's menu follows. In the Radio Menu, set the MK2's [▲] key and the 705's mic [A] key to a new choice, check the radio, and put it back. Set VOX delay to 15 and check the radio shows 1.5 s. ✎
- [ ] **Radio Menu: IC-705 later items, colors, pick-lists (group 7b)** — on the IC-705 open TOOLS & SETUP > Radio Menu and scroll to the end: the last item is **Compass Direction**. Change one GPS, one VOX and one display setting and check the radio follows, then put them back. On the IC-705 and MK2 move a color slider (for example a scope waveform color) and watch the radio's color change, then put it back. Open **VOX delay**: the list runs from 0.0 to 2.0 s. ✎
- [ ] **The program follows the radio** — on each radio, connect: the program shows the radio's own frequency (it must NOT jump to 14.074). Then on the radio turn AF, RF gain, PBT, the filter width, press NB, NR, P.AMP, ATT, FIL and SPLIT: each shows in the program within about five seconds (split within a second). Turn CI-V Transceive OFF and turn the dial: the program catches up within a second; turn it back ON. While dragging AF in the program the knob never jumps back. Watch the meters and waterfall stay smooth; repeat over the network on the MK2 and IC-705. ✎
- [ ] **Radio Menu: IC-7300 settings and scope edges** — on the original IC-7300 open TOOLS & SETUP > Radio Menu: set the FM split offset (HF) to -0.600 MHz and check the radio shows it; change the [AUTOTUNE] key choice and one scope color, check the radio, put them back. Note the radio's firmware version, and whether the MIC [UP] key and PTT Port settings answer. On each radio set one band-scope fixed edge (for example 7.000 to 7.300 MHz), switch the radio's scope to Fixed mode and check it shows that range; put it back. ✎
- [ ] **TX band edges (group 5)** — on each radio open TOOLS & SETUP > TX Band Edges and click Read from radio: the fixed bands and user edges match the radio's own band edge screens. Write down one user edge, change it, Write, and check the radio shows the new edge; then put the old one back. ✎

## 5. Radio control panel (the collapsible drawer)

- [ ] **Drawer expands/collapses** — the Radio Controls drawer opens and the waterfall reclaims the space when closed.
- [ ] **Mode & band buttons** — as section 2.
- [ ] **Preamp / AGC / ATT** — stepped preamp (OFF/AMP1/AMP2 or per-band), AGC (FAST/MID/SLOW), attenuator toggle — each matches the radio. ✎
- [ ] **Function toggles** — NB, NR, ANF, notch, COMP, MONI, VOX, TPF, dial-lock, Tone, TSQL — each flips the radio's matching function.
- [ ] **RX levels** — AF, RF gain, squelch, NR level, PBT1/PBT2, notch position — sliders move the radio. ✎
- [ ] **TX levels** — RF power, mic gain, COMP level, BK-IN delay, VOX gain, Anti-VOX, monitor, backlight. ✎
- [ ] **Filter FIL1/2/3** — switches the IF filter (re-sends mode+filter).
- [ ] **BK-IN** — OFF / Semi / Full.
- [ ] **DSP filter shape** — SHARP / SOFT; **manual notch width** WIDE/MID/NAR.
- [ ] **FM CTCSS tones** — set repeater (TX) tone and tone-squelch (RX) tone from the pickers; radio shows the tones. ✎ **(pending-hardware item — confirm they land.)**
- [ ] **DTCS** — digital tone-squelch code + polarity set correctly.
- [ ] **ALC stays read-only** — there is no ALC "knob" (correct — ALC is a meter).
- [ ] **Passband graphic** — the live receive-filter picture tracks PBT/width changes.
- [ ] **TX width** — WIDE / MID / NAR switches the radio's SSB TBW (the radio's TBW menu shows which one). ✎
- [ ] **AGC time** — steps the time behind the current AGC speed; the radio's AGC menu shows the same seconds; in AM the labels change to the AM times; changing FAST/MID/SLOW reads the new time back. ✎
- [ ] **Radio TS** — sets the radio's own tuning step (705: 100 Hz–100 kHz; 7300/MK2: 100 Hz–25 kHz); the radio's TS shows the same. ✎
- [ ] **XFC** — on: you hear the transmit frequency while split is on; off: back to receive. ✎
- [ ] **BUSY / TONE / OVF words** — BUSY when the squelch opens; TONE when tone squelch opens (FM); OVF with a very strong signal (e.g. ATT off near a broadcast station). Note if the IC-7300 answers 15 05 / 15 07. ✎
- [ ] **[705] Duplex offset** — the Offset shows the radio's value; typing 0.600 then Set changes it on the radio. **[7300/MK2]** the DUP row is gone. ✎
- [ ] **[MK2] APF / APF peak / IP+ / Radio TX inhibit / RX ANT** — each matches the radio's own setting both ways. With Radio TX inhibit on, the radio must refuse to transmit. ✎

### 5a. Console layout (Settings > Appearance > Main window layout = Console)

- [ ] **Switching** — choosing Console and clicking Save Settings changes the main window at once; choosing Classic front panel changes it back. Repeat a few times: the scope keeps running, no second copy appears.
- [ ] **View box** — the box right of the SWR button under the menu bar says View: Classic, View: Light Console (Mode Light) or View: Dark Console (Mode Dark, or the Night style), and changes when you save Settings; clicking it opens Settings.
- [ ] **Other VFO** — the small number right of the big frequency shows the radio's other VFO with split off (press A/B on the radio: the two swap within a second or two); with split on its label says TRANSMIT (SPLIT), it lights, and you transmit there (check on the radio). A⇄B swaps them. On each radio. ✎
- [ ] **IC-705 frequency area (Console)** — IC-705 only. Put VFO A on a 2 m repeater (FM, DUP− or DUP+, tone on) and VFO B on 70 cm FM. Click **A** in the program: the label says VFO A · RECEIVE + TRANSMIT; the chips show 2m, FM, DUP−/DUP+ and TONE; the repeater line's transmit frequency, offset and tone match the radio's own screen. The other VFO shows 70cm FM beside its frequency (26 01 answered). Click **A⇄B** twice: the remembered line under the other VFO shows the 2 m repeater's shift and tone once it is the other VFO. Press **A/B on the radio**: the label goes back to VFO IN USE. Tune or swap: the repeater line never shows the previous VFO's tone. With tone squelch on, the chip says TSQL. ✎
- [ ] **Bar meters** — S-meter matches the radio's own meter on receive; PO / SWR / ALC / Vd / Id each match on transmit into a dummy load. IC-705: power bar ends at 10 W, Id at 4 A; IC-7300 / MK2: 100 W, 25 A. ✎
- [ ] **Needle meter** — Settings > Appearance > Signal meter = Needle meter, Save: the SIGNAL box shows a needle that reads the same as the bar did (S-units and dB over S9 against the radio's own meter); the inner scale, drawn in the accent color with its name in large letters, visibly changes as soon as PO / SWR / ALC / Vd / Id is clicked, even while receiving, and the line under the meter says which scale the needle is reading (IC-705: PO to 10 W, Id to 4 A; 7300s: 100 W, 25 A) and, keyed into a dummy load, the needle reads that scale and agrees with the bar and the radio's own meter; setting Bar (segments) brings the bar back. The Classic layout is unchanged. ✎
- [ ] **Main dial** — drag clockwise tunes up, counter-clockwise down; mouse wheel and arrow keys tune one step; the 10 Hz / 100 Hz / 1 kHz step buttons light correctly.
- [ ] **Band and mode rows** — the band you are in and the current mode light up, and follow when you tune or change mode on the radio. IC-705: 2m, 70cm and DV are there; the 7300s do not show them.
- [ ] **Knobs** — each knob moves the radio's level (press and circle the mouse round it — clockwise up, counter-clockwise down, no jump when you grab it or circle past the bottom; wheel; arrow keys), and follows when you turn the radio's own knob. Over a knob the pointer is the normal small arrow, not an up/down arrow that hides the knob. ✎
- [ ] **Switches** — stepped settings and on/off switches act as in the Classic drawer.
- [ ] **Sections** — the knobs and switches sit in RECEIVER, RECEIVE FILTER, NOISE, TRANSMIT, RADIO; CW appears only in CW / CW-R and FM & TONES only in FM (and DV on the 705). Settings with up to four choices show every choice, the one the radio is on lit; changing it on the radio lights the new one.
- [ ] **Filter picture** — turning PBT 1 / PBT 2 moves the picture's edges at once and the radio's own FILTER screen moves the same way; the picture gets wider and narrower with WIDTH; Notch on shows the dip where Notch pos puts it; Center PBT puts both PBT knobs (and the radio's) back to the middle. ✎
- [ ] **PBT / notch in Hz** — on the radio's FILTER screen, note the shift in Hz at PBT "left 25", "right 25" and "right 50" (and the notch position), in SSB and CW, on each radio. Until this is filled in, the program shows positions, not Hz. ✎
- [ ] **Getting-through width** — with a 2.4 kHz SSB filter, turn PBT 1 to "right 25" (half way): the label under the filter picture says ≈ 1.8 kHz getting through; turning PBT 2 the same way brings back "2.4 kHz wide"; compare with the radio's own FILTER screen (the ≈ figure follows wfview, community, one source only). On each radio. ✎
- [ ] **Readouts** — RF power reads in watts (≈ 50 W at 50 % on the 7300s, ≈ 5 W on the 705) and matches the PO bar into a dummy load; BK-IN delay's seconds change with CW speed; NB/NR level, Comp, Monitor and VOX knobs dim and say "… is off" while their switch is off. ✎
- [ ] **Filter width** (Console strip and Classic drawer) — shows the radio's width for the selected filter; choosing a width or − / + changes the radio's FIL width (check on the radio's screen) in USB, CW, RTTY (stops at 2.7 kHz) and AM; switching FIL1/2/3 or mode shows that filter's width; grayed out in FM. Repeat on each radio. ✎
- [ ] **Transmit column** — PTT keys and lights red; ATU, TUNE, Power on/off, TX Inhibit, SWR window and Calibrate drive work; SWR turns amber at 2:1 and red at 3:1.
- [ ] **More controls** — scan, DUP, band stacking, FM tones, scope trace color / fixed edges, activity log and beacon all work; opening it closes the knobs and switches; the filter picture is no longer there (it is in RECEIVE FILTER).
- [ ] **Smaller screens** — on the laptop's own screen the waterfall stays usable; note the smallest window size that still works.

## 6. Radio Menu (CI-V `1A 05` Set-menu mirror)

The per-radio catalogs were two-tool extracted, image-verified, and cross-checked against Hamlib.
The real radio is the final word.

- [ ] **Values read back** — open the Radio Menu on each radio; change a setting on the radio's front panel, refresh, confirm the app shows the new value. Spot-check a **toggle**, an **enum**, a **level**, and an **HPF/LPF or TBW pair**. ✎
- [ ] **Edits take effect** — change a safe item in the app (e.g. a beep level, a tone-control setting); the radio's own menu shows the change.
- [ ] **[705] SPEECH Language (item 0053) — KNOWN DISCREPANCY.** Set the radio's SPEECH Language to **English**, then read item 0053 in the app — it should say **English**. If the app shows "Japanese", the 705 PDF's reversed labels were right after all and we flip it back. ✎ *(the one cross-source conflict found.)*
- [ ] **Less-common writes** — try a few items badged "pending hardware confirmation"; note any that don't land. ✎
- [ ] **[705/MK2] Split offset** — Function > SPLIT Offset (705) and the two FM SPLIT Offset rows (MK2): type -0.600, Set; the radio's menu shows −0.600 MHz. ✎

## 7. Memory channels & ICS-205

- [ ] **Read All** — Memory Editor → Read All completes without stalling.
- [ ] **Hand-edit a channel** — edit freq/mode/name in the grid; write it; the radio's memory shows it.
- [ ] **ICS-205 import (CSV)** — import `samples/ICS-205-template.csv`; channels + TX freq + tone columns populate; the report lists warnings.
- [ ] **ICS-205 import (PDF)** — import a fillable ICS-205 PDF; fields map (or a clear "use CSV" fallback).
- [ ] **Tone + split write** — write a known repeater channel (offset + PL tone) and confirm on the radio the offset + tone landed. ✎ **(pending-hardware item — the key thing to confirm; matters most on the [705] for 2 m/70 cm repeaters.)**

## 8. CW

- [ ] **Keyer macros** — CW mode, dummy load. Edit M1, Send; radio keys the text as Morse. `^` makes a prosign. Stop aborts. Macros persist after reopen.
- [ ] **Voice memory** — fire T1–T8; radio plays the recorded voice memory. Stop works.
- [ ] **CW decode** — feed received CW; the CW Decode window copies clean machine CW. Pitch box + live WPM update.
- [ ] **Zero Beat** — click Zero Beat; the radio tunes to null the received tone. Confirm the sign is right (Reverse toggle for CW-R). ✎
- [ ] **CW Auto** — tunes onto pitch **and** narrows the IF filter.
- [ ] **CW copy trainer** — plays characters, you type, Reveal & check scores (LICW order, Farnsworth).
- [ ] **CW send trainer** — key it back (keyboard or sound-card straight key); it grades honestly via the real decoder.

## 9. RTTY

- [ ] **RTTY decode** — feed received RTTY; the window copies. Reverse toggle recovers mark/space swap.
- [ ] **RTTY transmit** — type + Send modulates and transmits; echoes `>> TEXT`. Live TX toggle streams per-keystroke.
- [ ] **RTTY Auto** — measures shift + baud on a real signal and switches the decoder live.
- [ ] **Save decoded** — Save… writes the buffer to `Documents/IcomRigControl/Decoded`.

## 10. Other digital modes (USB sound card, no external program)

- [ ] **PSK31 decode + TX** — PSK31 Decode window copies BPSK31; tuning hint tracks offset; Send transmits. Try PSK63/125/250 and QPSK31/63/125/250 (Mode picker) with another station or fldigi; on plain band noise the hint reads "No signal heard" and almost nothing prints.
- [ ] **Many PSK Signals** — on a busy PSK31 frequency (14.070 USB, widest filter): several stations are listed, no station twice, no lines of nonsense on an empty frequency; CQ marks are right; a click shows the full text; Open in PSK window reads the same station. Also on a Raspberry Pi: the main window stays smooth. ✎
- [ ] **Olivia / Contestia RX** — with fldigi (or another station) sending Olivia 8/500 and then Contestia 8/500, the window says Copying and prints the text; try it 100 Hz off tune, and with Weak signals on and off. ✎
- [ ] **MFSK RX and TX** — same window, with fldigi on the other end in MFSK16 and then MFSK32: text both ways, and receive with the signal 40 Hz off tune. ✎
- [ ] **DominoEX and THOR RX and TX** — same window, with fldigi on the other end in DominoEX 11 and then THOR 16: text both ways, and receive with the signal 40 Hz off tune. Check that picking a kind of mode also picks its usual setting. ✎
- [ ] **Throb RX and TX** — same window, with fldigi on the other end in Throb2 and then ThrobX2: text both ways, and receive with the signal 10 Hz off tune. ✎
- [ ] **Olivia / Contestia TX** — Send is read by fldigi on another radio; the time shown matches; Stop Sending unkeys the radio within about a second; TX Inhibit refuses. Use low power. ✎
- [ ] **MT63 TX / RX** — MT63 Transmit sends; MT63 Receive locks + copies (bandwidth + interleave must match). ✎
- [ ] **Feld-Hell TX / RX** — Transmit paints text; Receive shows the scrolling raster. Try each Kind both ways with another station or fldigi; Stop Sending unkeys within about a second (try it on Slow Hell); Hell X5 / X9 fill a page of five lines.
- [ ] **SSTV TX / RX** — send a picture in a few modes of each family (Martin, Scottie, Robot, PD, Pasokon, Wraase) to another SSTV program or phone app; Stop Sending unkeys within about a second; SSTV Receive auto-detects the mode and paints a straight picture with the right colors from real stations; Save Image… writes a PNG. ✎
- [ ] **WSPR TX** — WSPR Transmit beacons on the even-minute boundary with your call/grid/power. ✎
- [ ] **WSPR RX** — WSPR Receive decodes spots on the even-minute window; rows show call/grid/power/SNR; Map opens the grid. Cross-check against wsprnet.org. ✎
- [ ] **Calibrate Drive (ALC)** — from a digital-mode window / control panel, run the drive auto-calibration **into a dummy load**; it settles drive to a near-zero ALC target. ✎

## 11. HF APRS (self-contained, HF only)

- [ ] **Beacon TX** — send an APRS beacon; confirm audible AFSK and that it decodes (another HF-APRS station or aprs.fi via an igate). ✎
- [ ] **Receive** — HF APRS window builds a live station list from received packets; per-station aprs.fi link opens.
- [ ] **Messaging** — send a message to a station; auto-ACK replies to numbered messages addressed to you.
- [ ] **Stuck-PTT safety** — yank the audio device mid-beacon; PTT still releases.

## 12. IC-705 only — D-STAR (DV) & GPS / D-PRS

- [ ] **[705] DV config** — D-STAR window: switch to DV, set MY call+note (1F 00), UR/R1/R2 (1F 01), TX message (1F 02); Received panel shows caller/called/repeaters/message. ✎ **(TX frames pending-hardware.)**
- [ ] **[705] GPS fix** — GPS/D-PRS window: Read my GPS shows lat/lon/alt/course/speed/UTC; Show-on-map link opens. ✎
- [ ] **[705] D-PRS receive** — received D-PRS stations list (Position/Object/Item) with aprs.fi links.
- [ ] **[705] D-PRS TX setup** — GPS source / TX mode / symbol / SSID / comment / manual position write; enabling a non-OFF TX mode is refused under Receive-Only. ✎ **(pending-hardware.)**

## 13. Logging, awards, analytics, contesting

- [ ] **Log a QSO** — QSO Logger writes to the local ADIF (`Documents/IcomRigControl/Logs`), independent of HRD.
- [ ] **Per-QSO audio** — with Band DVR monitoring, a logged QSO gets a ♪ clip; Play works.
- [ ] **Callsign lookup** — QRZ/HamQTH/Callook fills details (needs credentials where required).
- [ ] **HRD bridge** — Awards/DX read worked entities from HRD's log (your v6.10 `.hrdsql`).
- [ ] **Contacts into HRD** — work on a COPY of your HRD logbook first: put the copy's path in Settings and open the same copy in HRD. Log a contact: the Integrations line says **added to HRD**, and a copy appears in Documents/IcomRigControl/HrdBackups. In HRD, check callsign, date, time, frequency, band, mode, reports, name, grid. Try with HRD open and closed. ✎ *does HRD show it at once, or only after reopening the logbook?*
- [ ] **Awards window** — DXCC / grid / WAS counts show from this app's log + HRD.
- [ ] **Grid Map (VUCC)** — worked grids fill in on the map; unique-grid count vs. 100.
- [ ] **Analytics** — totals + per-band/mode/year/hour charts render.
- [ ] **Contest mode** — rate meter shows N/hr; dupe + new-mult banner updates live; super-check-partial suggests calls; F-key macros expand.
- [ ] **Cabrillo export** — exports a valid Cabrillo log; confirm the contest ID + header are right for the contest.
- [ ] **cty.dat** — import a cty.dat; DXCC resolves to full/exact entities.
- [ ] **Net Control: saved as you go** — NET LOGGING → Net Control (run a net). Add three check-ins, then close the program from the task bar (or end it from Task Manager / Force Quit). Reopen Net Control: the three check-ins are back with their times, and the status line says "Picked up the net you were running". Repeat once on each computer you use (Windows, Mac).
- [ ] **Net Control: past nets** — click **Close net and start a new one**; the roster clears and the net appears in **Past nets**. Pick it, click **Open**: it is back with its name, start time and frequency. Save its report again. ✎ *frequency on the report matches the radio at the first check-in:*
- [ ] **Net Control: check-in list** — take five check-ins on the radio's net frequency. Use **Status ▾** to mark one Short time and one Checked out, **Role ▾** to make one a Relay, and **Talking** on another: the tags show, the checked-out row is dimmed and the talking row is outlined. Pick **List by → Calling order**: the short-time station is above routine ones and the checked-out one is at the bottom. Type the checked-out call again and click **Add check-in**: the status line says it is back in the net. Click **Log all to QSO log** twice: the QSO Logger shows each station once. Click **Save net as ADIF** and import it into HRD: ✎ *band, frequency and mode right for every station:*
- [ ] **Net Control: fill-in and member list** — close the net, start a new one and type a call from it: name and location fill in. Load a small CSV member list (call, name, location, state, county) and type a member's call: their details fill in.
- [ ] **Net Control: several nets** — with one net running, click **NET LOGGING → Start another net (new window)**. Name it differently: the two window titles show the two names. Add a check-in to each, then end the program from Task Manager / Force Quit. Reopen and click **Net Control (run a net)**: both nets come back, each in its own window, with their own check-ins.
- [ ] **Net Control: station address book** — after a net, open **NET LOGGING → Station address book**: every station from it is listed with "1 net". Pick one, change its name, clear its county, add a note and click **Save** (it shows CHANGED). With a Net Control window open, type that call in **Take a check-in**: the new name fills in, the county stays empty and the note shows under the form. Click **Undo my changes**: the old details come back. Add a station with **New station**, then type its call in Net Control: it fills in. ✎ *notes:*
- [ ] **Net Control: net script** — pick a saved net, open **Save or change a saved net**, click **Use the sample script** and **Save as a saved net**. Click **Go to net**, then **Read the net script**: step 1 shows the net's name, your call, the frequency, today's date and the local and UTC times. **Next**, **Back**, the arrow keys and the space bar move through the steps; **A+** and **A−** change the size. Add two check-ins and step to the last step: it says 2 check-ins. Nothing is transmitted and the radio doesn't change. ✎ *notes:*
- [ ] **Station address book: roster file** — in a spreadsheet make a roster with columns in a jumbled order (State, Callsign, Last Name, First Name, City, an E-mail column), save as CSV. **Load roster file…**: each column is matched right and E-mail is (don't use); the preview shows "First Last" names. Change one column and the preview follows. **Add to my member list** and **Save**: the stations show MEMBER. Load a second file with one of the same calls and only a name: its county and notes are kept. Click **Save a blank roster file…** and open it: one line of column names. **New station**, type a call and name, press **Enter**: it saves and the form clears with the cursor in Call. ✎ *notes:*
- [ ] **Net Control: saved net (HF, all three radios)** — tune to an HF net frequency, open **Save or change a saved net**, click **Use radio's frequency**, pick FIL2 and click **Save as a saved net**. Tune to another band, pick the saved net and click **Go to net**: the radio returns to that frequency, mode and filter and nothing is transmitted (no TX light). Turn the dial more than 1 kHz: the red warning shows; **Go to net** clears it. ✎ *radio / frequency / filter shown on the radio:*
- [ ] **Net Control: saved repeater net (IC-705 only)** — save a local 2 m repeater net: FM, DUP− (or DUP+), its offset, TONE or TSQL and its tone. Set the radio to simplex with no tone, then click **Go to net**: the radio shows the DUP sign, the offset (FUNCTION > DUP/TONE screen) and the tone. Key up yourself and check the repeater opens. Then go to a simplex FM saved net: DUP and tone turn off. ✎ *offset and tone as shown on the radio:*

## 14. DX tools, propagation, satellites

- [ ] **DX Cluster** — connect a node (NC7J / RBN), spots appear; ★ flags new DXCC entities; click-to-tune QSYs; post a spot (verify on a web cluster). ✎
- [ ] **Propagation** — SFI/A/K/sunspots + per-band conditions load.
- [ ] **NCDXF beacons** — the 18-beacon monitor shows which beacon is up on the tuned band; one-click tune; signal tally colors by region. World map draws the beacons. ✎
- [ ] **Grey line** — sunrise/sunset + live grey-line window status for your location.
- [ ] **Satellite tracking** — pick a bird; sky plot shows position + next-pass arc; Doppler auto-tune follows the downlink through a pass (RX-only). World ground-track map draws the pass. ✎ **[705]** flagship — confirm an end-to-end pass. ✎

## 15. Remote operation

- [ ] **CI-V network** — client in Remote mode → Pi/host server; remote freq/mode control works (Phase 9).
- [ ] **Rig Server (rigctld :4532)** — point WSJT-X / N1MM / fldigi at "Hamlib NET rigctl" host:port; they control the radio through IcomRigControl. Keying refused when Receive-Only is on. ✎
- [ ] **Web remote (phone/tablet)** — open `http(s)://IP:port/?token=…` on a phone; live freq/mode/meters; tap-to-tune on the waterfall; Listen plays RX audio; (HTTPS) Hold-to-Talk keys + sends mic. ✎
- [ ] **Web remote needs a token** — empty the Access token box and click Start: status says "Set an access token first (or click New token)" and nothing starts; New token fills the box; on the Pi, `--webport 8080` without `--webtoken` prints an error with a suggested token and exits. ✎
- [ ] **Remote Audio (Phase 12) — the big one** — Pi server `--audioport`; client Remote Audio window: hear RX (Opus — note dropouts/robotic = jitter buffer; lag = latency); push-to-talk keys + sends mic (watch ALC/Po); disconnect always un-keys; note round-trip latency. ✎
- [ ] **Network mode (Icom LAN) — IC-7300MK2 over Ethernet** — on the radio set SET > Network user ID/password; in Settings choose **Network**, fill Radio Address / User Name / Password, restart. Status shows the radio's name; frequency, mode, meters and the scope work as over USB. ✎ **[MK2]**
- [ ] **Network mode — IC-705 over Wi-Fi** — SET > WLAN Set > Remote Settings (Network Control ON, User1 ID/password); same checks as above. ✎ **[705]**
- [ ] **Network mode — wrong password** — the status line says the radio rejected the login; nothing hangs. ✎
- [ ] **Network mode — radio busy** — with RS-BA1 or wfview already connected, IcomRigControl reports the radio refused the connection. ✎
- [ ] **Network mode — model mismatch** — pick a different radio model in Settings than the one on the network: a CI-V address warning appears. ✎
- [ ] **Network mode — receive audio** — RX Audio window with the default input: you hear the radio; CW and RTTY decoders decode over the network; Band DVR replays. Note any choppiness on the 705's Wi-Fi. ✎
- [ ] **Network mode — transmit audio** — radio MOD Input DATA MOD = LAN (MK2) / WLAN (705); into a dummy load: send an RTTY or PSK line and a voice-keyer message (DATA OFF MOD = LAN/WLAN for voice). Clean audio, ALC sensible (set LAN/WLAN MOD Level), PTT drops after the last sound, not before. Note the delay key → sound. ✎
- [ ] **Network mode — record the open magic and token 0x24 bytes that work** (we send 0x04 and 07 98; kappanhang uses 0x05 and 00 00) in FINDINGS.md. ✎
- [ ] **Remote Power ON/OFF** — set the radio's "Power OFF Setting (for Remote Control)" to **Standby/Shutdown** first; then Power Off → standby, Power On → wakes.

## 16. Winlink (Pat bundled)

- [ ] **Pat present** — the Pat path is pre-filled (bundled); Winlink window opens.
- [ ] **Transport** — pick Pactor / (VARA on Windows) / Telnet; Check shows a green/red readiness reason.
- [ ] **Start a session** — Start launches Pat pointed at the Rig Server; CAT keys through TX-Inhibit + SWR guard.
- [ ] **Compose & forms** — "Open Winlink (compose & forms)" opens Pat's web GUI; Standard Templates download.
- [ ] **[Pactor]** — with the SCS modem, confirm a real connect + message exchange. ✎
- [ ] **Sound-card handover** — on a VARA session the app warns to stand audio features down.

## 17. Companion programs & CAT sharing

- [ ] **Detect/launch** — Companion Programs detects + launches WSJT-X, N1MM, HRD, fldigi, Pat, APRS-Command, ActivationPlanner, GridTracker, JTAlert (Browse override on a miss).
- [ ] **Point WSJT-X** — "Point WSJT-X at IcomRigControl" writes the CAT settings (backup made); WSJT-X controls the radio via the Rig Server.
- [ ] **com0com CAT sharing (Windows)** — the helper generates the setupc + hub4com batch scripts for a serial-only program (HRD Rig Control/DM780). ✎
- [ ] **Ham Radio Deluxe buttons** — on the Windows computer with HRD: the card finds HRD by itself, and Rig Control, Logbook, DM780, Satellite Tracking and Rotor Control each start; pressing one again says it is already running. (No rotor needed: only that the program opens.)
- [ ] **Ham Radio Deluxe link, with DM780** — on the Windows computer, HRD Rig Control closed, Receive-Only ON: Rig Server window → Start HRD link; connect DM780's Radio pane to 127.0.0.1 port 7809. Connected shows 1; the frequency and mode follow both ways. Then a dummy load, Receive-Only OFF: DM780 keys and unkeys; closing DM780 while it transmits unkeys the radio. Click **Copy list** and keep the list whatever happens. ✎
- [ ] **WSJT-X decode companions** — GridTracker/JTAlert receive decodes (UDP multicast guidance).

## 18. Station tools

- [ ] **Set Radio Clock** — set the radio's date/time/UTC-offset from PC / NTP / **[705]** GPS; optional auto-set-on-connect. Confirm the radio's clock updates. ✎ *(7300 offset-sign byte flagged — confirm +/− is right.)*
- [ ] **Scheduler** — add a timed task (freq/mode/beacon/record/power); it fires at the set UTC time.
- [ ] **Alerts** — add a meter rule (e.g. SWR ≥ 2.0); it fires on-screen / push / voice when crossed.
- [ ] **SWR guard** — set a threshold; a high SWR while transmitting unkeys + inhibits TX. ✎
- [ ] **Voice announcements** — freq/mode spoken after tuning; ID + SWR alerts spoken.
- [ ] **Voice keyer** — record a message, Send transmits it (keys through TX-Inhibit + SWR guard).
- [ ] **HELP menu** — HELP → User Manual (online) opens ke4con.github.io/IcomRigControl with every guide and the Change Log, each with a PDF button; HELP → What's new opens the Change Log section; HELP → About IcomRigControl shows the version, copyright and GPL notice, and its three buttons open the manual, the license and the source page.
- [ ] **Backup & Restore** — create a backup ZIP; restore it (safe-merge / overwrite). The window shows both the Data folder and the Settings folder; the ZIP holds settings.json and secrets.json.
- [ ] **Settings move (first start after updating)** — with an old Documents\IcomRigControl\settings.json present, start the app: every setting and saved password is still there; the old file is gone and `settings-moved.txt` is in its place; `settings.json` and `secrets.json` are in %APPDATA%\IcomRigControl (Windows) or ~/Library/Application Support/IcomRigControl (Mac); settings.json has no passwords in it. On the Mac, `ls -l` shows secrets.json as `-rw-------`. ✎
- [ ] **Band DVR** — monitor; replay last 30/60 s; record to file; recordings manager Play/Delete (delete asks to confirm).
- [ ] **Waterfall rewind** — replay the buffered scope frames.
- [ ] **ID timer** — the 10-minute FCC ID countdown + banner + Identified reset.
- [ ] **Push alerts** — ntfy topic receives a new-DXCC push.
- [ ] **Macros** — write a macro (FREQ/MODE/PTT/CW/WAIT/REPEAT…), Run it; F1–F12 quick-run; a macro always un-keys at the end. ✎
- [ ] **MQTT / Home Assistant** — bridge publishes freq/signal/SWR/power/supply + a mode select + a Transmit switch; HA "Transmit ON" refused under Receive-Only. ✎
- [ ] **TX-Inhibit (Receive-Only)** — the master toggle blocks every keying path (PTT, CW, voice, beacon, remote, macro); red banner shows. ✎

## 19. Two-radio (if you run two at once)

- [ ] **[705]+[7300/MK2] side-by-side** — enable Radio B in Settings; both panels show live VFO/waterfall/meters.
- [ ] **Focus follows click** — click a panel to move your ears (audio) + mic/TX to it; the unfocused radio is held receive-only. ✎

## 20. Cross-platform & headless

- [ ] **[Pi/Linux] APRS beacon audio** — a beacon actually plays on Linux (ALSA `aplay`).
- [ ] **[Pi] Headless server** — `IcomRigControl.UI --headless-server --port /dev/ttyUSB0 --tcpport 7300 --token <secret> --model IC705 [--audioport 7301 --audiocapture plughw:1,0 --audioout plughw:1,0] [--webport 8080] [--rigctldport 4532]`. Use `arecord -l`/`aplay -l` for ALSA device numbers. ✎
- [ ] **[macOS]** audio capture/stream (SoX `rec`/`play` — `brew install sox`) works.

## 21. Per-radio differences to watch

- **[705]** — QRP meter scales (Vd 0–16 V, Id 0–4 A); 2 m/70 cm bands; DV + GPS/D-PRS; USB-C (your modded board). The flagship for satellite + portable.
- **[7300]** — HF/6 m, 100 W desk scales; no DV/GPS; antenna tuner refuses > 3:1 SWR (matches our SWR curve). Clock offset-sign byte to confirm.
- **[MK2]** — treat as a 7300 with address `0xB6`; confirm the regrounded MK2 Radio-Menu catalog + MK2 meter scales on the real unit (first MK2 hardware pass). Note anything that differs from the 7300.

---

## Tuning knobs we can turn after testing (milestone 6)

- Jitter buffer depth (default 3 frames ≈ 60 ms) — raise for stability, lower for latency.
- Opus sample rate (default 16 kHz) / frame size (default 20 ms).
- ALSA device strings and Windows output-device selection.
- HF-APRS decode window/interval (and the deferred DPLL bit-sync rewrite).
- Any meter-scaling breakpoint that read wrong on a real radio (bring the raw-vs-expected notes).

*Bring the notes from this sheet back and we'll fix/tune whatever misbehaved.*
