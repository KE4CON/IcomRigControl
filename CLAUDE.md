# IcomRigControl — Project Rules (CLAUDE.md)
## Project Identity
Name: IcomRigControl
Author: Jim, KE4CON
Language: C# (.NET 10)
UI Framework: Avalonia 12.x (cross-platform desktop — macOS, Windows, Linux, Raspberry Pi).
See "Avalonia Version Decision" below before considering any version change.
Target Radios: Icom IC-7300 (address 94h), IC-7300MK2 (address B6h), and IC-705 (address
A4h) — all three IMPLEMENTED. IC-705 first pass done 2026-08-15 (freq/mode/PTT/meters/
scope/logging); its meter-scaling shares the IC-7300 decoder and is pending byte-for-byte
confirmation against the real IC-705. See "IC-705 Support Research" below.
Connection: USB serial (local) or TCP/network mode (remote, Phase 9) — COMPLETE.
## KE4CON Engineering Standard (applies to this project)
This project follows the **KE4CON Engineering Standard** — the copy in `standards/` (version in
`standards/VERSION`; source: github.com/KE4CON/Engineering-Standards). It is part of these
instructions; the rules in it apply to every change here. Do not edit files in `standards/` — update the
standard upstream and re-sync with its `scripts/sync_standard.py`.

@standards/ESSENTIALS.md

The full documents are in the same folder — read the relevant one when the task calls for it (they are
deliberately NOT imported, to keep every session's context small): `standards/PRINCIPLES.md` (the why
behind each rule), `standards/QA.md` (gates and the M0–M12 audit methods — read before any audit),
`standards/AUDIT-TRAIL.md` (record formats), `standards/WORKFLOW.md`, `standards/DOCUMENTATION.md`
(read before writing any guide), `standards/DISTRIBUTION.md` (signing and releases),
`standards/STACK-DOTNET.md` (.NET projects only).

Where this project's CLAUDE.md is stricter than the standard, this file wins. Where it is looser, the
standard wins. Project-specific records live below: scope decision, layers, phases, Verified/Unverified
lists, decision records, packages.

Audit trail for this project: `docs/CHANGELOG.md` (changes) and `docs/internal/audit/FINDINGS.md`
(audits, test sessions, and their findings).

## Supported Radios — Scope Decision (LOCKED 2026-08-15)
This project deliberately supports ONLY three radios: the IC-7300, IC-7300MK2, and IC-705.
This is a firm scope boundary, not a temporary limitation. RATIONALE (the user's own
principle): only claim support for radios that can be PROPERLY TESTED against real
hardware. The user owns an IC-7300 and an IC-705; the IC-7300MK2 differs from the IC-7300
essentially only in its CI-V address (0xB6 vs 0x94 — every other MK2 change is analog/RF
or connectivity, invisible to CI-V), and the MK2 code path can be exercised on the real
IC-7300 by temporarily setting the 7300's own CI-V address to 0xB6 (Menu > SET >
Connectors > CI-V > CI-V Address). All three share the same CI-V command/sub-command set
(freq/mode/PTT/meters/scope/memory), so the abstraction cost is small and every supported
radio is verifiable. DO NOT add support for other Icom radios (IC-7610, IC-7851, IC-718,
IC-706, IC-746, IC-7000/7100/7200, classic 80s-90s rigs, etc.) — shipping unverifiable
"support" for hardware we cannot test would mislead those owners, the opposite of this
project's honesty/backup-of-record discipline. If broad multi-radio control is ever
wanted, the right path is delegating the generic tier to Hamlib/rigctld, NOT hand-coding
untested per-radio CI-V. The three supported radios have a large combined installed base;
depth-on-three beats breadth-on-many here. These three radios also happen to be exactly
the SDR-scope class, so the spectrum waterfall — the app's headline feature — applies to
all of them. See docs/internal/reference/CAPABILITIES.md for the full inventory and the tier analysis behind this.
## Core Design Principle: Resilience / Backup-of-Record (EMCOMM discipline)
IcomRigControl's own QsoLogger is the resilient backup of record for all logged QSOs,
independent of whether HRD Logbook, N1MM, or any other external program is running,
reachable, or healthy. Every QSO logged anywhere in this ecosystem must land in
IcomRigControl's own persistent local log. Integrations with HRD, N1MM, LoTW, etc. are
one-way, best-effort *additions* on top of this local log — never a dependency the local
log needs to function, and never a gate that can cause a QSO to go unrecorded if the
external program is down. This mirrors the user's EMCOMM "always have a backup plan"
principle, applied to logging infrastructure.
## IC-705 Support Research (IMPLEMENTED first pass 2026-08-15)
User asked whether this project would work with an IC-705 in addition to the IC-7300/MK2.
Researched directly against the official IC-705 CI-V command reference PDF (see Key
References). Findings: default CI-V address is 0xA4 (vs. 0x94 for IC-7300). Core commands
we already use — 00/01/03/04/05/06 (frequency/mode), 07 (VFO), 0F/10/11 (split/tuning
step/attenuator), 14 (levels), 15 (S-meter/Po/SWR/ALC meters), 1C 00 (PTT), and the 27 xx
scope/waveform commands — are ALL present in the IC-705 with the same command/sub-command
numbers as the IC-7300. This means Transceiver's core logic (frequency, mode, PTT,
meters, waterfall) would very likely work against a real IC-705 with just the different
default address configured. NOT yet ported/verified: meter scaling formulas should be
checked byte-for-byte against the IC-705 manual rather than assumed identical (the
numbers look similar but this hasn't been confirmed with real hardware). GENUINELY NEW
territory, not a port: GPS/D-PRS commands (1A 05 02xx-03xx, 20 03, 23 xx) and D-STAR/DV
mode commands (17, 18, 1F, 20, 22) — the IC-705 has hardware/features the IC-7300 simply
doesn't have, so these would be new feature work, not adaptation of existing code. Also
worth noting: Icom's own RS-BA1 remote software officially supports the IC-705 including
its spectrum scope, per Icom's own compatibility chart — see RS-BA1 Comparison below —
which is a good real-world signal the IC-705's CI-V implementation is solid for this kind
of use. STATUS: first pass IMPLEMENTED 2026-08-15 — IC705 added to the RadioModel enum
(address 0xA4), a persisted radio-model picker in Settings, both construction sites wired,
address verified by test for all three radios. GPS/D-PRS and D-STAR were deliberately left
out of the first pass.
SCOPE REVERSAL 2026-12-04 (user asked to add "the IC-705 GPS and D-STAR work" — this REVERSES
the earlier "deliberately left out" decision). Both are now being BUILT, grounded byte-for-byte
against the official IC-705 CI-V Reference (never-guess rule — the real command tables were
extracted from the PDF, not assumed). This is testable per the project's own principle: the user
owns a real IC-705. Order of work (Rule #1): D-STAR DV configuration first (ASCII, unambiguous),
GPS/D-PRS second (BCD position packing needs its own verification pass). GROUNDED COMMAND MAP
(IC-705 CI-V Reference pp.22-25): DV MY call sign = 1F 00 (12 ASCII: 8 call + 4 note); DV TX
call signs = 1F 01 (24 ASCII: 8 UR + 8 R1 + 8 R2); DV TX message = 1F 02 (up to 20 ASCII, "FF"
stops); DV RX call sign data = 20 00 01/02 (read; header flags + caller/called/R1/R2, 8 ASCII
each); DV RX message = 20 01 01/02 (read; 20-char msg + 8 caller + 4 note); DV RX status = 20 02
01/02; Auto DV RX Call output on/off = 20 00 00; GPS/D-PRS received data = 20 03 (position/object/
item/weather); MY position data (own GPS) = 23 00 (lat dd°mm.mmm 5-byte BCD + S=0/N=1 sign nibble,
lon ddd°mm.mmm 6-byte BCD + W=0/E=1, altitude 0.1m, course 1°, speed 0.1km/h, date UTC
yyyymmddHHMMSS); position sign/nibble layout from the "Manually entered position data" block
(1A 05 0286 / 23 02). NOTE: the parser's hasSubCommand list does NOT include 1F/20/22/23, so those
frames arrive with SubCommand=null and the sub bytes live in Data[0]/Data[1] — dispatch on Data.
REMAINING: verify meter scaling byte-for-byte against a real IC-705 (currently shares the
IC-7300 decoder), and confirm the full app on real IC-705 hardware. See [[ic705-gps-dstar]].
## RS-BA1 Comparison and Planned Additions (researched — Remote Power ON/OFF and Remote
## Audio identified as the two genuine capability gaps vs. Icom's own remote software)
Researched Icom's official RS-BA1 Version 2 product page and compatibility chart directly
(see Key References) to compare against IcomRigControl. RS-BA1 confirmed to support the
IC-7300 and IC-705 (including spectrum scope for both); the IC-7300MK2 is NOT listed in
RS-BA1's current official compatibility chart at all — this is unconfirmed as either a
genuine gap or just an outdated chart, and should be verified with Icom or the community
before assuming either way.
FEATURE COMPARISON (RS-BA1 v2 vs. IcomRigControl, based on Icom's own published
compatibility chart and feature descriptions):
- Remote CI-V control: both have it (IcomRigControl's Phase 9, proven via loopback,
  real-hardware test still pending).
- Remote real-time audio (listen/transmit live over IP): RS-BA1 has it; IcomRigControl now
  does too (Phase 12, CODE-COMPLETE 2026-08-15, pending live hardware tuning) — see below.
- Dualwatch / dual scope: RS-BA1 only for IC-7851/7850/7610, not relevant to our target
  radios either way.
- Spectrum waterfall scope: both have it; IcomRigControl additionally has frequency axis
  labels and click-to-tune, which RS-BA1 does not advertise.
- Remote Power ON/OFF: RS-BA1 has it; IcomRigControl now has it too (IMPLEMENTED
  2026-08-15) — see "Remote Power ON/OFF" below.
- CW Keyer and Voice memory playback: IMPLEMENTED 2026-08-15 (Keyer window — CI-V 17 sends
  CW macros up to 30 chars, CI-V 28 fires voice memories T1-T8). Voice RECORDING is done on
  the radio itself; RC-28 USB dial hardware support remains out of scope (no user request).
- CW DECODE (receive) + ZERO BEAT: IMPLEMENTED 2026-08-15. The audio-capture gate (see the
  digital-modes decision) is lifted, so CW decode was built entirely from audio (the radio does
  NOT stream its own decode over CI-V — verified — so decoding from RX audio ourselves is the
  only path). CivEngine DSP: MorseCode (ITU table), MorseDecoder (streaming, adaptive-speed
  dit/dah + gap timing, unit-testable), CwToneDetector (Goertzel at the CW pitch + AGC keying
  with hysteresis, stateful/streaming so a dit split across capture buffers still measures as
  one), CwModulator (OOK audio, for a modulate->decode ROUND-TRIP test — the CW mirror of the
  APRS round-trip), CwPitchMeter (Goertzel bank + parabolic interpolation to measure the actual
  received tone), CwDecoder (offline convenience). Services: CwDecodeService (live reader off
  IAudioCapture -> streaming detector+decoder -> TextDecoded/WpmChanged events, plus tone
  measurement -> ToneMeasured; resilient, never throws to the capture thread). UI: non-modal
  CW Decode window (scrolling decoded text, Pitch box, live WPM, tuning hint) with a ZERO BEAT
  button — measures received-tone-minus-pitch and tunes the radio via CI-V SetFrequencyAsync to
  null it (CW-Normal default: raise VFO to lower tone; a Reverse ToggleButton flips the sign for
  CW-Reverse — the sign is the one thing to confirm on real hardware). CwPitchHz + CwZeroBeatReverse
  persisted in AppSettings. 23 tests (round-trip at 44.1k/48k, speed tracking, pitch meter, live
  service). HONEST LIMITATION told to the user: software CW readers copy clean/machine CW well and
  degrade on poor fists / QSB / QRM — inherent to the problem, a good ear still beats them.
- CW AUTO — IMPLEMENTED 2026-10-21 (prompted by a competing project, mm5agm's "Icom Web Control",
  shipping a "CW Auto: tunes the station onto your pitch and sets the filter" feature in its v1.5.0
  release). A new "CW Auto" button next to the existing Zero Beat: does the same tuning Zero Beat does,
  AND also narrows the IF filter — Transceiver.SetFilterAsync(filterNumber) re-sends the CURRENT mode
  with a different filter byte via CI-V command 06 (the same frame SetModeAsync/SetFt8ModeAsync already
  build — 06 has no filter-only form, mode and filter always travel together). CwAutoFilterNumber
  (1/2/3, default 2) persisted in AppSettings, editable via a small box in the CW Decode window.
  Zero Beat itself is unchanged (tune only, no filter change) for anyone who doesn't want the filter
  touched automatically. 1 new Transceiver test (confirms the filter-only CI-V frame; Mode property
  unchanged).
- RTTY AUTO (shift + baud detection) — IMPLEMENTED 2026-10-21 (same competing-project prompt as CW
  Auto above; the release also advertised "RTTY decoding, with Auto to measure the shift and speed").
  RttyAutoDetector (CivEngine): a FIRST ATTEMPT brute-forced RttyDecoder across the whole (shift, baud)
  candidate grid and scored by decoded character count — REJECTED, it rewarded wrong, FASTER bauds
  (more candidate start-bit attempts per second is just more lucky framing matches on noise, not a
  real lock). The shipped approach is two direct measurements instead: (1) SHIFT — a full-buffer
  Goertzel sweep of the 300-3000 Hz passband finds the two strongest tones actually present (an FSK
  signal's energy sits at exactly two frequencies regardless of bit timing), lower = Mark, higher =
  Space, same convention as RttyProfile.Hf45Baud; (2) BAUD — with the real tones now known, a fine
  Goertzel sweep across time gives a bit-on/bit-off sequence; every run of consecutive equal bits is a
  whole number of real bit periods, and the candidate baud whose period divides every run most evenly
  (least total squared deviation from an integer count) ranks best — ties among the closest few
  candidates (needed because the window wide enough to tell Mark/Space apart at a narrow 170 Hz shift
  is itself close to one whole bit period, blurring 45.45 vs 50) are broken by an actual RttyDecoder
  attempt restricted to just those close candidates (NOT the whole grid, so the rejected-approach
  failure mode doesn't come back). CandidateBauds = {45.45, 50, 56.92, 75, 100}, CandidateShiftsHz =
  {170, 200, 425, 850}. RttyDecodeService gained Profile + BeginAutoDetect(seconds)/AutoDetected: a
  one-shot measurement runs off the capture thread on the next few seconds of audio while decoding
  keeps running on the old profile, then the decoder switches live. UI: an "Auto" button in the RTTY
  Decode window (replaces the hardcoded "45.45 baud · 170 Hz shift" label with a live
  ProfileDescription). 4 new tests (standard 170/45.45 round-trip, non-standard 850/75 round-trip, the
  full 4-point candidate grid, and a service-level BeginAutoDetect test) — all pass; see git history
  for the rejected first attempt and why it failed.
- RTTY DECODE (receive): IMPLEMENTED 2026-08-15. Baudot/ITA2 FSK, 45.45 baud, 170 Hz shift
  (2125 mark / 2295 space). CivEngine: RttyProfile; BaudotCode (5-bit LTRS/FIGS table + an encoder
  that inserts shift codes); RttyModulator (continuous-phase FSK, for a modulate->decode ROUND-TRIP
  test); RttyDecoder (STREAMING async start/stop framing — re-syncs each character on its own start
  bit via an arm-on-mark/edge-on-space state machine, Goertzel mark-vs-space per bit, LTRS/FIGS shift
  state, USOS unshift-on-space, and a Reverse mark/space swap). Services: RttyDecodeService (live
  reader off IAudioCapture; Reverse flippable live; resilient). UI: non-modal RTTY Decode window
  (scrolling text + Reverse toggle) + "RTTY Decode" dashboard button. RttyReverse persisted. 8 tests
  (round-trip at 44.1k/48k, figures/shift, reverse recovery, chunked streaming). CRITICAL DECODER
  GEOMETRY (do not "fix" naively): with a full-bit Goertzel window, IsMark(center) tips mark->space
  when the window is centered on the TRUE start edge, so the detected position p sits half a bit
  BEFORE the edge — the true edge is p + 0.5*bit, and all bit centers must be measured from there
  (sampling from p directly hits bit BOUNDARIES and misreads). RTTY decodes far more reliably than CW
  (rigid machine standard); real-world gotchas are tuning and mark/space reversal (the Reverse toggle).
- RTTY TRANSMIT (keyboard terminal) — IMPLEMENTED 2026-08-15. The RTTY window is now a full TRANSCEIVE
  terminal: a text box + Send modulates the typed text with RttyModulator (45.45 baud / 170 Hz, "\r\n"
  diddle) and transmits it, echoing ">> TEXT" into the window. Transmit goes through a new reusable
  AudioTransmitter (Services) — the generalized safe-transmit primitive (gate; key PTT which honors
  TransmitInhibited; settle; play; ALWAYS unkey via try/finally), the same discipline as the APRS
  beacon. RttyDecodeViewModel now takes Transceiver + IAudioPlayer. 2 AudioTransmitter tests (keys
  during playback + unkeys after; TX-inhibit prevents keying). NOTE: CW keyboard transmit already
  exists via the Keyer window (CI-V 17 — the radio's own keyer, cleaner than audio OOK), so "digital-
  mode TX" is complete: RTTY via AFSK audio here, CW via the CI-V keyer. Live character-by-character
  RTTY keyboard TX (vs send-the-whole-buffer) is a future refinement.
- DECODED-TEXT SAVE: both the CW and RTTY windows have a "Save…" button that writes the decoded
  buffer to Documents/IcomRigControl/Decoded/{CW|RTTY}_{timestamp}.txt via the shared DecodeLog
  helper (Services), so the operator can open and print it. (User asked "can the rtty messages be
  printed out" — this is the cross-platform answer; no direct-to-printer code, which Avalonia doesn't
  do portably.) 374 tests incl. a DecodeLog write/read test.
- QSO logging, callsign lookup, LoTW, HRD integration, N1MM/WSJT-X integration, APRS
  beacon, memory bulk editor, CSV activity logging, DX cluster (with spot posting),
  headless Pi server
  mode, cross-platform (macOS confirmed working): IcomRigControl has ALL of these; RS-BA1
  has NONE of them — RS-BA1 is purely a CI-V/audio remote-control tool, not a logging or
  operations ecosystem. This is IcomRigControl's real, substantial differentiation.
- Cost: RS-BA1 is commercial (~$150 street price incl. required cable); IcomRigControl is
  free and self-extensible.
IMPLEMENTED 2026-08-15: Remote Power ON/OFF. CI-V command 0x18 (0x18 00 = off, 0x18 01 =
  on), present in both the IC-7300 and IC-705 command tables. CivFrameBuilder.PowerOn()/
  PowerOff(), Transceiver.PowerOnAsync()/PowerOffAsync(), and Power On / Power Off buttons
  in the PTT row on the main dashboard. PowerOn() prepends a wake-up preamble of 150 0xFE
  bytes (the Icom/Hamlib value for 115200 baud) to rouse the CI-V CPU from standby.
  REAL LIMITATIONS to document for the user: (1) 0x18 01 (power on) only works if the radio
  is in a low-power standby state with its CI-V listener still alive — it cannot power on a
  radio that is fully unplugged, hard-off, or (over USB) whose USB serial device has
  disappeared. (2) For remote power-on to be possible at all, the radio's own menu setting
  "Power OFF Setting (for Remote Control)" must be set to "Standby/Shutdown" (not
  "Shutdown only") — otherwise a remote power-off fully shuts the radio down and it cannot
  be woken. This is the same limitation RS-BA1 itself has, not a gap
  specific to our implementation.
Remote Audio (Phase 12) — IN PROGRESS (started 2026-08-15). DESIGN DECIDED with the user:
  UDP transport, Opus codec, full RX+TX (full duplex), and it MUST work on Linux/Raspberry
  Pi (the Pi headless server at the radio is the whole point — it captures RX audio and
  plays TX audio). MILESTONE 1 DONE + TESTED (all cross-platform, pure C#, so it runs on the
  Pi): OpusAudioCodec (Concentus, pure-managed Opus — no native lib), AudioPacket (UDP
  header: 16-bit seq + 32-bit timestamp + Opus payload), JitterBuffer (reorder/prime/conceal),
  and the IAudioCapture interface (the missing capture half; IAudioPlayer only plays).
  MILESTONE 2 DONE (2026-08-15) — platform audio I/O: NAudioCapture (Windows), LinuxAudioCapture
  (Pi/Linux via ALSA arecord), MacAudioCapture (macOS via SoX `rec` — implemented 2026-08-15,
  was a stub; needs `brew install sox`, throws a clear message if absent; pending live Mac confirmation),
  LinuxAudioPlayer (Pi/Linux via aplay — which also FIXED the long-standing gap where the Phase
  10 APRS beacon couldn't play on Linux), and an AudioDevices factory that centralizes the
  platform-aware selection (both audio construction sites in the UI now route through it).
  Platform audio can't be unit-tested in CI; a factory test verifies the right type per platform.
  MILESTONE 3 DONE + TESTED (2026-08-15) — the streaming engine. IAudioStreamOutput (the
  CONTINUOUS output the one-shot IAudioPlayer couldn't be) with NAudioStreamOutput (Windows
  BufferedWaveProvider), LinuxStreamOutput (Pi aplay-stdin, with natural back-pressure), and
  MacStreamOutput (macOS via SoX `play`-stdin — implemented 2026-08-15, was a stub; needs SoX);
  FrameAccumulator (reframes capture buffers into codec frames); and RemoteAudioLink
  — the full-duplex engine: capture->reframe->Opus->AudioPacket->UDP out, and UDP in->parse->
  JitterBuffer->Opus decode (PLC on loss)->stream output, with a play-out clock and a SendEnabled
  gate. Capture/output are injected so it's testable: an end-to-end test pushes a tone through two
  links over real UDP loopback and confirms it arrives decoded at the far output.
  MILESTONES 4 + 5 DONE (2026-08-15) — CODE-COMPLETE. (4) TX + PTT: the client's Remote Audio
  window has a push-to-talk Transmit toggle that keys the radio's PTT over the Phase 9 CI-V link
  and flips SendEnabled (mic on) while held — key-first/mic-second on, mic-first/unkey-second off,
  and PTT is always released on disconnect/dispose (never leave the radio keyed). RemoteAudioLink
  gained a server mode (learns the client's UDP address, NAT-friendly) + client keepalives (so RX
  flows before PTT) + capture/output device selection. (5) Wiring: RemoteAudioViewModel + window
  (server host, audio UDP port, mic device, connect/disconnect), a "Remote Audio" dashboard button,
  AppSettings.RemoteAudioPort/CaptureDevice, and the headless Pi server runs a server-mode
  RemoteAudioLink via --audioport [--audiocapture <alsadev>] [--audioout <alsadev>] beside
  CivTcpServer. Tested: the server-mode learn-then-stream path (in addition to the milestone-3
  end-to-end test). ONLY REMAINING: (6) real-hardware latency tuning (buffer depths, timer
  precision, device routing) — this is the user's live testing session; the code is ready.
  Original design rationale follows:
  PLANNED (rationale): Remote Audio is a genuinely different category of engineering from
  Phase 10's
  AFSK audio pipeline, which is one-shot (generate samples once, play them, done). Remote
  audio requires: continuous low-latency audio CAPTURE from the radio (not just playback
  — a new capability entirely, since IAudioPlayer only plays), a streaming protocol over
  the network (parallel to or extending CivTcpServer/TcpCivTransport, which currently
  only carries CI-V bytes, not audio), jitter buffering, and real latency tuning — plus
  the reverse path (mic input on the client, streamed to the radio's transmit audio
  input). Do NOT attempt to bolt this onto Phase 9 or Phase 10's existing code casually —
  plan it as a deliberate, dedicated multi-session phase when the time comes, likely
  requiring new interfaces (e.g. IAudioCapture alongside IAudioPlayer) and careful design
  before any code is written, given how different its real-time streaming demands are
  from every other Service built in this project so far, all of which are either
  request/response or one-shot.
## Comprehensive User Manual (planned, deliberately deferred — do not start early)
User has explicitly requested a professional, incredibly complete, step-by-step manual
with nothing left out (real screenshots, verified click-by-click steps, every known
quirk documented as troubleshooting). TRIGGER CONDITION to begin: macOS audio is DONE.
macOS audio capture + stream output are now IMPLEMENTED (SoX rec/play, 2026-08-15) — code-complete,
pending live confirmation on a real Mac (SoX must be installed). So the remaining prerequisite is an
explicit decision on the UI redesign question (see "UI Design" note below): either it happens, or the
user consciously decides to keep the current layout and move on. Once triggered: dedicate session(s) specifically to this —
walk through every window in the running app together, capture real screenshots, verify
every instruction against live behavior, and fold in every known quirk as troubleshooting
entries. The generated User Manual (from the `docs/user-manual/chapters/*.json` pipeline — see
"Generated Artifacts / Source-of-Truth Manifest") is the current, functional reference meanwhile.
## Cross-Platform Lesson: Platform-Specific Services Must Be Selected at EVERY
## Construction Site, Not Just One (learned the hard way, Phase 10 macOS session)
When a service has multiple platform-specific implementations behind a shared interface
(e.g. IAudioPlayer: NAudioPlayer for Windows, MacAudioPlayer for macOS), EVERY place in
the codebase that constructs that service must use the platform-aware selection, not just
the first place it was introduced. CONFIRMED REAL BUG: SettingsViewModel had a hardcoded
`new NAudioPlayer()` separate from MainWindowViewModel's correctly-fixed version, crashing
the entire app with an unhandled PlatformNotSupportedException the moment a macOS user
clicked Settings. NOT caught by the test suite (NAudioPlayerTests correctly skips on
non-Windows) — only surfaced by actually running the live app on macOS. LESSON: when
introducing a new platform-specific interface implementation, grep the whole codebase for
the OLD concrete type's name to find every construction site, and don't consider the
migration done until you've run the actual app on the non-default platform and clicked
through every window that might touch it.
## Avalonia Version Decision (researched and decided — do not revisit without new evidence)
This project stays on Avalonia 12.x. Researched and decided after the third confirmed UI
rendering bug (CheckBox, following the DataGrid and WaterfallControl Image repaint bugs).
Findings: the "control invisible until interaction" symptom is a real, filed upstream
Avalonia issue (AvaloniaUI/Avalonia#20726), explicitly reported as new to the 12.x line.
DECISION: stay on 12.x. Working, tested fixes exist for all known rendering bugs.
Revisit only if a new, genuinely unexplainable rendering bug appears.
## .NET Version Decision (researched and decided 2026-12-02 — do not revisit without new evidence)
This project stays on .NET 10 (LTS) for now; the next planned move is straight to .NET 12
(LTS, expected Nov 2027), skipping .NET 11. Researched against Microsoft's support policy and
the .NET 11 release (shipped 2026-11-10). FINDINGS: .NET 11 is an STS release whose support
ends Nov 14, 2028 — the SAME month .NET 10 LTS support ends (24-month STS policy), so moving to
11 buys newer features (C# 15, etc.) but NO longer support runway. DECISION: remain on .NET 10
LTS; it is current and supported to ~Nov 2028. A framework bump is not free here (retarget all
projects net10.0->netX.0, re-run the full test suite, re-verify the Avalonia 12 rendering
workarounds, bump CI `release.yml`/`ci.yml` which pin `10.0.x`, and re-test packaging on all four
platforms), for little gain today. BEFORE any future bump: confirm Avalonia 12.x officially
supports the target .NET, then do it on a branch that retargets + passes all tests + updates CI
and the installer scripts. Revisit only if a specific .NET 11 / C# 15 feature or a dependency
starts requiring it, or when .NET 12 LTS is out and we plan the LTS->LTS jump.
## Architecture Layers (never mix concerns across layers)
Layer 1 — CivEngine: Raw CI-V framing, serial port I/O, BCD encode/decode, plus Phase 10's
AX.25/APRS/AFSK protocol layer. No UI, no radio model.
Layer 2 — RigModel: Transceiver class exposing clean C# properties and events. Consumes
CivEngine only. Also hosts the Phase 9 network layer (CivNetworkProtocol, CivTcpServer,
TcpCivTransport).
Layer 3 — Services: Logger, ADIF logger, callsign lookup, LoTW bridge, HRD
SQLite bridge, RadioInfo UDP broadcaster, N1MM/WSJT-X UDP listener, SettingsService,
IAudioPlayer (NAudioPlayer/MacAudioPlayer), AprsBeaconService, PeriodicBeaconScheduler.
Consume RigModel only.
Layer 4 — UI: Avalonia views and view-models. Consume Services and RigModel only. Never
touches CivEngine directly.
## Documentation Requirements
Two things must be kept current, together, as a single discipline:
- CLAUDE.md (this file) — the developer/AI-facing project rules and phase status.
- The end-user documentation, which is GENERATED from the per-chapter JSON pipeline — see
  "Generated Artifacts / Source-of-Truth Manifest" immediately below. The legacy root
  `UserManual.md` has been RETIRED (reconciled into the pipeline 2026-12-06); do not recreate it.
Whenever a phase (or sub-phase) is marked COMPLETE in Feature Priorities below, the relevant
`docs/<doc>/chapters/*.json` (or `docs/CHANGELOG.md`) MUST be updated AND the published docs
regenerated (`python docs/build_all.py`) in the SAME commit.

## Generated Artifacts / Source-of-Truth Manifest (LOCKED 2026-12-06)
Every published document is GENERATED from exactly one source of truth and is NEVER hand-edited.
Do not edit the published `.docx`/`.pdf` or the generated `.md` mirrors directly — edit the source
and regenerate.

| Published artifact | Single source of truth | Regen |
| --- | --- | --- |
| `docs/published/IcomRigControl_User_Manual.docx` / `.pdf` + `docs/user-manual/IcomRigControl_User_Manual.md` | `docs/user-manual/chapters/*.json` | `python docs/build_all.py` |
| `docs/published/IcomRigControl_Programming_Guide.docx` / `.pdf` + `docs/programming-guide/IcomRigControl_Programming_Guide.md` | `docs/programming-guide/chapters/*.json` | `python docs/build_all.py` |
| `docs/published/IcomRigControl_Installation_Guide.docx` / `.pdf` + `docs/installation-guide/IcomRigControl_Installation_Guide.md` | `docs/installation-guide/chapters/*.json` | `python docs/build_all.py` |
| `docs/published/IcomRigControl_Digital_Modes_Guide.docx` / `.pdf` + `docs/digital-modes-guide/IcomRigControl_Digital_Modes_Guide.md` | `docs/digital-modes-guide/chapters/*.json` | `python docs/build_all.py` |
| `docs/published/IcomRigControl_Changelog.docx` / `.pdf` | `docs/CHANGELOG.md` (hand-written diary — ITS the source) | `python docs/build_all.py` |

- **One regen command:** `python docs/build_all.py` rebuilds all five (`.md` + `.docx`, plus `.pdf`
  on Windows with Microsoft Word). Needs `python-docx` installed.
- **Drift guard (CI):** `python docs/build_all.py --check` rebuilds the deterministic Markdown mirrors
  and FAILS if any committed mirror differs from a fresh build. It runs in `.github/workflows/ci.yml`
  (the `docs-drift` job). The four JSON-pipeline guides have generated `.md` mirrors that ARE
  drift-checked; the changelog's source IS its `.md`, so it has no separate mirror.
- **PDFs/.docx are NOT drift-checked** — they are byte-non-deterministic and the `.pdf` needs Word
  (GitHub runners have none). They are locally-built release artifacts: build them on a Windows machine
  with Word via `python docs/build_all.py` and commit the refreshed `docs/published/*` alongside the
  source change.
## Coding Standards
- C# 12 features are fine (.NET 10 target)
- async/await everywhere I/O is involved — no blocking calls on the UI thread
- CancellationToken passed through all async paths
- Events fired on the UI thread via Dispatcher.UIThread.InvokeAsync
- Nullable reference types enabled — no suppression without a comment explaining why
- Records for immutable data
- No magic numbers — all CI-V command bytes defined as named constants in CivCommands.cs
- All serial port access goes through ICivTransport interface to allow mocking in tests
- For DataGrid-style tabular UI: prefer ItemsControl + DataTemplate over Avalonia.Controls.DataGrid.
- AVOID Avalonia's CheckBox control — CONFIRMED BUG. Use a ToggleButton instead.
- FOR EVENLY-SPACED ITEMS ACROSS A CONTAINER'S WIDTH: use ItemsControl + UniformGrid
  (Rows="1"), NOT Canvas + IValueConverter.
- FOR PER-ROW LOOKUPS AGAINST A VIEWMODEL-LEVEL COLLECTION: use IMultiValueConverter with
  a MultiBinding, not a single-value IValueConverter.
- FOR TOGGLEBUTTON BOUND TO BOTH IsChecked AND Command: set IsChecked's binding Mode to
  OneWay when the Command's handler itself sets the underlying property.
- EACH NEW ToggleButton NEEDS ITS OWN DEDICATED TEXT CONVERTER, not a reused one.
- EVERY ToggleButton NEEDS THE FULL THREE-SELECTOR STYLE SET (:checked, :pointerover,
  :checked:pointerover), copied completely each time.
- WHEN A SERVICE HAS MULTIPLE PLATFORM-SPECIFIC IMPLEMENTATIONS, grep for every
  construction site of the old/single implementation before considering a platform port
  done — see the Cross-Platform Lesson section above.
- REAL-SOCKET/BACKGROUND-TASK TESTS SHOULD USE GENEROUS TIMEOUTS OR POLLING, NOT TIGHT
  FIXED DELAYS. Confirmed: TcpCivTransportTests.RadioDataReceived_IsRelayedToClientAs...
  flaked once under full-suite system load with a 2-second fixed wait across a five-hop
  async relay chain (radio transport -> CivTcpServer -> network -> TcpCivTransport read
  loop). Fixed with a 10-second timeout plus a clear failure message, and a polling loop
  for a sibling test with a shorter chain. Verified stable across multiple consecutive
  full-suite runs after the fix. When a test relays through more than one background
  task/real socket, prefer generous timeouts with clear failure messages, or polling,
  over a single tight fixed delay.
  FLAKY-TEST HARDENING 2026-12-05 (the real fix for the recurring CI false-failures): even
  with generous timeouts, the timing/socket tests kept flaking on CI because xUnit runs test
  collections IN PARALLEL — while one waited, the other ~900 tests saturated the CI runner's
  CPU and starved the timing-sensitive work (seen as TcpCivTransportTests.RadioDataReceived…
  timing out even at 30s, and TransceiverMemoryTests.ReadMemoryChannel… dropping an injected
  reply). FIX: a single non-parallel xUnit collection "SerialIo"
  ([CollectionDefinition(..., DisableParallelization = true)] in SerialIoCollection.cs) that
  every real-socket / background-reader / wall-clock-timing test class is tagged into
  ([Collection("SerialIo")]) — they run sequentially and NOT concurrently with the parallel
  unit-test pool, so the timing work gets the machine to itself (same technique as the older
  "DxccGlobal" collection, which exists for a different reason — a process-wide static).
  ALSO made the TransceiverMemory read test's reply injection race-free: instead of a fixed
  Task.Delay guess that the read had reached its await, it polls WrittenFrames until the
  request frame (0x03/0x04) is actually written, THEN injects. RULE: a new test that binds a
  real socket, runs a background reader/relay loop, or asserts on something a timer/background
  task produces MUST be tagged [Collection("SerialIo")]; and inject simulated replies only
  after confirming the code under test is actually awaiting them (poll for the written request
  frame), never after a bare fixed delay. Verified: 933 green across three consecutive local
  full-suite runs after the change.
- Environment.SpecialFolder.MyDocuments resolves to a cloud-sync-redirected Documents
  path (OneDrive on Windows, potentially iCloud Drive on macOS) — always verify actual
  file output location when debugging file I/O, on either platform.
- Network-calling services must never throw back to the Transceiver's event dispatch —
  catch and record errors internally, never crash the polling loop.
- Neither IC-7300 nor IC-7300MK2 has a built-in TNC or APRS engine. APRS is built as
  software AFSK/AX.25 packet audio. COMPLETE on BOTH Windows (NAudio/WASAPI) and macOS
  (afplay via Process.Start) — see Phase 10.
- Custom-drawn UI controls sometimes need an explicit InvalidateVisual() call on the
  specific child element, not just the parent UserControl.
- Never reproduce copyrighted product photography as an asset in this project.
- HRD Logbook's SQLite schema is reverse-engineered — HrdSqliteBridge is defensive and
  purely a bonus layer. COMPLETE — see Phase 8e. SCHEMA CHANGES ACROSS HRD VERSIONS: the
  v6.9/6.10 Logbook rewrite renamed the contacts table TABLE_HRD_CONTACTS_V01 -> _V07,
  uppercased the columns (col_call -> COL_CALL; harmless — SQLite identifiers are
  case-insensitive, so the lowercase col_* queries still match), and changed the file
  extension to .hrdsql. FIX 2026-12-02: HrdSqliteBridge now DISCOVERS the contacts table at
  runtime (newest TABLE_HRD_CONTACTS_Vnn, else any %CONTACT% table) instead of hardcoding a
  version, so it survives future HRD version bumps. Verified against a real v6.10 .hrdsql
  (table was V07); 2 regression tests (CreateV07HrdDatabase). The user runs HRD v6.10.
- N1MM/WSJT-X/HRD UDP integration COMPLETE — see Phase 8f.
- ICallsignLookupSource implementations must NEVER throw. COMPLETE — see Phase 8c.
- LoTW signing MUST be delegated to ARRL's own TQSL tool via ITqslProcessRunner.
  COMPLETE — see Phase 8d.
- Microsoft.Data.Sqlite transitively pulls a vulnerable native SQLite build via
  SQLitePCLRaw.lib.e_sqlite3 2.1.11 (CVE-2025-6965). Pin SQLitePCLRaw.lib.e_sqlite3 to
  3.50.3+ in every project referencing Microsoft.Data.Sqlite.
- Never store QRZ/HamQTH credentials, Phase 9's RemoteAuthToken, or any other secrets in
  AppSettings' backing JSON file within source control — settings.json is in .gitignore.
- LARGE CODE BLOCKS FROM CLAUDE CAN GET COPIED INCOMPLETE IF THE COPY BUTTON IS CLICKED
  BEFORE THE BLOCK HAS FULLY SCROLLED INTO VIEW. CONFIRMED FIX: scroll to the bottom
  before clicking Copy.
- ON WINDOWS: if a full-file replacement doesn't verifiably land on the first attempt,
  switch to File -> New File -> Save As rather than re-pasting into the same tab.
- ON MACOS: VS Code's Select All (Cmd+A) + Delete has been observed to NOT reliably clear
  editor content on this machine. Use terminal-based file writes instead: `cat > path 
  'EOF' ... EOF` for full-file writes, or `sed -i '' 's/old/new/'` for precise
  substitutions (note the empty '' after -i is required on macOS's BSD sed). ALSO
  CONFIRMED: even large heredoc pastes can silently fail to complete if not fully
  scrolled before copying — same root cause as the general large-paste issue, just
  showing up in a terminal heredoc instead of a VS Code paste. If a heredoc appears stuck
  waiting for more input (prompt shows `>` instead of returning), press Ctrl+C, verify
  nothing partial was written, and retry with a SMALLER chunk, not the same large one.
- WHEN VERIFYING WHETHER A LARGE FILE ACTUALLY WROTE COMPLETELY, don't just check a
  keyword count — check the file's line count/size against a reasonable independent
  estimate AND spot-check both the very beginning and the very end of the file. CONFIRMED
  REAL BUG (not a session artifact — found ALREADY BROKEN ON GITHUB): UserManual.md had
  been silently truncated to 86 lines, missing its entire first half (title through most
  of section 9), for an unknown prior period, undetected because verification checks had
  only ever grepped for specific keywords deep in the file, never checked total line
  count or the actual first line. Full rewrite was required. Always sanity-check total
  size/line count against expectation, not just "does this one phrase exist somewhere."
- WHEN PASTING A CODE SNIPPET, VERIFY IT LANDED IN THE INTENDED FILE. Check with
  `findstr` (Windows) or `grep` (macOS/Linux) if a build error shows syntax from the
  wrong file type.
- Phase 9's remote CI-V protocol requires a non-empty auth token.
- Avalonia UI projects built with OutputType=WinExe (Windows) will silently swallow
  Console.WriteLine output — fix via AttachConsole(ATTACH_PARENT_PROCESS) P/Invoke.
## UI Design (redesign IN PROGRESS 2026-12-03 — theme system shipped)
User indicated the current UI was not satisfying and wanted a real design pass. That pass
is now UNDERWAY and substantially shipped (all merged to main 2026-12-03):
- Selectable THEME SYSTEM in Settings only — 11 styles, Light/Dark mode, 10 accents,
  warm-sand "Soft raised · Light · Amber" default; a centralized ThemeManager re-skins
  every window via DynamicResource brushes (PR #13). Night (red) ignores mode/accent/custom
  bg; Retro terminal draws CRT scanlines — both INTENTIONAL, documented in the manual.
- Optional custom Light-mode background color wheel (Settings → Appearance), stored as
  AppSettings.CustomLightBackground (PR #13); the ColorView wheel renders only once the
  Avalonia.Controls.ColorPicker Fluent theme is registered in App.axaml (PR #17 — do NOT
  remove that StyleInclude or the wheel goes invisible again).
- Grouped top toolbar (tools grouped by function, wrapping) — SHIPPED (PR #13).
- Dashboard: one-click radio-aware band buttons + forgiving frequency entry (PR #14);
  station clock now shows day/date/time on a theme-stable LCD chip (PR #18); the activity
  CSV button renamed "Start Activity Log" to disambiguate from QSO Logger / Band DVR (PR #19).
STILL OPEN before the Comprehensive User Manual gate flips: the user has NOT yet declared the
redesign "done" (they are still iterating window-by-window), so treat the manual trigger as
still pending their explicit go. When continuing redesign work, still clarify direction with
the user first (transceiver-panel vs. flat dashboard, tabs vs. one long scroll) rather than
assuming. (RESOLVED 2026-12-04: the earlier doc debt — UserManual.md missing sections 6-8
and 9.1-9.2 from a pre-existing truncation — was already fixed by PR #20; verified all 15
top-level sections present and in order, 440 lines, 6 / 7.1-7.4 / 8.1-8.4 / 9.1-9.4 all with
real content.)
MAIN-WINDOW REDESIGN — transceiver front panel + full radio controls (DECIDED + IN PROGRESS
2026-12-04). The user flagged that the dashboard had no way to adjust the radio's functions
(volume/squelch/RF gain/power/mic/etc.) and wanted a tuning dial. After a mockup, the user
chose: the MAIN WINDOW becomes a transceiver-style FRONT PANEL; the WATERFALL is the hero (as
big as possible); the CONTROLS are COLLAPSIBLE so the waterfall can expand to nearly the whole
window; include a tuning dial. Build order (Rule #1): (1) DONE — ground every CI-V byte/scale
vs the IC-705 CI-V reference (command 14 levels, command 16 functions, attenuator 11); existing
CivCommands constants verified correct. (2) DONE — the control API: BcdCodec.EncodeLevel/
DecodeLevel, CivFrameBuilder SetLevel/ReadLevel/SetFunction/ReadFunction/SetAttenuator, and
Transceiver SetLevelAsync/SetFunctionAsync/SetAttenuatorAsync (+ reads, RefreshControlsAsync)
with Levels/Functions/AttenuatorOn state + LevelChanged/FunctionChanged/AttenuatorChanged
events; 29 tests, suite 719 green. Landing as PR part 1 (API only — no user-visible change).
(3) DONE 2026-12-04 — MainWindow/MainWindowViewModel rebuilt as the panel: VFO head with a
draggable rotary tuning dial (+ ◄/► nudge + 10/100/1k step selector, clamped to radio
coverage), the spectrum waterfall as the hero (ClipToBounds), a 6-up meter strip, and a
COLLAPSIBLE Radio Controls drawer (collapsed by default so the waterfall fills the window)
holding mode buttons, radio-aware band buttons, stepped preamp/AGC, function toggles
(NB/NR/ANF/notch/COMP/MONI/VOX/TPF/dial-lock/ATT), and RX/TX level sliders — all wired to
the part-1 Transceiver API with live two-way state (RefreshControlsAsync on connect +
Level/Function/Attenuator Changed events). Every existing tool/logging button stays reachable
via the grouped top toolbar. New VM members: BuildControls(), NudgeFrequency/SetTuningStep/
ToggleControlsExpanded commands; new files RadioControlViewModels.cs + TuningStepConverter.cs;
MainWindow.axaml(.cs) front-panel layout + rotary-dial pointer handlers. Suite 719 green.
Landing as PR part 2. User Manual ch.2 rewritten to document the panel. ALC stays a READ-ONLY meter (15 13), never a
knob; auto-drive to a target ALC for digital modes is a roadmap follow-up (see the backlog).
Controls that send but aren't hardware-confirmed must say so (same honesty gate as the ICS-205
tone/split write). This supersedes the "clarify direction first" note above for THIS pass —
direction is now set; the Comprehensive User Manual gate is still separately pending.
FULL CI-V CONTROL PARITY — IMPLEMENTED 2026-12-08 (user directive: "everything that the radio has that
we can do" — mirror every radio front-panel/menu control that CI-V exposes; at the time this was
built the scope reference level + span were believed NOT to be in CI-V and were left out — that
belief was WRONG, see the SCOPE SPAN SYNC note below). Expanded the drawer beyond the
part-2 set: new RX level sliders PBT 1 / PBT 2 (14 07/08, center-mapped -50..+50) and Notch position
(14 0D); new TX sliders BK-IN delay (14 0F, mapped 2.0-13.0 dots per the reference), VOX gain (14 16),
Anti-VOX (14 17), Backlight (14 19); new function toggles Tone (16 42) / TSQL (16 43) / Split; new
stepped controls Filter (FIL1/2/3 via SetFilterAsync — re-sends mode+filter, read-back via the mode
reply so NOT in _steppedBySub) and BK-IN (16 47 OFF/Semi/Full); and an FM-TONES panel with two CTCSS
pickers (the standard 50-tone EIA/TIA-603 set) wired to new Transceiver.SetRepeaterToneFrequencyAsync /
SetToneSquelchFrequencyAsync (1B 00/01, via the already-tested BcdCodec.EncodeCtcssTone). Split is its
own command (0F) so Transceiver gained SetSplitAsync + SplitOn + SplitChanged (optimistic state, no
plain split-read polled); the UI mirrors it like the attenuator toggle. RefreshControlsAsync now also
reads the new readable subs (07/08/0D/17/19 levels, 42/43 funcs). Everything else reused the existing
generic SetLevelAsync/SetFunctionAsync + the auto-wiring drawer ItemsControls (new Level/Toggle/Stepped
entries flow in with two-way state for free). 3 new Transceiver tests (split frame+state+event, repeater
+TSQL tone BCD frames); User Manual ch.1020 drawer section expanded + a "mirrors the radio's own controls"
parity callout (names the scope-ref/span exclusion + the honesty gate). HONEST GATE: the new control
frames are byte-correct per the IC-705/7300 reference but the less-common ones are PENDING real-hardware
confirmation (same gate as ICS-205 tone/split). ALC remains READ-ONLY (see above).
SCOPE SPAN SYNC — IMPLEMENTED 2026-12-08 (user flagged it as "a major glare": if the span is changed
on the RADIO, the waterfall trace re-scales but the app's frequency-axis labels + click-to-tune were
left on the OLD span — silently wrong). FIX: while the scope runs, Transceiver.ScopeLoopAsync now also
polls the span read (27 15) ~once/sec; ApplyFrame parses the reply and, on a real change, updates
CurrentSpanHz and raises a new SpanChanged event; MainWindowViewModel re-runs UpdateAxisLabels on it
(click-to-tune + markers already read CurrentSpanHz live, so they follow for free). NEVER-GUESS GROUNDING
(IC-705 CI-V reference p.28 "Command formats" diagram, rendered from the real PDF and read nibble-by-nibble —
NOT assumed): command 27 15 span = a 6-byte field (circled bytes ①..⑥) = a fixed 0x00 pad byte followed by the
standard 5-byte little-endian operating-frequency BCD of the radio's ± HALF-span (2.5/5/10/25/50/100/250/500 kHz
→ e.g. ±50 kHz = 00 00 00 05 00 00, ±25 kHz = 00 00 50 02 00 00, ±2.5 kHz = 00 00 25 00 00 00); the app's
CurrentSpanHz is the FULL display width (what WaterfallFrequencyMapper uses: center ± span/2), so read = 2×half,
set = half = full/2. New BcdCodec.EncodeScopeSpanHz/DecodeScopeSpanHz + CivFrameBuilder.ReadScopeSpan/
SnapScopeSpan; the OLD CivFrameBuilder.SetScopeSpan was BROKEN (sent a made-up single preset-code byte
0x00-0x08, not the real field — would not have worked on real hardware) and is now correct. NEVER-GUESS CATCH:
an interim pass of this very fix shipped a WRONG 3-byte span field (truncated frequency BCD, no pad byte); it was
caught before merge by rendering the p.28 diagram at high zoom and counting the six circled bytes — the field is
6 bytes, not 3. 19 new tests (8 grounded 6-byte span vectors + round-trips, builder frame+snap, ReadScopeSpan,
span reply doubles+fires+dedupes, StartScope sends the right half-span). CORRECTS A LOCKED CLAIM: the scope span
(27 15) AND reference level (27 19) ARE in CI-V after all — the "not in CI-V" exclusion above and in the
RS-BA1 section was wrong (an earlier un-grounded assumption). Making span + ref-level *settable from the
program* (not just synced/read) is a pending user decision, NOT yet built. Fixed mode (edge freqs via the
27 00 stream / 27 1E) is still not handled — the axis assumes Center mode; a Fixed-mode axis is a separate
follow-up. User Manual ch.2010 block updated. Suite 1419 green.
UPDATE 2026-12-09: both follow-ups above are now DONE. (1) Fixed-mode scope AXIS was built in the v1.0
wrap-up (#122, "Fixed-mode scope axis") — the axis + click-to-tune are correct in Center AND Fixed mode
(setting the Fixed EDGE frequencies from the app, 27 1E, remains the one open scope item). (2) Span (27 15)
AND reference level (27 19) ARE settable from the app — the Transceiver SetScopeSpanAsync/SetScopeRefLevelAsync
+ a scope control strip above the waterfall (Mode / Span box / Ref slider, with live read-back) were already
built as part of the scope + control-parity work. So "pending user decision, NOT yet built" is obsolete; the
only scope set-from-app item still open is the Fixed-mode EDGE frequencies (27 1E).
CROSS-MODEL CI-V AUDIT (2026-12-08) — the user asked, during the scope-span work, for an exhaustive
check that the IC-7300, IC-7300MK2 and IC-705 really share the one CI-V command table the code uses
(the code switches only the CI-V address: 7300=0x94, MK2=0xB6, 705=0xA4). Verified byte-by-byte against
ALL THREE primary references, rendered from the real PDFs and read, NOT assumed: the IC-705 CI-V Reference,
the IC-7300MK2 CI-V Reference (icomuk.co.uk link is DEAD now — got it from northcom.se sample_id 724), and
the original IC-7300 Full Manual §19 (both the icomuk + k-state copies are DEAD — got it from rigreference.com;
the 2016 full manual carries the CI-V table on pp.154-161/165). RESULT: every shared command/sub the program
sends is IDENTICAL on all three — frequency/mode 03-06, VFO/mem 07/08, split 0F, step 10, att 11, levels 14
(01-19), functions 16 (02-50), tones 1B, PTT 1C, power 18, and the WHOLE scope set 27 (00 waveform / 10 on-off /
11 output / 14 center-fix 2-byte / 15 span 6-byte / 16 edge / 19 ref-level / 1A sweep / 1D VBW / 1E fixed-edge)
is byte-identical. 705-only D-STAR (1F/20/22) + GPS (23, 1A 05 02xx) are correctly gated by IsIc705 so they
can never reach a 7300/MK2. The ONE genuine model difference found: the Vd and Id METER CALIBRATION scales
differ (the IC-705 is a 10 W battery/QRP radio, the 7300/MK2 are 100 W desk radios on a PSU):
  Vd (15 15): 705 = 0000=0V/0075=5V/0241=16V (linear);  7300 & MK2 = 0000=0V/0013=10V/0241=16V (compressed low).
  Id (15 16): 705 = 0000=0A/0121=2A/0241=4A;             7300 & MK2 = 0000=0A/0097=10A/0146=15A/0241=25A.
  (S-meter 15 02, Po 15 11, SWR 15 12, ALC 15 13 are identical on all three; COMP 15 14 top end differs trivially.)
RESOLUTION (own PR, meter-scaling-models): MeterDecoder is now MODEL-AWARE — a CivEngine MeterProfile {Ic705,
Ic7300Family} selects the Vd/Id breakpoints, and Transceiver maps its RadioModel to it. ALSO fixed two UNIVERSAL
meter bugs the audit exposed (same wrong formula on all three): Po (15 11) is non-linear 0/143=50%/213=100% — was
linear raw/255; and ALC (15 13) maxes at raw 120 not 255 — was raw/255 (under-read ~2.1x). New DecodePower +
DecodeAlc; DecodeVoltage/DecodeCurrent now take a MeterProfile. This RETIRES the long-standing "meter scaling
pending / shares the IC-7300 decoder" caveat for the formulas themselves; only the final on-air confirmation on
each real radio remains (hardware session). Grounding PDFs saved under the session scratchpad. [[cross-model-civ-audit]]
RADIO MODEL BADGE at the top of the main window — IMPLEMENTED 2026-12-04 (user asked for the
selected model to be shown "at the top of the program … so people know they're using the program
for the correct model"). MainWindowViewModel.RadioModelName (set once at construction from
BandPlan.DisplayName(radioModel), like BandsHeader — changing the model in Settings applies on
restart); an accent-colored badge in MainWindow.axaml's VFO head above the frequency readout.
User Manual §2.3. Suite 730 green.
MENU BAR — IMPLEMENTED 2026-12-06 (own PR, structural, done BEFORE more Wave 2 buttons per Rule #1 and
[[menu-bar-redesign]]). The grouped WrapPanels of feature buttons across the top became ONE Avalonia
`Menu`: five top-level menus (LOGGING, DECODE & KEYER, DX & PROPAGATION, REMOTE, TOOLS & SETUP), every
feature a `MenuItem` with its existing Open*Command; pure menu, no favorites kept out (user's choice).
So the top stays one line no matter how many features land — the waterfall hero keeps its space. Themed
via DynamicResource (Menu/MenuItem/MenuFlyoutPresenter styles track all 11 themes); IsVisible IC-705
gating preserved on D-STAR / GPS-D-PRS. The menu is wrapped in a ThemeButton chip and the top row is a
bar-line Grid where the two-line clock chip drives the height and the menu chip STRETCHES to match it
(the clock's secondary controls — ⟳, ID timer, Announce, Voice — moved to a line beneath), so the two
read as a matched pair at any theme's font metrics. Also: the bottom Radio-Controls drawer toggle now
uses a dedicated DrawerToggleTextConverter (▸ Show … click to expand / ▾ Hide …) + an accent outline so
it's obviously clickable (user flagged it looked like a header). User Manual ch.2 rewritten (menu bar +
new drawer label) and the toolbar→menu wording updated across ~19 chapters. Solution builds 0-warning.
## Feature Priorities (build in this order)
Phase 1: CI-V engine + serial connection + frequency read/set + mode read/set — COMPLETE (23 tests)
Phase 2: Meter polling — COMPLETE (43 tests)
Phase 3: Avalonia UI — main panel — COMPLETE
Phase 4: Memory bulk editor — COMPLETE (52 tests)
Phase 5: Activity logger (CSV) — COMPLETE (56 tests)
Phase 6: EMMCOM dashboard integration — RETIRED 2026-08-15. Was COMPLETE, but removed
  as program drift: FieldCommand IMS (which now hosts the emcomm server) is an incident/
  net-management app that does NOT control radios and has no rig-status ingestion endpoint;
  during real traffic Winlink/Pat owns the radio, not IcomRigControl. The two apps stay
  SEPARATE and meet at the RF/APRS layer, not via a rig-telemetry API. Do not re-add a
  push-rig-status-to-a-dashboard integration without a new, deliberate decision.
Phase 7: Spectrum scope capture and waterfall display — COMPLETE (180 tests).
Phase 8: ADIF logging (general + contest + callsign lookup + LoTW + HRD + N1MM/WSJT-X) —
  COMPLETE, ZERO REMAINING ITEMS. Includes ARRL Field Day and ARRL RTTY Roundup, both
  verified against official ARRL rules, selectable in the QSO Logger UI.
Phase 9: Remote/network mode — COMPLETE. REMAINING: real-world testing against actual
  IC-7300 hardware over a real network link.
Phase 10: APRS beacon over HF — FULLY COMPLETE ON BOTH WINDOWS AND MACOS. Confirmed live
  on both platforms including real audible playback. 259 passing tests, confirmed stable
  including a flaky-test fix (see Coding Standards above). NOTHING REMAINING.
  SCOPE DECISION (2026-08-15): IcomRigControl's APRS is a SELF-CONTAINED, TX-ONLY HF position
  beacon — no dependency on APRS-Command or any external program. IMPORTANT CORRECTION
  (verified 2026-08-15 by inspecting C:\Dev\APRS-Command): APRS-Command is VHF-ONLY. It has no
  HF (300-baud) support and no built-in modem — it shells out to Direwolf with a hardcoded
  MODEM 1200, and there is no documented reason for VHF-only (HF was simply never built; it's a
  byproduct of the Direwolf-1200 dependency, not a deliberate choice). So the earlier premise
  "leave HF APRS to APRS-Command" was WRONG — APRS-Command cannot do HF. The correct split is by
  BAND: HF APRS lives HERE (IcomRigControl has its own self-contained 300-baud AFSK engine),
  VHF full-APRS is APRS-Command's. General full-APRS-client scope (messaging, map, APRS-IS,
  igate, digipeat) is still NOT wanted here on VHF (that's APRS-Command). HF APRS RECEIVE —
  DECIDED 2026-08-15: BUILD the HF-appropriate set (RX decode + station list + messaging; NO
  map — a per-station aprs.fi link instead; NO digipeat/igate/telemetry — HF doesn't need them).
  DECODE PIPELINE DONE + TESTED (2026-08-15), the receive mirror of the TX chain, all in
  CivEngine: AfskDemodulator (Goertzel per-bit tone detect + NRZI decode), HdlcDeframer (flag
  split + de-stuff + FCS check), Ax25Decoder (address chain + info), AprsParser (uncompressed
  position lat/lon/symbol/comment, text messages, status). Proven by a modulate->demodulate->
  deframe->decode->parse round-trip test (no hardware) at 44.1k and 48k. NOTE: the TX beacon was
  found undecodable (missing FCS + HDLC flags) and FIXED in the same work — see the FCS/framing
  commit. HF APRS STATION — CODE-COMPLETE 2026-08-15 (awaits the massive hardware testing
  session): (a) live receive SERVICE done — AprsReceiveService (IAudioCapture -> rolling buffer
  -> periodic AprsReceiver.DecodePackets with brute-force bit-sync sweep -> PacketReceived event,
  overlapping windows + 15s content-dedup, decode errors recorded never thrown); AprsReceiver
  adds the bit-phase sweep (tries every offset 0..samplesPerBit-1, so any packet arrival time
  syncs) — tested with offset packets (37/200/1000 samples) and a FakeCapture round-trip.
  (b) UI done — AprsReceiveViewModel + AprsReceiveWindow: live station list (one row per call,
  updated in place: heard-time/call/position/info), a per-station "aprs.fi" button
  (Process.Start https://aprs.fi/#!call=<CALL> in the default browser — the map substitute,
  NO in-app map), a Messages panel, and a to-call + text + Send box. Opened via the "HF APRS"
  dashboard button (OpenAprsReceiveCommand), non-modal .Show() so the main radio dashboard (TX
  indicator, meters, PTT, TX-inhibit banner) stays visible alongside it — the window is a
  monitor + messaging panel, it deliberately has NO radio controls of its own (drives the same
  Transceiver the main window shows). NO per-station click-to-tune: all HF APRS stations are on
  the one calling frequency you're already monitoring, so tuning is meaningless (unlike DX
  Cluster spots). (c) messaging done — AprsBeaconService refactored so SendBeaconAsync and the
  new SendMessageAsync both call a shared TransmitAprsAsync (build UI frame -> ModulateAx25Frame
  with full FCS+HDLC framing -> gate -> key/settle/play/unkey via try/finally, TX-inhibit
  respected); SendMessageAsync builds ":ADDRESSEE:text{msgNo" (addressee padded to 9 chars).
  Message ACK handling IMPLEMENTED 2026-08-15: AprsParser now keeps the "{nn" line number
  (AprsPacket.MessageNumber), and AprsReceiveViewModel auto-replies ":<sender>:ackNN" (via the shared
  SendMessageAsync path, TX-inhibit respected) for a numbered message addressed to us — gated by an
  Auto-ACK toggle (persisted AprsAutoAck, default on), skipping ACKs themselves (no line number ->
  no loop) and relying on the receive service's 15s dedup to avoid ACK storms.
  aprs.fi DOES surface HF APRS (igates gateway HF packets to APRS-IS just like VHF),
  so the per-station link is genuinely useful. Bit-sync for off-air timing drift is exercised by
  the sweep; real-hardware tuning of the process window/interval is a testing-session refinement.
  PERF BACKLOG (deferred 2026-12-03, do during the HF-APRS hardware session, NOT before):
  AprsReceiver.DecodePackets finds packets by brute force — it re-runs the ENTIRE AfskDemodulator
  pass once per bit-phase (samplesPerBit passes, ~147 at 44.1k/300-baud), ~100x the DSP of a single
  pass. Only runs while HF-APRS RX is on, every ~2s, so it's fine on a desktop but is the heaviest
  thing the app does on a Pi. The real fix is a transition-tracking DPLL bit-sync (one pass, and more
  tolerant of timing drift, so it should also decode real signals BETTER). DELIBERATELY DEFERRED
  because HF-APRS receive has never been confirmed on real off-air audio yet: rewriting the decoder's
  core before its first real-world validation risks reworking it twice (Rule #1). Do the DPLL in the
  hardware session, where the speedup AND the decode-quality win can be proven against real packets
  instead of only synthetic ones. (Already done 2026-12-03: the cheap, safe hot-path wins —
  FrameAccumulator array-backing, CwToneDetector Span Goertzel, AprsReceiveService capacity reserve.)
  COEXISTENCE SUPPORT (2026-08-15): to run IcomRigControl and APRS-Command on the same radio
  cleanly, added a central Receive-Only / TX-Inhibit guard on Transceiver
  (TransmitInhibited) — when on, NO path can key the radio (PTT, CW 17, voice 28, beacon,
  remote-audio TX all blocked; un-key/stop always allowed). It is a self-contained, master
  toggle (persisted in AppSettings, with an unmissable red dashboard banner) — it knows
  nothing about APRS-Command, so it's the coupling-free way to let the other program own TX.
  CAT sharing (the other coexistence need) is handled EXTERNALLY (com0com + a CI-V hub, or the
  MK2's dual COM ports) — not IcomRigControl's job. New TX-causing code MUST honor
  TransmitInhibited (route through the guarded Transceiver methods).
Phase 11: Clickable radio front-panel control — user-photographed or vector image with
  transparent clickable regions overlaid. See UI Design note above. NOT STARTED.
Phase 12: Remote Audio — real-time low-latency audio capture/streaming/playback over the
  network, matching RS-BA1's core capability. CODE-COMPLETE 2026-08-15 (milestones 1-5:
  Opus/Concentus, UDP + jitter buffer, cross-platform audio I/O incl. Pi/ALSA, the
  full-duplex RemoteAudioLink engine, the Remote Audio client window with push-to-talk, and
  the headless Pi audio server). ONLY remaining: milestone 6, real-hardware latency tuning —
  the live testing session. See the detailed milestone breakdown under "RS-BA1 Comparison and
  Planned Additions" above.
Remote Power ON/OFF — IMPLEMENTED 2026-08-15 (CI-V command 0x18; PowerOn wake-up preamble;
  Power On/Off buttons on the dashboard). See "RS-BA1 Comparison and Planned Additions"
  above for the command details and the two real limitations (standby-only; the radio's
  remote power-off menu setting must allow Standby).
IC-705 support — IMPLEMENTED (first pass, 2026-08-15). Added IC705 to the RadioModel enum
  (address 0xA4), a persisted radio-model picker in Settings, and wired both the desktop
  and headless construction sites to it. Covers freq/mode/PTT/meters/scope/logging via the
  shared CI-V command set. GPS/D-PRS and D-STAR were OUT of the first pass. REMAINING:
  verify meter scaling byte-for-byte against the real IC-705 (currently shares the IC-7300
  decoder); confirm the full app on real IC-705 hardware.
IC-705 D-STAR (DV) — IMPLEMENTED 2026-12-04 (scope REVERSAL; user asked to add it — see the
  "SCOPE REVERSAL 2026-12-04" note under "IC-705 Support Research" for the full grounded command
  map). A D-STAR window (dashboard DECODE & KEYER group, gated on IsIc705 so it shows only for
  the IC-705): switch to DV mode, set MY call+note (1F 00), TX call signs UR/R1/R2 (1F 01,
  Simplex CQ helper = UR CQCQCQ), TX message (1F 02), and a live Received panel (caller/called/
  repeaters/message) via ReadDvRxCall/Message (20 00 01 / 20 01 01) + an Auto-RX toggle (20 00
  00). CivEngine: DStarCodec (ASCII fixed-width call/note/message encode+decode, 0xFF=blank),
  DStarRxDecoder (DvRxCall/DvRxMessage records from the 20 00/01 blocks, defensive). Transceiver:
  SetDvMyCallAsync/SetDvTxCallsAsync/SetDvTxMessageAsync/ReadDvRxCallAsync/ReadDvRxMessageAsync/
  SetAutoDvRxCallAsync + cached DV state + DvRxCallReceived/DvRxMessageReceived events (parsed in
  ApplyFrame; the parser leaves 0x20 as no-subcommand so the sub bytes are Data[0]/Data[1]). DV
  routing persisted in AppSettings (DStar* fields, load-then-modify). Bytes GROUNDED against the
  IC-705 CI-V Reference pp.22-25 (never-guess), NOT assumed. 16 tests; suite 810 green; 0-warning
  build; no new NuGet. User Manual ch.19. HONEST LIMITATION: TX frames are byte-correct per the
  reference but PENDING real-IC-705 hardware confirmation (same gate as the ICS-205 tone/split
  write). [[ic705-gps-dstar]]
IC-705 GPS / D-PRS (receive) — IMPLEMENTED 2026-12-05 (completes the GPS/D-PRS half of the scope
  reversal). A GPS / D-PRS window (dashboard DECODE & KEYER group, gated on IsIc705): own GPS fix
  via Read my GPS (command 23 00) shown as plain lat/lon + altitude/course/speed/UTC with a
  Show-on-map OpenStreetMap link, and a live received-D-PRS-station list (command 20 03, Position/
  Object/Item) mirroring the HF-APRS window — one row per call, updated in place, each with an
  aprs.fi link, filled by an Auto RX toggle (reuses 20 00 00 DV data output) or a one-off Read last
  (20 03 01 00). RECEIVE-ONLY — nothing here keys the radio. CivEngine: DPrsPositionCodec (pure,
  defensive — MyPosition/DPrsStation records + Decode{Latitude,Longitude,AltitudeMeters,
  CourseDegrees,SpeedKmh,DateUtc,MyPosition,DPrsStation}; all-"FF" fields → null, never throws).
  CivFrameBuilder.ReadMyPosition/ReadDvRxPosition. Transceiver: LastMyPosition/LastDPrsStation
  state + MyPositionReceived/DPrsStationReceived events, parsed in ApplyFrame (0x23 and the 0x20
  category-0x03 GPS branch; parser leaves 0x20/0x23 as no-subcommand so sub bytes live in Data).
  UI GpsDPrsViewModel + GpsDPrsWindow. BYTE LAYOUTS GROUNDED nibble-by-nibble on the IC-705 CI-V
  Reference pp.23-25 ("Manually entered position data" / "MY position data" / "GPS/D-PRS data"):
  lat 5-byte dd°mm.mmm (sign nibble S=0/N=1), lon 6-byte ddd°mm.mmm (W=0/E=1), altitude 4-byte
  0.1 m (sign +=0/-=1), course/speed/date BCD. VERIFIED by round-tripping known coordinates
  (N 40°26.767′ → 40 26 76 70 01; W 087°39.000′ → 00 87 39 00 00 00) as the required second pass.
  15 tests; 0-warning build; no new NuGet. User Manual ch.20. HONEST LIMITATION: position math is
  byte-correct per the reference + verified against known coords, but NOT yet confirmed end-to-end
  against a real IC-705's GPS output (hardware session). [[ic705-gps-dstar]]
IC-705 D-PRS position TRANSMIT — IMPLEMENTED 2026-12-05 (completes the D-PRS half). The GPS / D-PRS
  window gained a "Transmit — D-PRS beacon setup" section: GPS source (1A 05 0281: 00=OFF/01=ON-
  internal/02=Manual), GPS TX Mode (1A 05 0287: 00=OFF/01=D-PRS/02=NMEA), D-PRS identity — symbol
  (write No.1 1A 05 0291 + select 0290), SSID (0295; code = ssid+1, i.e. 01=(-0)..16=-15), comment
  (write No.1 0297 + select 0296) — and a manual position write (1A 05 0286, 15 bytes lat5+lon6+
  alt4, alt FF when absent) with a "Use my GPS fix" helper. SAFETY: enabling a non-OFF GPS TX Mode
  lets the radio beacon on its own schedule, so SetGpsTxModeAsync is gated by TransmitInhibited
  (returns bool; refused + picker snaps to OFF when Receive-Only is on); OFF always allowed. The
  position ENCODER (DPrsPositionCodec.Encode{Latitude,Longitude,AltitudeMeters,ManualPosition}) is
  the exact inverse of the receive decoder — round-trip tested AND its byte output matches the same
  verified vectors (N 40°26.767′ → 40 26 76 70 01; W 087°39.000′ → 00 87 39 00 00 00). Every item
  number/value code GROUNDED on the IC-705 CI-V Reference GPS Set table pp.18-21 (never-guess).
  CivFrameBuilder SetGpsSelect/SetGpsTxMode/SetManualPosition/SetDPrsSymbolNo1/SelectDPrsSymbol/
  SetDPrsSsid/SetDPrsCommentNo1/SelectDPrsComment via a BuildGpsSet(1A 05 02 xx) helper; Transceiver
  SetGpsSelectAsync/SetGpsTxModeAsync/SetManualPositionAsync/SetDPrsSymbolAsync/SetDPrsSsidAsync/
  SetDPrsCommentAsync; AppSettings DPrsSymbol(default "/>")/DPrsSsid(9)/DPrsComment (load-then-
  modify). 12 new tests; suite 837 green; 0-warning build; no new NuGet. User Manual ch.20 §20.6.
  HONEST LIMITATION: TX-setup frames byte-correct per the reference but PENDING real-IC-705
  confirmation; the radio runs its own beacon timer (no "send one now" button). This completes the
  IC-705 GPS/D-STAR section; REMAINING across the 705: meter-scaling byte-for-byte verification, and
  the whole set of "pending hardware confirmation" items in the live IC-705 session. [[ic705-gps-dstar]]
CW decode + Zero Beat — IMPLEMENTED 2026-08-15 (see the CW DECODE entry above). RTTY decode —
  IMPLEMENTED 2026-08-15 (see the RTTY DECODE entry). macOS audio capture/stream output —
  IMPLEMENTED 2026-08-15 via SoX rec/play (pending live Mac confirmation). APRS message auto-ACK —
  IMPLEMENTED 2026-08-15 (see HF APRS above). CW Auto (zero-beat + filter) and RTTY Auto (shift/baud
  detection) — IMPLEMENTED 2026-10-21 (see the CW AUTO / RTTY AUTO entries above).
Phase 13: Browser / phone / tablet remote client — IN PROGRESS (started 2026-08-15). The flagship
  "operate from anywhere, nothing to install" feature — a mobile web UI served by the app, genuinely
  beyond RS-BA1 (which needs its own software on the client). Built with NO new dependencies: a plain
  TcpListener speaks HTTP + does the WebSocket upgrade handshake (WebSocketHandshake computes the
  Sec-WebSocket-Accept key), then hands the stream to the framework's WebSocket.CreateFromStream — no
  ASP.NET/Kestrel. Layered cleanly: WebRemoteServer (Services) consumes ONLY the Transceiver, so PTT
  still honors TransmitInhibited. MILESTONE 1 DONE + TESTED (2026-08-15): WebRemoteServer serves a
  self-contained mobile page (WebRemotePage — inline HTML/CSS/JS, no CDN, works offline/field) that
  opens a WebSocket, shows live freq/mode/meters (~5 Hz state push), and sends tuning / mode / PTT
  commands (token-gated via ?token= query; browser prompts + reconnects on unauthorized). Wired into
  BOTH the desktop app ("Phone / Tablet" dashboard button -> WebRemoteWindow lists the http://IP:port
  URLs to open, keep-window-open-to-serve, security note) and the headless Pi (--webport [--webtoken];
  spins up its own polling Transceiver). IMPORTANT headless constraint: web mode's Transceiver OWNS
  the serial port (it polls), so it CANNOT coexist with the raw-CI-V relay (CivTcpServer) on one port
  — --webport replaces the raw relay; running both needs a future CI-V multiplexer. Settings:
  WebRemotePort (default 8080) + WebRemoteToken. 3 tests (RFC-6455 accept-key vector, serves page +
  live state + command over real sockets, token rejection). MILESTONE 2 DONE + BROWSER-VERIFIED
  (2026-08-15): live waterfall — the server streams a {type:scope,center,span,data[]} frame whenever
  Transceiver.LastWaveform changes; the page draws a scrolling waterfall on a <canvas> (per-frame AGC
  colormap) with TAP-TO-TUNE (maps the tapped x across center±span/2 -> a freq command). Headless web
  mode now also StartScopeAsync's. VERIFIED live in a real browser via a DemoCivTransport harness:
  page rendered, WS connected, showed 14.074.000 USB / S9 -69 dBm / 82% power / waterfall pixels lit,
  and tapping "up" moved 14.074 -> 14.075 (two-way confirmed). GAP FOUND + FIXED during this: the
  meter poll (PollOnceAsync) does NOT read frequency/mode — the desktop keeps them current itself, but
  the headless web server would show 0, so added Transceiver.RefreshFrequencyAndModeAsync() and a
  ~700ms refresh loop in the headless web branch (also makes the browser reflect front-panel tuning).
  MILESTONE 3 DONE + BROWSER-VERIFIED (2026-08-15): RX audio in the browser. Chose PCM-over-WebSocket
  (NOT Opus/WebCodecs) for simplicity, universal phone support, and offline/self-contained operation —
  the server captures the radio's RX audio (IAudioCapture via an injected captureFactory), downsamples
  44100->11025 by 4x averaging, packs little-endian 16-bit PCM, and fans binary WS frames out to every
  listening session (bounded DropOldest queue per session so a slow phone bounds latency, not memory).
  Capture starts on the first listener, stops on the last. The page has a "Listen" button (satisfies
  mobile autoplay — needs the tap) that plays frames gaplessly via WebAudio (createBuffer at the sent
  audioRate, scheduled on a play-out clock with underrun/overrun resync). audioRate + audioAvailable in
  the state JSON; button hides if the server has no capture. Wired capture into desktop (AudioDevices.
  CreateCapture) and headless (--audiocapture <alsadev>). VERIFIED live in a browser: 203 PCM buffers
  played in ~2s from a tone-generating capture, state/waterfall still rendered (onmessage text+binary
  split works). 1 audio test (inject a PushCapture, request audio, assert binary PCM frames arrive).
  MILESTONE 4 DONE (2026-08-15) — TX audio (browser mic -> radio), completing the flagship. Server:
  an injected txOutputFactory (AudioDevices.CreateStreamOutput) plays received PCM into the radio's TX
  audio input; a {cmd:tx,on} toggle keys/unkeys PTT (SetPttAsync — HONORS TransmitInhibited) with
  key-first/mic-second on, mic-first/unkey-second off; binary WS frames from the client are the mic
  PCM, written to the TX output only by the current TX owner. SINGLE TRANSMITTER (server-wide _txOwner)
  so two phones can't cross-key. PTT is ALWAYS released — on tx-off, on session end (finally), and in
  Stop() — never leave the radio keyed. State adds txAvailable/txBusy. Page: a push-to-talk "Hold to
  Talk" button (pointer events) captures the mic (getUserMedia), downsamples to the stream rate via a
  ScriptProcessorNode, and sends Int16 PCM while held; a muted gain node avoids mic->speaker feedback;
  the plain "PTT" button remains (key-only, for CW/tuning). 2 TX tests (keys PTT + feeds mic audio +
  unkeys; TX-inhibit blocks keying). BROWSER-VERIFIED: page renders the Talk button, WS connects, and
  two-way control still works (set 14.074 from the page). KNOWN LIMITATION (documented for the user):
  browsers only allow the microphone over HTTPS or localhost, so "Hold to Talk" over plain http://LAN
  is blocked by the browser (the page shows a clear message; RX/control/listen all still work over
  http). The follow-up that unlocks LAN voice TX is an optional self-signed HTTPS listener (SslStream +
  generated cert) — a good "M5" if the user wants voice TX from a phone over the LAN.
  MILESTONE 5 DONE + TESTED (2026-08-15) — optional HTTPS, which unlocks "Hold to Talk" from a phone
  over the LAN (browsers gate the mic to secure contexts). WebRemoteServer generates a self-signed cert
  IN-PROCESS (CertificateRequest.CreateSelfSigned, round-tripped through PFX via X509CertificateLoader.
  LoadPkcs12 so SslStream can use the key on every platform — no external tools, no files), wraps each
  accepted connection in an SslStream (AuthenticateAsServerAsync) and runs the same HTTP/WS over it
  (the read/write/WS helpers now take Stream, not NetworkStream). Toggle: WebRemoteUseHttps setting +
  a "Use HTTPS" ToggleButton in WebRemoteWindow (URLs shown become https://, Scheme drives GetLanUrls);
  headless --webhttps. The page already derives wss:// from location.protocol. The browser shows a
  one-time self-signed-cert warning the user accepts (documented). 1 test (HTTPS serves the page + WSS
  over TLS, with the test bypassing cert validation). Phase 13 (M1-M5) COMPLETE — control, waterfall,
  listen, and (over HTTPS) talk, from any phone/tablet browser.
  SECURITY: token in query; HTTP is plain (trusted LAN/VPN), HTTPS is self-signed (encrypts the link,
  untrusted issuer). Same posture as Phase 9's remote CI-V.
Smart DX spot alerts — IMPLEMENTED 2026-08-15. Cross-references DX cluster spots against the operator's
  own QSO log: SpotNeedAnalyzer (Services) builds worked-call and worked-call+band sets from
  QsoLogger.Qsos; a spot for a station not worked ON THAT BAND is flagged (DxSpot.IsNew). DX Cluster
  window highlights new spots with a gold ★, shows a live "★ N new" count, and has a "New only" filter
  toggle. Band mapping extracted from QsoLogger's private FrequencyToBand into a shared Bands.FromHz so
  the logger and analyzer classify bands identically. DxClusterViewModel now takes the QsoLogger; the
  analyzer is rebuilt per spot so contacts made during the session count immediately. 2 analyzer tests
  (new-call + new-on-band + case-insensitive). Entity/DXCC-level "new one" (prefix->entity) is a future
  refinement; this first version is per-callsign-per-band, which is the common daily need.
ICS-205 IMPORT (memory channels) — IMPLEMENTED 2026-12-02 (user-requested; extends Phase 4 Memory bulk
  editor). Loads an ICS-205 "Incident Radio Communications Plan" as memory channels for EMCOMM use.
  Ics205Importer (Services): imports CSV (primary, zero-dependency, RFC-4180-ish parser, comma/tab
  auto-detect, flexible header matching via normalized column names) and fillable PDF (Ics205PdfReader
  via PdfPig 0.1.9 — reads AcroForm text fields, groups them into rows by a trailing row index in the
  field name, then feeds the SAME MapRows mapping path as CSV). Mapping: RX freq (MHz->Hz) ->
  FrequencyHz; TX freq -> TxFrequencyHz; CTCSS RX/TX tones -> RxToneHz/TxToneHz (DCS/NAC noted + dropped,
  not CTCSS); mode A->FM, D->DV(D-STAR, 705 only), M->FM, named modes pass through; Channel Name/Function
  -> Name; channel number from the plan or auto-assigned 1-99. Never throws — problems come back as
  warnings. MemoryChannel (RigModel) EXTENDED with optional TxFrequencyHz/RxToneHz/TxToneHz (+ HasSplit/
  HasTone/display helpers); existing 4-arg construction sites unaffected (optional params). UI: "Import
  ICS-205…" button + file picker in the Memory editor, new TX Freq / Tone columns, and a scrollable
  import-report panel (count + warnings). 44 importer tests. TONE + SPLIT WRITE — IMPLEMENTED 2026-12-02
  (user: "implement the tone + split memory write now"). WriteMemoryChannelAsync (RigModel) now, after
  selecting the channel and setting RX freq + mode (the existing select-08 + live-05 + live-06 mechanism,
  NOT a 1A 00 bulk write), ALSO sends, per channel, only when the plan carries them: the repeater (PL) TX
  tone via 1B 00 + enable 16 42 (MemoryChannel.TxToneHz), the RX tone squelch via 1B 01 + enable 16 43
  (RxToneHz), and the split via 0F 01 + the TX frequency on the unselected VFO via 25 01 (HasSplit /
  TxFrequencyHz). Plain simplex/HF channels (no tone, no split) send nothing extra, so the radio's FM-only
  tone functions are never poked on an SSB/CW channel. New CivFrameBuilder methods SetRepeaterToneFrequency/
  SetToneSquelchFrequency/SetRepeaterTone/SetToneSquelch/SetSplit/SetUnselectedVfoFrequency; new BcdCodec
  .EncodeCtcssTone/DecodeCtcssTone. ALL command bytes + the 3-byte CTCSS tone BCD (byte0=00, byte1=100/10Hz
  digits, byte2=1/0.1Hz digits; 88.5->00 08 85, 156.7->00 15 67) were VERIFIED against the official IC-705
  CI-V Reference Guide PDF — extracted the real command tables, did NOT assume (standing rule). DTCS/DCS NOT
  written (the importer drops DCS/NAC as CTCSS-only; 1B 02 + 16 56 exist if ever needed). +19 tests (tone
  BCD theory + round-trip; each builder frame; repeater-channel write sends tone+split, simplex sends
  neither). HONEST LIMITATION (documented in UI import report + manual ch.11): the tone/split frames are
  SENT and byte-correct per the reference, but WHETHER THESE LIVE EDITS PERSIST INTO THE SELECTED MEMORY
  CHANNEL IS NOT YET CONFIRMED ON REAL HARDWARE — same verification gate as the pre-existing freq/mode
  write. REMAINING: on a real IC-705, write one known repeater channel and confirm the offset + PL tone land
  correctly (matters mainly on the 705 — 2m/70cm FM repeater work; the 7300/MK2 are HF/6m where tones rarely
  apply). If live-edit doesn't persist, the fallback is the 1A 00 "memory contents" bulk write (its record
  carries byte 14 duplex+tone mode, 16-21 tone freqs, 22-24 DTCS, 26-28 offset — but its layout differs
  7300 vs 705 re: DV fields, so it needs its own hardware verification).
  CSV template at samples/ICS-205-template.csv. PDF path is best-effort across agency templates (field
  names vary) — tune against a real sample if a user's form doesn't map; falls back with a clear
  "use CSV" warning when no usable form fields are found. See NuGet (PdfPig) above.
RTTY LIVE (keyboard) TRANSMIT — IMPLEMENTED 2026-08-15. LiveRttyTransmitter (Services): keeps the radio
  keyed and continuously streams RTTY via IAudioStreamOutput (back-pressured), sending characters as
  typed and idle rest-tone between; StartAsync honors TransmitInhibited (returns false), StopAsync
  ALWAYS unkeys, DisposeAsync stops it. BuildChunk(text|null) is pure/testable. RTTY window: a "Live TX"
  toggle (keys + streams); OnSendTextChanged enqueues newly-typed chars (per-keystroke), echoed into the
  window. The one-shot Send button remains. 3 tests. The "live char-by-char" refinement atop buffer TX.
Phase 14: Band DVR (record & rewind the radio) — IN PROGRESS (started 2026-08-15). "Who was that? —
  rewind." WavWriter (Services): pure-managed streaming 16-bit mono WAV (RIFF header patched on Close),
  works on Windows/mac/Linux/Pi with no audio lib. BandRecorder (Services): IAudioCapture -> a rolling
  ring buffer (default 60 s) for INSTANT REPLAY, plus optional continuous recording to a timestamped
  WAV under Documents/IcomRigControl/Recordings; resilient (capture errors recorded, not thrown). UI:
  non-modal Band DVR window + dashboard button — Start/Stop monitor, "Replay last 30s/60s" (plays the
  ring buffer via IAudioPlayer), a Record-to-file toggle, and Open-recordings-folder. 3 tests (WAV
  round-trip incl. 44-byte header + data length + sample value; rewind returns the most-recent N
  seconds from the ring; record-to-file produces a valid WAV of the pushed audio).
  STORAGE + PER-QSO AUDIO + DISK MGMT — DONE 2026-08-15: BandRecorder now captures at 44.1k but STORES
  at 11.025k (decimate by 4) — 4x smaller (~1.3 MB/min, ~80 MB/hr) and plenty for comms; the ring
  buffer, continuous WAV, and per-QSO clips are all at the store rate. BandRecorder implements
  IQsoAudioSource (SaveQsoAudio(callsign) -> writes the last QsoClipSeconds=60 to
  Documents/IcomRigControl/QsoAudio/QSO_<call>_<time>.wav, or null if not monitoring). QsoRecord gained
  AudioFile + HasAudio; QsoLogger.AudioSource (settable) attaches a clip on LogQso (wrapped in try/catch
  — an audio failure NEVER blocks the log write, backup-of-record discipline). ONE SHARED BandRecorder
  is owned by MainWindowViewModel (set as _qsoLogger.AudioSource, passed to the DVR window) so per-QSO
  audio works and monitoring survives closing the DVR window. UI: the DVR window has a recordings
  manager (list of WAVs from both Recordings + QsoAudio with size, per-file Play/Delete, Delete-all,
  live total-size), and the QSO log rows show a "♪" Play button when HasAudio. NOTE: AudioFile is NOT
  persisted to ADIF (the WAV files persist on disk, named by call+time; the in-app link resets on
  restart) — an ADIF APP_ custom field is a future refinement.
  WATERFALL DVR — DONE 2026-08-15: ScopeRecorder (Services) keeps a bounded in-memory ring of the most
  recent scope frames (default 300 ≈ ~90 s) by just listening to Transceiver.WaveformUpdated — the
  scope is already running, so it costs NOTHING extra, opens NO device, and writes NO disk (a fixed
  <1 MB of RAM that auto-discards; nothing to fill up or delete). A shared ScopeRecorder is owned by
  MainWindowViewModel. The DVR window has a "Replay waterfall" button + an embedded WaterfallControl;
  the VM raises WaterfallReplayRequested with the buffered frames and the window code-behind pushes
  them into the control via its existing PushSweep (reusing the exact live rendering — no new renderer).
  2 ScopeRecorder tests (ring caps + order; ignores empty + clear). Both Band DVR extensions now done
  (per-QSO audio + waterfall rewind). HARDWARE NOTE: the shared recorder + CW/RTTY decode + web remote each open their own
  IAudioCapture — multiple captures of the radio's one audio device is fine on Windows/WASAPI shared
  mode but ALSA (Pi) may report the device busy; a shared capture-fan-out is the fix if the testing
  session hits it.
Dashboard clock + FCC ID timer — IMPLEMENTED 2026-08-15. StationClockViewModel shows local + UTC time
  (1s DispatcherTimer). IdReminderTimer (Services, pure/testable): counts down IdTimerMinutes*60; at zero
  latches ReminderDue + raises Elapsed once, stays latched until Acknowledge() (operator IDed). Dashboard
  shows the countdown + an "ID timer" toggle (persisted IdTimerEnabled/IdTimerMinutes) and an unmissable
  orange "IDENTIFY YOUR STATION — 10-minute FCC ID is due" banner with an "Identified" reset button (FCC
  §97.119). 2 tests (elapses once then latches until acknowledged; MM:SS display). CLOCK ACCURACY: the
  display follows the OS clock (DateTime.Now/UtcNow). NtpClient (Services) is a tiny SNTP client — a
  "⟳" button on the clock checks the PC clock against internet time and reports the offset ("PC clock
  is 0.4s behind…"). ParseTransmitTimestamp is unit-tested; the UDP query itself returns null on any
  failure (no network / blocked).
SWR protection (rig-saver) — IMPLEMENTED 2026-08-15. SwrProtection (Services) watches Transceiver.
  MeterUpdated; if SWR >= threshold WHILE transmitting (PttActive) it unkeys (SetPttAsync false) and
  engages TransmitInhibited to protect the finals; the op clears the inhibit once fixed. Pure
  ShouldTrip(enabled,transmitting,swr,threshold) is unit-tested (5 cases). Settings: SwrGuardEnabled +
  SwrGuardThreshold (default 3.0); a ToggleButton + NumericUpDown in the Settings window; MainWindowVM
  creates the guard once and reconfigures it on ApplySettings, and on Tripped shows a status warning.
CONFIRMED-AND-FIXED BUG 2026-08-15: SettingsViewModel.Save() built a FRESH AppSettings from only the
  fields it knew, silently RESETTING every setting owned by other windows (CwPitchHz, RttyReverse,
  WebRemotePort/Token/UseHttps, RemoteAudioPort, IdTimer*, AprsAutoAck, DxCluster*, etc.) to defaults
  whenever the user opened Settings and clicked Save. Fixed to LOAD-then-modify (mutate the loaded
  AppSettings, preserving unlisted fields). When adding a setting owned by a non-Settings window, this
  load-then-modify pattern is now the rule everywhere.
DXCC award tracking + DXCC-aware "new one!" spot alerts — IN PROGRESS 2026-08-15. DxccResolver
  (Services): callsign->DXCC entity via a CURATED prefix table (~150 common entities, longest-prefix
  match, portable-suffix handling; NOT the full ~340 — cty.dat import is the noted refinement; unknown
  -> "Unknown"). AwardTracker (Services): from WorkedContact(call,band,grid) computes distinct DXCC
  entities + grid squares worked and IsNewEntity(call). LOGGER TIE-IN IS HRD-ONLY (user decision
  2026-08-15: "i'm going to stick just with hrd … this is open source … if they want another program
  they can code that themselves"): HrdSqliteBridge.ReadWorkedAsync() reads (call,band,grid) from HRD's
  log defensively (grid query with call+band fallback; empty on any error, never throws). DX Cluster
  window now flags a spot with a gold ★ when its DXCC ENTITY isn't in HRD's history OR this session
  (was call+band via SpotNeedAnalyzer, which still exists/tested) — loaded on Connect via
  LoadWorkedEntitiesAsync; "New only" filter + live ★-count now mean new-entity. 13 tests (resolver
  known/unknown; tracker counts + new-one). AWARDS WINDOW DONE 2026-08-15: AwardsViewModel + AwardsWindow
  ("Awards" dashboard button) show DXCC entity count (vs the 100 goal) + grid-square count from this
  app's log + HRD, a sorted worked-entity list, and Refresh. WAS DONE 2026-08-15: QsoRecord.State +
  WorkedContact.State; AwardTracker.States counts only valid US states (50-state set) -> StateCount;
  HrdSqliteBridge.ReadWorkedAsync also reads col_state (progressive fallback); QsoLogger.LogQso takes
  state; the QSO logger has a 2-letter State box; AdifWriter emits STATE; Awards window shows a
  US-states tile + "X / 50 for WAS". cty.dat full/exact DXCC is on the Version 2 list.
Propagation / band intelligence — IMPLEMENTED 2026-08-15. SolarDataService (Services) fetches
  hamqsl.com's public solar XML and Parse()s SFI / A-index / K-index / sunspots + per-band day/night
  modeled conditions (BandCondition). Parse is unit-tested (2: full sample + missing-fields don't
  throw); the fetch returns null on any failure. PropagationViewModel + PropagationWindow
  ("Propagation" dashboard button): the numbers as tiles + a band-conditions list + Refresh. An
  operating assistant that pairs with the DX cluster.
Phone push alerts — IMPLEMENTED 2026-08-15. PushNotifier (Services) POSTs to ntfy.sh/<topic> (free,
  no-signup, open push — operator installs the ntfy app + subscribes to a topic). Defensive (returns
  bool, never throws); SanitizeTopic is unit-tested (4). Settings: PushEnabled + PushTopic (toggle +
  topic box in Settings, with a how-to hint). Wired into the DX cluster: a genuinely NEW DXCC entity
  spot fires one push per entity per session ("New one! <entity> — <call> on <kHz>"). Easy future adds:
  push on SWR trip and on incoming APRS message (the notifier is generic).
Station scheduler — IMPLEMENTED 2026-08-15. Scheduler (Services): fires ScheduledTask(Id, "HH:mm" UTC,
  Action, Parameter, Enabled) once per day; a 20s timer + pure IsDue() (enabled, matching minute, not
  already fired this minute — unit-tested, 5 cases incl. next-day). Tasks persist in AppSettings.
  ScheduledTasks. MainWindowViewModel owns the Scheduler and dispatches TaskDue on the UI thread:
  Frequency (Hz), Mode, Beacon, RecordStart/RecordStop (shared BandRecorder), PowerOn/PowerOff.
  SchedulerViewModel + SchedulerWindow ("Scheduler" dashboard button): add (time + action dropdown +
  parameter) / list / delete; changes persist and are pushed to the live Scheduler. For nets and
  unattended (Pi) operation.
Grey-line DX timing — IMPLEMENTED 2026-08-15. GreyLine (Services): SunriseSunset(lat,lon,date) via the
  standard sunrise equation (null at polar day/night), plus Windows()/StatusAt() — grey-line windows
  (event ± 45 min) across yesterday->tomorrow with an active-now / next-in status. DESIGN ADAPTED (with
  the user's permission — "it's my code") from the user's ActivationPlanner project
  (ActivationPlanner.Services/GreyLine: GreyLinePeriod/GreyLineStatus/Windows/StatusAt), reimplemented
  in IcomRigControl's namespaces (no cross-project reference). Uses the operator's APRS lat/lon from
  settings. GreyLineViewModel + GreyLineWindow ("Grey Line" dashboard button): sunrise/sunset (UTC +
  local), a live "GREY LINE NOW … / next in Xh Ym" status, and a low-band DX note. 4 tests (equator
  equinox ~6/18; arctic-summer null; StatusAt active-in-window + reports-next).
Rig Server (Hamlib NET rigctl) — IMPLEMENTED 2026-12-04 (promoted off the Version 2 list; approved by
  the user 2026-12-04 as the next phase). Makes IcomRigControl the single owner/arbiter of the radio's
  CI-V port and serves it over TCP in the standard Hamlib NET rigctl protocol, so WSJT-X / N1MM+ / JTDX /
  fldigi / Log4OM etc. use IcomRigControl AS their radio (choose "Hamlib NET rigctl", enter host:port).
  Two new files in Services (Layer 3, consumes ONLY Transceiver — so TransmitInhibited + the SWR guard
  still gate all keying): RigctldProtocol (pure/testable — mode-token mapping Hamlib<->our mode strings,
  RPRT/RIG_MODE_*/VFO/PTT constants, and BuildDumpState from our own BandPlan) and RigctldServer (the
  TcpListener accept loop + per-line command dispatch). Protocol GROUNDED in real Hamlib source, NOT
  guessed: RIGCTLD_PROT_VER=1; dump_state field order from tests/rigctl_parse.c; RIG_MODE_* 64-bit bits
  + RIG_VFO_*/RIG_PTT_* from include/hamlib/rig.h; chk_vfo returns a bare 0/1; GET commands return value
  lines with NO trailing RPRT, SET commands return "RPRT 0"/negative error. Commands handled: F/f (freq),
  M/m (mode+passband), T/t (PTT — keying refused with RPRT -11 when TransmitInhibited, never keys),
  V/v + S/s/I/i/X/x (VFO/split — split tracked server-side, radio not driven into hardware split in v1;
  WSJT-X "Fake It"/"None" needs only set_freq, which IS honored), \dump_state, \chk_vfo, \get_powerstat/
  \set_powerstat (-> PowerOn/PowerOffAsync), \get_info, q/quit; short letters, \longnames, bare longnames,
  and an ERP punctuation prefix all parsed. SECURITY: rigctl has NO auth, so binds 127.0.0.1 by default;
  AllowLan opens 0.0.0.0 (trusted-network-only, documented). UI: RigServerViewModel + RigServerWindow
  ("Rig Server" button in the dashboard REMOTE group) — Port + "Allow other computers" toggle + Start/Stop
  + live connected-client count + the address(es) to enter; persists RigServerEnabled/RigServerPort(4532)/
  RigServerAllowLan in AppSettings (load-then-modify). HEADLESS: --rigctldport <port> [--rigctldlan]
  [--model …]; it owns the serial port like web mode (replaces the raw CI-V relay), and can run TOGETHER
  with --webport on ONE shared polling Transceiver. 24 tests (RigctldProtocolTests: mode mapping both
  ways, dump_state header/terminators/range span, IC705 advertises more TX bands; RigctldServerTests:
  real-socket WSJT-X-style handshake chk_vfo->dump_state->F/f->M/m->T/t, TransmitInhibited blocks keying
  with RPRT -11, binds localhost). Full suite 627 green. NO new NuGet deps. REMAINING: confirm against a
  real WSJT-X/N1MM connection on hardware — in particular whether that client's NET backend wants a
  trailing "RPRT 0" after dump_state (implemented WITHOUT one, per Hamlib source) and whether real split
  operation (vs. "Fake It") is ever needed; hardware split (0F/25) is the follow-up if so. Distinct from
  Phase 9 CivTcpServer (proprietary raw-CI-V relay — WSJT-X/N1MM cannot use that). Companion launcher
  (auto-start WSJT-X/N1MM/HRD pointed at this server) is the next planned phase; see the rig-server
  roadmap. Documented in User Manual ch.14 + ch.13.8 (HRD DM780/Satellite coexistence via a second CAT
  path; HRD Logbook via the bridge, no CAT needed).
Companion launcher — IMPLEMENTED 2026-12-04 (the planned phase after the rig server; user roadmap
  2026-12-04). A "Companion Programs" window (dashboard REMOTE group) that detects, launches, and
  (for WSJT-X) auto-points WSJT-X / N1MM+ / HRD at the rig server. User decisions 2026-12-04:
  auto-configure WSJT-X (with a backup), GUIDE N1MM+/HRD (don't touch their configs), all three
  Windows-first (WSJT-X also detected on mac/Linux). Two Services files (consume nothing from the
  radio layers — filesystem/process only): CompanionLauncher (best-effort detect via common install
  paths + a user-overridable/persisted exe path, IsRunning, Launch; pure FindExecutable(override,
  candidates, existsFn) is unit-tested — never asserts a guessed path as truth, probes the real FS and
  the user corrects a miss) and WsjtxConfigurator (surgically edits WSJT-X.ini). CRITICAL, VERIFIED
  AGAINST WSJT-X's OWN Configuration.cpp (standing never-guess rule — WSJT-X is not installed on this
  machine, so this was read from source + two independent community projects, NOT assumed): in the
  [Configuration] section, `Rig` and `CATNetworkPort` are PLAIN QStrings (safe to write — we write
  `Rig=Hamlib NET rigctl` + `CATNetworkPort=127.0.0.1:<port>`), but `PTTMethod` and `SplitMode` are
  enums wrapped in a QVariant with custom QDataStream ops → QSettings serializes them as opaque
  @Variant(...) BINARY BLOBS whose bytes differ across Qt5/Qt6/WSJT-X versions. So we DELIBERATELY do
  NOT write PTTMethod/SplitMode (hand-writing the blob risks corrupting the file); the user sets
  "PTT Method = CAT" once in the GUI (it persists). WSJT-X also rewrites its whole settings file on
  exit, so Configure() refuses while WSJT-X is running, backs the file up first (timestamped), writes
  atomically (temp+replace), preserves every other line + the CRLF/LF style byte-for-byte, and returns
  null (→ guide instead) if there's no [Configuration] section. ApplyRigSettings is a pure in-place INI
  editor, heavily unit-tested (replace-in-place, insert-when-missing, section-boundary respect, CRLF
  preserved, idempotent, leaves @Variant blobs untouched). UI: CompanionLauncherWindow (ItemsControl
  per-program card: detected/pasteable exe path + Re-detect + Launch, a "Point WSJT-X at IcomRigControl"
  button on the WSJT-X card, per-program guidance incl. the HRD second-CAT-path note, and the rig
  address to enter). AppSettings: WsjtxPath/N1mmPath/HrdPath/WsjtxIniPath (load-then-modify). 14 tests
  (WsjtxConfigurator + CompanionLauncher.FindExecutable). Full suite 641 green. No new NuGet deps.
  Docs: User Manual §14.5 + the ch.14 troubleshooting rows. NOTE: WSJT-X auto-config is Windows path
  by default (DefaultIniPath covers mac/Linux too); N1MM+/HRD are launch-and-guide only. NEXT per the
  roadmap: in-app PSK31 (+PSK63/125/QPSK), then MT63, Feld Hell.
PSK31 (in-app decode + keyboard transmit) — IMPLEMENTED 2026-12-04 (roadmap step 3, the first in-app
  digital mode after the rig server + companion launcher; see [[rig-server-roadmap]]). Decodes AND
  transmits BPSK31 straight off the radio's USB sound card like the CW/RTTY readers — radio-agnostic
  (7300/MK2/705), no external program, no modem. CivEngine DSP: PskVaricode (the G3PLX Varicode table +
  Encode/Decode/EncodeText with the "00" inter-character delimiter), PskProfile (center/baud/qpsk record,
  baud-PARAMETERIZED so PSK63/125 and QPSK come cheaply later; only BPSK31 shipped/verified here),
  PskModulator (differential BPSK with a raised-cosine pulse so amplitude glides through zero at each
  reversal — the narrow PSK31 spectrum; also the round-trip test source), PskDecoder (streaming: NCO
  downconvert -> one-symbol boxcar matched-ish filter -> Gardner symbol-timing recovery -> differential
  detection Re(z·conj(zprev)) -> smoothed-error FLL AFC -> Varicode "00"-delimiter reassembly; exposes
  CarrierOffsetHz for a tuning hint; static Decode() for the offline round-trip test). Services:
  PskDecodeService (live reader off IAudioCapture -> TextDecoded + CarrierOffsetMeasured; resilient,
  never throws to the capture thread). UI: non-modal PskDecodeWindow + PskDecodeViewModel (scrolling
  text, editable Center Hz, live tuning hint, Send one-shot TX via the existing AudioTransmitter so
  TransmitInhibited/SWR guard still gate keying, Save… via DecodeLog); "PSK31 Decode" dashboard button in
  the DECODE & KEYER group. AppSettings.PskCenterHz (load-then-modify). VERIFICATION (standing never-guess
  rule): the Varicode table was taken verbatim from the psk31lx psk31.cod data file and cross-checked
  char-for-char against Wikipedia for ASCII 0-127 (agreed on every entry; a self-consistent round-trip
  alone would NOT prove on-air correctness). The AFC's ~±6 Hz pull-in and its correction sign in BOTH
  directions were MEASURED with a throwaway offset/gain sweep (not guessed), then a ±4 Hz offset
  round-trip locked in as the stable regression guard; gain 0.05 chosen (higher gains chase noise and
  destabilize zero-offset locks). 17 tests (varicode anchors + no-"00"/unique/EncodeText invariants;
  round-trip 44.1k/48k; mixed case+figures; ±4 Hz AFC both directions; live service). Full suite 658
  green. NO new NuGet deps. HONEST LIMITATIONS (documented in User Manual ch.15): ~6 Hz AFC pull-in (not a
  substitute for tuning — tune close via the waterfall), single-signal (decodes the one nearest Center,
  not every signal in the passband), Send is whole-buffer (live char-by-char TX is the future refinement,
  as it was for RTTY). REMAINING: confirm on real off-air PSK31 (the hardware session).
  PSK63 + PSK125 — IMPLEMENTED 2026-12-04 (the cheap baud-parameterized follow-on). A "Speed" ComboBox
  (PSK31/PSK63/PSK125) in the PSK window drives PskDecodeViewModel.BuildProfile and is persisted as
  AppSettings.PskBaud (load-then-modify); PskProfile.Bpsk63 (62.5 baud) / Bpsk125 (125 baud) already
  existed. NO DSP changes were needed — the modulator/decoder scale with samples-per-symbol — and this
  was CONFIRMED not assumed: a round-trip test at 31.25/62.5/125 baud passes at both 44.1k and 48k
  (ModulateThenDecode_RoundTrips_AtEachSpeed). Decode AND transmit both honor the selected speed; Speed
  is locked while receiving. 3 new test cases; full suite 661 green (one pre-existing TransceiverMemory
  timing flake under full-suite load, passes in isolation and on re-run — unrelated to PSK).
  QPSK31 — IMPLEMENTED 2026-12-04 (roadmap step after PSK63/125; genuine new work, not a baud change).
  Same 31.25 baud and Varicode as PSK31, but each Varicode bit is convolutionally coded (rate-1/2,
  constraint-5) to one of four differential phase shifts {0,+90,180,-90} and Viterbi-decoded, so it
  error-corrects and copies better in noise — at the cost of being sideband-sensitive (USB, both ends on
  QPSK31). Added to the PSK "Mode" picker (the ComboBox, formerly labeled "Speed", is now "Mode");
  PskProfile.Qpsk31 (Qpsk=true); persisted AppSettings.PskQpsk (load-then-modify). New CivEngine files:
  PskConvolutionalCode (the ARRL spec's verbatim 32-entry PhaseShift table + the derived OutPhase/
  NextState trellis + streaming EncodeBit — the spec's worked-example "90" sign typo is flagged in a
  comment, table is authoritative), QpskViterbi (soft-decision streaming 16-state Viterbi, fixed-lag
  traceback depth 25 — note the traceback must descend depth+1 edges or it drops the first bit and shifts
  the whole stream), and PskVaricode.BitDecoder (streaming "00"-delimiter reassembly fed by the Viterbi).
  PskModulator generalized to a complex-symbol path (BPSK symbols are real, so BPSK output is
  byte-for-byte UNCHANGED — verified by the existing BPSK round-trip tests still passing); QPSK accumulates
  the coded phase differentially. PskDecoder QPSK path: feeds the per-symbol differential vector to the
  Viterbi instead of hard-slicing. CRITICAL DSP FIX QPSK exposed (do NOT revert): the full-symbol boxcar
  matched filter smears QPSK's ±90° steps to the halfway angle (MEASURED — recovered symbols read ±45°);
  QPSK uses a SHORT CENTERED boxcar (~spb/8) that samples the pulse-shaped carrier's stationary center
  where the phasor is the clean symbol (BPSK keeps the full-symbol boxcar). AFC: BPSK squares the
  differential (~±7.8 Hz pull-in); QPSK 4th-powers it (~±3.9 Hz) — pull-in MEASURED (clean to ±3.5 Hz,
  aliases at 4.0), gain 0.02. 9 tests (table/idle/trellis; bit-level encode→Viterbi round-trip + 90°
  error-correction; audio round-trip 44.1/48k; ±3 Hz AFC both signs). Full suite 670 green; no new
  packages. Docs: User Manual ch.15.
MT63 (in-app transmit) — IMPLEMENTED 2026-12-04 (roadmap step after PSK; see [[rig-server-roadmap]]).
  The rugged 64-tone EMCOMM text mode, TRANSMIT side shipped this phase (user chose "Transmit first"
  via AskUserQuestion); off-air RECEIVE (carrier + symbol-timing acquisition) is a deliberately
  separate later phase. Radio-agnostic (7300/MK2/705), USB sound card, no external modem, no new NuGet.
  INTEROP-CRITICAL DATA GROUNDED VERBATIM from Pawel Jałocha SP9VRC's MT63 code as carried in fldigi
  (standing never-guess rule — fldigi cloned via the GitHub API because a reserved `aux` path blocks a
  Windows git clone): the Walsh-Hadamard FEC transform + its exact sign convention (Mt63Dsp — forward
  (b1+b2, b2−b1), inverse (b1−b2, b1+b2)), BOTH interleave patterns (Mt63Data: ShortIntlvPatt = {4,5,6,7}
  repeated, LongIntlvPatt = {1..63,0}), the 512-point SymbolShape Nyquist pulse (verbatim), and the
  timing constants (SymbolLen=512, SymbolSepar=200, DataCarrSepar=4, DataCarriers=64). CivEngine:
  Mt63Encoder (char&127 → Walsh delta → WalshInvTrans → interleave; Output[64] bits, 1=no flip,
  0=180° flip), Mt63Decoder (deinterleave → WalshTrans → |max|>|min|?max+64:min; Margin=0 i.e.
  carriers already aligned — the sync-free core a real receiver will call), Mt63Profile (per-bandwidth
  500/1000/2000 physical layout: BasebandRate=2·BW, 64 tones at center−BW/2 + i·BW/64, symbol rate
  BW/100), Mt63Modulator (DIRECT time-domain OFDM synthesis — NOT fldigi's FFT comb, but the same
  on-air signal: 64 DBPSK tones, each shaped by SymbolShape and overlap-added one symbol apart, odd
  carriers staggered half a symbol = OQAM, triangular starting-phase scramble T_i=i(i+1)/2 mod 512 for
  low PAPR; emits one leading reference symbol so the first differential is defined; absolute-time
  carrier so the scramble + carrier phase cancel in the demod differential), Mt63Demodulator (matched,
  KNOWN-TIMING: windowed DFT per carrier per symbol → differential Re(Z·conj(Zprev)) → soft bits;
  does NOT acquire — that's the receive phase), Mt63Transmit (text→audio helper: prime interleaver
  with `il` NUL idles + message + flush 2·il NULs → modulate; the single TX path the UI + test share).
  SOFT-BIT SIGN (validated): differential +1 = no flip = bit 1, so soft = (bit==1)?+1:−1 feeds the
  decoder directly — had to be flipped once (core decode returned code 64 "@" with the wrong sign).
  Services/UI: AppSettings.Mt63BandwidthHz/Mt63LongInterleave (load-then-modify); Mt63TransmitViewModel
  + Mt63TransmitWindow ("MT63 Transmit" button in the DECODE & KEYER group) — Bandwidth + Interleave
  ComboBoxes (must match the far station), type + Send via AudioTransmitter so TransmitInhibited + the
  SWR guard gate keying, echoes ">> text". 12 tests (Walsh round-trip; FEC round-trip short/long; audio
  round-trip 500/1000/2000 × 44.1k/48k + long interleave; transmit-helper round-trip; carrier layout).
  Full suite 682 green. Docs: User Manual ch.16.
Feld Hell (in-app transmit) — IMPLEMENTED 2026-12-04 (the last mode on the roadmap; see
  [[rig-server-roadmap]]). Classic Hellschreiber: a "fuzzy"/facsimile mode that PAINTS each
  character as a dot raster (no character encoder, no FEC) by on-off-keying a single audio tone;
  the receiving operator reads the letters as pictures, which is why it survives noise. TRANSMIT
  side shipped (consistent with MT63's "transmit first"); live RECEIVE needs a scrolling raster
  display + capture and is a separate later phase (its known-timing demodulator core is already
  here). Radio-agnostic (7300/MK2/705), USB sound card, no external modem, no new NuGet.
  GROUNDED vs fldigi (standing never-guess rule; fetched from GitHub like MT63): timing from
  src/feld/feld.cxx MODE_FELDHELL — feldcolumnrate 17.5 col/s, FELD_COLUMN_LEN 14 rows/col →
  245 px/s ("245 baud"), 7-col font → 2.5 char/s; OOK with ~4ms raised-cosine pixel edges
  (OnShape/OffShape, hardkeying 0); tx_char framing — one blank column before each char, space =
  4 blank columns, glyph columns scanned bottom-to-top (LSB-first over the 14-bit column), one
  blank column after. The default font (FeldHellFont) is the feld7x7_14 table transcribed
  VERBATIM from src/feld/Feld7x7-14.cxx (95 glyphs ' '..'~', each 14 rows × 16-bit; mechanically
  diffed against source — 0 mismatches). NOTE: the glyph shapes are NOT a wire constant (the RX
  paints whatever pixels arrive; any legible font works) — only the TIMING/geometry is
  interop-critical. CivEngine: FeldHellFont (table + GetColumn replicating get_font_data's
  end-of-glyph -1 rule, row0 = bottom), FeldHellProfile (ColumnRate/ColumnRows/PixelRate/
  EdgeRiseSec, CenterHz default 1500), FeldHellModulator (BuildColumns framing → ToPixels →
  OOK render: continuous carrier, per-pixel Amp = OnShape if rising / OffShape if falling / cur
  otherwise, rising-edge precedence exactly as fldigi send_symbol), FeldHellDemodulator
  (known-timing: per-pixel single-bin Goertzel at CenterHz → AGC threshold → regroup into 14-row
  columns; the sync-free core the RX phase will call). Services/UI: AppSettings.FeldHellCenterHz
  (load-then-modify); FeldHellTransmitViewModel + FeldHellTransmitWindow ("Feld-Hell Transmit"
  button in DECODE & KEYER) — Tone box + type/Send via AudioTransmitter so TransmitInhibited +
  the SWR guard gate keying, echoes ">> text". 8 tests (GetColumn 'I' shape+width + blank/
  out-of-range; full-ASCII coverage = 95; exact raster round-trip "HELLO 73" @44.1k/48k +
  "CQ de KE4CON"; 245-baud/180-spp timing). Full suite 690 green. Docs: User Manual ch.17.
  ROADMAP COMPLETE: Feld Hell was the last in-app digital mode on [[rig-server-roadmap]]. The
  standalone Digital Modes Operating Guide [[digital-modes-guide]] SHIPPED 2026-12-04 (PR #36) and
  was EXTENDED 2026-12-05 (PR #56) to add the SSTV + RTTY-contest-aids chapters so it covers the
  complete final mode set. ACRONYM-HIGHLIGHT CONVENTION (user decision 2026-12-05): the Digital
  Modes Guide and the other python-docx core docs (Installation Guide, User Manual, Programming
  Guide) use BOLD for each acronym's first-use definition — NOT the yellow `<mark class="acro">`
  highlight. Bold is this project's established, consistent convention for the python-docx pipeline
  (the yellow-highlight rule took hold on the Markdown→PDF side). Do NOT retrofit one guide to
  yellow — that makes it the odd one out; if ever wanted, it's a single deliberate pass across ALL
  four core docs at the shared style.py level, and the user judged that not worth doing now.
  Remaining mode backlog: SSTV TRANSMIT and RTTY-contesting
  ergonomics are now both IMPLEMENTED 2026-12-05 (see the backlog section); SSTV RECEIVE, MT63 RECEIVE, and
  FELD-HELL RECEIVE are now also IMPLEMENTED 2026-12-05 (Wave 1 — see "W1 (c) SSTV RECEIVE", "W1 (d) MT63 RECEIVE",
  and "W1 (e) FELD-HELL RECEIVE" below). WSPR TRANSMIT is now also IMPLEMENTED 2026-12-06 (see "W1 (f) WSPR
  TRANSMIT"), completing the Wave 1 mode set; WSPR RECEIVE (Fano decoder) is an optional follow-on.
## Version 2 List (deferred to v2 by the user 2026-08-15 — "put the rest on the version 2 list")
These are the bigger "light years" ideas explicitly deferred to a version 2. Do NOT build in v1.
SATELLITE TRACKING + DOPPLER AUTO-TUNE — IMPLEMENTED 2026-12-05 (both PRs done; promoted off this V2
  list; user chose to build it next, "top to bottom" through the remaining list). Predict amateur-
  satellite passes for the operator's grid and auto-correct Doppler through a pass (range-rate). Flagship
  for the IC-705 (the portable sat radio). Built in two PRs (Rule #1 sequencing): PR 1 = orbital core
  (pure/testable, no UI, no new NuGet); PR 2 = curated amateur-sat catalog + TLE fetch + Satellite window
  UI + Doppler auto-tune tie-in.
  PR 1 DONE 2026-12-05 — the orbital core, all in IcomRigControl.Services/Satellites/ (Layer 3, pure
  computation): Tle (NORAD two-line-element parser — rigid column layout, implied-decimal B* exponent
  field, epoch→Julian date; flags deep-space via period≥225 min); Sgp4Propagator (HAND-ROLLED near-earth
  SGP4, user's explicit choice over a NuGet dep — ported faithfully from the Vallado / python-sgp4
  reference: _initl de-kozai + sgp4init near-earth constants + the sgp4 propagation routine, WGS72
  gravity constants, TEME r/v km & km/s output; deep-space/SDP4 deliberately NOT implemented — throws
  NotSupportedException rather than returning wrong numbers, since essentially all workable amateur birds
  are LEO); SatelliteObserver (observer geodetic→ECI on the WGS72 oblate earth + topocentric SEZ look
  angles az/el/range/range-rate per T.S. Kelso's Celestrak method, GsTime GMST, plus DownlinkTuneHz/
  UplinkTuneHz/DopplerShiftHz and a UTC ObserveAt convenience); PassPredictor (coarse 30 s scan for
  horizon crossings → bisection-refined AOS/LOS + golden-section-refined peak elevation; reports only
  fully-bounded passes). VERIFICATION (never-guess rule, the authoritative check): Propagate is tested
  against the OFFICIAL SGP4-VER vectors (Vallado tcppver.out) for three near-earth sats — 00005 (high
  ecc), 06251 (moderate drag), 28057 (sun-sync LEO) — matching position to <1 m and velocity to <1e-5
  km/s at multiple tsince points, NOT merely self-consistent. 17 satellite tests (9 official vectors +
  TLE field/exponent parse + deep-space rejection + zenith/horizon look-angle geometry + Doppler
  up/down/shift + pass-predictor invariants); full suite 854 green (the one TransceiverMemory full-suite
  flake passes in isolation — pre-existing, documented). 0-warning build; NO new NuGet. User Manual
  chapter deferred to PR 2 when the UI lands (PR 1 has no user-visible surface). See [[satellite-tracking]].
  PR 2 DONE 2026-12-05 — catalog + TLE source + Satellite window + Doppler auto-tune. SatelliteCatalog
  (Services/Satellites): curated amateur birds an IC-705 can work (FM voice SO-50/AO-91/ISS-FM/PO-101/
  AO-123/TEVEL-2; inverting linear RS-44/FO-29/AO-7/AO-73/JO-97/TO-108; ISS APRS) with up/down Hz + mode
  + CTCSS, frequencies GROUNDED on AMSAT live pages (never-guess). MatchByTleName tokens taken from the
  REAL Celestrak amateur name lines (fetched + verified) — this caught a genuine bug: token "AO-7" is a
  substring of "AO-73" so AO-7 shadowed AO-73; fixed by matching AO-7 on "OSCAR 7"/"(AO-7)" with a
  regression test. TleStore: best-effort Celestrak amateur-group download (cached at Documents/
  IcomRigControl/tle/amateur.tle) + by-hand Import fallback (same posture as [[cty-dat-dxcc]]); never
  throws; parses named + bare 2-line forms. SatelliteTracker (pure, tested): catalog+TLE+observer →
  SatelliteTrackSample(LookAngle + Doppler-corrected downlink/uplink Hz + shift). SatelliteViewModel +
  SatelliteWindow + PolarSkyPlot (a custom-drawn Control: circular az/el sky plot, current-position dot +
  next-pass arc). CRITICAL FIX found by review before ship: the sky-plot's bound point collections are
  MUTATED IN PLACE each tick, so AffectsRender alone never repaints — PolarSkyPlot also subscribes to
  INotifyCollectionChanged and calls InvalidateVisual (the CLAUDE.md custom-control rule). "Satellites"
  button in the DX & PROPAGATION toolbar group; observer from AprsLatitude/Longitude; last pick persisted
  (AppSettings.SatelliteLastSelected; StationAltitudeMeters added). Doppler auto-tune is RECEIVE-ONLY by
  design — it tunes the downlink + sets the mode through a pass, NEVER keys (uplink shown for manual TX),
  so TX-Inhibit/SWR-guard are never in question. 22 new tests (catalog + AO-7/AO-73 collision + TLE
  parse/import + tracker Doppler sign relationships); suite 876 green; 0-warning; NO new NuGet. User
  Manual ch.21 (Field/EMCOMM → 22, Revision History → 23). REMAINING: live visual confirmation of the
  Satellite window / sky plot in the running app (computer-use couldn't resolve the dev-run window this
  session — the repaint bug the check targets was already fixed by review), and an end-to-end on-air pass
  on the real IC-705 (hardware session).
  WORLD GROUND-TRACK MAP — IMPLEMENTED 2026-12-05 (follow-on PR; user chose "Sky plot now + world map
  next"; a deliberate, documented exception to the no-in-app-map stance). A "World map" button at the top
  of the Satellite window opens an equirectangular WorldMapWindow for the selected bird: live sub-satellite
  point (green dot), current footprint small-circle (green), ground track over one orbit (yellow, broken at
  the antimeridian), and the operator's location (red diamond), with a sub-point lat/lon + altitude +
  footprint-radius readout. Coastlines are a compact PUBLIC-DOMAIN world outline (Natural Earth 110 m,
  GROUNDED not hand-drawn) embedded as IcomRigControl.UI/Assets/world-coastline.txt (AvaloniaResource,
  loaded once via AssetLoader) so it works offline. RECEIVE-ONLY (draws, never tunes/keys). New math in
  SatelliteObserver (SubPoint: ECI→geodetic iterative + GMST for sub-point longitude; FootprintRadiusDeg =
  acos(Re/(Re+altKm))), SatelliteTracker.SubPointAt/GroundTrack/PeriodMinutes, custom-drawn WorldMapControl
  (SAME in-place-collection repaint fix as PolarSkyPlot — subscribes to INotifyCollectionChanged +
  InvalidateVisual, the custom-control rule), WorldMapViewModel/WorldMapWindow, GeoPoint record. SubPoint
  VERIFIED by independent cross-check (observer at the sub-point sees the satellite within 1.5° of zenith),
  NOT just self-consistent. 5 new tests; suite 881 green; 0-warning; NO new NuGet. User Manual §21.10.
  REMAINING: live visual confirmation of the map window in the running app (computer-use couldn't resolve
  the dev-run window this session — the repaint bug the check targets was fixed by review), plus the same
  on-air IC-705 pass. ROTATOR CONTROL (az/el auto-tracking for a motorized Yagi — user
  asked 2026-12-05) is a FURTHER follow-on built on this same orbital core; see the backlog ROTATOR entry.
VOICE ANNOUNCEMENTS — IMPLEMENTED 2026-12-04 (promoted off this V2 list during the "add all of
  V2" build). Speaks freq/mode/status + alerts via platform TTS. SpeechPhrases (Services, pure/
  tested): megahertz frequency, modes expanded (USB->"upper sideband"), S-meter, spelled-out
  callsigns, ID/SWR/new-entity lines. ISpeechService + SpeechServiceFactory (same pattern as
  AudioDevices): Windows SAPI via PowerShell (NO new NuGet), macOS `say`, Linux/Pi `espeak`
  (install espeak or it's unavailable — IsAvailable false, nothing spoken). Text goes to the child
  process STDIN, never the command line (no injection). VoiceAnnouncer (Services): freq+mode after
  tuning settles (debounced 0.7s), on-demand status, ID-due + SWR-trip alerts; consumes only the
  Transceiver; guarded so TTS never throws into event dispatch; utterances serialized. UI: a Voice
  toggle + "🔊 Announce" button by the dashboard clock; Settings has the 3 what-to-speak flags.
  AppSettings VoiceEnabled/VoiceAnnounceFrequency/VoiceAnnounceIdReminder/VoiceAnnounceAlerts
  (load-then-modify). 20 tests. Suite 784 green. NOTE: new-DXCC-entity voice hook exists
  (AnnounceNewEntity) but isn't wired from the DX cluster window yet — that's the noted follow-up.
NCDXF BEACON MONITOR — IMPLEMENTED 2026-12-04 (promoted off this V2 list during the "add all of
  V2" build). Follows the 18-beacon NCDXF/IARU International Beacon Project — 5 frequencies
  (14.100/18.110/21.150/24.930/28.200 MHz) on a deterministic, UTC-synced 3-minute cycle (10s per
  beacon per band). NcdxfBeacons (Services, pure, 10 tests): the 18-beacon list + 5 bands + slot
  math — CurrentBeacon(bandIndex, utc) = (slot - bandIndex) mod 18 where slot = floor((UTC
  time-of-day sec mod 180)/10), anchored to midnight UTC (equivalent to top-of-hour since 180
  divides 3600/86400). SecondsLeftInSlot + NextTransmission too. DATA + FORMULA GROUNDED against
  ncdxf.org and VERIFIED against three real published schedule cells, NOT assumed (never-guess
  rule): YV5B 00:00 on 18.110, OA4B 00:00 on 21.150, VR2B 01:20 on 14.100 (slot order 4U1UN first,
  YV5B last; band labels 20/17/15/12/10m are the standard names — the frequencies are the
  authoritative part). NcdxfBeaconMonitorViewModel + NcdxfBeaconWindow ("Beacons" button, DX &
  PROPAGATION toolbar group): a 1-second DispatcherTimer shows which beacon is up on the tuned band
  (or 20m reference) with a countdown + gold row highlight; one-click band buttons tune the radio to
  that beacon frequency in CW (SetFrequencyAsync + SetModeAsync, honors the usual state); and while
  tuned it tallies each beacon's best S-meter reading this session (only in the steady middle of the
  10s slot, seconds 3-8, to skip the callsign-ID edges), shown color-coded green(S7+)/amber(S4-6)/
  red(S1-3)/gray(none) so the 18-row table reads as a propagation snapshot by region. Consumes only
  the Transceiver (Layer 4→Layer 2); the timer stops on window close. New BeaconRowBackgroundConverter
  (dedicated, not shared). No new NuGet. Suite 794 green. User Manual ch.18 (Field/EMCOMM + Revision
  History renumbered to 19/20). The "table now, map later" VISUAL WORLD MAP follow-up is now also
  IMPLEMENTED 2026-12-05 — see "NCDXF BEACON PROPAGATION MAP — IMPLEMENTED" in the backlog section
  below. Signal tally depends on the pre-existing meter-scaling accuracy item, but "strong vs. weak
  vs. nothing" is robust regardless.
LOGBOOK ANALYTICS DASHBOARD — IMPLEMENTED 2026-12-04 (promoted off this V2 list during the "add
  all of V2" build). LogAnalytics (Services) is a pure tally over this app's QsoLogger.Qsos:
  totals (QSOs, unique calls, DXCC entities via the shared DxccResolver, US states, grids, date
  range), QSOs per band/mode (ranked), QSOs per year (gap years zero-filled), a 24-slot UTC
  active-hours histogram, cumulative DXCC-entity growth by year, and top entities. Fully unit-
  tested (7 tests), in the DxccGlobal non-parallel collection since it uses DxccResolver.
  LogAnalyticsViewModel + LogAnalyticsWindow ("Analytics" button, LOGGING group) draw stat tiles +
  simple bar charts with plain Avalonia primitives (ItemsControl + UniformGrid, bar pixel-lengths
  precomputed in the VM — NO chart library, no new NuGet). Suite 764 green. SCOPE: v1 is over this
  app's own log only (QsoRecord has the timestamps/mode the time/hour/mode charts need; HRD's
  WorkedContact lacks them). Folding HRD history into the entity/band totals is the noted
  refinement. "Worked-world heatmap" (the map) deliberately deferred — no in-app map (same stance
  as HF APRS); a per-entity count list stands in.
  (NOTE: the Hamlib NET rigctld server was on this list, was PROMOTED off and IMPLEMENTED
  2026-12-04, and now lives under Feature Priorities as "Rig Server (Hamlib NET rigctl)" — it
  is no longer a deferred v2 item.)
cty.dat IMPORT for full/exact DXCC — IMPLEMENTED 2026-12-04 (promoted off this V2 list during the
  "add all of V2" build program). CtyDatabase (Services) parses the full AD1C cty.dat — format
  grounded against fldigi's src/misc/dxcc.cxx parser + a real WSJT-X cty.dat, NOT assumed (never-
  guess rule): records split on ';', 8 colon-terminated header fields, comma-separated alias list,
  the (n)/[n]/<lat/lon>/{aa}/~n~ markers stripped to the bare prefix, '=CALL' exact callsigns;
  lookup is exact-first then longest-prefix; never throws. CtyService imports a supplied file
  (cached at Documents/IcomRigControl/cty.dat, reloaded on startup) or best-effort downloads from
  country-files.com / N1MM (clear manual-download fallback — country-files.com 403s automated
  fetches, so the honest path is Import). DxccResolver gained an optional LoadedCty consulted
  before the curated table, so AwardTracker, DX cluster, and contest scoring all upgrade with no
  change. UI: a "DXCC country file" section in the Awards window (status + Import + Download).
  AppSettings.CtyDatPath (load-then-modify). 27 tests; DXCC tests serialized in a non-parallel
  collection (LoadedCty is process-wide). Suite 757 green. The DxccResolver curated ~150-entity
  table remains the always-available fallback when no cty.dat is loaded.

## Feature Expansion 2026-12-05 (IN PROGRESS — user approved building ALL ~29 brainstormed features)
After the backlog build-out finished (PRs #53–#58), the user approved a large new expansion: "I'd
like to put all of them in." Building them ALL, continuously, one PR each into main, merge each when
the single "Build and Test" CI check is green (same authorization as the last run); UserManual chapter
in the same commit. Waves (Rule #1, foundations first; CW trainer pulled to Wave 1 per user): W0 (1)
Settings & log backup/restore, (2) Station Programs hub (grow CompanionLauncher to launch/guide ALL the
user's apps + wire CAT coexistence), (3) Operating profiles/presets, (4) Alerting rules engine; W1 LICW
CW trainer then SSTV/MT63/Feld-Hell receive + WSPR TX/RX; W2 Bandmap, FT8/WSJT-X traffic monitor, Voice
keyer, Contest rate meter + Cabrillo; W3 ICS-309 export, Net control, Radiogram/NTS, Go-kit banks, 705
battery telemetry, Auto-grid from GPS; W4 VUCC grid map, QRZ/eQSL/ClubLog uploads, Analytics expansion,
Propagation prediction; W5 Waterfall peak-hold/persistence/markers, RX EQ/notch, Per-QSO transcription;
W6 (biggest, last) Macro/scripting, MQTT/Home Assistant, Two-radio simultaneous. CAT sharing design
(answered for user): prefer the already-shipped Rig Server (rigctld) over com0com; com0com+hub4com only
for concurrent serial-only (HRD rig control/DM780/Sat); the Station Programs hub will detect com0com and
generate the setupc+hub4com config + auto-fill dependent programs. FLAGS: 705 battery telemetry (verify
CI-V exposes it, drop if not); transcription (Windows SAPI vs Whisper dep — confirm); two-radio is a real
architectural change. See memory [[feature-expansion-2026-12]].
- W0 #1 Settings & log backup/restore — IMPLEMENTED 2026-12-05. BackupService (Services, pure/testable):
  [Flags] BackupCategory {Settings,Logs,ReferenceData,Decoded,Audio}; CreateBackup → one ZIP (atomic
  temp+move, JSON manifest), RestoreBackup (safe-merge default / overwrite option, zip-slip guard),
  InspectBackup; never throws (per-file issues are warnings). BackupRestoreViewModel + BackupRestoreWindow
  ("Backup & Restore" button in the TOOLS & SETUP group); include-toggles (ToggleButtons, shared 3-selector
  style), Overwrite toggle, pickers in code-behind, work off the UI thread. Audio off by default (large);
  credential-privacy warning (Settings backup can hold saved passwords). 11 tests; suite 944 green; 0-warning;
  no new NuGet. User Manual ch.23.
- W0 #2 Station Programs hub (part A) — IMPLEMENTED 2026-12-05. Grew the existing Companion Programs window
  (CompanionLauncher + CompanionLauncherViewModel) from 3 programs to 7: added APRS-Command (Aprs.Desktop.exe),
  ActivationPlanner (ActivationPlanner.UI.exe) — exe names GROUNDED from the real projects (both net10.0, from
  C:\Dev\APRS-Command + C:\Dev\ActivationPlanner), not guessed — plus fldigi and Pat (Winlink). Per-program
  coexistence guidance (honest): APRS-Command = TX-Inhibit + CI-V splitter (owns VHF/UHF APRS; this app stays
  HF); ActivationPlanner = no radio control, runs alongside; fldigi = own CAT only (can't use a network rigctld),
  needs its own CI-V path; Pat = can use the Rig Server directly (Hamlib rig at the rig address, network=true).
  AppSettings AprsCommandPath/ActivationPlannerPath/FldigiPath/PatPath (load-then-modify). FieldCommand-IMS
  (Python/Linux web server) + Direwolf (APRS-Command launches it itself) deliberately NOT exe-launch rows.
  9 tests; suite 953 green; 0-warning; no new NuGet. User Manual §14.5.
- W0 #2 Station Programs hub (part B) — IMPLEMENTED 2026-12-05. The one-click com0com + hub4com CAT-sharing
  helper for Windows serial-only programs (chiefly HRD Rig Control/DM780/Satellite) that can't use the Rig
  Server. Com0comHelper (Services, PURE/testable — composes text + locates the two exes, never installs the
  driver or runs anything): FindSetupc/FindHub4com (reuse CompanionLauncher.FindExecutable; probe Program Files
  (x86)\com0com + \hub4com), BuildInstallArgs (`install <n> PortName=<COM> -`), BuildHub4comArgs (the splitter),
  BuildInstallBatch (run-once-as-admin) + BuildStartupBatch (every boot, Startup folder), BuildPlan, and
  CrossPlatformNote (mac/Linux: use the Rig Server, or socat/tty0tty — com0com is Windows-only). COMMAND SYNTAX
  GROUNDED, not guessed (never-guess rule), against TWO authoritative sources: (1) the official com0com +
  hub4com ReadMe.txt — `install <n> PortName=COM# -` (first param set = CNCA/renamed/program side, `-` keeps the
  default CNCB hub side), `--bi-route=0:1,2` ("Enable route data and signals", two-way, indices in port-list
  order with endpoint 0 = first port), `--octs=off` before the real port; (2) a verified worked walkthrough
  (Al Taylor KN3U, "Using com0com and hub4com to Distribute a GPS Data Stream…", mcacs.net 2025) whose verbatim
  hub4com line confirmed the leading-options-then-`\\.\`-port-list order, `--baud=`, and `--no-default-fc-route=
  All:All`. KN3U uses one-way `--route` (GPS→apps); CAT must be two-way so we use `--bi-route` (grounded in
  source 1). Final CAT form: `--baud=<civ> --octs=off --no-default-fc-route=All:All --bi-route=0:1,2,… \\.\<real>
  \\.\CNCB0 \\.\CNCB1 …`. UI: Com0comHelperViewModel + Com0comHelperWindow ("Advanced: CAT port sharing
  (com0com)…" button in the Companion Programs window header, + OpenCom0comHelper on the hub VM); editable
  exe paths + real port + baud + one editable program→COM row each, Generate → two copyable .bat scripts with
  Save… pickers; on non-Windows shows CrossPlatformNote instead. AppSettings Com0comSetupcPath/Com0comHub4comPath/
  Com0comRealPort/Com0comBaud (load-then-modify). 15 tests (install/hub4com arg forms incl. endpoint-index
  scaling + `\\.\` de-doubling + no-pairs throw, both batch scripts, BuildPlan, FindSetupc override, candidate
  exe names, cross-platform note); suite 966 green; 0-warning; no new NuGet. User Manual §14.10. HONEST
  LIMITATION: com0com needs a kernel driver the user installs, and the generated commands are byte-correct per
  the two sources but not end-to-end hardware-verified (Windows virtual-serial setup). This completes W0 #2.
- W0 #3 Operating profiles/presets — IMPLEMENTED 2026-12-05. One-click named freq/mode(/filter) setups the
  operator recalls instantly ("40m FT8", "20m SSB DX") — APP-SIDE favorites, distinct from Phase 4 radio
  memory channels (which write radio memory + tones); a profile just retunes the live VFO via the
  Transceiver and NEVER keys. OperatingProfile positional record (Name, FrequencyHz, Mode, FilterNumber=0
  meaning leave-filter-alone else FIL1/2/3, Note) persisted in AppSettings.OperatingProfiles (serializes
  like ScheduledTask). Pure helper OperatingProfiles (Services, 10 tests): MakeUniqueName (case-insensitive
  dedupe, preserves typed casing), FormatFrequency (Hz→"14.074.000"), Describe, ParseFrequencyHz
  (UNAMBIGUOUS rule: ≥2 dots = grouped display→Hz; 1 dot = MHz; no dot = plain Hz — the earlier "small
  number = MHz" heuristic was removed as guessy), and StarterFt8Presets (40/20/15/10m = 7.074/14.074/
  21.074/28.074 MHz USB, GROUNDED on WSJT-X's conventional FT8 dial frequencies, not guessed — verified
  7.074 via WSJT-X "Work the World" doc + 14.074/21.074/28.074 via qsl.net). OperatingProfilesViewModel +
  OperatingProfilesWindow ("Profiles" button, TOOLS & SETUP group): Add-from-form / Save-current-radio-
  setup / Add-starter-presets, per-row Apply (SetFrequencyAsync+SetModeAsync+optional SetFilterAsync) and
  Delete, live status; OperatingProfileDescribeConverter renders each row. Modes limited to what
  Transceiver.StringToModeCode accepts (LSB/USB/CW/CW-R/RTTY/RTTY-R/AM/FM/DV). 11 tests (10 helper + 1
  AppSettings JSON round-trip); suite 983 green; 0-warning; no new NuGet. User Manual new ch.24 (Field/
  EMCOMM→25, Revision History→26). NEXT: W0 #4 Alerting rules engine, then Wave 1 LICW CW trainer.
- W0 #4 Alerting rules engine — IMPLEMENTED 2026-12-05 (last Wave 0 foundation). Operator-defined meter
  watchers: each AlertRule watches one meter value (SWR/Signal dBm/S-units/Power%/ALC/Supply V/Current A)
  and, when it crosses an at-or-above / at-or-below threshold, notifies via three optional sinks — on-screen
  (dashboard status 🔔), phone push (ntfy, reusing PushEnabled/PushTopic), and spoken voice (VoiceAnnouncer).
  READ-ONLY by design: it only reads meters and notifies, NEVER keys/tunes (that is the separate SWR guard's
  job). CivEngine-free, all in Services. AlertRule.cs: AlertMetric/AlertOp enums; AlertRule positional record
  (Name, Metric, Op, Threshold, Enabled, NotifyOnScreen, Push, Speak, CooldownSeconds, Message) persisted in
  AppSettings.AlertRules like ScheduledTask/OperatingProfile; Alert record (fired alert + action flags);
  static AlertRules helpers (MetricValue, Matches, ShouldFire [edge-trigger + cooldown], MetricLabel, Describe,
  ComposeText, StarterRules = editable High SWR ≥2.0 + Low supply ≤11.0 V) — all PURE/unit-tested. The pure
  AlertRuleEvaluator holds the rule set + per-rule edge/cooldown state and returns the alerts a MeterSnapshot
  fires (fire-ONCE on the rising edge, re-arm on drop-out, cooldown gates re-fire). AlertRulesEngine (thin):
  subscribes Transceiver.MeterUpdated, feeds the evaluator, fans out each Alert to Alerted event + PushSink +
  SpeakSink (each best-effort, never throws into the meter loop); Raise(Alert) lets other features reuse the
  same fan-out. VoiceAnnouncer gained a public AnnounceAlert(text) (gated by Enabled && AnnounceAlerts). UI:
  AlertRulesViewModel + AlertRulesWindow ("Alerts" button, TOOLS & SETUP group) — add form (metric/op combos,
  threshold, cooldown, 3 notify ToggleButtons, message), per-row Enable/Disable + Delete, Add-starter-rules,
  live fired-alerts log; AlertRule{Describe,MetricLabel,OpLabel,ToggleText}Converters. MainWindowViewModel
  creates the engine once in ApplySettings (wired to the same _push + _voice sinks the SWR trip uses),
  reloads rules on every settings apply, disposes it. 20 tests; suite 1003 green; 0-warning; no new NuGet.
  User Manual new ch.25 (Field/EMCOMM→26, Revision History→27). Wave 0 COMPLETE. NEXT: Wave 1 LICW CW trainer.
- W1 (a) LICW CW copy trainer — IMPLEMENTED 2026-12-05 (first Wave 1 feature). A sound-first Morse COPY
  trainer built on the Long Island CW Club method: plays characters (NEVER shows dits/dashes), student types
  what they hear, Reveal & check scores it. Characters introduced in the LICW order, Farnsworth timing (fast
  character speed, slow effective speed). Uses the PC speakers only via IAudioPlayer — NO radio, NO transmit.
  CivEngine: FarnsworthModulator (Farnsworth OOK audio; timing GROUNDED on the ARRL/KE3Z "A Standard for Morse
  Timing Using the Farnsworth Technique" — tf = (60/s − 37.2/c)/19, VERIFIED against the published worked
  example c=18,s=5 → dit 66.7ms / letter-gap 1568.4ms / word-gap 3659.6ms; degenerates to standard when s≥c;
  renders <AR>/<SK>/<BT>/<BK> prosigns run-together). MorseCode gained EncodeProsign (AR/SK/BT/BK/KN run-together
  patterns). Services: CwTrainer (pure — BuildGroups random Koch-style groups, BuildFromList, Score position-by-
  position with a per-char diff), LicwCurriculum (the GROUNDED LICW order: BC1 L1-6 = 18 letters 3/lesson starting
  R E A; BC2 L1-9 = remaining letters + digits + punctuation + prosigns AR/SK/BT/BK; BC3 = review, no new chars;
  CharsUnlockedThrough cumulative). SOURCE + ONE DOCUMENTED TYPO FIX: per-lesson order from the official LICW⇄
  Morse Code Ninja partnership page (morsecode.ninja/licw — the old v7.1 Student&Instructor PDF is now 404;
  current Curriculum Guide v5.1 confirms structure/counts but publishes no per-lesson table). That page lists Y
  twice (BC2 L1 + L3) and V never — impossible since both LICW sources state all 26 letters are covered by end of
  BC2; the 8 letters BC2 adds beyond BC1's 18 are J K M Q V X Y Z, so BC2 L3 "Q X Y" is the only-consistent "Q X V".
  Used Q X V, flagged to the user + documented in-code + locked by a test (all 26 letters once, all 10 digits).
  AppSettings CwTrainer* (CharWpm 18 / EffectiveWpm 9 / PitchHz 600 / LastLesson / GroupCount 5 / GroupLength 5,
  load-then-modify). UI: CwTrainerViewModel + CwTrainerWindow ("CW Trainer" button, DECODE & KEYER group) — lesson
  picker + "characters so far" (letters only, never patterns), Echo/Groups/Words-&-signals modes, speed/shape
  controls, Play / Play again / Reveal & check / Practice-my-misses, 90%-to-advance hint, LICW sound-first +
  straight-key-first-when-sending tips. 23 tests (Farnsworth incl. KE3Z worked example + prosign render; CwTrainer
  scorer/generator; LicwCurriculum order+invariants). Suite 1026 green; 0-warning; no new NuGet. User Manual new
  ch.26 (Field/EMCOMM→27, Revision History→28).
- W1 (b) LICW CW SENDING trainer — IMPLEMENTED 2026-12-05 (second Wave 1 feature; its own PR per Rule #1). The
  student is given a target (played so they hear the rhythm) and KEYS IT BACK; their keying is decoded by the
  EXACT SAME streaming MorseDecoder that copies real CW off the air, so the grade is strict and honest — sloppy
  keying reads as the wrong letters and is shown as such, NEVER fudged to pass (the Morserino-32 OE1WKL echo
  model; user: "be very strict … don't send something that isn't true"). Receive-only — nothing keys the radio.
  Two inputs: (1) KEYBOARD straight key — hold the on-screen KEY pad or the space bar; the window code-behind
  forwards pointer/space down-up edges (space tunneled + Handled so a focused button can't eat it; OS auto-repeat
  de-duped) to the VM, which times them off a Stopwatch; LICW straight-key-FIRST is the default. (2) SOUND CARD —
  a real straight key/paddle into a code-practice oscillator or the radio's CW sidetone, captured via IAudioCapture.
  CivEngine (pure): CwKeyTimer (key down/up timestamps → CwSegments, ignores stray leading key-up + same-state
  auto-repeat), CwSendGrader (decode the segments via a fresh MorseDecoder+Flush → honest text; exact-match →
  per-char CwScore; ONLY on a match, timing analysis vs the PARIS standard — unit = mean of the student's own dit
  durations, dah:dit ratio ideal 3, element-gap ideal 1, char-gap ideal 3 — a 0-100 fist-quality + plain feedback;
  ratios GROUNDED on the Morse standard, the penalty WEIGHTS a documented pedagogical tuning). Services:
  CwSendTrainerService (sound-card path — CwToneDetector segments; attempt-end detected from ELAPSED CAPTURED
  AUDIO not a gap-segment, because the detector only emits an off-segment at the NEXT key-down so a trailing pause
  never surfaces otherwise; resilient, never throws to the capture thread). Keyboard path auto-grades after ~1.3 s
  idle via a DispatcherTimer; sound-card grades on each pause (quiet window). AppSettings CwSendTrainer* (CharWpm 18
  / PitchHz 600 / LastLesson / UseSoundCard, load-then-modify). UI: CwSendTrainerViewModel + CwSendTrainerWindow
  ("CW Send Trainer" button, DECODE & KEYER group) — lesson + input pickers, speed/pitch/target-length, New target /
  Hear it again / Check my sending / Start over, listen controls, honest green-match/red-miss result + "reader heard"
  + fist-quality. 8 tests (CwKeyTimer auto-repeat/stray-edge; perfect R/PARIS/CQ read back exactly + fist ≥90 +
  dah:dit≈3; short dahs misread → fail honestly + no fist analysis; slightly-short dahs still decode but lower fist +
  "dah" feedback; nothing keyed = no match; service real-CW-push-then-pause raises an attempt that grades to "R").
  Suite 1034 green; 0-warning; no new NuGet. User Manual new ch.27 (Field/EMCOMM→28, Revision History→29). HONEST
  LIMITATIONS: no live keyboard sidetone yet (use the sound-card path to hear yourself); a single very short char
  can misread until the reader locks (send a longer group).
- W1 (c) SSTV RECEIVE — IMPLEMENTED 2026-12-05 (third Wave 1 feature; its own PR per Rule #1). The off-air RECEIVE
  companion to the SSTV TRANSMIT window: decodes pictures straight off the radio's USB sound card, radio-agnostic
  (7300/MK2/705), no external program/modem, no new NuGet. AUTO-DETECTS the mode from the incoming VIS header (the
  operator never picks a mode) and paints the image line-by-line as it arrives. CivEngine (pure): SstvFreq (the
  3-point linear-prediction tone estimator lifted out of SstvDemodulator so the VIS detector + receiver share ONE
  grounded implementation); SstvVisDecoder (finds the sustained 1900 Hz leader, then reads + even-parity-checks the
  7-bit VIS at its fixed 30 ms offsets → mode id + scan-start sample; VIS structure GROUNDED on the same N7CXI Dayton
  spec the modulator uses — NOT re-guessed); SstvReceiver (VIS auto-detect + per-line decode with PER-LINE SYNC
  SNAPPING — each line is re-aligned to its own 1200 Hz sync pulse, whose position is read GENERICALLY from that mode's
  own element timeline (mode.Line(l)), so Martin/Robot line-leading sync and Scottie mid-line sync are handled the same
  way without hard-coding; the 1200 Hz sync is the only tone below 1350 Hz so its leading edge is unambiguous). The
  receiver also decodes INCREMENTALLY (a line limit + "lines actually covered" return) so the live display scrolls in;
  the last line decodes once ~98% present (modulator trims to the last pixel + VIS start can be a few ms late). Services:
  SstvReceiveService (IAudioCapture → rolling buffer → ~1 s ticks; pre-lock keeps only ~6 s and hunts for a VIS, then
  FREEZES the buffer front, anchors scan-start from the buffer END (front-trim-safe), re-decodes the growing audio each
  tick → VisDetected / ImageProgress / ImageComplete, trims the finished frame + hunts again; resilient, never throws to
  the capture thread; receive-only, never touches the Transceiver). UI: SstvReceiveViewModel + SstvReceiveWindow ("SSTV
  Receive" button in the DECODE & KEYER group) — Start/Stop, auto-detected Mode label, line/percent progress, the image
  via SstvImageLoader.ToPreviewBitmap, Save… (PNG to Documents/IcomRigControl/SSTV via Bitmap.Save + PngBitmapEncoderOptions
  — the non-obsolete Avalonia 12 overload). VERIFIED (never-guess): the receiver round-trips the modulator's OWN output
  back with lead-in silence and the mode HIDDEN — it auto-detects Martin/Scottie/Robot + recovers solid colors (tol 10
  RGB / 18 Robot) and a left-to-right gradient; the VIS detector finds each mode's code + scan start after silence and
  rejects silence; the service locks + completes a streamed frame. 10 tests (SstvReceiveTests + the SerialIo service
  test); suite 1044 green; 0-warning; no new NuGet. User Manual new ch.28 (Field/EMCOMM→29, Revision History→30; also
  fixed the stale TOC that PR #66 left missing the CW Send Trainer entry). HONEST LIMITATIONS: three modes only; one
  signal at a time; within-line clock-offset SLANT is NOT corrected yet (per-line snapping re-zeroes at each line's sync,
  but a sample-rate mismatch still shears a line — slant correction is the future refinement); noise shows as picture
  speckle; decoding is spec-correct + self-verified but a real over-the-air receive is the final confirmation (hardware
  session). The known-timing SstvDemodulator is untouched (still the transmit round-trip's decode half).
- W1 (d) MT63 RECEIVE — IMPLEMENTED 2026-12-05 (fourth Wave 1 feature; its own PR per Rule #1). The off-air RECEIVE
  companion to the MT63 TRANSMIT window: decodes MT63 text straight off the radio's USB sound card, radio-agnostic
  (7300/MK2/705), no external program/modem, no new NuGet. MT63 carries NO start-of-message marker, so the receiver
  does its own BLIND ACQUISITION before the existing known-timing core can run. Mt63Receiver (CivEngine, stateful
  streaming): (1) SIGNAL ONSET via block-RMS (rejects leading silence + an absolute floor so silence never locks);
  (2) SYMBOL TIMING by a matched-filter energy search — Σ|Z|² over one symbol period peaks at grid alignment (unique
  per period because each carrier is correlated at its own freq → no half-symbol-stagger ambiguity), with a CIRCULAR
  parabolic refine since the energy curve is periodic in the symbol phase; (3) CARRIER OFFSET by SQUARING the
  differential-BPSK (the classic trick that removes the 0/π data phase → arg/2 = per-symbol rotation → Hz), capture
  ≈ ±SymbolRate/4 (±2.5 Hz @1000BW); (4) a COHERENCE gate (ΣRe(d)²/Σ|d|² ≥0.6, ~1 for real MT63, ~0.5 for noise) so
  it won't false-lock. Acquisition runs on a ~11 kHz DECIMATED copy (signal <2.5 kHz) to keep the grid search cheap;
  steady state correlates full-rate. Then it STREAMS: Feed(float[]) appends, locks once, and DrainSymbols correlates
  each whole symbol as it arrives (reusing the EXACT differential-BPSK maths of Mt63Demodulator — soft[i] =
  Re(Z·conj(Zprev))), feeds Mt63Decoder (Walsh/interleave, untouched), emits printable text. CRITICAL BUG found + fixed
  during the chunked-streaming test (do NOT regress): the correlation's incremental oscillator must reference
  STREAM-ABSOLUTE time, not the buffer index — when the live buffer is trimmed between symbols, a buffer-relative phase
  shifts the per-carrier reference and the DBPSK differential (which only cancels a CONSTANT per-carrier phase) picks up
  a spurious rotation → garbled symbols straddling a trim boundary. Fixed with an _absBase (total samples trimmed)
  added into the oscillator's starting phase; a pre-lock buffer cap (8 s) bounds silence, and the static Decode() feeds
  in 0.5 s chunks so it behaves like live capture. Mt63ReceiveService (Services): IAudioCapture → Feed → TextDecoded /
  LockChanged / CarrierOffsetMeasured; resilient, never throws to the capture thread; receive-only. UI:
  Mt63ReceiveViewModel + Mt63ReceiveWindow ("MT63 Receive" button in DECODE & KEYER) — Start/Stop, Bandwidth +
  Interleave pickers (must match the sender — NO auto-detect for these), a LOCKED indicator + tuning hint, Save… (txt
  to Documents/IcomRigControl/Decoded via DecodeLog). AppSettings reuses Mt63BandwidthHz/Mt63LongInterleave. VERIFIED
  (never-guess): round-trips the modulator's OWN output back blind — acquires + copies across 500/1000/2000 BW ×
  44.1/48k + long interleave after lead-in silence, measures+corrects a deliberate +2 Hz offset, copies when fed in
  200 ms chunks (the live case), rejects silence; a SerialIo service test streams + locks + copies. 9 tests; suite 1053
  green; 0-warning; no new NuGet. User Manual new ch.29 (Field/EMCOMM→30, Revision History→31). HONEST LIMITATIONS:
  bandwidth+interleave must match the sender (no auto-detect); tune within the capture range; LOCKS ONCE and holds (no
  steady-state clock/AFC re-tracking yet — Stop/Start to re-lock); one signal at a time; weak/garbled signal garbles;
  spec-correct + self-verified but a real over-the-air receive is the final confirmation (hardware session). The
  known-timing Mt63Demodulator is untouched (still the transmit round-trip's decode half).
- W1 (e) FELD-HELL RECEIVE — IMPLEMENTED 2026-12-05 (fifth Wave 1 feature; its own PR per Rule #1). The off-air
  RECEIVE companion to the Feld-Hell TRANSMIT window: shows incoming Feld-Hell straight off the radio's USB sound
  card, radio-agnostic (7300/MK2/705), no external program/modem, no new NuGet. Feld-Hell is a FUZZY PICTURE mode
  with NO sync word and NO character decoder — a human reads the dot raster by eye — so "receive" is NOT a blind
  acquisition (unlike MT63/SSTV): it is a streaming per-pixel tone measurement with AGC that paints a scrolling
  raster. CivEngine: FeldHellReceiver (stateful streaming — per-pixel single-bin Goertzel at the carrier over each
  1/245 s slot, a streaming AGC [peak follows up instantly + leaks down ~0.5 s, floor the reverse] normalizing to
  0..1 intensities, emitted continuously; SignalPresent hint; static ThresholdColumns groups the flat stream into
  14-bit columns for the display + tests, default threshold 0.4 to match FeldHellDemodulator's proven value). The
  Goertzel MAGNITUDE is phase-independent, so buffer trimming between Feed() calls cannot rotate anything (the
  MT63 stream-absolute-phase hazard does NOT arise here — a magnitude has no differential to corrupt); a
  stream-absolute pixel position still keeps the pixel grid continuous across trims. Services: FeldHellReceiveService
  (IAudioCapture → Feed → PixelsDecoded batches + SignalPresentChanged; resilient, never throws to the capture
  thread; receive-only, never touches the Transceiver). UI: FeldHellReceiveViewModel + FeldHellReceiveWindow
  ("Feld-Hell Receive" button in DECODE & KEYER) — Start/Stop/Clear, editable Center (Hz) persisted as
  AppSettings.FeldHellCenterHz (load-then-modify, reused from TX), a signal-present hint, and a scrolling grey strip
  drawn into a WriteableBitmap TWICE-TALL (each 14-row column repeated just below) so a full line is always legible
  whatever the vertical phase — the same approach fldigi uses; row 0 = bottom, matching FeldHellModulator.ToPixels.
  NO Save (Feld-Hell produces no text — it is a picture; the manual points the operator at a screenshot). VERIFIED
  (never-guess): the display timing is grounded on fldigi's Feld-Hell figures (245 dots/s, 14 rows/column) already
  in FeldHellProfile, and the receiver is validated by painting the modulator's OWN output back — pixel-fidelity
  round-trip (the fuzzy-mode-appropriate bar, ≥97%, NOT bit-exact columns, since edge-shaped ramp pixels and the
  no-column-sync nature make exact recovery the wrong criterion), an exact chunked-equals-one-shot streaming
  invariant, recovery after lead-in silence through the AGC, and silence → no lit pixels; a SerialIo service test
  streams pixels + flips signal-present. 8 tests; 0-warning build; no new NuGet. User Manual ch.30 (Field/EMCOMM→31,
  Revision History→32; also updated ch.17 Feld-Hell Transmit's "receive is a later version" notes to point at ch.30).
  HONEST LIMITATIONS: it shows a picture, not typed text (by design — no decoded-text box, no Save); tune the tone
  onto Center; noise shows as speckle; one signal at a time; spec-grounded + self-verified but a real over-the-air
  receive is the final confirmation (hardware session). The known-timing FeldHellDemodulator is untouched (still the
  transmit round-trip's decode half). NEXT in W1: WSPR TX/RX (the last Wave 1 mode).
- W1 (f) WSPR TRANSMIT — IMPLEMENTED 2026-12-06 (the last Wave 1 mode; TRANSMIT side, its own PR per Rule #1).
  WSPR ("whisper" — Weak Signal Propagation Reporter) beacon TX off the USB sound card, radio-agnostic
  (7300/MK2/705), no external software/modem, no new NuGet. Sends the fixed WSPR message (plain callsign +
  4-char grid + power dBm) as 162 continuous-phase 4-FSK symbols (~110.6 s), aligned to the even-UTC-minute
  start window. CivEngine: WsprProfile (standard WSPR-2 constants — 162 symbols, tone spacing/keying rate
  12000/8192 = 1.4648 Hz, symbol 8192/12000 s, ~110.6 s total, base tone 1500 Hz), WsprEncoder (message →
  162 symbols), WsprModulator (symbols → continuous-phase 4-FSK audio + a Transmit(call,grid,power,…) helper).
  EVERYTHING GROUNDED VERBATIM on the WSJT-X WSPR encoder (never-guess): pack_call (28-bit, left-align/shift),
  pack_grid4_power (22-bit), the 50-bit+31-zero-tail bit layout into 11 bytes, the K=32 rate-1/2 Layland-
  Lushbaugh convolutional code (POLY1=0xF2D05351, POLY2=0xE4613C47), the 8-bit bit-reversal interleave, and
  the pr3 162-bit sync vector; symbol = 2*codebit + sync. SOURCE = TLeconte/multi-wspr wsprsim_utils.c + fano.c
  (faithful WSJT-X copies); pr3 cross-checked against swharden's protocol notes; interleave checked (i=1→128,
  i=13→176). INDEPENDENT VERIFICATION (the required 2nd check): packing reproduces published values byte-for-
  byte (9H1SIX → 67152074; "JM75" 37 dBm → 1905381; W8ZLW/AA00/3 → packed bytes F9 72 F2 8F BB 90 C0 re-derived
  by hand), and the whole chain matches the WsprSharp end-to-end vector (W8ZLW AA00 3 → its exact 162 symbols);
  a modulator round-trip (per-symbol 4-tone Goertzel) recovers the encoded symbols at 44.1k/48k. COMPOUND/
  slashed calls (WSPR type-2/3 hashed messages) deliberately OUT of scope — plain calls only, throws a clear
  message. Services/UI: AppSettings WsprCallsign/WsprGrid/WsprPowerDbm/WsprBaseToneHz/WsprAlignToEvenMinute
  (load-then-modify; blank call/grid fall back to MyCallsign / MyGrid[:4]); WsprTransmitViewModel +
  WsprTransmitWindow ("WSPR Transmit" button in DECODE & KEYER) — callsign/grid/power(dBm picker)/tone/even-
  minute controls, live message preview, Transmit (waits for the next ":01 past an even UTC minute", then keys
  via AudioTransmitter so TransmitInhibited + SWR guard gate keying) + Cancel + Calibrate Drive. 12 tests;
  suite 1072 green; 0-warning; no new NuGet. User Manual ch.31 (Field/EMCOMM→32, Revision History→33). HONEST
  LIMITATIONS: transmit only (RX/decode a later phase — see wsprnet.org to view reports); plain calls only;
  needs an accurate PC clock; spec-correct + verified against reference vectors but a real on-air WSPRnet decode
  is the final confirmation (hardware session). WAVE 1 MODE SET COMPLETE (CW copy+send trainers, SSTV RX, MT63
  RX, Feld-Hell RX, WSPR TX). WSPR RECEIVE (Fano sequential decoder) is the natural follow-on if wanted.
- W2 (a) Contest rate meter + Cabrillo export — IMPLEMENTED 2026-12-06 (first Wave 2 feature; PR #71). Two
  operating aids on the QSO Logger's Contest Mode, both PURE/testable in Services. (1) ContestRateMeter.cs
  (record ContestRate + static Compute(qsos, nowUtc)): last-10-min rate (count×6/hr), last-60-min count,
  overall rate (total/elapsedHrs with a 1-min floor so a single QSO doesn't divide-by-tiny), best sliding
  60-min window, first/last UTC; future-dated QSOs excluded from trailing windows but counted in total;
  order-independent. Shown as a gold line in the logger ("Rate: N/hr (last 10 min) · N last hour · N/hr avg
  · best hour N · N total"), refreshed on LogQso/ImportAdif/Contest-Mode-on, hidden until the first QSO and
  only in Contest Mode. (2) CabrilloWriter.cs (record CabrilloStationInfo + static Generate/FormatQso/
  FrequencyToken/ModeCode/SanitizeContestId): standard Cabrillo v3 — START-OF-LOG: 3.0 first + END-OF-LOG:
  last, header TAG: lines, one QSO: line each (freq kHz on HF / 50·144·432 designators on VHF+, chronological),
  mode map CW/PH/RY/DG/FM, serial fills the exchange when no exchange text, CLAIMED-SCORE only when the
  contest's score is honestly points × multipliers (ContestScoreCalculator), a stronger SOAPBOX "CONFIRM"
  note when the contest id is unconfirmed. ALL FORMAT RULES GROUNDED on the official WWROF Cabrillo Header +
  QSO-data spec pages (never-guess); CONTEST ids are sponsor-defined (NOT part of the spec) so the UI
  pre-fills a grounded id where the catalog has one (new ContestDefinition/ContestRule.CabrilloName, seeded
  "ARRL-10" on the 10-Meter entry) else a SanitizeContestId fallback flagged ⚠ unconfirmed for the operator
  to verify. UI: QsoLoggerViewModel rate display + an "Export Cabrillo (contest submission)" Expander
  (editable Contest id + confirm flag, Operator/Power pickers, Export button writing cabrillo_<id>_<ts>.log to
  Documents\IcomRigControl\Logs\); AppSettings CabrilloCategoryOperator/Power (load-then-modify). Storage
  unchanged (contest QSOs still write through to the ADIF session log; this is an export, not a new store).
  2 new test files (ContestRateMeterTests, CabrilloWriterTests). 0-warning build; no new NuGet. User Manual
  ch.9 (two new sections + troubleshooting rows). NEXT in W2: Voice keyer, FT8/WSJT-X traffic monitor, Bandmap.
- W2 (b) Voice keyer — IMPLEMENTED 2026-12-06 (second Wave 2 feature). A software voice keyer: record
  spoken messages (CQ, exchange, 73, or any the operator adds) to WAV files on the PC and transmit any
  with one click — the voice analogue of the CW keyer's text memories, and distinct from the radio's own
  built-in voice memories (CI-V 0x28, in the Keyer window): no slot limit, portable files. Services:
  WavAudio.cs (pure — reads a 16-bit mono PCM WAV back to float[], the inverse of WavWriter; walks RIFF
  chunks so it tolerates extra chunks / a placeholder size; ToPcm16 clamp; WriteFloatMono) and VoiceKeyer.cs
  (record VoiceKeyerMessage(Name, FilePath) + enum VoiceKeyerResult; SendAsync reads the WAV and transmits
  via the shared AudioTransmitter — so TransmitInhibited + the SWR guard gate keying and PTT is always
  released — applying TxDriveGain; StartRecording/StopRecording capture the operator's mic via an injected
  IAudioCapture to a WavWriter, one recorder at a time, resilient/never throws to the capture thread).
  SendAsync returns Inhibited when Receive-Only is on (checked before keying), NoRecording for a missing/
  empty file, Busy when a send is already in flight, Sent otherwise. UI: VoiceKeyerViewModel +
  VoiceKeyerWindow ("Voice Keyer" button in DECODE & KEYER) — mic picker, add/delete named messages,
  per-row Record/Stop + Send + Delete, four starter messages (CQ/My Call/Exchange/73); dedicated
  VoiceKeyer{RecordButton,HasRecording}Converters; messages persisted in AppSettings.VoiceKeyerMessages +
  VoiceKeyerCaptureDevice (load-then-modify). Recordings in Documents\IcomRigControl\VoiceKeyer. 16 tests
  (WavAudio round-trip 44.1/48/11k + clamp + extra-chunk parse + non-WAV reject; VoiceKeyer send plays+keys+
  unkeys, refuses when inhibited, NoRecording on missing file, applies drive gain, AppSettings JSON round-
  trip). 0-warning build; suite green; no new NuGet. User Manual new ch.48 (reference chapters renumbered
  48-53 -> 49-54). NEXT: the main-window menu-bar conversion as its own PR (see [[menu-bar-redesign]]),
  THEN resume W2 (FT8/WSJT-X traffic monitor, Bandmap).
- W4 (a) Grid Map (VUCC) — IMPLEMENTED 2026-12-07 (PR #96, first Wave 4 feature; built after the Winlink
  "big section" + the GPLv3 license formalization). A "Grid Map (VUCC)" item in the LOGGING menu opens a
  world map that fills in every Maidenhead grid square in the log as a green 2°×1° cell, with the operator's
  station as a red diamond; a gold line counts unique grids vs the 100-grid VUCC milestone. RECEIVE/READ-ONLY
  (draws from the log, drives nothing). Reuses the SHARED WorldMapProjection + coastline (satellite + NCDXF
  maps) — one projection, never a second copy. Grid-cell geometry is DERIVED from the already-verified
  MaidenheadLocator.ToLatLon decoder via a new pure MaidenheadLocator.GridSquareBounds (center ± half a cell,
  so the box can never drift from the decoder; grounded: a square is exactly 2° lon × 1° lat, FN31 → 41–42°N /
  74–72°W, verified in tests). Reads this app's QsoLogger + HRD bridge (same source as the Awards window).
  CivEngine-free: GridMapViewModel (Cells + ObserverPoint + VUCC line, loads like AwardsViewModel.RefreshAsync)
  + GridMapControl : Control (shared projection, repaints on CollectionChanged per the custom-control rule) +
  GridMapWindow; OpenGridMap command + menu item next to Awards. 12 new tests (MaidenheadGridBoundsTests:
  FN31 box, 2°×1° + brackets-the-center across 4 hemispheres, 6-char uses containing square, invalid→null).
  0-warning build; no new NuGet. User Manual new ch.3035 (Grid Map, slotted between Awards 3030 and Analytics
  3040 by gap-numbering; Awards' forward-reference updated). HONEST SCOPE: v1 counts unique grids across ALL
  bands (worked, not confirmed) as a working VUCC view — real VUCC is per-band + confirmed. [[satellite-tracking]]
  NEXT in W4: QRZ/eQSL/ClubLog uploads, Analytics expansion, Propagation prediction. ALSO QUEUED (user asked
  2026-12-07): add GridTracker + JTAlert to the Companion Programs hub (they attach to WSJT-X's UDP decode
  stream, NOT the radio, so they already coexist — the value is detect/launch + guiding the WSJT-X UDP-multicast
  setting so IcomRigControl's logger + GridTracker + JTAlert all receive decodes; guidance bakes in the known
  HRD↔JTAlert conflict fix = let JTAlert own the UDP and log INTO HRD, don't double-capture). JTAlert + HRD are
  Windows-only; GridTracker is cross-platform. See [[feature-expansion-2026-12]].
- W4 (b) GridTracker + JTAlert in the Companion Programs hub — IMPLEMENTED 2026-12-07 (PR #97; the
  user-asked GridTracker/JTAlert item from the W4(a) note above). Both added to CompanionLauncher
  (enum GridTracker/JtAlert + DisplayName + ProcessName GridTracker2/JTAlert + CandidatePaths) and the
  Companion Programs window as two more cards with detect/launch + per-program guidance. They attach to
  WSJT-X's UDP decode stream, NOT the radio, so there is NOTHING to configure on the radio side — the
  guidance explains (1) if several programs read WSJT-X's UDP, set WSJT-X Settings→Reporting→UDP Server to
  a MULTICAST address so IcomRigControl's logger + GridTracker + JTAlert all receive it; (2) the HRD↔JTAlert
  fix = let JTAlert own the stream and log INTO HRD, don't enable HRD's own WSJT-X capture. Exe names
  GROUNDED via web search (GridTracker2.exe — current Electron build, per-user %LOCALAPPDATA%\Programs or
  all-users %ProgramFiles%; older v1 GridTracker.exe under Program Files\GridTracker; JTAlert.exe under
  HamApps\JTAlert) — candidates to CHECK, Browse override wins on a miss (the FindExecutable pattern).
  AppSettings GridTrackerPath/JtAlertPath (load-then-modify). JTAlert + HRD Windows-only; GridTracker
  cross-platform (noted in-app + manual). 4 new tests (DisplayName + EveryApp theories extended + a grounded
  GridTracker2.exe/JTAlert.exe candidate test). 0-warning build; no new NuGet. User Manual ch.7020 gains a
  "WSJT-X decode companions" section + the 2 table rows. NO UDP fan-out built (JTAlert already rebroadcasts;
  the user chose the hub+guide option). [[feature-expansion-2026-12]]
- W6 (a) MQTT / Home Assistant bridge — IMPLEMENTED 2026-12-08 (PR #116, first Wave 6 feature). Publishes
  the radio to Home Assistant over MQTT using HA's MQTT Discovery, and accepts Mode/PTT commands back.
  Layer 3, consumes ONLY the Transceiver, so keying still routes through SetPttAsync → TransmitInhibited +
  SWR guard apply (an HA "Transmit ON" is refused when inhibited; the switch snaps back to OFF via a
  state republish). Pure HomeAssistantDiscovery (topic layout + per-entity discovery-config JSON, invariant
  state formatting) + HomeAssistantMqttBridge (connect w/ LWT availability, retained discovery + state,
  subscribe mode/transmit command topics, publish on FrequencyChanged/ModeChanged/PttChanged/MeterUpdated;
  resilient — broker I/O never throws into the Transceiver's event dispatch). Entities under one HA device:
  sensors Frequency(MHz)/Signal(dBm)/SWR/Power(%)/Supply(V), a Mode select (the exact 9 modes SetModeAsync
  accepts), a Transmit switch. MqttViewModel + MqttWindow (REMOTE menu "Home Assistant (MQTT)"); AppSettings
  Mqtt* (load-then-modify; MqttPassword stored in gitignored settings.json — never committed). MQTTnet 5.2
  API grounded by reflecting the real net10.0 assembly (MqttClientFactory, WithWill*/WithCredentials,
  WithRetainFlag, ConvertPayloadToString, WithTopicFilter) before writing — not assumed. 17 discovery tests;
  0-warning build; cross-platform (managed MQTTnet, runs on the Pi). User Manual ch.7027. HONEST SCOPE:
  MQTT itself has no message-level auth — documented as trusted-network-only w/ broker user+password.
  [[feature-expansion-2026-12]]
- W6 (b) Macro / scripting — engine PART 1 IMPLEMENTED 2026-12-08 (PR #117, engine only, CHANGELOG only
  — NO manual chapter yet; the manual chapter is PART 2 with the UI, where the docs plan is discussed
  with the user first, per [[macro-scripting-docs]]). A small, safe, in-house line-based macro language
  (NO scripting-runtime NuGet): verbs FREQ/MODE/PTT/CW/WAIT/FILTER/SPLIT/POWER/SAY/LOG + REPEAT <n>…END
  and REPEAT FOREVER…END (nestable); '#' and '//' comments. Pure MacroScript.Parse (Services) validates
  every argument at parse time (unknown verb, bad freq/mode/on-off/wait/filter, CW>30 chars, unmatched
  REPEAT/END) with line numbers — a saved Macro is known-good before it runs; reuses OperatingProfiles
  .ParseFrequencyHz (unambiguous) for FREQ and a local AcceptedModes list mirroring Transceiver
  .StringToModeCode. MacroRunner executes a parsed program against an injected IMacroActions sink
  (so fully unit-testable): sequential + REPEAT loops, WAIT = Task.Delay(ct), honors the
  CancellationToken throughout (Stop), and ALWAYS unkeys (PttAsync(false) in finally) on complete/stop/
  error — a macro can never leave the radio keyed. Real sink TransceiverMacroActions routes keying
  (PTT, CW) through the Transceiver, so TransmitInhibited + the SWR guard still apply; SAY/LOG via
  optional callbacks (UI wires speech later). AppSettings.Macros (List<Macro{Name,Script,FunctionKey}>,
  load-then-modify; JSON round-trip tested). 36 tests; 0-warning; no new NuGet; cross-platform (runs on
  the Pi). PART 2 (next PR): Macros window — list/edit/run/stop, live step highlight + run log, F-key
  binding — and the exhaustive plain-language User Manual chapter (discuss docs plan first).
  [[feature-expansion-2026-12]] [[macro-scripting-docs]]
- W6 (b) Macro / scripting — UI PART 2 IMPLEMENTED 2026-12-08 (PR #118). MacrosViewModel + MacrosWindow
  (TOOLS & SETUP → "Macros & Scripts"): saved-macro list + Add on the left; name box, F1–F12 Key picker,
  monospace script editor, Save/Run/Stop/Insert-example/Delete, a live run log, and a status line on the
  right. Save validates via MacroScript.Parse and refuses with per-line problems listed (saved = runnable).
  Run executes via MacroRunner+TransceiverMacroActions on a background Task; Stop cancels; SAY→platform
  speech (if available); LOG→run log. Delete uses the shared ConfirmDialog ([[confirm-before-destructive-delete]]).
  F-key quick-run: MainWindow tunnels F1–F12 KeyDown → MainWindowViewModel.RunMacroByFunctionKeyAsync (one
  at a time, status on the dashboard). Keying still gated by TX-Inhibit + the SWR guard; a macro always
  unkeys at end. DOCS (plan agreed with the user first, per [[macro-scripting-docs]]: structure = tutorial +
  cookbook + reference; delivery = comprehensive chapter + one-page card): User Manual ch.8025 "Macros &
  Scripts" (~3400 words — what/why/when, step-by-step first macro, 5-recipe cookbook, full command reference,
  REPEAT, function keys, safety, an error-message table, troubleshooting) + ch.9045 "Macro Command Card"
  (one-page quick ref); 8020 + 9040 forward-refs updated surgically (no JSON reflow). 0-warning build; engine
  tests from #117 cover the logic; no new NuGet. W6 (b) COMPLETE. NEXT: W6 (c) two-radio simultaneous
  (architectural, last). [[feature-expansion-2026-12]] [[macro-scripting-docs]]
- W6 (c) Two-radio simultaneous — FOUNDATION PART 1 IMPLEMENTED 2026-12-08 (PR #119, engine only,
  CHANGELOG + CLAUDE only — NO manual chapter yet; the chapter lands in PART 2 with the UI, like the
  macro engine/UI split). USER DECISIONS (2026-12-08, via AskUserQuestion + follow-up): UI = TWO
  side-by-side panels (both radios' VFO/waterfall/meters live at once); AUDIO = hear ONE AT A TIME
  (the FOCUSED radio — click a panel to switch your ears), with the user noting they may later switch
  to stereo-split (A left / B right) or mixed — so the audio routing is kept as ONE swappable seam.
  The MODEL: both radios connected + displayed continuously; exactly one is FOCUSED (owns audio +
  mic/transmit + the decode/keyer/web/Winlink windows); the NON-focused radio is ALWAYS held
  receive-only so a stray macro/PTT/beacon can't key the wrong rig. Second radio OFF by default →
  single-radio stations and ALL existing behavior unchanged. Rule #1 sequencing: PART 1 = the engine
  seam (this PR, no visible change); PART 2 = the side-by-side panel + focus-on-click + audio-follows-
  focus + a Settings "Radio B" section + the User Manual chapter. THIS PR: RadioManager (Services,
  pure/testable — holds RadioA + optional RadioB, Focused/Unfocused, Focus()/FocusOther(),
  FocusChanged, and UserTransmitInhibited which applies to the focused radio while forcing the
  unfocused one receive-only via ApplyInhibit); Transceiver gained a public Model (so a panel can
  label itself + the manager tells the radios apart); AppSettings SecondRadio* fields (Enabled=false/
  Model=IC705/ConnectionMode/SerialPortName/RemoteHost/RemotePort/RemoteAuthToken, load-then-modify,
  unused until PART 2); MainWindowViewModel now owns a RadioManager (B=null for now) and routes the
  master Receive-Only switch through it (identical to today with one radio). 9 RadioManagerTests
  (single-radio parity; two-radio non-focused-held; focus swaps the hold + raises event; user-inhibit
  applies to focused only + follows focus across a switch; unknown-radio ignored; same-radio re-applies
  hold without raising). 0-warning build; no new NuGet; cross-platform. [[feature-expansion-2026-12]]
- W6 (c) Two-radio simultaneous — UI PART 2a: SHARED RADIO PANEL extracted 2026-12-08 (PR #120, internal
  refactor, CHANGELOG only — NO manual chapter yet; the chapter lands in PART 2b with the actual second
  panel). USER CHOSE "clean shared component" (vs a lighter duplicated panel) via AskUserQuestion. The
  whole per-radio surface — VFO head (freq/dial/mode/freq-entry/PTT/power), the waterfall HERO + scope
  controls + trace/markers, the meter strip, and the collapsible radio-control drawer (modes/bands/levels/
  function toggles/stepped preamp-AGC-filter/FM tones) — moved out of MainWindowViewModel + MainWindow.axaml
  into a REUSABLE RadioPanelViewModel + RadioPanelView(.axaml.cs), bound to ONE Transceiver. MainWindow now
  hosts `<views:RadioPanelView DataContext="{Binding Panel}"/>` in the one `*` row under the shared banners
  + menu/clock top bar; MainWindowViewModel keeps the station chrome (menu Open* commands, clock, voice,
  TransmitInhibited master, activity-log/APRS/integrations, the feature windows) and exposes `Panel`.
  NO VISIBLE CHANGE with one radio. The code-behind dial/waterfall/trace handlers + the WaveformUpdated feed
  moved into RadioPanelView.axaml.cs (per panel); MainWindow.axaml.cs keeps only the F-key macro handler.
  THE INTERLEAVING: a few station-level controls sit visually inside the panel's rows (the master TX-Inhibit
  toggle in the VFO head; the activity-log/APRS/integrations block + the "Calibrate Drive (ALC)" button in
  the drawer) — for now they bind up to the hosting window via `$parent[Window].((vm:MainWindowViewModel)
  DataContext).X`; in PART 2b they move to a shared strip (a deliberate layout change) so the panel is fully
  standalone and not duplicated across two panels. Transceiver.Model (added in #119) labels the panel + lets
  RigServer/MQTT read the model without MainWindowViewModel's removed `_radioModel`. SWR-trip + alert-engine
  status now writes to Panel.StatusMessage (the focused radio's status line). VERIFICATION: compiled bindings
  (x:DataType on both views) mean the 0-error build validates every binding path incl. the $parent casts; the
  app launches + runs stable in demo mode (no XAML parse crash). Computer-use can't grab the dotnet-run window
  (same limit as the satellite window) so no screenshot — relied on the compiled-binding build + clean launch.
  0-warning; full suite green; no new NuGet. NEXT: PART 2b — second panel beside the first, click-to-focus
  (audio + mic/TX + the decode/keyer/web/Winlink windows follow focus — ONE swappable audio seam, hear the
  focused radio), a Settings "Radio B" section to enable it, and the User Manual two-radio chapter. This
  COMPLETES Wave 6 and the whole Feature Expansion when 2b lands. [[feature-expansion-2026-12]]

## v1.0 Wrap-up Features (final 7, then HALT dev → manual images → hardware testing — [[v1-wrapup-plan]])
User-approved 2026-12-08: build these 7, one PR each, continuously (same authorization as the waves),
then STOP feature work and move to manual images + hardware testing (develop a test check sheet first —
[[testing-checklist-request]]). Label printer DROPPED (HRD duplication). Order (Rule #1): Set Radio Clock
→ Fixed-mode scope axis → WSPR receive → record-real-scope→demo → POTA/SOTA → QSL confirmations download
→ VOACAP point-to-point (lift ActivationPlanner's shell-out design, installer AUTO-installs voacapl +
shows its license per AP's install manual — see [[voacap-approach]]).
- #1 SET RADIO CLOCK — IMPLEMENTED 2026-12-08 (PR TBD). Sets the radio's date/time/UTC-offset over CI-V
  (Time-Set group 1A 05), fixing a dead backup-battery radio that forgets the clock each power-off. Time
  source = PC clock / NTP (reuses NtpClient) / IC-705 GPS (LastMyPosition.TimestampUtc); optional auto-set-
  on-connect. NEVER keys the radio (works under Receive-Only). MODEL-AWARE item numbers, GROUNDED byte-for-
  byte (never-guess) and CONFIRMED from the official IC-705 CI-V Reference (date 0165/time 0166/NTP 0167/
  UTC 0170) and IC-7300MK2 CI-V Reference (0132/0133/0134/0136); IC-7300 (0094/0095/0096) from long-used
  community tooling (cniesen/loughkb + PE4BAS) — date/time well-proven, offset SIGN byte (00=+/01=−,
  confirmed on 705+MK2) FLAGGED for real-7300 confirmation. Data formats identical across all three: date
  4 BCD YYYYMMDD, time 2 BCD HHMM, UTC offset 2 BCD HHMM + sign. CivEngine: BcdCodec.EncodeDate/EncodeTime/
  EncodeUtcOffset (+ decoders); CivFrameBuilder.SetTimeSetItem(hi,lo,data). RigModel: Transceiver ClockItems
  per-model map + SetClockAsync(local,offset) + HasNtpSetting. Services: pure RadioClock.LocalFor(utc,zone)
  (DST-correct) + RadioClockService (PC/NTP/GPS source picker, resilient — returns a result, never throws).
  UI: SetClockViewModel + SetClockWindow ("Set Radio Clock" in TOOLS & SETUP), auto-set-on-connect wired in
  MainWindowViewModel. AppSettings ClockAutoSetOnConnect/ClockSource/ClockNtpServer (load-then-modify). 14
  tests; suite 1549 green; 0-warning; no new NuGet. User Manual ch.8015 (scheduler forward-ref updated).
- #2 FIXED-MODE SCOPE AXIS — IMPLEMENTED 2026-12-08 (PR TBD). Makes the scope's frequency axis +
  click-to-tune correct in Fixed/Scroll-F mode, not just Center. The CivEngine already parsed
  Fixed-mode edges (ScopeWaveform.ParseGeometry normalizes lower/higher → center+span) and the UI
  already used ScopeCenterHz, so the axis was *mostly* wired — but a real bug remained: ScopeLoopAsync
  polls the Center-mode span read-back (27 15) ~1/s, and ApplyFrame's 27 15 handler set CurrentSpanHz
  unconditionally, so in Fixed mode the stale Center ± half-span CLOBBERED the correct edge-to-edge
  width from the 27 00 header (axis flickered to the wrong width on hardware). FIX: Transceiver
  .IsScopeFixedMode (Fixed|ScrollFixed); the 27 15 handler now ignores the reply in Fixed mode (the
  27 00 edges are authoritative), and ScopeLoopAsync skips the 27 15 poll in Fixed mode (still polls
  27 14 mode so a front-panel switch back to Center is detected). UI: span ComboBox disabled in Fixed
  mode (RadioPanelViewModel.ScopeSpanEnabled) with the live fixed width shown beside it (ScopeSpanLabel,
  IsVisible on ScopeFixedMode). Demo: DemoCivTransport now pins a STATIC 100 kHz Fixed window (snapped to
  the operating freq when Fixed is entered) that does NOT follow tuning — so the no-hardware demo shows
  the real Fixed behavior, and its width (100 kHz ≠ the 50 kHz Center half-span*2) would reveal any
  regression of the no-clobber fix. 3 new tests (Fixed 27 15 ignored + width stands; Center 27 15 still
  updates after the guard; Fixed edges map to the axis edges via WaterfallFrequencyMapper); suite 1552
  green; 0-warning; no new NuGet. User Manual ch.2010 (span + mode blocks updated). NOTE: setting Fixed
  EDGE frequencies from the app is still not offered (the radio's own Fixed-edge menu sets them; the app
  reads + displays them) — a possible later control, not needed for the axis.
- #3 WSPR RECEIVE — ENGINE (PART 1) IMPLEMENTED 2026-12-08 (PR TBD, CivEngine only — no UI, CHANGELOG
  only; the WSPR Receive window + User Manual chapter are PART 2, the macro/two-radio engine/UI split
  pattern). Decodes WSPR off the USB audio, the receive mirror of the already-shipped WSPR TRANSMIT
  (WsprEncoder/WsprModulator/WsprProfile). At K=32 constraint length a Viterbi decoder is impossible
  (2^31 states), so WSPR uses a FANO SEQUENTIAL DECODER. NEVER-GUESS GROUNDING: fano() ported VERBATIM
  from Phil Karn KA9Q / Joe Taylor K1JT fano.c + fano.h (the GPL wsprd decoder as carried in
  TLeconte/multi-wspr — the SAME source the encoder was grounded on; this project is GPLv3 so the port
  is license-compatible) — node book-keeping, forward/back threshold search, the "both polys odd ⇒
  branches are complementary pairs (1-branch = 3^lsym)" shortcut, the 31-bit zero-tail region (tail
  nodes take only the 0-branch), and the Layland-Lushbaugh polys 0xF2D05351/0xE4613C47 (identical to
  the encoder). Message unpack (WsprMessageUnpack) reverses the encoder's bit layout for N(28)/M(22)
  then the base-arithmetic pack — grounded on wsprd unpackcall/unpackgrid AND re-derived from this
  project's own verified pack formula (two independent ways). DSP (WsprReceiver): pr3 sync search over
  time(dt)+audio-frequency(df) (coarse grid → fine refine), 4-FSK Goertzel soft demod (known sync bit
  per symbol → 0-255 code-bit confidence), de-interleave (inverse of the encoder's bit-reversal perm),
  Fano, unpack, then a RE-ENCODE confidence gate (WSPR has no CRC — reject if >half the channel symbols
  disagree, so pure noise can't false-decode). The metric table is a standard soft LLR (a design
  parameter, validated empirically, not a wire constant). VERIFICATION: round-trips our own
  WSJT-X-verified encoder/modulator back to the exact message — clean (0 symbol errors) at 44.1k/48k,
  with a frequency offset, with a time offset, through moderate added noise, and pure noise returns no
  decode. 15 new tests (FEC-only ideal-soft decode isolating Fano+unpack, pure unpack vectors, and the
  audio round-trips); suite green; 0-warning; no new NuGet. PERF NOTE: the sync search runs direct
  Goertzel at the native rate (heavy, runs once per 2-min window); decimating to ~375 Hz baseband (the
  wsprd approach) is the planned speed-up, DEFERRED until real off-air WSPR is confirmed so the decoder
  core is validated before its DSP is optimized (same discipline as the HF-APRS DPLL). HONEST LIMITATION:
  spec-correct + self-verified, but a real over-the-air WSPRnet-confirmed decode is the final check
  (hardware session); plain callsigns only (type-2/3 hashed/compound out of scope, matching the encoder).
  WSPR RECEIVE — UI (PART 2) IMPLEMENTED 2026-12-08 (PR TBD). WsprReceiveService (Services, consumes only
  IAudioCapture — receive-only, never touches the Transceiver): even-UTC-minute-aligned collector — waits
  for the boundary (chunk-granularity, within the decoder's dt search), gathers one transmission + ~4 s
  margin, then runs WsprReceiver.Decode OFF the capture thread (Interlocked single-decode guard) and raises
  SpotDecoded; resilient, never throws to the capture thread; public DecodeWindow(float[]) is the testable
  seam the live path calls. WsprReceiveViewModel + WsprReceiveWindow ("WSPR Receive" in the DECODE & KEYER
  menu, next to WSPR Transmit): Start/Stop/Clear + Open-wsprnet.org + an Audio-tone(Hz) NumericUpDown
  (reuses AppSettings.WsprBaseToneHz), a newest-first spot list (UTC/Call/Grid/Power/SNR/Freq via
  ItemsControl+DataTemplate per the house tabular rule) with a per-row Map button (OpenStreetMap at the
  grid via MaidenheadLocator.ToLatLon), and a status line. 1 new service test (DecodeWindow decodes a known
  transmission + raises the spot); suite green; 0-warning; no new NuGet. User Manual new ch.4105 (full
  depth, slotted after the WSPR Transmit ch.4100 by gap-numbering; the TX chapter's "receive is a planned
  later addition" lines updated to point at it). Same even-minute-alignment refinement + real-hardware
  decode remain for the on-air session. This COMPLETES wrap-up feature #3 (WSPR receive).

## Winlink Integration — "One Roof" (IN PROGRESS, started 2026-12-07; design PR #78)
The "big section" after Wave 3: bring Winlink (radio email + ICS/Winlink forms) inside IcomRigControl
by bundling **Pat** (MIT, Go) as a helper process — "Pat is the engine, IcomRigControl is the cockpit."
Full design in `docs/internal/planning/WINLINK_INTEGRATION_DESIGN.md` (approved 2026-12-07; pinned Pat
**v1.1.0**). Transports, operator-selected (never silent auto-switch): **Pactor** (SCS modem, primary,
cross-platform) ▸ **VARA HF/FM** (Windows-only fallback, owns the PC sound card → WinlinkService must
release our audio features during a VARA session) ▸ **Telnet** (last resort). CAT/frequency goes
through the already-shipped **Rig Server (rigctld :4532)**, so TX-Inhibit + the SWR guard stay in force
when PTT is keyed via CAT. We do NOT reimplement the Winlink protocol and do NOT bundle VARA or the
Winlink forms (Pat downloads the official Standard Templates at runtime, same as Winlink Express).
Build sequence (Rule #1, each its own PR): (1) DONE — WinlinkService + pure PatConfigWriter; (2) transport
selection + fallback + platform gating + VARA sound-card release; (3) Winlink UI (native transport/session/
status panel; "Compose form" opens Pat's web GUI in the built-in browser pane); (4) Companion Programs
"Point Pat at IcomRigControl" button + User Manual Winlink chapter; (5) packaging/CI bundle the per-platform
`pat` binary.
- STEP 1 DONE 2026-12-07 (PR #90, engine only — no user surface): `PatConfigWriter` (Services, PURE/tested)
  — JSON parse→merge→reserialize of Pat's `config.json` that sets identity (`mycall`/`locator`, a 6-char
  locator REQUIRED by Pat 1.1.0 so a short/blank one is NOT written), `http_addr`, the `hamlib_rigs` entry
  pointed at our Rig Server (`{network:tcp, address:localhost:4532}`), and the one chosen transport's modem
  block (`pactor` engine serial/ptb + `pactor_ptb`, `varahf`/`varafm` addr/rig/ptt_ctrl/bandwidth-omitempty,
  telnet needs none) — preserving EVERY key it doesn't own (load-then-modify; a hand-tuned
  `custom_init_script` survives) and REFUSING to clobber an existing non-JSON file; atomic write + timestamped
  backup like WsjtxConfigurator; `DefaultConfigPath()` targets Pat 1.1.0's XDG location
  (`%LOCALAPPDATA%\pat\config.json` / `~/.config/pat/` / `~/Library/Application Support/pat/`; Pat auto-migrates
  legacy `~/.wl2k`). `WinlinkService` — launches/supervises `pat --config <path> http`, resilient HTTP client
  with `ParseStatus` (PURE) + `GetStatusAsync`/`IsApiReachableAsync` (null on down/absent Pat, never throws).
  EVERY Pat field name/value GROUNDED on Pat v1.1.0 source (`cfg/config.go`, `cfg/pactor_engine.go`
  serial/ptb, `cfg/locator.go` = plain string, `internal/directories/directories.go` = XDG, `api/types/types.go`
  Status), not assumed. 20 tests (PatConfigWriter 10 + status parse 8 + a real-HttpListener status fetch 2 in
  the SerialIo collection). 0-warning; NO new NuGet (System.Text.Json + System.Net.Http, both BCL). [[winlink-integration]]
- STEP 2 DONE 2026-12-07 (PR #91, engine only — no user surface): transport policy + platform gating + the
  VARA sound-card handover, all PURE/tested. New `WinlinkTransports` (Services): `PreferenceOrder` =
  Pactor ▸ VaraHf ▸ VaraFm ▸ Telnet; `IsWindowsOnly`/`UsesSoundCard` (both = the two VARA transports);
  `Available(isWindows)` filters the VARA options out entirely off Windows (UI never offers an unrunnable
  path); `Next(current, isWindows)` steps down the platform-filtered list and WRAPS, and an unknown/
  unavailable current (e.g. VARA selected then moved to Linux) restarts at the top; `CheckReadiness(transport,
  isWindows, TransportPrerequisites{ScsSerialPortPresent,VaraRunning,InternetReachable})` → `TransportReadiness
  (Ready, plain-language Message)` — the UI supplies the real-world facts, the policy over them is pure;
  `ShouldReleaseSoundCard(transport, patConnected)` = `UsesSoundCard && connected` (Pactor/Telnet never release).
  NEVER a silent auto-switch — selection is manual; "try next fallback" is an explicit operator action this
  just computes the target for (per the design doc). `WinlinkService` gained the arbitration state machine:
  `SelectedTransport` (manual), `SoundCardInUse`, `event SoundCardInUseChanged`, and `NotifyStatus(PatStatus?)`
  (null = Pat gone = disconnected = resume); a private `ReevaluateSoundCard` raises the event ONLY on a real
  transition (release once on VARA-connect, resume once on disconnect; switching to VARA while already
  connected releases immediately). The UI (step 3) subscribes and stops/starts its own audio features. 21 new
  tests (17 WinlinkTransports policy + 4 service arbitration, all pure — no SerialIo tag needed); suite green;
  0-warning; NO new NuGet. [[winlink-integration]]
- STEP 3 DONE 2026-12-07 (PR #92, first user-visible surface): the Winlink window. New "Winlink" item in the
  dashboard REMOTE menu → WinlinkViewModel + WinlinkWindow (Layer 4 over the Layer-3 WinlinkService + the pure
  WinlinkTransports policy). Transport picker (ComboBox over WinlinkTransports.Available(OperatingSystem.
  IsWindows()) so VARA is simply absent off Windows), a Check button → ProbePrerequisites (best-effort/honest:
  SerialPorts.List() for Pactor, a VARA* process scan on Windows, NetworkInterface.GetIsNetworkAvailable() for
  Telnet) → WinlinkTransports.CheckReadiness → green/red reason line (new WinlinkGoodBadBrushConverter, true=
  green/false=red IBrush — dedicated, NOT the PTT-semantics BoolToColorConverter which is red-for-true and
  returns Color not brush); Pactor serial port+baud boxes (visible only for Pactor); Pat-program path box;
  Start (PatConfigWriter.Configure(DefaultConfigPath, input built from MyCallsign/MyGrid + Rig Server port +
  selected transport) then WinlinkService.StartPat), Stop, and "Open Winlink (compose & forms)" (Process.Start
  the Pat web URL in the default browser — the design's "Pat's own web GUI" path; the in-app browser pane is a
  dev/Claude-testing notion, the shipped app opens the system browser like the aprs.fi/OpenStreetMap links). A
  2s DispatcherTimer polls GetStatusAsync → connection dot + status line AND feeds NotifyStatus so the step-2
  sound-card arbitration drives a red VARA banner. New dedicated WinlinkTransportNameConverter for the picker.
  AppSettings: WinlinkTransport/WinlinkHttpPort/WinlinkPactorPort/WinlinkPactorBaud/WinlinkVaraAddr/
  WinlinkVaraBandwidth (load-then-modify); identity reuses MyCallsign/MyGrid, exe reuses PatPath, CAT uses
  RigServerPort. User Manual new ch. 7025-winlink.json (Part 7 Remote & Networking, after Companion Programs;
  gap-numbered so nothing renumbers; 7020's forward-ref updated, one-line edit). 0-warning; NO new NuGet.
  HONEST SCOPE: the sound-card banner TELLS the operator to stand audio features down — it does not yet auto-
  tear-down every audio window (a central capture coordinator is the follow-up); Watermark→PlaceholderText to
  stay 0-warning. REMAINING for Winlink: step 4 (Companion Programs "Point Pat at IcomRigControl" button +
  Digital Modes guide note), step 5 (bundle the per-platform pat binary in packaging/CI). [[winlink-integration]]
- STEP 4 DONE 2026-12-07 (PR #93): the Companion Programs "Point Pat at IcomRigControl" button + the Digital
  Modes guide note. CompanionProgramRow gained CanConfigurePat (Pat only, mirroring CanAutoConfigure for
  WSJT-X); CompanionLauncherViewModel.PointPatAtRigServer() builds a PatConfigInput from settings (MyCallsign/
  MyGrid, RigctldAddress=localhost:RigServerPort, Transport parsed from WinlinkTransport, Pactor/VARA fields,
  HttpAddr from WinlinkHttpPort) and calls PatConfigWriter.Configure(DefaultConfigPath,…) — same load-then-
  modify writer the Winlink window uses, so the two can't drift; status reports Written/NoChange/InvalidJson.
  A "Point Pat at IcomRigControl" button (IsVisible=CanConfigurePat) added to CompanionLauncherWindow beside
  the WSJT-X one; the Pat row's guidance text rewritten to describe it + point at the Winlink window for a full
  session. Digital Modes guide ch.09 (FT8/Rig Server) gained a one-callout "See also: Winlink" note + an
  in_this_chapter entry — inserted as single-line blocks matching the file's hand-compact style (NOT a json.dump
  round-trip, which reflowed the whole file — reverted and done surgically per the topical-grouping rule). No
  new tests (UI + a one-line config call over the step-1 writer that's already tested); 0-warning; NO new NuGet.
  Regenerated the Digital Modes guide + Changelog artifacts. REMAINING for Winlink: step 5 (bundle the per-
  platform pat binary in packaging/CI). [[winlink-integration]]
- STEP 5 DONE 2026-12-07 (PR #94, FINAL — the Pat engine now ships inside the installers): no more separate
  Pat download. New `scripts/fetch-pat.sh <rid> <dest>` downloads the pinned Pat v1.1.0 release asset for the
  rid, SHA-256-verifies it against a HARDCODED hash (taken from the real v1.1.0 assets via
  `gh release view v1.1.0 --repo la5nta/pat` + `sha256sum`, NOT guessed — win-x64→windows_i386.zip
  b5854b1…, linux-x64→linux_amd64.tar.gz 0154a38…, linux-arm64→linux_arm64.tar.gz c41f443…,
  osx-x64→darwin_amd64.pkg 2e91cbc…), extracts the `pat`/`pat.exe` binary, and stages it at `<dest>/pat/`.
  APPLE SILICON: Pat publishes no native arm64 build, but Pat is Go and open-source, so osx-arm64 BUILDS A
  NATIVE arm64 binary from the pinned source tag via `go install github.com/la5nta/pat@v1.1.0`
  (GOOS=darwin GOARCH=arm64) — Go's module checksum database verifies the source, so it's a trustworthy
  supply chain without a pinned binary hash; falls back to the Intel .pkg binary + a Rosetta note if Go is
  absent. NEVER fails the packaging build — a download/checksum/extract failure stages an INSTALL-PAT.txt
  how-to and exits 0; a tampered asset fails the SHA check and is NOT staged. LICENSE COMPLIANCE (user
  confirmed 2026-12-07 — building from source changes nothing: Pat stays MIT, our code stays GPLv3, Pat runs
  as a SEPARATE PROCESS so no linking/interaction): `stage_license()` fetches Pat's full MIT LICENSE text from
  the v1.1.0 tag into `PAT-LICENSE.txt` beside the binary (MIT requires shipping the license + copyright), and
  Pat is credited in User Manual ch.9060 (Licenses & Credits). App side: `PatConfigWriter.BundledPatPath()`
  returns `<AppContext.BaseDirectory>/pat/pat(.exe)` if present else null; WinlinkViewModel + the Companion
  Programs Pat row default their Pat path to it (still overridable). Wiring: `release.yml` build job gained a
  "Bundle the Pat engine" step (+ `actions/setup-go@v5` gated on rid==osx-arm64, in both the build and
  installer-macos jobs); all three installer scripts (make-windows-installer.ps1, make-linux-packages.sh,
  make-macos-app.sh) call fetch-pat after their `dotnet publish` so NSIS `File /r` / `cp -R` ship the pat/
  folder. Tested fetch-pat locally for linux-arm64 (correct aarch64 ELF + full MIT text) and win-x64 (PE32
  i386). 0-warning build; NO new NuGet. User Manual ch.9060 + CHANGELOG. This COMPLETES the Winlink
  integration (steps 1-5: engine config → transport policy → Winlink window → Companion button → bundling).
  [[winlink-integration]]
- macOS HOMEBREW FALLBACK NOTE 2026-12-08: prompted by a ham-group thread (relayed by the user) noting
  Pat's own GitHub releases have NO simple Mac installer (Intel .pkg only, no Apple Silicon build), and
  Pat's author publishes a Homebrew tap as the easy Mac path. Our bundling is unaffected — Pat still ships
  INSIDE the installer on every platform, so users don't run brew — but the manual-install FALLBACK docs
  were made Mac-aware and corrected for the bundling: fetch-pat.sh's INSTALL-PAT.txt (shown only when
  bundling fails) and the osx-arm64 README now recommend `brew install la5nta/tap/pat` (a NATIVE Apple
  Silicon binary) over the Intel-under-Rosetta note; and the User Manual Winlink chapter (7025), which
  still wrongly said "IcomRigControl does not include Pat — download it," was corrected to "Pat usually
  comes bundled; the Pat-path box is pre-filled," with the Homebrew one-liner as the Mac fallback (callout,
  field description, startup step, and troubleshooting row). Docs-only + the one shell script; no code,
  no new NuGet. [[winlink-integration]]

## Possible Future Features (backlog — NOT scheduled, do not build without an explicit go)
- ROTATOR CONTROL: antenna rotator az/el control (Yaesu GS-232 / Hy-Gain protocol over serial, or
  delegate to Hamlib rotctld). From the user's original brainstorm list; deliberately parked here
  2026-08-15 (user: "put on the possible future list"). Apply the same testability principle as the
  radios — only build/claim support for a rotator/protocol that can be tested against real hardware.
  REVISITED 2026-12-05 (user asked, during satellite work, how hard automatic az/el tracking of a LEO
  satellite would be so they don't hand-aim the Yagi): architecturally LOW risk and the groundwork is
  now DONE — the satellite orbital core ([[satellite-tracking]]) already computes the az/el the rotator
  needs, so this is "feed those angles to a controller a few times a second through the pass." The clean,
  testable path is a Hamlib NET rotctld bridge (the rotator sibling of the rigctld server we shipped —
  loopback-testable like it was), with the direct-serial GS-232 path flagged UNVERIFIED until a real
  rotator is on the bench (user may not own one yet). Elevation capability is required (LEO birds go
  overhead — azimuth-only TV rotators won't do). CONFIRMED PARKED AS A FUTURE PROJECT 2026-12-05 (user,
  after the satellite world map merged: "put the rotor control as a future project"): all the satellite
  groundwork it builds on has now landed (orbital core #49, catalog/window/Doppler #50, world map #51),
  so this is ready to pick up whenever the user gives the go — but it is NOT scheduled and needs an
  explicit go before building.
- IC-705 CAT OVER BLUETOOTH — CONSIDERED AND DROPPED 2026-08-15 (user: "drop the bluetooth idea").
  Rationale: little real advantage in this app's setup — the audio-dependent features (RX-audio
  streaming, CW/RTTY decode, APRS, remote audio) all need the USB sound card, and once USB is connected
  it already carries CAT, so BT CAT is redundant; for wireless, the Wi-Fi web remote beats BT on range
  and also carries scope+audio. Do NOT re-propose without a new, deliberate reason. NOTE: the Settings
  serial-port PICKER (AutoCompleteBox over SerialPorts.List() + Refresh) that came out of this stays —
  it's a general USB port-selection UX win, not a Bluetooth feature.
- (ICS-205 import into memory channels — now IMPLEMENTED 2026-12-02; see "ICS-205 IMPORT
  (memory channels)" in the feature entries above. TX frequency + CTCSS tone writing is now
  IMPLEMENTED 2026-12-02 (1B 00/01 tones, 16 42/43 on-off, 0F split, 25 01 TX VFO — bytes
  verified against the IC-705 CI-V PDF); remaining: confirm these live edits persist into the
  memory on a real IC-705.)
- VHF/UHF APRS ON THE IC-705 — DECIDED 2026-12-02: DO NOT BUILD HERE; keep the band-split.
  The IC-705 covers 2m (144 MHz) and 70cm (430/440 MHz), so it COULD do VHF/UHF APRS, and
  the user surfaced that 2026-12-02 (the APRS RX/TX pipeline is baud-parameterized — AfskProfile
  .Hf300Baud exists — so a Vhf1200Baud/Bell-202 profile would technically let the existing
  beacon/receive/messaging code work on 2m/70cm). The user CONFIRMED the decision: VHF/UHF APRS
  stays with APRS-Command (KE4CON's companion VHF/UHF APRS client), IcomRigControl stays HF-only.
  This preserves the deliberate Phase 10 band-split (HF APRS here; VHF/UHF full APRS ->
  APRS-Command) and avoids duplicating APRS-Command's map/igate/digipeat/APRS-IS for no benefit.
  DOCUMENTED for the user in User Manual chapter 24 ("VHF/UHF APRS and the IC-705 (Use
  APRS-Command)" section: what APRS-Command does, GPL v3, how to obtain it at
  github.com/KE4CON/APRS-Command, and coexistence on one 705 via TX-inhibit + a CI-V splitter).
  Do NOT re-propose building VHF/UHF APRS here without a new, deliberate reversal by the user.
- PSK31 (in-app decode + keyboard transmit) — IMPLEMENTED 2026-12-04. Promoted off this backlog and
  built; see the "PSK31 (in-app decode + keyboard transmit)" feature entry under Feature Priorities for
  the full implementation. (Was: BPSK at 31.25 baud + varicode, decoded/transmitted from RX/TX audio like
  the CW/RTTY readers, radio-agnostic via the USB sound card; surfaced 2026-12-03 from the Xiegu G7250
  firmware prompt.) The baud-parameterized engine makes PSK63/PSK125 (+QPSK) the cheap next step.
- SSTV (Slow-Scan Television — image over audio) — TRANSMIT IMPLEMENTED 2026-12-05 (promoted off
  this backlog during the "do everything except rotator" build; user chose "Transmit first" + "the
  common set" of modes via AskUserQuestion). Sends a still picture over the air as SSTV tones,
  radio-agnostic (7300/MK2/705), USB sound card, no external software/modem, no new NuGet. Three
  modes, the common HF set: Martin M1 (VIS 44, 320×256, ~114 s), Scottie S1 (VIS 60, 320×256,
  ~110 s), Robot 36 (VIS 8, 320×240, ~36 s). CivEngine DSP: SstvColor (1500 Hz black..2300 Hz white,
  3.1372549 Hz/byte; RGB and YCrCb Y/R-Y/B-Y conversions), SstvImage (24-bit RGB buffer), SstvMode
  (per-mode VIS/size/element timeline — sync 1200, porch/sep 1500, Robot 36's 1900/2300 chroma
  separators), SstvModulator (VIS header + per-pixel scans → continuous-phase cosine; Robot 36
  chroma averaged over the even/odd line pair), SstvDemodulator (KNOWN-TIMING decode half of the
  round-trip test — walks the same element timeline; per-pixel frequency via the classic 3-point
  linear-prediction estimator, chosen because a mix-and-differentiate discriminator had a self-
  image/DC bias on Robot 36's ~6-sample chroma pixels). UI: SstvImageLoader (Avalonia Bitmap decode
  → RenderTargetBitmap fit+letterbox on black → CopyPixels BGRA→RGB; + ToPreviewBitmap so the preview
  shows exactly what transmits), SstvTransmitViewModel (mode picker persisted as
  AppSettings.SstvModeName, image pick+preview, Send via AudioTransmitter so TransmitInhibited + SWR
  guard gate keying, TxDriveGain applied), SstvTransmitWindow + "SSTV Transmit" button in the DECODE
  & KEYER group. GROUNDED VERBATIM (never-guess) on JL Barber N7CXI "Proposal for SSTV Mode
  Specifications" (Dayton 2000) — timings/VIS/color all from the spec (fetched via a DARC mirror of
  the Dayton paper; barberdsp.com was unreachable). INDEPENDENT second check: a test asserts each
  mode's rendered body duration against the spec's OWN published transmission times (Martin 114.3 s /
  Scottie 109.6 s / Robot 36 36.0 s), plus solid-color round-trips and a Martin horizontal-gradient
  test that proves left-to-right scan order. 20 tests; suite 933 green; 0-warning. User Manual ch.22.
  HONEST LIMITATION: transmit only — off-air RECEIVE (scrolling image display + leader/VIS sync +
  per-line resync) is a deliberately separate later phase (the known-timing demod core is already
  here for it); three modes only; and the tones are byte-correct to the spec + self-decode but a
  real over-the-air SSTV-program receive is the final confirmation (hardware session).
- RTTY CONTESTING ergonomics — IMPLEMENTED 2026-12-05 (promoted off this backlog during the
  "do everything except rotator" build). The DSP was already DONE (RTTY RX/TX + RTTY Auto + the
  contest-logging/scoring infrastructure); this added the operating aids ON TOP, all in the QSO
  Logger's Contest Mode. (1) LIVE dupe + new-multiplier banner that updates as the call + received
  exchange are typed (red DUPE / gold ★ new-mult / green new-station); the new-mult test reuses the
  EXACT scorer via two new PUBLIC helpers on ContestScoreCalculator — ScopedMultiplierKeys(contest,
  qso) (refactored out of the private MultiplierKeys+ScopeKey, so CalculateScore and the live check
  can never drift) and WouldBeNewMultiplier(contest, existing, prospective). (2) SUPER-CHECK-PARTIAL
  (new pure SuperCheckPartial.Match — exact→begins-with→contains, shorter-first, dedup, ≥2 chars):
  candidates = own-log calls ∪ an optional MASTER.SCP list; new MasterScpStore (Parse/Import/cache/
  best-effort DownloadLatestAsync, mirrors CtyService; supercheckpartial.com, Import primary +
  download-by-hand fallback). (3) F1-F8 FUNCTION-KEY MACROS (new pure ContestMacroExpander; bracketed
  placeholders [MYCALL] [CALL] [RST] [SERIAL](0-padded 3) [NR] [EXCH] [NAME]; unknown placeholder left
  visible, never blanked) — click a key to expand against the live QSO + copy to clipboard (window
  code-behind via IClipboard.SetTextAsync, Avalonia.Input.Platform) to paste into the RTTY TX box;
  macros persist in AppSettings.ContestMacros. Also added AppSettings.MyCallsign + MasterScpPath
  (load-then-modify) and a Callsign box in Settings → My Station (feeds [MYCALL]; falls back to
  AprsCallsign/DxClusterLoginCall if blank). QsoLoggerViewModel ctor gained an OPTIONAL SettingsService
  param (backward-compatible; existing tests/callers unaffected) so macro/SCP edits persist. New
  dedicated ContestLiveStatusBrushConverter (IMultiValueConverter, [IsDupe,IsNewMult]→brush). STORAGE
  UNCHANGED — contest QSOs still write through to the ADIF session log; these are operating aids, not a
  new store (answered a user question 2026-12-05: the log is plain-text ADIF in Documents\IcomRigControl\
  Logs\, one write-through qsolog_<ts>.adi per session, NOT a database; the in-app view is per-session,
  the durable history is the pile of .adi files; transfer to HRD = Export ADIF → HRD import; the HRD
  bridge is read-only the other way). 17 tests; suite 898 green; 0-warning; NO new NuGet. User Manual
  §7.3. HONEST LIMITATION: band/mode for the live dupe/mult check come from the most-recent logged QSO
  (best-effort, same basis as the pre-existing log-time dupe check).
- AUTO-DRIVE / ALC CALIBRATION (for digital modes) — IMPLEMENTED 2026-12-04 (user asked
  "is there a way to set the ALC automatically for digital modes", approved adding it after the
  control panel landed). CLARIFICATION (never-guess): ALC is a READ-ONLY meter (CI-V 15 13),
  NOT a settable control — you cannot "set the ALC". What this feature does is auto-calibrate
  TRANSMIT DRIVE so the measured ALC sits at the digital target (near zero / just flickering;
  more than that = overdrive/splatter). Closed loop: key a steady calibration tone (through the
  TransmitInhibited + SWR guard; best into a dummy load, with the user's OK since it keys), read
  ALC (15 13), lower drive until ALC hits the target, remember that level. THE DRIVE KNOB IS OUR
  OWN PC TX-AUDIO AMPLITUDE (the AudioTransmitter path that all in-app digital modes use) — so
  this needs NO radio-menu write; optionally also trim RF power (14 0A). PLACEMENT (user decision
  2026-12-04: "both"): a button in the digital-mode windows (CW/RTTY/PSK/MT63/Feld-Hell) AND in
  the new control panel. CAVEAT: the ALC meter's absolute scaling is the pre-existing
  meter-accuracy item (MeterDecoder.DecodePercent uses /255 but ALC maxes ~120 per the IC-705
  reference) — the loop only needs "near zero vs. moving", so it works regardless, but fix the
  scaling when the control panel's read-back lands. See [[auto-drive-alc]].
  PART 1 DONE 2026-12-04 (engine, no UI, no behavior change): AudioTransmitter.Gain (0-1, scales
  the generated audio before play; 1.0 = unchanged) persisted as AppSettings.TxDriveGain;
  AutoDriveCalibrator (Services) — SearchAsync binary-searches the drive gain for the highest
  value whose ALC is still at the clean target, with the "transmit tone at gain g → peak ALC"
  step INJECTED so the search is deterministic + unit-tested; CreateToneAlcProbe is the real glue
  (keys via AudioTransmitter, reads Transceiver.AlcLevel off the meter poll, refuses when
  TransmitInhibited since a non-transmitting radio reads ~0 ALC and would look falsely clean);
  GenerateTone helper. Reports Converged/FloorReached/Inhibited/Aborted; caps keyings. 11 tests,
  suite 730. PART 2 DONE 2026-12-04 (UI): AutoDriveViewModel + AutoDriveWindow — a keys-the-radio
  warning (use a dummy load), Start (runs the probe loop with live per-step status), Cancel, and
  Reset-to-100%; on success persists AppSettings.TxDriveGain (load-then-modify) and reports
  Converged/FloorReached/Inhibited/Aborted; refuses when TransmitInhibited. Entry points BOTH:
  a "Calibrate Drive (ALC)…" button in the control panel's Transmit section AND in each
  digital-mode window (RTTY/PSK/MT63/Feld-Hell). Each mode's transmit now sets
  _transmitter.Gain = TxDriveGain just before sending, so the saved drive applies live (CW is
  CI-V keyer, no audio drive). Suite 730, no new deps. User Manual §2.9 + new §2.9.1. REMAINING:
  confirm the target ALC + tone params (1500 Hz / 1.2 s, target 0.05 ±0.03) against a real IC-705
  in the hardware session; wire the optional RF-power (14 0A) trim only if drive-only proves
  insufficient.
- NCDXF BEACON PROPAGATION MAP — IMPLEMENTED 2026-12-05 (the "table now, map later" follow-up to
  the beacon monitor; built during the "do everything except rotator" backlog push). A "🗺 World
  map" button in the Beacons window opens NcdxfMapWindow: the 18 IBP stations drawn at their real
  locations on a flat equirectangular world map, each dot colored by the best signal heard this
  session (green/amber/red/gray — same traffic-light as the table), the beacon transmitting now on
  the tuned band ringed white + labeled (roves every 10 s), operator's station a red diamond.
  RECEIVE-ONLY (draws, never tunes/keys). Reuses the satellite map's coastline + projection, now
  factored into a shared WorldMapProjection (ONE coastline parser for both maps — refactored
  WorldMapControl onto it too). Beacon coords GROUNDED not guessed: each NcdxfBeacon now carries its
  published Maidenhead grid (from the IBP station list), decoded by a new pure MaidenheadLocator
  (grid→lat/lon), VERIFIED against the Wikipedia worked example (Munich 48°08′N 11°36′E ⇒ JN58td ⇒
  ≈48.146°N,11.625°E). Custom control follows the in-place-collection repaint rule (repaints on
  CollectionChanged + each row's PropertyChanged, hooked/unhooked on attach/detach). The map window
  carries the same plain-language explanation in a "What this map shows" panel AND the User Manual
  (§18.6) explains it in full — both per the user's request. 15 tests; suite 913 green; 0-warning;
  NO new NuGet. This is a deliberate, documented exception to the no-in-app-map stance (like the
  satellite map), for propagation where "which part of the world is open" is the whole point.
- MULTI-MANUFACTURER / OTHER-RADIO SUPPORT (Yaesu, Kenwood, Elecraft, non-scope Icoms, etc.) —
  CONSIDERED AND PARKED 2026-12-05 (user asked "how hard would it be to add other radios?"; user:
  "we won't be doing it now, but let's not forget it … so we have a record"). NOT scheduled; needs
  an explicit go, and must obey the testability principle (only claim support for a radio that can
  be tested on real hardware). Effort by tier: (1) Another SCOPE-CLASS Icom (IC-7610 / IC-9700 /
  IC-7851) = EASY — same CI-V command/sub-command set incl. the scope commands; work is just the
  CI-V address + byte-for-byte meter-scaling verification + scope-format check (same never-guess gate
  as the IC-705). (2) A NON-scope Icom (IC-7100 / IC-718) = EASY to control but NO waterfall (no
  spectrum stream), so the app's headline feature is absent. (3) Yaesu / Kenwood / Elecraft via
  HAMLIB = MODERATE and the RIGHT path (matches the existing "delegate the generic tier to Hamlib,
  don't hand-code untested CAT" decision): introduce an IRig interface seam (today's Transceiver
  becomes IcomCivRig; add a HamlibRig that is a rigctld CLIENT — the mirror of the rigctld SERVER we
  already ship), after which each Hamlib-supported radio is ~free. The layered architecture keeps
  this bounded (the UI/Services would bind to IRig, not the concrete Transceiver). (4) Hand-coding
  native Yaesu/Kenwood CAT ourselves = HARD and explicitly DISCOURAGED (unverifiable breadth, the
  opposite of this project's honesty discipline). KEY CAVEAT that changes the product's character:
  the headline SDR WATERFALL exists only on the scope-class Icoms (CI-V scope commands); most Yaesu/
  Kenwood HF rigs don't stream a panadapter and Hamlib doesn't carry one, so a Hamlib tier gives
  control-only (freq/mode/PTT/basic S-meter) with NO waterfall/Band-DVR/click-to-tune on those
  radios — it would be clearly marked "control only, no scope," sitting BESIDE the three fully-tested,
  full-waterfall Icoms, never replacing them. See [[multiradio-future]].
- RECORD REAL SCOPE -> REPLAY IN DEMO MODE — user idea 2026-12-08 (while reviewing the demo
  waterfall's realism): instead of the synthetic signal generator, capture a minute of the user's
  OWN radio's live scope sweeps to a file and loop-replay it in demo mode, so the no-hardware demo
  is genuinely his real band (authentic + fully owned/licensable — the right version of "use a real
  recording", since an SSB AUDIO clip is the wrong data type: the waterfall is whole-band RF scope
  data, not one signal's 2.4 kHz audio). Groundwork exists: ScopeRecorder already keeps scope sweeps
  in memory for the Band-DVR waterfall rewind; this extends it to save-to-file + replay-in-demo. Keep
  the synthetic generator as the always-available fallback. NOT scheduled — do during/after the
  hardware session when a real capture can be made; needs an explicit go.
- V2/V3 FEATURE WISH-LIST (brainstormed + user-approved for recording 2026-12-11 — "I like all
  of them"). All of these are future (v2/v3+), NOT scheduled, and need an explicit go before building;
  each obeys the project's locked rules (testability: only claim what the real three Icoms can verify;
  backup-of-record: AI/optional features never gate core logging; honesty labels on anything unconfirmed).
  - SELECTABLE TTS VOICES (female + accents) for Voice Announcements — today it uses the one default
    platform voice (computer-ish male). Add a Settings voice picker + "Test voice" preview + persisted
    AppSettings.VoiceName; each SpeechServiceFactory platform impl selects by name. Mostly OS voices
    already present: macOS `say -v` has many accents out of the box; Windows SAPI has David/Zira + accent
    packs the user adds once; Pi espeak is robotic (piper = a better-but-new dependency). Enumerate what's
    installed and offer it — don't hard-code a list; document the "depends on OS-installed voices" caveat.
    See [[multi-voice-tts-request]]. (User's originating request for this whole list.)
  - VOICE CONTROL (hands-free) — speech-in -> command parser -> radio action ("tune to 14.074", "log this
    contact", "what's my SWR", "start the beacon"). Whisper is already a dep (transcription), so STT exists;
    this adds a grammar/intent parser over the Transceiver + logger. Big for mobile/portable + accessibility,
    and rare in rig-control software. Natural partner to the multi-voice item.
  - AI "WHAT SHOULD I WORK NOW?" — fuse solar/propagation + live DX spots + the operator's own log needs
    into a plain-English recommendation ("20m open to EU; you still need Luxembourg, spotted on 14.021").
    Builds on SolarDataService + DX cluster + QsoLogger/AwardTracker already present.
  - NATURAL-LANGUAGE LOGBOOK — ask the log in English ("how many states on 20m CW?", "did I work Japan
    this year?"). Over this app's own log (+ HRD bridge). Needs an LLM (API key or local model), optional.
  - AI DECODE CLEANUP — repair garbled CW/RTTY/PSK text with a model, clearly marked "assisted" and NEVER
    overwriting the raw decode (honesty rule). Optional/offline-aware.
  - POTA/SOTA ACTIVATION MODE — self-spot, quick-log, dupe/hunter alerts, end-of-activation upload. Huge
    active community, perfect for the IC-705. (Already on the v1.0 wrap-up list [[v1-wrapup-plan]] — elevate.)
  - EMCOMM "MISSION" DASHBOARD — one incident view tying together Winlink, ICS forms, net-control check-ins,
    ICS-309, and a GO-KIT READINESS CHECK (audio device? serial? Pat? battery?). Consolidates the scattered
    field tools; squarely the app's EMCOMM soul. (Winlink/forms/net-control/ICS-309/go-kit pieces exist.)
  - BATTERY / POWER MANAGEMENT — runtime estimate, solar-in logging, low-power alerts (extends the 705
    battery window [[ic705-battery]]).
  - MULTI-OPERATOR / CLUB REMOTE — several people share one radio over the web remote with a request/queue
    + permissions. Turns the flagship remote into something a whole club adopts.
  - CHAT-BOT BRIDGE (Discord/Telegram) — spot alerts, "what's on the waterfall", remote status to a phone
    without the app open. The PushNotifier/DX-cluster plumbing generalizes to this.
  - PER-QSO AUDIO + SEARCHABLE TRANSCRIPTS — "who was that? rewind AND read it." Band DVR already records
    per-QSO audio; add transcription (Whisper dep already present) + search.
  - WATERFALL INTELLIGENCE — record->replay (the separate "record real scope -> replay in demo" item above),
    plus mode auto-ID from the trace and an RFI / noise-hunting view.
- (add other parked ideas here as they come up, with a one-line rationale.)
## NuGet Packages (list here BEFORE adding — see "What NOT to do")
- Avalonia 12.x (UI), CommunityToolkit.Mvvm (MVVM).
- Avalonia.Controls.ColorPicker 12.1.0 (UI) — the ColorView color wheel used in
  Settings for the optional custom Light-mode background color. Part of Avalonia
  itself (same version pin), so no new third-party dependency. Added 2026-12-03.
- NAudio 2.3.0 (Windows audio playback/capture).
- Microsoft.Data.Sqlite 10.0.10 + SQLitePCLRaw.lib.e_sqlite3 pinned 3.50.3+ (HRD bridge;
  CVE-2025-6965 pin — see below).
- Concentus 1.1.7 (Services) — pure-C# Opus codec for Phase 12 remote audio. Chosen
  specifically because it is fully managed (no native library), so it works on Windows,
  macOS, Linux, AND the Raspberry Pi/ARM64. Added 2026-08-15.
- PdfPig 0.1.9 (Services) — pure-managed (MIT) PDF reader, used by Ics205Importer to read a
  fillable ICS-205 PDF's AcroForm fields. Fully managed like Concentus, so it runs on the Pi.
  Added 2026-12-02 for the ICS-205 import feature.
- Whisper.net 1.9.1 + Whisper.net.Runtime 1.9.1 (Services) — offline speech-to-text for Wave 5c
  per-QSO transcription. Whisper.net is the managed wrapper; the CPU Runtime carries the native
  whisper.cpp libs and its NuGet page lists win/mac/linux incl. linux-arm64 + linux-arm, so it
  runs on the Pi (needs glibc >= 2.31 / libstdc++6, which Pi OS Bookworm has). Deliberately NOT
  Whisper.net.AllRuntimes (that drags in CUDA/Vulkan/CoreML/OpenVINO — x64-only GPU bloat we
  don't want). The ggml model is downloaded once to Documents/IcomRigControl/models (not bundled;
  best-effort + manual fallback, like cty.dat). Added 2026-12-08.
- MQTTnet 5.2.0.1603 (Services) — fully-managed MQTT client for the Wave 6 Home Assistant bridge.
  No native dependency, so it runs on Windows, macOS, Linux, AND the Raspberry Pi/ARM64 (confirmed
  restores on net10.0). Used by HomeAssistantMqttBridge to publish the radio's state + accept
  mode/PTT commands over MQTT. Added 2026-12-08.
## What NOT to do
- Do not implement features out of phase order without explicit instruction
- Do not add NuGet packages without listing them here first
- Do not put CI-V logic in ViewModels
- Do not put UI code in CivEngine or RigModel
- Do not use Thread.Sleep — use Task.Delay with CancellationToken
- Do not swallow exceptions silently — log and surface them
- Do not hardcode radio addresses — read from config
- Do not store credentials/tokens in plain text in source-controlled files
- Do not write to HRD Logbook's SQLite database without defensive schema checks
- Do not broadcast N1MM/WSJT-X/HRD UDP traffic to anything other than 127.0.0.1 or an
  explicitly user-configured LAN address
- Do not make any external integration a dependency that could prevent a QSO from being
  recorded in IcomRigControl's own local log
- Do not mark a phase COMPLETE without also updating the relevant `docs/<doc>/chapters/*.json`
  (or `docs/CHANGELOG.md`) and regenerating the published docs (`python docs/build_all.py`) in the
  same commit. Never hand-edit the generated docs, and never recreate the retired root `UserManual.md`
- Do not let any ICallsignLookupSource implementation throw an exception under any condition
- Do not reimplement ARRL's TQSL signing/certificate logic
- Do not remove the SQLitePCLRaw.lib.e_sqlite3 version pin without confirming the CVE is
  resolved upstream first
- Do not trust a large paste without verifying it landed correctly — check size/line
  count against expectation, not just a keyword search, and check both the start and end
  of the file
- Do not rely on manual VS Code editing for file changes on macOS — use terminal
  heredoc/sed instead
- Do not assume a prior session's file set is intact — run `dotnet build` at the start
  of any session
- Do not use Avalonia's CheckBox control — use ToggleButton instead
- Do not use Canvas + IValueConverter for evenly-spaced item layout
- Do not use a single-value IValueConverter to check a row against a ViewModel-level
  collection — use IMultiValueConverter + MultiBinding instead
- Do not bind a ToggleButton's IsChecked TwoWay when its Command also drives the same property
- Do not reuse another feature's button-text converter for a new toggle
- Do not write a ToggleButton's style block with only some of the three required selectors
- Do not introduce a new platform-specific service implementation without grepping the
  whole codebase for every construction site of the old one
- Do not use a single tight fixed delay for a test that relays through more than one
  background task or real socket — use a generous timeout with a clear failure message,
  or polling
- Do not begin a UI redesign pass without first getting the user's input
- Do not begin the Comprehensive User Manual project until the UI redesign question is resolved
- Do not downgrade Avalonia to 11.x without new evidence
- Do not run a CivTcpServer with a blank/empty auth token
- Do not assume Console.WriteLine output is visible in a WinExe-built app without AttachConsole
- Do not attempt Remote Audio (Phase 12) as a casual addition to existing Phase 9/10 code
  — plan it as its own dedicated phase, see "RS-BA1 Comparison and Planned Additions" above
## Radio Addresses
IC-7300: 0x94 (controller default: 0xE0)
IC-7300MK2: 0xB6 (controller default: 0xE0)
IC-705: 0xA4 (controller default: 0xE0) — implemented (first pass); meter scaling pending
  real-hardware verification, see IC-705 Support Research above
## Key References
- IC-7300MK2 CI-V Reference Guide: icomuk.co.uk/files/icom/PDF/productAdditionalFile/IC-7300MK2_ENG_CI-V_0.pdf
- IC-705 CI-V Reference: icomeurope.com/wp-content/uploads/2020/08/IC-705_ENG_CI-V_1_20200721.pdf
- RS-BA1 Version 2 product/compatibility page: icomamerica.com/lineup/options/RS-BA1_Version2/
- wfview source: github.com/wf-group/wfview
- ADIF spec: adif.org
- QRZ.com XML API: xml.qrz.com, spec at qrz.com/docs/xml/current_spec.html
- HamQTH XML API: hamqth.com/developers.php
- Callook.info API: callook.info/api_reference.php
- ARRL LoTW / TQSL: lotw.arrl.org
- HRD Logbook docs: support.hamradiodeluxe.com
- N1MM External UDP Messages docs: n1mmwp.hamdocs.com/appendices/external-udp-broadcasts/
- SQLitePCLRaw CVE tracking: github.com/dotnet/efcore/issues/38257,
  github.com/advisories/GHSA-2m69-gcr7-jv3q
- Avalonia 12 rendering bug tracking: github.com/AvaloniaUI/Avalonia/issues/20726
- APRS 1.0.1 spec: worked example !4903.50N/07201.75W- matched exactly in
  AprsPositionFormatterTests
- ARRL RTTY Roundup rules: contests.arrl.org/ContestRules/RTTY-RU-Rules.pdf
- macOS afplay reference: ss64.com/mac/afplay.html
- End-user documentation: generated from the per-chapter JSON pipeline under `docs/`
  (see "Generated Artifacts / Source-of-Truth Manifest"); published to `docs/published/`.
  The legacy root `UserManual.md` was retired 2026-12-06.
## Related Projects
- APRS-Command (formerly CrossPlatformAPRS, KE4CON): originally the intended Phase 10
  beacon target; Phase 10 was ultimately built as a self-contained pipeline within
  IcomRigControl instead.
- FieldCommand IMS (formerly EMMCOM Field Comms Server): a SEPARATE incident/net-management
  app. The old Phase 6 rig-status push integration was RETIRED 2026-08-15 (see Phase 6
  above) — the apps are deliberately kept separate.
- Ham Radio Deluxe: user's PRIMARY day-to-day logger — Phase 8e COMPLETE
- N1MM Logger+: Phase 8f COMPLETE
- WSJT-X: Phase 8f COMPLETE
- RS-BA1 (Icom's own remote control software): see comparison above — not a codebase we
  interact with, but a useful feature-parity reference point.
## Session Start Checklist
1. Read this file
2. Run `dotnet build` before making any changes to confirm the prior session's file set
   is genuinely intact
3. Confirm which Phase is active
4. Check that the layer being touched matches the Phase
5. Do not refactor other layers unless the current Phase explicitly requires it
6. When completing a phase this session, update the relevant `docs/<doc>/chapters/*.json`
   (or `docs/CHANGELOG.md`) AND regenerate the published docs with `python docs/build_all.py`
   in the same commit — the legacy root `UserManual.md` is retired; never recreate it
7. On Windows: scroll to bottom before copying large blocks; switch to File -> New File
   -> Save As if a same-tab paste doesn't verifiably take. On macOS: use terminal
   heredoc/sed for file writes, in SMALL chunks (large heredocs can also fail to paste
   completely) — see Coding Standards.
8. Never use CheckBox in new UI work — use ToggleButton
9. For evenly-spaced item layout, use ItemsControl + UniformGrid, not Canvas + converter
10. For per-row lookups against a ViewModel collection, use IMultiValueConverter + MultiBinding
11. For any new ToggleButton: dedicated text converter, IsChecked Mode=OneWay if a
    Command also drives the property, and the complete three-selector style set
12. Do not start the Comprehensive User Manual project until the UI redesign question is resolved
13. When adding or modifying a platform-specific service, grep the whole codebase for
    every construction site of the type being replaced
14. When verifying a large file wrote correctly, check size/line count against
    expectation and spot-check both the start and end — not just a keyword search
15. For tests relaying through multiple background tasks/real sockets, use generous
    timeouts with clear failure messages, or polling — not a single tight fixed delay
## Deployment Targets
Headless CI-V server (Phase 9): Raspberry Pi 4 or 5, 2GB minimum, 4GB comfortable —
runnable via `IcomRigControl.UI --headless-server`.
Full Avalonia UI + scope on Pi: Raspberry Pi 5, 8GB RAM.
Storage: 16-32GB microSD (A2 rated recommended).
## Supported Desktop Platforms (all four, via Avalonia 12)
Windows: primary development platform — VS Code + GitHub Desktop
macOS: fully supported secondary platform — Phase 10 audio COMPLETE here too, confirmed
live. VS Code manual editing has been observed unreliable — use terminal heredoc/sed
instead, in small chunks.
Linux desktop: full support
Raspberry Pi OS (Linux ARM64): Pi 5, 8GB
---

## Documentation & Installer Standards

These apply to **every** user-facing document (installation guide, user manual, programming guide, README) and **every** installer / setup script in this repo. Locked house standards.

### Audience & voice
- Assume a **lazy, non-technical reader**: does the least effort, won't read ahead, copy-pastes literally.
- **Plain, simple, layman's language**; short sentences. Detailed but easy to follow.
- **Spell out every step and click**; name the exact button/menu/field label. Say **what the reader will see** after each action.
- **Front-load a short "In a nutshell" / "Quick version" summary** at the top of each document and each chapter, so a skimmer still succeeds.
- **Define every acronym in full on first use** — e.g. "Application Programming Interface (API)" — then use the short form.
- **Never use a placeholder a reader might type literally** (e.g. `SERVER-IP`). Tell them to substitute their real value and give a concrete example.
- **Anticipate common errors** and say exactly what to do about each.
- **Length is not a concern — thoroughness is.** Never trade completeness for brevity.
- **American English spelling** (color, center, meters).

### User manuals — depth standard (the APRS-Command User Manual is the benchmark)
- Roughly **1,500–1,800 words and ~33 content blocks per chapter**.
- **Name every UI element exactly**; **tabulate every field / column / option** with a plain-language "what it means".
- Use sub-sections for variations/edge cases; **end every feature chapter with a Troubleshooting section** (symptom → fix).
- Include dedicated **reference chapters**: Troubleshooting & FAQ, Glossary, Keyboard Shortcuts, Menu/Navigation Reference (and Licenses & Credits where relevant).
- **Ground every step in the real application UI / source** — read the actual screens; never guess a label.

### Installation guides — standard (the OpenTrack Installation Guide is the model)
- Lead with a short **"In a nutshell"** summary of the whole install (download → run → answer prompts → done).
- **Spell out every click**, name exact buttons/menus, and say **what the reader will see** after each step.
- **Automate first:** the primary path is a **one-command setup script** with **interactive prompts** (Enter accepts each default); keep by-hand steps only as a clearly-marked fallback.
- Never use a literal placeholder (e.g. `SERVER-IP`) in a step — tell the reader to use their real value with a concrete example (`http://192.168.1.50:5035`).
- Remove tricks that cause failures (e.g. "drag the folder into the window" instead of typing a path); use the real folder/file names.
- Cover **every operating system** the product supports (e.g. Windows and macOS), each spelled out.
- End with a **Troubleshooting** section (symptom → fix) and a backups / keeping-it-running note where relevant.

### Programming guides — standard (the APRS-Command / OpenTrack Programming Guide is the model)
- A developer / maintainer book that explains **how AND why** the code works — plain enough for a curious non-programmer to follow, deep enough for a maintainer.
- Every section answers **What it does → Why it was built this way → How it works**.
- **Define jargon inline** with a "Jargon, in plain words" callout; open each chapter with a "What This Is / What It Is For" and a one-sentence-version callout; close with "Why It Matters / Design Takeaways" and a **maintainer's rule** callout.
- **Ground every claim in the real source** — read the actual files and quote exact code excerpts; never invent class names, methods, or paths.
- Built on the same per-chapter-JSON pipeline (Markdown is the living source of truth). No screenshots — it is a code book.

### Installers / setup
- **Automate as much as possible**: a **one-command setup script** with **interactive prompts** whose defaults are accepted by pressing **Enter**. The fewer chances to fail installing, the better.

### House doc pipeline
- Navy + gold python-docx house style (`style.py`). **Markdown is the living source of truth**; the styled `.docx` / PDF is generated from **per-chapter JSON** (`chapters/*.json` + a `build.py`) — the same pipeline as the APRS-Command manual and the OpenTrack guides.
- Each project ships three core documents: **Installation Guide, User Manual, Programming Guide.**
