# IcomRigControl — Build History

*Moved here VERBATIM from CLAUDE.md on 2026-12-12 (owner decision E; KE4CON Engineering Standard,
WORKFLOW §8: history that no longer guides decisions leaves CLAUDE.md). Nothing was reworded or dropped.
CLAUDE.md keeps a one-line status per entry, the rules still in force and the decision records. Before
changing a feature, read its entry here: it holds the design, the grounding sources and the test notes.*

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
  DECISION A (2026-12-12, Jim): the web remote ALWAYS requires a token (standard P9, fail closed).
  WebRemoteServer's constructor throws on a blank token; the window refuses Start with an empty box and
  offers "New token" (WebRemoteServer.GenerateToken: 3×4 characters, no 0/O/1/l/I, ~59 bits); the
  headless --webport needs --webtoken (or --token) and otherwise prints a suggested token and exits.
  Before this, a blank token meant "monitor and tune, no transmit". Tests: Constructor_RefusesBlankToken,
  RejectsWebSocket_WhenTokenIsMissing_AndIgnoresItsCommands, GenerateToken_….
  rigctld LAN mode — ACCEPTED EXCEPTION to P9 (same decision): the Hamlib NET rigctl protocol has no way
  to send a password, and WSJT-X/N1MM/fldigi cannot send one, so the rig server cannot require a token.
  It listens on 127.0.0.1 by default; LAN (--rigctldlan / the Rig Server window's LAN toggle) is an
  explicit opt-in with a printed warning, for a trusted network or VPN only. Reopen if a client-side
  authentication scheme for rigctld appears.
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

**Owner-requested after the halt**
- ANTENNA TUNING (SWR) WINDOW — IMPLEMENTED 2026-12-19. Jim asked how well the SWR meter tracks SWR while he
  tunes a motorized screwdriver antenna and a Chameleon F-Loop (very narrow dip), then approved a tuning panel
  and asked for a RigExpert-style SWR graph. FINDINGS: the meter poll was a fixed 500 ms for all six meters, and
  `PollOnceAsync` built the MeterSnapshot straight after WRITING the requests, so every displayed reading was one
  poll old (0.5-1 s lag) — fixed for every meter by waiting (bounded: min(interval, 300 ms)) for the cycle's last
  reply. ENGINE (RigModel): `StartPolling(interval, MeterPollSet)`, `BeginTunePolling` (Po+SWR, restores the
  previous poll unless something restarted it), `SwrMeasured` event per SWR reply, `ReadSwrNowAsync`,
  `QueryLevelAsync`, `QueryModeStateAsync` (26 00 mode+data+filter, falling back to 04) + `RestoreModeStateAsync`,
  `TuneCarrierPowerCapPercent`; `CivFrameBuilder.ReadSelectedModeWithData` (26 00). SERVICES: `SwrTuneSession`
  (pure: best point, 30 s trace, 100 Hz-binned frequency curve), `SwrTone` (pitch 1000 Hz at 1:1 down to 250 Hz
  at 6:1), `SwrSweepPlanner` (band/edge/60 m/step limits), `TuneCarrierController` (carrier + sweep with the
  safety list in CLAUDE.md), `SwrProtection.ShouldTrip(..., tuneCarrierActive)`. UI: `AntennaTuneWindow` +
  `AntennaTuneViewModel`, `SwrChartControl` / `SwrBarControl` (log SWR scale 1-6), TOOLS & SETUP menu item and a
  📈 SWR button; one window at a time (it owns the fast poll). HONEST GATE: carrier modes on CI-V PTT unconfirmed
  on hardware (RTTY default; no-carrier check unkeys). 50 tests (SwrTuneTests.cs). User Manual ch.2022.
- OLIVIA + CONTESTIA — IMPLEMENTED 2026-12-29. First of the digital modes DM780 has and we lacked (Jim, 2026-12-28).
  GROUNDING: fldigi (GPL-3.0-or-later) `src/include/jalocha/pj_mfsk.h` by Pawel Jalocha SP9VRC, plus olivia.cxx and
  contestia.cxx for the mode lists, centers and squelch scale. ENGINE (CivEngine): `OliviaProfile`, `OliviaCode` (Walsh block
  code, scrambling, Gray code), `OliviaModulator`, `OliviaReceiver` (spectrum leveling, two slices a symbol, every block
  start and ±8 half-tone steps at once), helpers `Fft` and `RateConverter`. SERVICES: `OliviaReceiveService`, `ReceivedText`
  (backspaces), `AudioTransmitter` gained a stop token. UI: `OliviaWindow` / `OliviaViewModel`, time on the air shown, 9-minute
  limit, Stop Sending. RTTYM was left out: fldigi has it commented out, so there is no second source to check against.
  HONEST GATE: no radio yet.
- MFSK — IMPLEMENTED 2026-12-29 (second of the DM780 modes). GROUNDING: fldigi (GPL-3.0-or-later) mfsk.cxx (mode table, idle
  bits, soft decisions), viterbi.cxx, interleave.cxx, mfskvaricode.cxx (IZ8BLY's table; its two copies agree). ENGINE:
  `MfskProfile`, `MfskVaricode`, `MfskCode`, `MfskModulator`, `MfskReceiver`. The receiver's search is our own: 33 quarter-tone
  steps decoded at once, the best error-correction fit printed, characters held 40 bits until the fit is judged. Levels per
  tone count measured on 10 minutes of noise. `ITextMode` / `TextModes` let the Olivia window and service carry every
  typed-text mode. NOT BUILT: MFSK64L / 128L (very long interleave), MFSK pictures, lower sideband.
- DominoEX + THOR — IMPLEMENTED 2026-12-29 (third of the DM780 modes). GROUNDING: fldigi (GPL-3.0-or-later) dominoex.cxx,
  dominovar.cxx, thor.cxx, thorvaricode.cxx (mode tables, letter codes, start and end marks). ENGINE: `IfkProfile`,
  `DominoVaricode`, `IfkModulator`, `IfkReceiver`; `ToneReceiverParts` holds what they share with `MfskReceiver`. The receiver
  is our own: it weighs every pair of tones by likelihood instead of taking the strongest. Print levels measured on 10 minutes
  of noise. WINDOW: renamed Text Modes, with a kind picker (`TextModes.Families` / `UsualIn`). NOT BUILT: MultiPSK's DominoEX
  error correction, THOR 25x4 / 50 / 100 (a 15-bit code), THOR pictures, showing the secondary text, lower sideband.
- Throb — IMPLEMENTED 2026-12-29 (fourth of the DM780 modes). GROUNDING: fldigi (GPL-3.0-or-later) throb.cxx / throb.h (tone
  pairs, tone spacing, pulse shapes, idles). ENGINE: `ThrobCode` (tables by script), `ThrobProfile` (settings + sender),
  `ThrobReceiver` (weighs every tone pair; one tone too high still reads as characters, so usual characters count for more;
  the timing also uses loudness, since the idles are all alike). Levels measured on 10 minutes of noise. NOT BUILT: reversed
  sideband.
- PSK250, QPSK63/125/250 and a new PSK receiver — IMPLEMENTED 2026-12-29. GROUNDING: fldigi psk.cxx / viterbi.cxx /
  pskcoeff.cxx, plus the earlier ARRL / psk31lx tables. ENGINE: `PskDecoder` rewritten (16 steps per symbol; lowest-noise filter
  with no leak from 3 neighbors each side; timing from the averaged loudness cycle; AFC on the averaged data-free phase step,
  released when there is no signal; squelch with separate open and close levels from 10 minutes of noise). It replaces the
  one-symbol and short boxcar filters of the 2026-12-04 entries. `PskProfile.All` / `Find` / `Name` feed the window. NOT BUILT:
  PSK500 / 1000, the PSK-R modes, multi-carrier PSK, reversed-sideband QPSK.
- Slow Hell, Hell X5 / X9, FSK Hell 245 / 105, Hell 80 — IMPLEMENTED 2026-12-29. GROUNDING: fldigi feld.cxx. ENGINE:
  `HellSetting` (table of kinds) on `FeldHellProfile`; `HellShiftReader` for the two-tone kinds (Hann filter two pixels long,
  loudness-weighted phase speed per pixel). WINDOWS: Kind picker in both, Stop Sending, a page of five lines for the two fast
  kinds. AppSettings.HellKind. NOT BUILT: other fonts, wider letters, a reversed-sideband switch.
- SSTV: 15 more modes and a new receiver — IMPLEMENTED 2026-12-29 (replaces the receive engine of "W1 (c) SSTV RECEIVE").
  GROUNDING: the Dayton 2000 paper (N7CXI) for every timing; Pasokon's exact values from its RS-232 clock. ENGINE:
  `SstvMode.All` (one table; `RowsPerScan` 2 for PD, `ChromaAlternates` for Robot 36), `SstvPainter` (scans to rows),
  `SstvBaseband` (shift + filter), `SstvVisDecoder` (whole-pattern search, needs only the second leader, reports the tuning error),
  `SstvPictureReader` (line fit through all sync pulses = start + clock difference; signal to noise from the pulses' purity picks
  the window length), `SstvToneTrack` (spectrum peak in a longer window for noisy signals). SstvFreq removed. The window
  lengths were chosen by measuring against the original picture at 0 to 30 dB. NOT BUILT: SC2-120 (sources disagree), Martin M3 /
  M4, Scottie 3 / 4, black-and-white Robot, joining a picture part way, FSK ID after the picture.
- Ham Radio Deluxe link (for DM780) — IMPLEMENTED 2026-12-29, UNTESTED WITH DM780. `HrdProtocol` (text line and binary UTF-16
  forms, found per request) + `HrdRadioServer` (TCP 7809, 127.0.0.1 only, off until started), in the lower half of the Rig
  Server window. GROUNDING: HRD Software's forum post node/34951 (requests); JS8Call HRDTransceiver.cpp (community, ONE source:
  header, get radios, vfo-count, frequencies). Mode set to the mode already in use sends nothing, so filter and data mode stay.
  DESIGN CHOICES, not published facts: reply "Error" for a refusal, id "IcomRigControl", vfo-count 2, our own button, dropdown
  and slider names (WSJT-X looks for TX, Split, Mode and Data / D1). NOT BUILT: VFO A/B buttons, tuner, other computers.
- Many PSK signals at once — IMPLEMENTED 2026-12-29 (last of the DM780 pieces Jim approved). ENGINE: `PskBandFinder` (spectrum
  through PskDecoder's own filter, 8 looks per symbol; a tone counts when its phase steps are PSK-like, not when it is loud; the
  swing test rejects steady carriers) + `PskBand` (one PskDecoder per signal, 5 s replay, letters held 48 symbols, up to 40
  signals, lines kept 3 minutes). `PskBandService`, `PskBandWindow`. The method and thresholds are OUR OWN, measured on made-up
  signals; no outside source. FIX in PskDecoder: overlapping step weights, so strong signals 500 / 1000 Hz away do not fold in.
  NOT BUILT: PSK125 and faster, QPSK, CW or RTTY in the list, and answering from the list itself.
