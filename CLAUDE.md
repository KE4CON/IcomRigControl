# IcomRigControl — Project Rules (CLAUDE.md)
## Project Identity
Name: IcomRigControl
Author: Jim, KE4CON
Language: C# (.NET 10)
UI Framework: Avalonia 12.x (cross-platform desktop — macOS, Windows, Linux, Raspberry Pi).
See "Avalonia Version Decision" below before considering any version change.
Target Radios: Icom IC-7300 (address 94h), IC-7300MK2 (address B6h), and IC-705 (address
A4h) — all three IMPLEMENTED. The IC-7300MK2 is UNTESTED until Jim's own MK2 arrives (decision D below). IC-705 first pass done 2026-08-15 (freq/mode/PTT/meters/
scope/logging); its meter-scaling shares the IC-7300 decoder and is pending byte-for-byte
confirmation against the real IC-705. See "IC-705 Support Research" in docs/internal/planning/BUILD_HISTORY.md.
Connection: USB serial (local) or TCP/network mode (remote, Phase 9) — COMPLETE. Icom's own network
protocol (RS-BA1-style, the IC-7300MK2's RJ45 and the IC-705's Wi-Fi) — IN PROGRESS, decision F: engine
(#183), Settings choice (#184), receive audio (#185) and transmit audio (part 3b) built; the hardware session next.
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
DECISION D (2026-12-12, Jim): the IC-7300MK2 stays in scope, but it is marked "not yet tested on a real
MK2" everywhere a user reads the radio list (README, Settings hint, User Manual welcome, Installation Guide
nutshell) until Jim's own MK2 — on order — arrives and is tested (standard P3: only claim what you can
test). The 7300-set-to-0xB6 trick above exercises the address only, not the radio. Reopen when the MK2 has
been connected and run through the hardware checklist: then remove the "not yet tested" wording and record
the session in docs/internal/audit/FINDINGS.md.
## Core Design Principle: Resilience / Backup-of-Record (EMCOMM discipline)
IcomRigControl's own QsoLogger is the resilient backup of record for all logged QSOs,
independent of whether HRD Logbook, N1MM, or any other external program is running,
reachable, or healthy. Every QSO logged anywhere in this ecosystem must land in
IcomRigControl's own persistent local log. Integrations with HRD, N1MM, LoTW, etc. are
one-way, best-effort *additions* on top of this local log — never a dependency the local
log needs to function, and never a gate that can cause a QSO to go unrecorded if the
external program is down. This mirrors the user's EMCOMM "always have a backup plan"
principle, applied to logging infrastructure.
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
## Version decisions and the construction-site lesson — in the standard
Avalonia 12.x and .NET 10 LTS (next: .NET 12 LTS, skipping 11) are DECIDED in `standards/STACK-DOTNET.md`
("Version decisions"), with their findings and revisit triggers. The rule "grep every construction site of a
platform-specific service, then run the real app on the other platform" is there too; it was learned here
(Phase 10 macOS: a second `new NAudioPlayer()` in SettingsViewModel crashed Settings on macOS).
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
| Web manual at https://ke4con.github.io/IcomRigControl/ (not committed; `docs/reader/` is git-ignored) | every `docs/<guide>/chapters/*.json` + `docs/CHANGELOG.md` | `.github/workflows/pages.yml` on every push to main (locally `python docs/build_reader.py`) |

- **Guide pictures (standard 1.3.2):** every picture is a row in `docs/internal/screenshots/shotlist.json`
  (AUTO / PHOTO; `docs/internal/SCREENSHOT_SHOTLIST.md` is generated from it). `python docs/screenshots/capture.py`
  runs the in-app harness (`--capture-shots`, `IcomRigControl.UI/Capture/ShotCapture.cs`, demo mode) and copies
  each window's PNG to every picture that shows it. LINUX ONLY (WSL works): HOME/XDG point at a throw-away
  folder so no picture can contain the owner's logs or settings. The harness also moves every folder to a
  throw-away one itself (`AppPaths.RedirectTo`) and refuses to run otherwise; so only `AppPaths` may ask the
  operating system for a personal folder (`AppPathsTests` fails the build if another class does). The two labeled dashboard figures
  (`annotate_dashboard.py`) are kept until their callout positions are re-measured. A PR that changes a window
  re-runs capture.py; a new window gets a harness entry and a shot-list row.
- **Web manual (standard 1.3.0/1.3.1):** `docs/build_reader.py` and `.github/workflows/pages.yml` are the
  standard's templates, UNCHANGED — update them by copying the new template, never by editing here. The
  main window's **HELP** menu (User Manual (online), What's new, About IcomRigControl) opens it;
  addresses live in `AppInfo` (Services); `HelpMenuTests` fails the build if the menu, its order or the
  addresses change.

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
General C#/.NET/Avalonia rules (async + cancellation, UI-thread events, nullable, records, ItemsControl over
DataGrid, never CheckBox, UniformGrid, MultiBinding, the ToggleButton rules, platform construction sites,
MyDocuments is cloud-redirected, InvalidateVisual, WinExe + AttachConsole, the SQLitePCLRaw CVE pin) are in
`standards/STACK-DOTNET.md`; test reliability (the `SerialIo` collection, generous timeouts or polling,
inject a reply only after the request is seen) in `standards/QA.md`; paste and editor safety on Windows and
macOS, and checking both ends of a large write, in `standards/WORKFLOW.md` §7 and PRINCIPLES P11; never
throwing into the polling loop in P6; no copyrighted product photos in P16; secrets in P9. IcomRigControl's
own rules:
- No magic numbers — all CI-V command bytes defined as named constants in CivCommands.cs
- All serial port access goes through ICivTransport interface to allow mocking in tests
- Network-calling services must never throw back to the Transceiver's event dispatch —
  catch and record errors internally, never crash the polling loop.
- Neither IC-7300 nor IC-7300MK2 has a built-in TNC or APRS engine. APRS is built as
  software AFSK/AX.25 packet audio. COMPLETE on BOTH Windows (NAudio/WASAPI) and macOS
  (afplay via Process.Start) — see Phase 10.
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
- Phase 9's remote CI-V protocol requires a non-empty auth token.
- Settings and secrets — DECISION B (2026-12-12, Jim): settings.json and secrets.json live in the per-user
  app-data folder (`AppPaths.SettingsFolder` = .NET ApplicationData + IcomRigControl: Windows
  %APPDATA%\IcomRigControl, macOS ~/Library/Application Support/IcomRigControl, Linux
  ~/.config/IcomRigControl — Microsoft Learn "GetFolderPath behavior on Unix"), not Documents (OneDrive/
  iCloud sync). Every password/API key/token property in AppSettings carries `[Secret]`; SettingsService
  writes those to secrets.json (owner-only 0600 on macOS/Linux) and the rest to settings.json — callers
  still see one AppSettings. A NEW secret property MUST get `[Secret]` (test SecretNames_AreExactly… lists
  them). At start-up App moves an old Documents/IcomRigControl/settings.json once (write, read back,
  compare, then delete the old file and leave settings-moved.txt). A settings.json that still holds
  secrets (older file or older backup) wins on Load and is split at once. Backups keep settings.json and
  secrets.json at the ZIP root and restore them to the settings folder. Data (logs, recordings, decodes,
  reference files) stays in Documents/IcomRigControl. Tests: SettingsSecretsTests.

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
## Feature Phases — Status
The build history (every phase and feature entry, with its design, grounding sources and test notes) is in
`docs/internal/planning/BUILD_HISTORY.md`, moved there VERBATIM on 2026-12-12 (decision E below). The
backlog and the Version 2 list are in `docs/internal/planning/BACKLOG.md`. Wherever this file says "see
Phase 8e", "see the CW DECODE entry", "IC-705 Support Research" and the like, the entry is in
BUILD_HISTORY.md. **Before changing a feature, read its entry there.** The changelog
(`docs/CHANGELOG.md`) records each change for the user.

Current state (2026-12-12): feature development is HALTED after the v1.0 wrap-up (owner, 2026-12-08: build
the final 7, then stop features and move to manual images and hardware testing with the test checklist).
Headline of every entry in the history, in its original order:

**IC-705 Support Research (IMPLEMENTED first pass 2026-08-15)**

**RS-BA1 Comparison and Planned Additions (researched — Remote Power ON/OFF and Remote**

**Audio identified as the two genuine capability gaps vs. Icom's own remote software)**
- Remote CI-V control: both have it (IcomRigControl's Phase 9, proven via loopback, …
- Remote real-time audio (listen/transmit live over IP): RS-BA1 has it; IcomRigControl now …
- Dualwatch / dual scope: RS-BA1 only for IC-7851/7850/7610, not relevant to our target …
- Spectrum waterfall scope: both have it; IcomRigControl additionally has frequency axis …
- Remote Power ON/OFF: RS-BA1 has it; IcomRigControl now has it too (IMPLEMENTED …
- CW Keyer and Voice memory playback: IMPLEMENTED 2026-08-15 (Keyer window — CI-V 17 sends …
- CW DECODE (receive) + ZERO BEAT: IMPLEMENTED 2026-08-15.
- CW AUTO — IMPLEMENTED 2026-10-21 (prompted by a competing project, mm5agm's "Icom Web Control", …
- RTTY AUTO (shift + baud detection) — IMPLEMENTED 2026-10-21 (same competing-project prompt as CW …
- RTTY DECODE (receive): IMPLEMENTED 2026-08-15.
- RTTY TRANSMIT (keyboard terminal) — IMPLEMENTED 2026-08-15.
- DECODED-TEXT SAVE: both the CW and RTTY windows have a "Save…" button that writes the decoded …
- QSO logging, callsign lookup, LoTW, HRD integration, N1MM/WSJT-X integration, APRS …
- Cost: RS-BA1 is commercial (~$150 street price incl. required cable); IcomRigControl is …
- Remote Audio (Phase 12) — IN PROGRESS (started 2026-08-15).

**Feature Priorities (build in this order)**
- Phase 1: CI-V engine + serial connection + frequency read/set + mode read/set — COMPLETE (23 tests)
- Phase 2: Meter polling — COMPLETE (43 tests)
- Phase 3: Avalonia UI — main panel — COMPLETE …
- Phase 4: Memory bulk editor — COMPLETE (52 tests)
- Phase 5: Activity logger (CSV) — COMPLETE (56 tests)
- Phase 6: EMMCOM dashboard integration — RETIRED 2026-08-15.
- Phase 7: Spectrum scope capture and waterfall display — COMPLETE (180 tests).
- Phase 8: ADIF logging (general + contest + callsign lookup + LoTW + HRD + N1MM/WSJT-X) — …
- Phase 9: Remote/network mode — COMPLETE.
- Phase 10: APRS beacon over HF — FULLY COMPLETE ON BOTH WINDOWS AND MACOS.
- Phase 11: Clickable radio front-panel control — user-photographed or vector image with …
- Phase 12: Remote Audio — real-time low-latency audio capture/streaming/playback over the …
- Remote Power ON/OFF — IMPLEMENTED 2026-08-15 (CI-V command 0x18; PowerOn wake-up preamble; …
- IC-705 support — IMPLEMENTED (first pass, 2026-08-15).
- IC-705 D-STAR (DV) — IMPLEMENTED 2026-12-04 (scope REVERSAL; user asked to add it — see the …
- IC-705 GPS / D-PRS (receive) — IMPLEMENTED 2026-12-05 (completes the GPS/D-PRS half of the scope …
- IC-705 D-PRS position TRANSMIT — IMPLEMENTED 2026-12-05 (completes the D-PRS half).
- CW decode + Zero Beat — IMPLEMENTED 2026-08-15 (see the CW DECODE entry in the history).
- Phase 13: Browser / phone / tablet remote client — IN PROGRESS (started 2026-08-15).
- Smart DX spot alerts — IMPLEMENTED 2026-08-15.
- ICS-205 IMPORT (memory channels) — IMPLEMENTED 2026-12-02 (user-requested; extends Phase 4 Memory bulk …
- RTTY LIVE (keyboard) TRANSMIT — IMPLEMENTED 2026-08-15.
- Phase 14: Band DVR (record & rewind the radio) — IN PROGRESS (started 2026-08-15). "Who was that? — …
- Dashboard clock + FCC ID timer — IMPLEMENTED 2026-08-15.
- SWR protection (rig-saver) — IMPLEMENTED 2026-08-15.
- DXCC award tracking + DXCC-aware "new one!" spot alerts — IN PROGRESS 2026-08-15.
- Propagation / band intelligence — IMPLEMENTED 2026-08-15.
- Phone push alerts — IMPLEMENTED 2026-08-15.
- Station scheduler — IMPLEMENTED 2026-08-15.
- Grey-line DX timing — IMPLEMENTED 2026-08-15.
- Rig Server (Hamlib NET rigctl) — IMPLEMENTED 2026-12-04 (promoted off the Version 2 list; approved by …
- Companion launcher — IMPLEMENTED 2026-12-04 (the planned phase after the rig server; user roadmap …
- PSK31 (in-app decode + keyboard transmit) — IMPLEMENTED 2026-12-04 (roadmap step 3, the first in-app …
- MT63 (in-app transmit) — IMPLEMENTED 2026-12-04 (roadmap step after PSK; see [[rig-server-roadmap]]).
- Feld Hell (in-app transmit) — IMPLEMENTED 2026-12-04 (the last mode on the roadmap; see …

**Feature Expansion 2026-12-05 (IN PROGRESS — user approved building ALL ~29 brainstormed features)**
- W0 #1 Settings & log backup/restore — IMPLEMENTED 2026-12-05.
- W0 #2 Station Programs hub (part A) — IMPLEMENTED 2026-12-05.
- W0 #2 Station Programs hub (part B) — IMPLEMENTED 2026-12-05.
- W0 #3 Operating profiles/presets — IMPLEMENTED 2026-12-05.
- W0 #4 Alerting rules engine — IMPLEMENTED 2026-12-05 (last Wave 0 foundation).
- W1 (a) LICW CW copy trainer — IMPLEMENTED 2026-12-05 (first Wave 1 feature).
- W1 (b) LICW CW SENDING trainer — IMPLEMENTED 2026-12-05 (second Wave 1 feature; its own PR per Rule #1).
- W1 (c) SSTV RECEIVE — IMPLEMENTED 2026-12-05 (third Wave 1 feature; its own PR per Rule #1).
- W1 (d) MT63 RECEIVE — IMPLEMENTED 2026-12-05 (fourth Wave 1 feature; its own PR per Rule #1).
- W1 (e) FELD-HELL RECEIVE — IMPLEMENTED 2026-12-05 (fifth Wave 1 feature; its own PR per Rule #1).
- W1 (f) WSPR TRANSMIT — IMPLEMENTED 2026-12-06 (the last Wave 1 mode; TRANSMIT side, its own PR per Rule #1).
- W2 (a) Contest rate meter + Cabrillo export — IMPLEMENTED 2026-12-06 (first Wave 2 feature; PR #71).
- W2 (b) Voice keyer — IMPLEMENTED 2026-12-06 (second Wave 2 feature).
- W4 (a) Grid Map (VUCC) — IMPLEMENTED 2026-12-07 (PR #96, first Wave 4 feature; built after the Winlink …
- W4 (b) GridTracker + JTAlert in the Companion Programs hub — IMPLEMENTED 2026-12-07 (PR #97; the …
- W6 (a) MQTT / Home Assistant bridge — IMPLEMENTED 2026-12-08 (PR #116, first Wave 6 feature).
- W6 (b) Macro / scripting — engine PART 1 IMPLEMENTED 2026-12-08 (PR #117, engine only, CHANGELOG only …
- W6 (b) Macro / scripting — UI PART 2 IMPLEMENTED 2026-12-08 (PR #118).
- W6 (c) Two-radio simultaneous — FOUNDATION PART 1 IMPLEMENTED 2026-12-08 (PR #119, engine only, …
- W6 (c) Two-radio simultaneous — UI PART 2a: SHARED RADIO PANEL extracted 2026-12-08 (PR #120, internal …

**v1.0 Wrap-up Features (final 7, then HALT dev → manual images → hardware testing — [[v1-wrapup-plan]])**
- #1 SET RADIO CLOCK — IMPLEMENTED 2026-12-08 (PR TBD).
- #2 FIXED-MODE SCOPE AXIS — IMPLEMENTED 2026-12-08 (PR TBD).
- #3 WSPR RECEIVE — ENGINE (PART 1) IMPLEMENTED 2026-12-08 (PR TBD, CivEngine only — no UI, CHANGELOG …

**Winlink Integration — "One Roof" (IN PROGRESS, started 2026-12-07; design PR #78)**
- STEP 1 DONE 2026-12-07 (PR #90, engine only — no user surface): `PatConfigWriter` (Services, PURE/tested)
- STEP 2 DONE 2026-12-07 (PR #91, engine only — no user surface): transport policy + platform gating + the …
- STEP 3 DONE 2026-12-07 (PR #92, first user-visible surface): the Winlink window.
- STEP 4 DONE 2026-12-07 (PR #93): the Companion Programs "Point Pat at IcomRigControl" button + the Digital …
- STEP 5 DONE 2026-12-07 (PR #94, FINAL — the Pat engine now ships inside the installers): no more separate …
- macOS HOMEBREW FALLBACK NOTE 2026-12-08: prompted by a ham-group thread (relayed by the user) noting …

**Owner-requested after the halt**
- NET LOGGING (NetLogger-style, clean-room from public guides only) — IN PROGRESS 2026-12-24 (Jim chose "build it as
  its own tab"; plan: https://claude.ai/artifact/BAra7iJdTfsksaXLUGiV4V). Part 1 DONE: own NET LOGGING menu (after
  LOGGING; NetLoggingMenuTests pins it), roster saved after every change by Services `NetSessionStore`
  (Documents/IcomRigControl/Logs/Nets: current-net.json + .bak, atomic write, damaged file kept aside, History/ per
  closed net), picked up again on open, Past nets + Open, Close net archives before clearing (refuses to clear if the
  archive fails), one Net Control window at a time; 16 tests. Part 2 DONE: NetCheckIn gains State/County/Status/Role/
  Mobile/Qrp/FrequencyHz/Mode/Logged (all defaulted, so part-1 files load — test pins it), NetLog calling order + find,
  regulars from history + members.json member list (fill-in only empty boxes), re-check-in of a checked-out station,
  Log all (never twice; skips not heard / no response), ADIF export (blank mode rather than a guess); 30 tests.
  Part 3 DONE: several nets open at once — NetSessionStore slots 1..6 (slot 1 = current-net.json, unchanged; n =
  current-net-n.json), one window per slot (MainWindowViewModel._netControlWindows), Net Control reopens every slot
  in progress, "Start another net (new window)" takes the lowest free slot, a past net open in another slot is
  refused (OtherSlotHolding); 8 tests. Which radio a net belongs to is left to part 4's saved setups (one radio
  connection at a time). Part 4 DONE: saved nets (Services `NetSetup` / `NetSetups` / `NetTuner`, kept in Nets/net-setups.json
  via NetSessionStore.SaveSetups/LoadSetups, shared by every window). "Go to net" = frequency, mode, filter, then on the IC-705
  in FM only: duplex (simplex too, so a leftover DUP never surprises), offset, tone frequency, 16 42 / 16 43 on or off. TUNE
  ONLY, never keys; refuses when not connected. Off-frequency warning at 1 kHz (a design choice, NetSetups.OffFrequencyToleranceHz);
  11 tests. Station address book DONE (Jim approved 2026-12-24, before the net script): NET LOGGING → Station address book
  (StationBookViewModel, one window). The NCO's corrections are `NetStationEdit`s in Nets/stations.json (SaveStationEdits /
  LoadStationEdits, .bak, damaged file set aside); NetLog.BuildRegulars applies them LAST and WHOLE (a blanked box stays blank),
  so they win over past nets and members.json; attendance and last seen still come from the nets; past nets are never
  rewritten. A save refreshes every open Net Control window (ReloadStations); the fill-in hint carries the station's note.
  8 tests. Net script DONE: NetSetup.Script (defaulted, so part-4 files load), Services `NetScript` (Split on a blank line or
  ---, Fill-ins {NET} {NCS} {DATE} {LOCAL} {UTC} {FREQ} {MODE} {COUNT}, unknown value -> [reminder], StepsFor = saved net's script else
  preamble + closing), NetScriptReaderViewModel + NetScriptWindow (large print, Back/Next/keys, refilled every 10 s), one per Net
  Control window; words only, never transmitted; 6 tests. Roster loading DONE (Jim, 2026-12-24): Services `NetRoster`
  (Read, GuessFields by heading in any order, CheckFields, Apply, Merge add/replace; no heading row = call,name,location,state,county,notes);
  address book Load roster file… previews columns + first stations before saving, Save a blank roster file…, Enter saves and clears for
  the next new station; NetLog.ParseMemberList now uses NetRoster; member Notes reach the book; edits still win; 8 tests. Remaining (plan doc, 2026-12-24): optional extras. 44Net Connect sharing is a future idea only.
- DM780-STYLE DIGITAL MODES (Jim, 2026-12-28: build the missing modes in, and also link to his own DM780) — IN PROGRESS.
  Never bundle or reverse-engineer DM780 (HRD's license). Olivia + Contestia IMPLEMENTED 2026-12-29 (PR #221; 27 tests;
  User Manual ch.4085): CivEngine Olivia*.cs from fldigi's pj_mfsk.h, one window for receive and send. Do not lower the
  default squelch (OliviaReceiver.NormalSquelch 3.5). MFSK IMPLEMENTED 2026-12-29 (PR #223; 27 tests; same window through CivEngine
  `ITextMode` / `TextModes`: a new typed-text mode is added to `TextModes.All`, not given its own window). DominoEX + THOR IMPLEMENTED 2026-12-29 (PR #225; 29 tests; CivEngine Ifk*.cs; the window is now called
  "Text Modes", internal names still Olivia). Throb IMPLEMENTED 2026-12-29 (PR #226; 16 tests; CivEngine Throb*.cs). PSK250 + QPSK63/125/250 and a new PSK receiver
  IMPLEMENTED 2026-12-29 (PR #228; 31 tests; still its own PSK window, `PskProfile.All`). Slow Hell, Hell X5 / X9, FSK Hell 245 / 105 and
  Hell 80 IMPLEMENTED 2026-12-29 (PR #229; 18 tests; `HellSetting.All`). 18 SSTV modes (were 3) and a new
  SSTV receiver IMPLEMENTED 2026-12-29 (PR #230; 47 tests; `SstvMode.All`). DM780 link
  (Services `HrdProtocol` / `HrdRadioServer`, lower half of the Rig Server window) IMPLEMENTED 2026-12-29 (PR #231; 32 tests), NOT YET TRIED WITH
  DM780. Many PSK Signals window (PSK31 / PSK63, receive only; CivEngine `PskBandFinder` / `PskBand`) IMPLEMENTED 2026-12-29 (PR #232;
  21 tests). No list for CW or RTTY. Starting HRD's five programs (Services `HrdPrograms`, buttons on the
  Companion Programs HRD card) IMPLEMENTED 2026-12-29 (PR #222; 5 tests): start only, no rotor control of our own.
- CONSOLE LAYOUT (second main-window layout) — IMPLEMENTED 2026-12-20 (Jim asked for a station-console look
  like a screenshot of another program, "similar but our own, never a copy"; he chose to keep Classic as the
  default and add Console as a choice). Settings > Appearance > Main window layout (AppSettings.MainLayout,
  "Classic"/"Console", applied live by MainWindow's PanelHost). ConsolePanelView drives the SAME
  RadioPanelViewModel as RadioPanelView; new controls BarMeterControl, RotaryKnobControl, TuningDialControl;
  RigModel MeterBars gives the bar scales (705: 10 W / 4 A; 7300 family: 100 W / 25 A; Vd 16 V). The Console
  "More controls" section duplicates the Classic drawer's less-used panels: a change to one must be made in both.
  User Manual ch.1025. Waterfall drawn without smoothing (PR #192).
  A "View:" chip right of the SWR button names the view (Classic / Light Console / Dark Console, from
  Services MainLayoutName; Night counts as dark) because a light Console looked like Classic (Jim, 2026-12-21).
  SIGNAL METER + OTHER VFO (Jim, 2026-12-24): Settings > Appearance > Signal meter (AppSettings.SignalMeterStyle,
  "Bar" default / "Needle", Services SignalMeterStyle) picks the bar or NeedleMeterControl (same SMeterFraction).
  The other VFO (25 01) is shown small beside the big one at all times, captioned by role (RECEIVE + TRANSMIT /
  OTHER VFO, TRANSMIT (SPLIT)) and never as "A"/"B": 07 has no read form, so which VFO is selected is unknown.
  Knobs turn by circling the mouse (Services KnobTurn, relative, short way round, center dead zone).
  Knobs and the main dial are drawn raised (UI KnobShading, shaded from the theme face color). The needle meter has two
  scales: S (outer, read on receive) and the selected TX meter (inner, read while PttActive; RigModel MeterBars.Ticks /
  ScaleName / Description, marks at the bars' own positions). The inner scale is NEVER faded (accent
  PickedBrush, large name) and NeedleCaption says which scale the needle reads: a faded inner scale looked as if
  the PO / SWR / ... buttons did nothing (Jim, 2026-12-24).
  IC-705 FREQUENCY AREA (Jim approved the drawing 2026-12-24): band / mode / DUP / TONE chips and an FM repeater line
  for the VFO in use; the other VFO's band and mode (26 01, RigModel TransceiverOtherVfo.cs); its tones / shift only
  as REMEMBERED (Services VfoRecall, keyed by exact frequency) because only 25 / 26 have an unselected form. Shown
  only when Transceiver.FmSettingsCurrent (all six FM settings read since the VFO in use last moved). "VFO A/B"
  only from the program's own choice; an exchange of the two frequencies not caused by the program resets it to
  Unknown. Never swap VFOs in the background to read the other one. HF radios: captions = the plain roles.
  SECTIONS (Jim, 2026-12-24, PR #215; a work in progress he will refine): the Console's knobs and switches are
  grouped by job, each section beside its own picture or meter (rule: when you turn a control you can see right
  there what it does). Services `ControlSections` is the ONE table of control label -> section (unlisted -> Radio;
  ControlSectionsTests fails on a stale label); `ControlReadouts` gives the words under knobs. The VM side is
  RadioPanelViewModel.Sections.cs (ControlSection, Po/ALC bars, Center PBT); the controls are the same VMs as the
  Classic drawer, so a NEW control still goes into RxLevels/TxLevels/FunctionToggles/SteppedControls and only needs a
  line in ControlSections. The filter picture lives ONLY in the RECEIVE FILTER section now (not More controls).
- ANTENNA TUNING (SWR) window — IMPLEMENTED 2026-12-19 (Jim asked for it to tune a screwdriver antenna and a
  Chameleon F-Loop; fast Po+SWR poll, lag fix for every meter, best-SWR marker, SWR-vs-time and SWR-vs-frequency
  graphs, tuning tone, capped tune carrier, analyzer-style sweep; 50 tests; User Manual ch.2022).

## Rules still in force from the build history
Each is stated in full in its BUILD_HISTORY.md entry; this list exists so none is missed.
- **Transmit inhibit.** New code that can cause transmission MUST honor `TransmitInhibited` (go through the
  guarded Transceiver methods). CAT sharing with other programs is external (Rig Server, com0com + a CI-V
  hub, or the MK2's second COM port), not a feature to build in.
- **Antenna Tuning (SWR) window (2026-12-19).** Its tune carrier and sweep are explicit transmit features and
  go only through `TuneCarrierController`: read and restore power/mode/data/filter (refuse if unreadable), power
  cap ≤25%, carrier ≤30 s, sweep ≤41 steps, ham bands only (5 kHz from edges, never 60 m), no-carrier check.
  While its carrier is keyed `Transceiver.TuneCarrierPowerCapPercent` is set and the SWR guard does not trip on
  SWR; the controller unkeys on over-power instead. Every other transmit path keeps the normal guard.
- **Never key from a "tune or read" feature.** Satellite tracking tunes the downlink but never keys; Operating
  profiles, the Alerting rules engine, Set Radio Clock and the CW trainers read, tune or listen only. Only
  the explicit transmit features key the radio.
- **The local log is never blocked.** A per-QSO audio clip (or any other add-on) that fails must never stop
  the QSO being written (backup-of-record).
- **Phase 6 is retired.** Do not re-add a push-rig-status-to-a-dashboard integration (FieldCommand IMS)
  without a new, deliberate decision: the two apps meet at the RF/APRS layer.
- **APRS scope (2026-08-15).** HF APRS lives here — a self-contained 300-baud AFSK engine, no external program.
  VHF full APRS is APRS-Command's. HF receive = decode + station list + messaging; no map (aprs.fi link
  instead), no digipeat, igate or telemetry.
- **IC-705 scope reversal (2026-12-04).** IC-705 GPS / D-PRS and D-STAR are in scope (owner request).
- **Remote audio design (decided with the owner).** UDP, Opus via Concentus (pure managed — no native
  library), full duplex, and it MUST work on Linux / Raspberry Pi.
- **Winlink ("One Roof").** Pat (MIT) is bundled as a helper process, pinned to v1.1.0. Transport selection
  is manual — never a silent auto-switch. Do NOT reimplement the Winlink protocol, and do NOT bundle VARA or
  the Winlink forms. CAT goes through the Rig Server so TX-Inhibit and the SWR guard stay in force. A VARA
  session releases the program's own audio features. Packaging never fails on the Pat download: it stages
  INSTALL-PAT.txt and exits 0; an asset that fails the SHA check is never staged.
- **Do not revert these DSP fixes:** PskDecoder's no-leak receive filter (a one-symbol average smears QPSK's
  ±90° to ±45°) and its overlapping step weights (plain averages fold in strong signals 500 / 1000 Hz away); MT63 streaming receive's oscillator referenced to stream-absolute time, not the
  buffer index.
- **CW trainers (LICW method):** the copy trainer never shows dits and dashes; the sending trainer never
  fudges a wrong letter into a pass.
- **MT63 receive:** the interleave picker must match the sender — no auto-detect.
- **Backlog:** nothing in BACKLOG.md is built without an explicit go from the owner (P14).
- **Duplex is IC-705 only.** The IC-7300 and IC-7300MK2 have no DUP−/DUP+ (their 0F reads split OFF/ON only);
  `Transceiver.HasDuplex` gates it. Full-control pass (Jim, 2026-12-21): every command in Icom's CI-V references
  gets a control; the remaining groups are in RADIO_FEATURE_COVERAGE.md ("Full-control pass").

## Waiting on real hardware (from the build history — not yet confirmed; never present as fact)
- IC-705: meter scaling byte-for-byte against a real IC-705 (it shares the IC-7300 decoder); the full app on
  a real IC-705; one repeater channel written to memory with the offset and PL tone checked.
- Net Control saved nets (2026-12-24): "Go to net" on a real IC-705 repeater net (DUP, offset and tone shown on the
  radio, repeater opens), and on the IC-7300 / MK2 for frequency, mode and filter.
- IC-7300: Set Radio Clock's item numbers (0094/0095/0096 come from long-used community sources; the IC-705
  and MK2 numbers are from the official CI-V references).
- IC-7300MK2: everything — not yet owned (decision D).
- Remote CI-V (Phase 9): a real network link to a real radio. Remote audio: latency tuning on real hardware.
- Rig Server: a real WSJT-X / N1MM connection (whether the client wants "RPRT 0" after dump_state; split).
- Icom network connection (decision F): the whole login → CI-V sequence on a real IC-7300MK2 (Ethernet) and
  IC-705 (Wi-Fi). Two bytes where the community sources disagree: the CI-V "open" magic (wfview 0x04,
  kappanhang 0x05 — we send 0x04) and the token packet's 0x24 field (wfview 07 98, kappanhang 00 00 — we
  send 07 98). Also: the order the session ids are written (opaque to the radio in both sources), and that
  CI-V power-on (18 01) works over the network with the radio in standby. Receive audio (part 3a): that the
  radios send 48 kHz 16-bit PCM (codec 0x04) when asked, its level, and how it holds up on Wi-Fi. Transmit audio
  (part 3b): that the radio accepts our 1364+556-byte packets at real-time pace with MOD Input = LAN/WLAN, the
  key-to-sound delay, and whether our 150 ms transmit buffer (wfview's; kappanhang asks for 300) is enough on Wi-Fi.
- IC-705 frequency area (2026-12-29): that the IC-705 answers 26 01 (other VFO's mode) and 1B 00 / 1B 01 (tones) and
  replies 10 or 00 to 0F in simplex; the repeater line against the radio's own screen; that A/B pressed on the radio is
  seen as the two frequencies exchanging.
- SSTV, all 18 modes (2026-12-29): real off-air pictures both ways, and the receiver's load on a Raspberry Pi. Checked only on a
  computer; slowrx read our pictures, but no other program's pictures were fed to our receiver.
- The six other Hell kinds (2026-12-29): real off-air signals. Checked only on a computer, against fldigi's own Hell code.
- PSK31 to 250 and QPSK31 to 250: real off-air signals. Checked only on a computer, against fldigi's own PSK code.
- Many PSK Signals (2026-12-29): a busy band on a real radio, and its load on a Raspberry Pi. Checked only with our own made-up signals.
- HRD Logbook writes (2026-12-29): on a COPY of a real HRD 6.10 logbook, never the live one first: that HRD shows the added
  contact correctly, with HRD open and closed. Format from HRD's own Logbook Validator page; HrdLogWriter copies the log first.
- Ham Radio Deluxe link (2026-12-29): DM780 itself on the Windows computer. Unknown: which requests it sends, whether it accepts our id
  and version, text or binary form. Ask Jim for the window's Copy list. Keep the link on 127.0.0.1 only: the protocol has no password.
- Starting HRD's programs (2026-12-29): the five file names in Services `HrdPrograms` on a real HRD 6.10 install.
- Olivia / Contestia / MFSK / DominoEX / THOR / Throb (2026-12-29): a contact each way over the air; that Stop Sending unkeys within about a second on
  Windows, macOS and Linux. Checked only on a computer, against fldigi's own encoder and decoder.
- Full-control pass group 1 (2026-12-21): every new control on each radio (TX width, AGC time, Radio TS, XFC,
  BUSY/TONE/OVF, 705 duplex offset, split offsets, MK2 APF/IP+/TX inhibit/RX ANT). IC-7300: whether it answers
  15 05 / 15 07 (Hamlib says yes, community). Its FM split offset format was read on manual 11a p.19-10 (2026-12-24).
- Full-control pass group 2 (2026-12-23): the radio's own scope settings (27 17 / 1A / 1B / 1C / 1D, MK2 27 20 and
  27 14 SCROLL-C/F) on each radio. 27 1B and the scroll modes are left off the original IC-7300 until confirmed.
- Full-control pass group 3 (2026-12-24): memory write / M→VFO / clear, go to channel, P1/P2, 705 groups, every scan
  type, scan resume and the SEL controls (09 / 0A / 0B / 08 / 0E) on each radio.
- Full-control pass group 4 (2026-12-24): the radio's own memory keyer M1-M8 (1A 02) read and write on each radio;
  the IC-7300's 70-character limit (its manual copy was unreadable there; both references say 70).
- Full-control pass group 7a (2026-12-24): 13 announce on each radio; 1A 07/08 radio NTP on the IC-705 and MK2; 1C 04 on the
  MK2; the new key settings; and that VOX delay and the other two-digit Radio Menu values read and write right after the BCD fix.
- Full-control pass group 7b (2026-12-24): IC-705 Radio Menu items 0239-0362 come from the v1 reference (2020-07-21), not 4b;
  re-check them against 4b and the real IC-705. The color items (705, MK2) and the expanded pick-lists on each radio.
- IC-7300 Radio Menu from manual 11a (2026-12-24): every newly typed item on the real IC-7300, and whether its firmware
  answers items 0200-0217 (11a adds them; older firmware may not). Band-scope fixed edges ("edges") on each radio.
- Full-control pass group 6 (2026-12-24): the IC-705's DSQL/CSQL (16 5B), tone squelch type (16 5D), CSQL code (1B 07),
  Share Pictures (1A 0A) and DV Set items (22 02-05) on the real IC-705; what 24 00 00 "TX output power setting" does.
- Full-control pass group 5 (2026-12-24): TX band edges (1E 00-03) on each radio: that the counts are one BCD byte,
  and the IC-7300's 1E layout (taken from the two references; its manual p.19-8 not read).
- Filter width (1A 03, 2026-12-21): grounded on the IC-705 CI-V Reference p.19 only; the IC-7300 / MK2 tables (same
  command and ranges) come from Hamlib and wfview (community) until checked against their own references and radios.
- State sync (2026-12-24): that the once-a-second 03/04/0F/25 01 reads and the 10-per-second knob slice leave the meters and
  waterfall smooth on each radio over USB and the network; that the IC-7300 / MK2 answer the 0F split read.
- Console sections (2026-12-24): how many Hz one PBT 1 / PBT 2 / notch step moves on each radio (not in the CI-V
  references), so the readouts can show Hz instead of "left/right n"; the "≈ n kHz getting through" label follows
  wfview's PBT model (community, ONE source: shift = (v-128)/127 x filter width, passband = overlap of two copies
  each moved by half that; Hamlib gives no Hz here); the other-VFO readout (25 01 from the state-sync loop,
  PR #216) on each radio; that the filter picture moves the same way as
  the radio's own FILTER screen; RF power's "≈ W" against the PO meter (assumes 0-100 % maps linearly to watts).
- Antenna Tuning (SWR): which modes give a steady carrier on a CI-V PTT (RTTY default, AM, FM) on each radio;
  the IC-7300 answering the `26 00` mode read (falls back to `04`); readings per second over USB and the network.
A full Verified / Unverified list (standard P5) is still to be written with the owner — see the findings
ledger.

## Decision Records
- **A (2026-12-12, Jim) — the web remote always requires a token** (standard P9, fail closed).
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
- **B (2026-12-12, Jim) — settings and secrets in the app-data folder:** see "Coding Standards".
- **C (2026-12-12, Jim) — no signing account names in this public repository:** `build/sign-windows.ps1`
  finds the shared signer only through `SIGN_SCRIPT` / `SIGNING_DIR`; `release.yml` comments describe the
  account-level variables without their values (standard DISTRIBUTION.md).
- **D (2026-12-12, Jim) — IC-7300MK2 untested until it arrives:** see "Supported Radios".
- **E (2026-12-12, Jim) — build history out of CLAUDE.md:** about 1,700 lines of feature history moved
  verbatim to `docs/internal/planning/BUILD_HISTORY.md` and `BACKLOG.md` (standard WORKFLOW §8). This file
  keeps the status headlines, the rules still in force, the hardware still to confirm and the decisions.
  Reopen only if an agent repeatedly misses a rule that lives only in the history — then lift that rule
  here, don't move the history back.
- **F (2026-12-18, Jim) — connect to the radio over its own network port, as RS-BA1 does.** Jim now owns the
  IC-7300MK2 and wants its RJ45 port (and the IC-705's Wi-Fi) usable, matching RS-BA1, while USB and the
  Phase 9 Remote mode stay fully available. Icom has never published the protocol, so (standard P2) every
  layout comes from two independent community sources that must agree — wfview (GPL-3.0, Jim's choice of
  reference; credited in the User Manual) and kappanhang (MIT) — and every disagreement is listed under
  "Waiting on real hardware". Order (P1): (1) engine — CivEngine/IcomLan, IcomLanTransport : ICivTransport,
  no user surface; (2) a "Network (Icom LAN)" connection choice in Settings, password as a [Secret], guides;
  (3) network audio into the existing audio features; (4) hardware session on both radios. The original
  IC-7300 has no network port. Reopen if Icom publishes the protocol or a real radio contradicts a source.

## NuGet Packages (list here BEFORE adding — see "What NOT to do")
- Avalonia 12.1.0 (UI: Avalonia, Avalonia.Desktop, Avalonia.Themes.Fluent, Avalonia.Fonts.Inter),
  CommunityToolkit.Mvvm 8.4.1 (MVVM). AvaloniaUI.DiagnosticsSupport 2.2.3 (UI, Debug builds only).
  Avalonia.Controls.DataGrid was referenced but never used — removed 2026-12-12 (STACK-DOTNET: no DataGrid).
- System.IO.Ports 10.0.9 (CivEngine) — USB serial to the radio.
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
- Tests: xunit 2.9.3, xunit.runner.visualstudio 3.1.4, Microsoft.NET.Test.Sdk 17.14.1, coverlet.collector
  6.0.4; Microsoft.Data.Sqlite + the SQLitePCLRaw pin as above (NativeSqliteVersionTests guards the pin).
## What NOT to do
The standard's general rules apply (phase order, list packages first, no Thread.Sleep, no silent
exceptions, no secrets in source control, verify large pastes, CheckBox/ToggleButton/converter rules,
platform construction sites, test timing, docs regenerated with the phase — ESSENTIALS and STACK-DOTNET).
IcomRigControl specifics:
- Do not put CI-V logic in ViewModels
- Do not put UI code in CivEngine or RigModel
- Do not hardcode radio addresses — read from config
- Do not write to HRD Logbook's SQLite database without defensive schema checks
- Do not broadcast N1MM/WSJT-X/HRD UDP traffic to anything other than 127.0.0.1 or an
  explicitly user-configured LAN address
- Do not make any external integration a dependency that could prevent a QSO from being
  recorded in IcomRigControl's own local log
- Never recreate the retired root `UserManual.md`
- Do not let any ICallsignLookupSource implementation throw an exception under any condition
- Do not reimplement ARRL's TQSL signing/certificate logic
- Do not begin a UI redesign pass without first getting the user's input
- Do not begin the Comprehensive User Manual project until the UI redesign question is resolved
- Do not run a CivTcpServer or the web remote (WebRemoteServer) with a blank/empty token
- Do not attempt Remote Audio (Phase 12) as a casual addition to existing Phase 9/10 code
  — plan it as its own dedicated phase, see "RS-BA1 Comparison and Planned Additions" in docs/internal/planning/BUILD_HISTORY.md
## Radio Addresses
IC-7300: 0x94 (controller default: 0xE0)
IC-7300MK2: 0xB6 (controller default: 0xE0)
IC-705: 0xA4 (controller default: 0xE0) — implemented (first pass); meter scaling pending
  real-hardware verification, see IC-705 Support Research in docs/internal/planning/BUILD_HISTORY.md
## Key References
- IC-7300MK2 CI-V Reference Guide: icomuk.co.uk/files/icom/PDF/productAdditionalFile/IC-7300MK2_ENG_CI-V_0.pdf
- IC-705 CI-V Reference: icomeurope.com/wp-content/uploads/2020/08/IC-705_ENG_CI-V_1_20200721.pdf
- RS-BA1 Version 2 product/compatibility page: icomamerica.com/lineup/options/RS-BA1_Version2/
- wfview source: gitlab.com/eliggett/wfview (GPL-3.0; Icom network protocol reference — include/packettypes.h,
  src/radio/icomudp*.cpp)
- kappanhang source: github.com/nonoo/kappanhang (MIT; second, independent Icom network protocol source)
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
- RS-BA1 (Icom's own remote control software): see the comparison in docs/internal/planning/BUILD_HISTORY.md — not a codebase we
  interact with, but a useful feature-parity reference point.
## Session Start Checklist
The standard's checklist applies (`standards/WORKFLOW.md` §1 and the .NET additions in
`standards/STACK-DOTNET.md`): read this file, build AND test, confirm the phase and layer, check open
PRs/branches. IcomRigControl addition: do not start the Comprehensive User Manual project until the UI
redesign question is resolved.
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
`standards/DOCUMENTATION.md` applies to every user-facing document and installer here: audience and voice,
the depth of each guide (the APRS-Command User Manual is the benchmark; the OpenTrack Installation and
Programming Guides are the models), one-command setup scripts, the house visual style ("Look B") and the
per-chapter JSON pipeline. This project's documents are listed in the manifest above.
