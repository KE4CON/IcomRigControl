# IcomRigControl — Future Enhancements

*A running list of enhancements discussed for the app, so nothing is lost. Compiled 2026-12-02.*

*This is a planning/wish list, not a commitment or a schedule. Items are grouped by how firm they are: explicitly deferred decisions, parked ideas, verification still owed, technical refinements, interface & docs, and release.*

---

## 1. Explicitly deferred to "Version 2"

Bigger "light years ahead" ideas you deliberately moved to a version 2. Do not build in v1.

- **Satellite tracking + Doppler auto-tune** — predict amateur-satellite passes (SGP4 + Celestrak TLEs) for your grid and auto-correct Doppler through a pass. A flagship for the IC-705 (the portable satellite radio). The orbital math is unit-testable; only final on-air tuning needs hardware.
- **Voice announcements** (accessibility + hands-free) — speak frequency, mode, S-meter, and alerts through cross-platform text-to-speech: Windows SAPI, macOS `say`, Linux/Pi `espeak`. Plugs into the existing meter / spot / ID events.
- **NCDXF beacon monitor** — automatically follow the 18-beacon international network's deterministic 3-minute schedule (20/17/15/12/10 m) and show real-time propagation by region using the app's own tune + signal read.
- **Logbook analytics dashboard** — QSOs over time, band/mode breakdown, active hours, DXCC growth, and a worked-world heatmap. Pure computation over the local + HRD log (testable, no hardware).
- **Full cty.dat DXCC import** — replace the curated ~150-entity prefix table with ARRL's exhaustive, exception-accurate country file, for full/exact DXCC resolution.
- **Hamlib `rigctld` server (share the radio / replace HRD's rig control)** — add a Hamlib NET rigctl–compatible TCP server to IcomRigControl, built on the existing `Transceiver` (frequency/mode/PTT/meters). Then WSJT-X, JTDX, fldigi, N1MM and most ham software can use IcomRigControl **as their radio** — they point their rig at IcomRigControl's host:port, exactly as they point at Ham Radio Deluxe today. This makes IcomRigControl a **free replacement for HRD's paid rig-control module**, and makes it the single owner/arbiter of the CI-V port (removing the bus contention of running several programs through a splitter). Mostly a protocol adapter — the rig model already exists; `rigctld`'s text protocol is small and well documented. Surfaced by the user 2026-12-02 while comparing against the WSJT-X↔HRD setup.

## 2. Parked backlog (not scheduled — needs an explicit go)

- **Rotator control** — antenna rotator azimuth/elevation control (Yaesu GS-232 / Hy-Gain over serial, or delegate to Hamlib `rotctld`). Apply the same testability rule as the radios: only build/claim support for a rotator/protocol that can be tested against real hardware.
- **IC-705 CAT over Bluetooth** — *Dropped* (considered and set aside). Redundant in this app: the audio features need the USB sound card anyway, and once USB is connected it already carries CAT; for wireless, the Wi-Fi web remote beats Bluetooth on range and also carries scope + audio. Do not re-propose without a new, deliberate reason.

## 3. Real-hardware verification still owed

Built in code, but needs confirming against the real radios on the air.

- **IC-705:** verify the meter-scaling formulas byte-for-byte against a real IC-705 (it currently shares the IC-7300 decoder), plus a full-app shakeout on real IC-705 hardware.
- **Remote / network mode (Phase 9):** test against a real radio over a real network link.
- **Remote audio (Phase 12):** real-hardware latency tuning — buffer depths, timer precision, device routing.
- **CW Zero Beat:** confirm the tune-direction sign (CW-Normal vs. Reverse) on a real signal.
- **RTTY and HF APRS:** real-signal tuning, mark/space reversal, and the HF APRS bit-sync process window/interval.
- **macOS audio (SoX `rec`/`play`):** live confirmation on a real Mac (SoX installed).

## 4. Technical refinements noted in passing

- **Shared audio capture fan-out** — on a Raspberry Pi, several features (remote audio, CW/RTTY decode, Band DVR, web remote) each open the radio's single audio device, and ALSA may report it busy. A shared capture would let them run together.
- **CI-V multiplexer** — so one headless Pi server could run the phone web UI *and* the raw CI-V relay at the same time (today it is one or the other, because each needs the single serial port).
- **Persist the QSO-audio link to ADIF** — an `APP_` custom field so a contact's recorded-audio clip link survives an app restart (today the WAV files persist on disk, but the in-app link resets).
- **`systemd` install helper** — a script to set up the headless-Pi server as an auto-starting service (we documented the manual steps in the Installation Guide).

## 5. Interface & documentation

- **UI redesign pass** — you've flagged the current UI as unsatisfying; this is the stated prerequisite before the comprehensive User Manual. Decisions to settle first: color palette / theme, a transceiver-panel look vs. a modern flat dashboard, and tabs vs. one long scrolling window.
- **Clickable radio front-panel control (Phase 11)** — a photographed or vector image of the radio with transparent, clickable regions overlaid. Not started.
- **Comprehensive User Manual** — per-feature, click-by-click, with real screenshots and every known quirk as troubleshooting. Gated on the UI-redesign decision.
- **Programming Guide** — the developer/maintainer code book (how *and* why), no screenshots.
- **Insert real screenshots** into the Installation Guide (and the eventual User Manual) where the placeholders are.
- **Document the new CW Auto / RTTY Auto features** (added since August: zero-beat + filter, and shift/baud auto-detection) in the User Manual.

## 6. Release / distribution

- **Finish Apple Developer setup** → macOS code-signing + notarization activates automatically. The GitHub Actions release workflow is already wired and self-gates on the Apple secret; no code change is needed once the secret is added.
