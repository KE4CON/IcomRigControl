# IcomRigControl — Backlog and Version 2 List

*Moved here VERBATIM from CLAUDE.md on 2026-12-12 (owner decision E). Nothing here is scheduled: do not
build any of it without an explicit go from the owner (KE4CON Engineering Standard P14 — the backlog is
not a plan). Some Version 2 items were later promoted and built; their entries say so.*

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
- OPEN PACTOR-4 / hfmodem (W9SSJ) — CONSIDERED AND DECLINED 2026-12-12 (user: "we're not going to do it...
  Park. It's a no — I just wanted your opinion"). hfmodem (hfmodem.ssj.lol, github.com/sstjohn/hfmodem) is
  an **AGPL-3.0-only** Python/Rust SOFTWARE HF modem: Winlink over PACTOR-1/3, VARA, ARDOP, plus experimental
  PACTOR-4 monitor, MIL-STD/STANAG, ALE, Robust Packet. NOT integrable here, four blockers any one of which is
  fatal: (1) AGPL-3.0-only copyleft would relicense our GPLv3 app (Pat, which we already bundle for Winlink, is
  MIT — clean); (2) Python+Rust can't run in-process in .NET and its operator console is macOS/Linux-only; (3)
  experimental prerelease, author's own words "for developers only" / "this keys a transmitter", tested on a
  Yaesu FTDX10, NOT on any Icom (fails our testability/honesty rule); (4) redundant for the user — he runs
  Winlink on real SCS Pactor HARDWARE modems [[winlink-pactor-hardware]] and we already ship Pat. The ONLY
  legitimate seam: hfmodem drives its rig via Hamlib and we already ARE a Hamlib NET rigctld server, so it
  could point at IcomRigControl as its radio (coexistence, NOT integration) — not worth wiring up given the
  maturity + Mac/Linux-console limits. WATCH ITEM only: its CC BY 4.0 open PACTOR-4 protocol description
  (hfmodem.ssj.lol/pactor-4/) publishes real waveform constants, but PACTOR is an SCS product and the CC BY
  grant covers ONLY the author's copyright — no patent or trademark grant — so a clean-room C# reimplementation
  would be a huge, legally-fraught effort we could not honestly ship without a real PACTOR-4-capable rig to
  verify against. Revisit ONLY as an optional rigctld client, or if the PACTOR-4 patent/trademark picture
  clearly opens. Needs an explicit go.
- (add other parked ideas here as they come up, with a one-line rationale.)
