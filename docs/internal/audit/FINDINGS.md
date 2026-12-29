# IcomRigControl — Findings Ledger

Every audit and test session, newest first, and what happened to each finding.
(KE4CON Engineering Standard — `standards/QA.md` and `standards/AUDIT-TRAIL.md`, §2.)

Status: ☑ fixed (name the regression test) · ◐ partial · ☐ open · ⏸ won't-fix (give the reason).

## Adoption audit — KE4CON Engineering Standard v1.5.0 (2026-12-19)

Reviewed 67acbb28f7 against Engineering-Standards 6dca62e482 (Full). Confirmed the Claude import, version workflow, Git attributes, ignore file and change log. The applicable standard documents matched upstream. This review covers repository setup. Product behavior remains unverified.

- ☐ Principles and audit trail. Record an independent source, relevant decision and observed result for the scenario below.
- ☐ Documentation. Run the existing rebuild and drift check. Check recovery steps against the current guide.
- ☐ QA and workflow. Confirm all three platform jobs on this revision.
- ☐ Distribution. Verify release evidence for applicable targets, including signing where required. Record any inapplicable gates with reasons.
- ☐ .NET. Check framework and package pins, cancellation and UI dispatch against STACK-DOTNET.md for applicable code.
- ☐ P17. Disconnect the radio while reading a profile. Restore the connection and verify the displayed frequency against the radio without transmitting. Record first use, repeat use and recovery by supported platform, including elapsed time, errors, prompts and help needed.

## Audit hooks — fill in once, keep current

| Hook | This project |
|---|---|
| **Languages / stack** | C# .NET 10 + Avalonia 12.1.0 — layers CivEngine (CI-V) → RigModel → Services → UI. Radios: IC-7300, IC-7300MK2, IC-705 (CLAUDE.md scope lock). |
| **Build command** | `dotnet build IcomRigControl.slnx` (0 warnings, 2026-12-12, Linux) |
| **Test command** | `dotnet test IcomRigControl.slnx` (1,639 passed, 0 skipped, 2026-12-12, Linux) |
| **Coverage command** | `dotnet test IcomRigControl.slnx --collect:"XPlat Code Coverage"` (coverlet.collector) |
| **Static analysis / lint** | SDK analyzers, `Nullable` enabled in every project. No warning gate in CI yet (see the adoption audit below). |
| **Run / launch the app** | `dotnet run --project IcomRigControl.UI` (`--headless-server` for the Raspberry Pi) |
| **Input-parsing surfaces** (fuzz targets, M3) | CivEngine: CivFrameParser, BcdCodec, ScopeDataDecoder, MeterDecoder, DStarRxDecoder, DPrsPositionCodec, AprsParser, Ax25Decoder, HdlcDeframer, WsprMessageUnpack. RigModel: CivNetworkProtocol, TcpCivTransport. Services: AdifReader, DxSpotParser, Ft8MessageParser, WsjtxMessages, ContactPacketParser, CtyDatabase, Ics205PdfReader/Ics205Importer, HrdSqliteBridge, RigctldProtocol, WebRemoteServer/WebSocketHandshake, SettingsService.Load, BackupService restore. |
| **Reference oracle** (M2) | The Icom CI-V references for the IC-705, IC-7300MK2 and IC-7300 (CLAUDE.md "Key References") — CI-V encode/decode and meter formulas byte-for-byte; Hamlib meter tables (community). |
| **Concurrency hot spots** (M5) | Transceiver poll and scope loops; SerialCivTransport/TcpCivTransport write gates; CivTcpServer; WebRemoteServer; RemoteAudioLink/JitterBuffer; QsoLogger write path; RadioInfoUdpBroadcaster; audio capture threads; Scheduler; SwrProtection. |
| **Security-sensitive surfaces** (M6) | CivTcpServer, WebRemoteServer, RigctldServer, HomeAssistantMqttBridge (accepts PTT), PushNotifier, cloud-log clients (LoTW, Club Log, eQSL, QRZ, Cloudlog), secrets in settings.json. |
| **Real-world side effects** (P8) | **Transmit** (PTT `1C 00`) through Transceiver, guarded by `TransmitInhibited`, from AprsBeaconService, AudioTransmitter, LiveRttyTransmitter, MacroRunner, SwrProtection, WebRemoteServer, RigctldServer, HomeAssistantMqttBridge, RemoteAudioViewModel; radio power on/off (CI-V 18); memory writes; HRD database writes; log uploads; Winlink send. Every transmit path is safety-critical. |
| **Canonical spec / docs to check against** (M9) | Icom CI-V references; ADIF; APRS 1.0.1; ARRL contest rules; CLAUDE.md; the generated User Manual (`docs/user-manual/` → `docs/published/`). |
| **Known-latent list** | Not yet a single list — pending real-hardware items are scattered through CLAUDE.md (see the adoption audit). |

---

## Candidates for the standard

Lessons from this project that may belong in the KE4CON Engineering Standard for every project
(ADOPTION.md, "How the standard grows"). One line each: the rule or method, the evidence, and why it is
general. Mark ☑ with the standard's version once promoted.

None yet.

---

## Sessions

### 2026-12-29 — Many PSK signals at once: measured with our own made-up signals

Method: measurement on a computer. Nine made-up signals at once, 6 to 40 dB above the noise in a channel one baud wide, two of
them only 55 Hz apart, from our own `PskModulator`; plus plain noise.

- ☑ PSK31, 8 runs: all nine read in 6 runs and eight in 2 (missed: once the weaker of the close pair, once the 6 dB one). No
  false lines.
- ☑ PSK63: the weaker of the close pair is always missed (the two overlap), and one other was missed once. No false lines.
- ☑ Plain noise, 15 minutes at each speed, on the final code: no false lines. `PskBandTests.PlainNoiseAndSteadyTones_ListNothing`
  repeats a shorter run.
- ☑ Fault found in `PskDecoder` (PR 228): a strong signal 500 or 1000 Hz away folded in and was read on the wrong tone. Test:
  `PskModesTests.AStrongSignalFurtherAway_DoesNotFoldIn`.
- PSK125 is not offered: beside very strong signals it gave some false lines.
- Load: about 7 % of one core on the build computer. Not measured on a Raspberry Pi.
- Not covered: real off-air signals; signals made by any other program.

### 2026-12-29 — Ham Radio Deluxe link (for DM780): checked against published sources only

Method: M2 (reference oracle), on paper and on a computer. Requests: HRD Software's forum post "HRD Radio Control API"
(forums.hamradiodeluxe.com/node/34951), read through a page reader because the site did not answer directly. Message header
and start-up order: JS8Call's HRDTransceiver.cpp (community, one source). DM780's own address and port settings: HRD's DM780
V5 user guide, p.11.

- ☑ The start-up steps of the published client, repeated over a real connection, all get usable answers. Test:
  `HrdRadioServerTests.PublishedClientsStartUp_Works`.
- ☑ Receive-Only refuses to key; losing the program, or stopping the link, while transmitting unkeys the radio. Tests:
  `Transmit_IsRefusedInReceiveOnly`, `LosingTheProgramWhileTransmitting_UnkeysTheRadio`.
- ☐ DM780 itself: which requests it sends, whether it accepts our name and version, and whether it uses the text or the binary
  form. Needs the Windows computer with HRD.
- ☐ The forum post describes the S-meter answer two ways. We follow its example, "S4,65,255".
- Not covered: JS8Call and WSJT-X themselves were not run against the link, and no real radio was used.

### 2026-12-29 — SSTV: 18 picture types and a new receiver, checked against slowrx

Method: M2 (reference oracle). slowrx (GPL) was built as a separate command-line program and given our transmissions as sound,
with made-up pictures, on a computer. Every timing is from the Dayton paper itself, compared with slowrx's own table and
with the published source of pySSTV; the length of all 18 pictures matches the paper's printed times to 0.1 s.

- ☑ slowrx recognized all 18 types from their headers and drew all of them. Test (our side): `SstvModesTests`.
- ☑ FOUND: the old receiver (Martin M1, Scottie S1, Robot 36) found no picture at all at 8 dB of signal over noise, because it
  measured frequency on unfiltered audio. FIXED: a new header search and picture reader. Closeness to the original picture (dB,
  higher is better), noise in a 250 to 2850 Hz channel:

  | Mode | 25 dB: old / new / slowrx | 8 dB: old / new / slowrx | 1 dB: old / new / slowrx |
  | --- | --- | --- | --- |
  | Martin M1 | 20.9 / 31.9 / 28.1 | none / 27.1 / 21.5 | none / 22.6 / 19.0 |
  | Robot 36 | 18.9 / 22.3 / 20.8 | none / 21.0 / 16.2 | none / 18.2 / 15.3 |
  | Scottie DX | - / 38.7 / 28.2 | - / 31.1 / 24.6 | - / 26.2 / 23.8 |
  | PD120 | - / 26.8 / 21.3 | - / 24.0 / 13.8 | - / 20.9 / 15.8 |

  The number also counts a picture shifted by a dot or two, which costs slowrx some of its score; the eye would forgive that.
- ☑ Slant from a sender's clock 0.1 % off, and colors wrong from mistuning, are both corrected. Tests:
  `SenderWithADifferentClock_DoesNotMakeThePictureSlant`, `MistunedSignal_StillHasTheRightColors`.
- ☑ The last line of a live picture is now read when all of it has arrived; before, up to 2 % of it could be missing.
- ☐ Not done: a second sender. Pictures made by another program were not fed to our receiver, only our own.
- ☐ Not covered: any radio, any real signal, fading paths, each platform's sound device, the load on a Raspberry Pi.

### 2026-12-29 — Seven kinds of Hell, checked against fldigi

Method: M2 (reference oracle). fldigi's own Hell source was built as a separate command-line program and used as the other
station, on a computer, with made-up text; the received pictures were compared by eye.

- ☑ Each program paints readable letters from the other in all seven kinds, with and without noise. In noise our picture was at
  least as clear as fldigi's in every kind, and much clearer in the three two-tone kinds.
- ☑ Speeds, tone distances and which tone is a dot are fldigi's. Test: `HellKindsTests`.
- ☑ fldigi cuts most of the last dot of each stroke away in Slow Hell, because its 4 ms fall starts with the dot. Ours falls at
  the end, so the letters are full height on both programs.
- ☐ The green Signal present hint in the four on-and-off kinds can also light on plain noise (as it did before).
- ☐ Not covered: any radio, any real signal, fading paths, each platform's sound device, reversed sideband.

### 2026-12-29 — PSK31 to PSK250 and QPSK31 to QPSK250, checked against fldigi

Method: M2 (reference oracle). A separate command-line program was made from fldigi's own filters, Viterbi decoder, Varicode
and receive and send steps (psk.cxx), and used as the other station, on a computer, with made-up text. Squelch off in fldigi's.
Share of the text copied (8 runs each), symbol strength over noise 9 dB / 7 dB:

| Mode | fldigi | Ours before | Ours now |
| --- | --- | --- | --- |
| PSK31 | 0.99 / 0.82 | 0.39 / 0.25 | 0.99 / 0.79 |
| PSK63 | 0.99 / 0.83 | 0.75 / 0.44 | 1.00 / 0.90 |
| PSK125 | 0.93 / 0.70 | 0.59 / 0.42 | 1.00 / 0.92 |
| PSK250 | 1.00 / 0.88 | 0.94 / 0.64 | 1.00 / 0.90 |
| QPSK31 | 0.86 / 0.63 | 0.13 / 0.09 | 1.00 / 0.97 |
| QPSK63 | 0.89 / 0.55 | 0.10 / 0.07 | 1.00 / 0.93 |
| QPSK125 | 0.83 / 0.48 | 0.14 / 0.08 | 1.00 / 0.98 |
| QPSK250 | 0.97 / 0.71 | 0.19 / 0.11 | 1.00 / 1.00 |

- ☑ The receiver copied weak signals much worse than fldigi's. Rebuilt. Test: `PskModesTests.CopiesThroughNoise`.
- ☑ An odd number of idle zeros cost the first letter (the manual called this normal). Test: `EveryLetterCopies_TheFirstOneToo`.
- ☑ There was no squelch, so noise printed as letters. Test: `PlainNoiseAndASteadyToneStayQuiet`. A few letters in ten minutes
  of noise can still print, more in the fast modes.
- ☑ fldigi lost the last letter of our QPSK messages: the ending was too short for its error correction. Now 72 zeros or more.
  BPSK now ends with a steady tone, as fldigi's does. Test: `Bpsk_EndsWithASteadyTone`.
- ☑ Our QPSK code table (from the ARRL page) equals fldigi's polynomials in all 32 entries. Test: `QpskCode_IsTheOneFldigiUses`.
- ☑ Each program reads the other in all eight modes.
- ☐ At 5 dB, where neither copies more than two thirds, PSK63 copied slightly less than fldigi's (0.50 against 0.62).
- ☐ Not covered: any radio, any real signal, fading paths, and each platform's sound device.

### 2026-12-29 — Throb, checked against fldigi

Method: M2 (reference oracle). fldigi's own Throb source was built as a separate command-line program and used as the other
station, on a computer, with made-up text. All six settings.

- ☑ Our tones are the same as fldigi's, and each program reads the other. Test: `ThrobTests.Sender_MakesTheSameTonesAsFldigi`.
- ☑ In noise (3 levels, 6 runs each, on center) our receiver copied more of the message than fldigi's at the two levels where
  most of it can be read (`Receiver_CopiesThroughNoiseAndOffTune`).
- ☐ At the third level, where fldigi reads under 60 % and the rest is wrong letters, ours shows less than fldigi with its
  squelch off, because it stays quiet instead. Accepted: Weak signals reaches further.
- ☑ On 10 minutes of plain noise it prints nothing in any setting (`Receiver_StaysQuietOnSilenceAndNoise`).
- ☑ fldigi sends '-' in plain Throb but shows it as '='. Ours sends the same tones and shows '-'.
- ☐ A few stray letters can print just before or after a message (stated in the User Manual).
- ☐ Not covered: any radio, any real signal, fading paths, and each platform's sound device.

### 2026-12-29 — DominoEX and THOR, checked against fldigi

Method: M2 (reference oracle). fldigi's own DominoEX and THOR functions were built as a separate command-line program and used
as the other station, on a computer, with made-up text. All 16 settings. fldigi ran without its optional input filter.

- ☑ Our tones are the same as fldigi's, and each program reads the other. Test: `IfkTests.Sender_MakesTheSameTonesAsFldigi`.
- ☑ In noise (DominoEX 4, 8, 11, 16, 22 and THOR 8, 11, 16, 22; 3 levels, 6 runs each, on center) our receiver copied at least as
  much of the message as fldigi's at every level, on average (`Receiver_CopiesThroughNoiseAndOffTune`).
- ☑ On 10 minutes of plain noise it prints nothing in any setting (`Receiver_StaysQuietOnSilenceAndNoise`).
- ☐ A few stray letters can print just before or after a message (stated in the User Manual).
- ☐ Not covered: any radio, any real signal, fading paths, the settings listed as not built, and each platform's sound device.

### 2026-12-29 — MFSK, checked against fldigi

Method: M2 (reference oracle). fldigi's own MFSK functions were built as a separate command-line program and used as the
other station, on a computer, with made-up text. All nine settings.

- ☑ Our tones are the same as fldigi's, and each program reads the other. Test: `Sender_MakesTheSameTonesAsFldigi`.
- ☑ In noise (5 runs for each setting and level, on center) our receiver copied the message at least as often as fldigi's at
  every level tried. It also copies off center, up to four tones (`Receiver_CopiesThroughNoiseAndOffTune`).
- ☑ On 10 minutes of plain noise it prints nothing in any setting (`Receiver_StaysQuietOnSilenceAndNoise`).
- ☐ A few stray letters can print just before or after a message (stated in the User Manual).
- ☐ Not covered: any radio, any real signal, fading paths, MFSK pictures, and each platform's sound device.

### 2026-12-29 — Starting Ham Radio Deluxe's programs

Sources: HRD's features page (the five programs); HRD's own V6 support sheet for the Logbook fix on Windows 1709 (the folder and
HRDLogbook.exe); installed-file lists of HRD 6.5 and 6.7 on advanceduninstaller.com (community) for the other file names.

- ☑ Companion Programs looked for `HRD Software\HRDv6\Ham Radio Deluxe.exe`, which neither source knows. Now `HRD Software
  LLC\Ham Radio Deluxe\HamRadioDeluxe.exe`. Test: `UsualPlaces_UseHrdsRealFolderAndFileName`.
- ☐ On a real Windows computer with HRD 6.10: all five file names, and that each program starts (TESTING_CHECKLIST).

### 2026-12-29 — Olivia and Contestia, checked against fldigi

Method: M2 (reference oracle). fldigi's `pj_mfsk.h` was built as a separate command-line program and used as the
other station, on a computer, with made-up text. All 18 Olivia and 19 Contestia settings.

- ☑ fldigi's signal is read by our receiver, and our signal by fldigi's, in all 37 settings (clean signal). Encoder
  pinned by `Encoder_MakesTheSameTonesAsFldigi`.
- ☑ In noise our receiver copied every case fldigi's receiver copied. (Same noise, one run for each setting and level.)
- ☑ At fldigi's lowest squelch (3.0) plain noise printed 164 to 1,587 characters in 10 minutes. Default is now 3.5: 0 to 2
  (`Receiver_StaysQuietOnSilenceAndNoise`); 3.0 stays available as Weak signals.
- ☑ A stop pressed before the sound device had opened would have been lost and the whole message sent. AudioTransmitter now
  keeps asking until the audio ends (`Stop_BeforeTheAudioStarts…`, `Stop_WhileThePlayerIsStillOpening…`).
- ☐ Not covered: any radio, any real signal, fading paths, and sending through each platform's sound device.

### 2026-12-29 — Contacts into HRD Logbook (found while studying DM780)

Source: the code on main; HRD Software's Logbook Validator page (utilities.hamradiodeluxe.com/HRD_Logbook_Validator.html,
its own code read); Cloudlog's install.sql (community) for COL_FREQ as a bigint.
- ☑ HrdSqliteBridge's write had no caller outside the tests, though the guides said contacts go into HRD. Now HrdLogWriter.
  Tests: HrdLogWriterTests.LoggingAContact_AddsItToHrd_AfterCopyingTheLog, MainWindow_StartsAndStopsTheHrdWriter.
- ☑ That write used YYYYMMDD, HHMM and MHz; HRD 6.9+ keeps YYYY-MM-DD, HH:MM:SS and whole Hz. The old tests used a made-up
  layout, so they passed. Test: HrdLogWriterTests.Contact_IsStoredInHrdsOwnFormat_WithEveryFilledInBox.
- ☐ On a copy of a real HRD 6.10 logbook (TESTING_CHECKLIST): the layout check accepts it, HRD shows the contact correctly
  (open and closed), and HRD's own derived fields (country, distance) being blank does no harm. The bands' upper or lower
  case follows the newest contact in the log.

### 2026-12-24 — The program follows the radio (state sync)

Source: the code on main (Jim asked whether changes on the radio show in the program and the other way round); IC-705
CI-V ref (v1) p.4, IC-7300MK2 CI-V ref p.4 and IC-7300 manual 11a p.19-3, each rendered and read and checked with pdftotext.
- ☑ Found: only frequency, mode (CI-V Transceive), meters, filter width (on a mode change) and the scope's mode and span
  followed the radio. Knobs and switches were read once at connect, split never (optimistic), FIL1-3 never, and connect
  TUNED THE RADIO TO 14.074 MHz. Fixed: Transceiver state sync (TransceiverStateSync.cs): every second 03, 04, 0F, 25 01;
  the knobs and switches a slice of 10 per second; connect reads 03/04 instead of tuning. Tests: StateSyncTests.
- ☑ Split read 0F (no data): 00 off / 01 on on all three; the IC-705 also answers 11 DUP- / 12 DUP+. Test:
  StateSyncTests.Ic705_SplitRead_ReportsDuplexDirection.
- ☑ A read reply that crosses the program's own change no longer snaps a knob back: values the program sent are held
  1.5 s (not read, replies ignored). The radio's own 00/01 reports are always taken. Tests:
  StateSyncTests.LevelReply_RightAfterTheProgramSetIt_IsIgnored_ThenTakenLater, FrequencyReadReply_DuringHold_*,
  HeldItems_AreNotAskedFor. Two older tests that inject a reply straight after a set now switch the hold off.
- ☑ FIL1/2/3 now follows the radio (the 04 / 01 reply's filter byte). Test: StateSyncTests.ModeReply_CarriesFilterNumber.
- ⏸ No radio can be asked which VFO (A/B) is selected (07 is set-only in all three references): SelectedVfo is the
  program's own choice, Unknown until then. Radio Menu items are still read on open and Refresh only (about 360 items).
  The data flag (USB-D) is not in the 04 reply and is not followed.
- ☐ On the radios (TESTING_CHECKLIST): that the extra reads leave the meters and waterfall smooth over USB and the network.

### 2026-12-24 — IC-7300 Radio Menu from manual 11a; scope edges on all three radios (full-control pass)

Source: IC-7300 full manual 11a (icomeurope.com, IC-7300_ENG_IM_Advanced_11a_web.pdf), command table PDF pp.161-165
(19-3..19-7) and the format pages 19-9, 19-10 and 19-12, rendered and read; MK2 CI-V ref pp.11-12 and 22; IC-705 CI-V
ref (v1) p.20.
- ☑ Rebuilt the IC-7300 catalog from 11a with both extractors (new "code7300" format: 11a prints the item number in
  its own column). They agree on all 217 items except 0024, 0078 and 0155, the same three the 12b allow list held
  (one tool keeps only an item's first option row); checked on the rendered page. Every active item typed the same as
  from 12b except 0157 (now 1-9999, as 11a prints it). 11a adds items 0200-0217. Test: Ic7300RadioMenuTests.
- ☑ Typed from the format pages: split offsets 0031/0032 (p.19-10, same 4-byte layout as the IC-705 and MK2), eight
  colors (p.19-9), key settings 0198-0203 (p.19-12; the MIC table prints BAND DOWN for both 08 and 09, kept as printed),
  PTT port 0217. 0035, 0049 and 0059 were deferred only because the extractor missed the data "00 or 01".
  Tests: Ic7300RadioMenuTests.FormatPageItems_AreTyped, FullCivGroup1Tests.RadioMenu_SplitOffsetItems_AreActiveOffsetsOnAllThreeRadios.
- ☑ New "edges" type: band-scope fixed edges, lower then higher edge in kHz, BCD low digit first (1 kHz|0, 100 kHz|10 kHz,
  10 MHz|1 MHz, plus 0|100 MHz on the IC-705). IC-7300 0112-0150 + 0204-0216 (bands from each row's own text; the table
  misprints "edge 2" for 0144), MK2 0152-0203 (bands from the page's sub-headers, page and text dump agree), IC-705
  0188-0238 (band and edge from the row text, both extractors agree). A pair outside the band or backwards is refused
  before sending. Tests: Ic7300RadioMenuTests.ScopeEdges_*.
- ☑ BUG FIXED: IC-705 0248 Present Number ("0001 ~ 9999") was hidden as deferred. Test: ScopeEdges_OnTheMk2AndIc705_UseTheSameType.
- ⏸ Still not shown: IC-7300 0091 opening message (text), IC-705 0286/0312/0314/0326/0328/0346 (manual position, course,
  alarm group), MK2 network address and port items (on purpose).
- ☐ On the radios (TESTING_CHECKLIST). 11a's firmware level is not printed on those pages: an older IC-7300 may not
  answer items 0200-0217.

### 2026-12-24 — Radio Menu: IC-705 items 0239-0362, colors, pick-lists (full-control pass, group 7b)

Read the IC-705 CI-V Reference v1 (2020-07-21) pp.11-15 and p.20, and the IC-7300MK2 CI-V Reference pp.13-14 and p.22,
rendered. Both extractors (pdfplumber, PyMuPDF) were re-run on those pages; crosscheck.py agrees except for seven
image-verified allow-listed codes (0291-0294, 0310, 0324, 0335: the tools differ only in option prose).
- ☑ FIXED (found in group 7a): the IC-705 catalog stopped at item 0238. run_pipeline.py now reads the v1 reference's
  pp.12-15 for items after 0238 and merges them (each with a `source` field). 124 items added. The catalog was
  first built from the newer reference 4b, which is not in the cloud: v1 matches 4b on 233 of the 236 items both
  have (the three that differ are newer in 4b), so the numbering is stable. Test: FullCivGroup7bTests.Ic705_Catalog_RunsTo0362.
- ☑ FIXED: the extractors missed codes with a footnote mark ("0339*6") and headings with no ">" (VOICE, VOX, GPS,
  NB, CD), and PyMuPDF's last row (0362) swallowed the rest of the page.
- ☑ BUG FIXED: pick-lists stopped at the first ")" inside a label, did not spell out ranges ("00=0.0s ~ 20=2.0s"),
  and missed "to" and a missing "=". About 60 enum items on the three radios showed only one or two choices.
  type_catalog.py now reads balanced brackets and fills every code in the item's data range; the CI catalog test
  now fails if any code in an enum's "NN ~ MM" range has no choice. Tests: FullCivGroup7bTests.PickLists_HaveEveryChoice,
  RadioMenuCatalogValidationTests.
- ☑ BUG FIXED: IC-705 items 0173-0183 (scope colors and settings) were filed under SD Card. Test: Ic705_Catalog_RunsTo0362.
- ☑ Color items (IC-705 ref p.20, MK2 ref p.22: R, G, B, each 2-byte BCD 0000-0255): 8 on the IC-705, 12 on the
  MK2, typed "color" with sliders. Test: FullCivGroup7bTests.Color_IsThreeTwoByteBcdParts, ColorItems_AreTypedAndEditable.
- ⏸ Left deferred on purpose: the MK2's IP address, gateway, DNS and port items (0101-0106, 0110-0112). Writing them
  from the program could cut off the network link in use. Text items (names, My Call, NTP server) are not shown.
- ◐ The IC-7300's deferred items: its manual pp.19-10 to 19-12 are still not read. One inconsistency noted: the
  IC-7300 manual lists only OFF/ON for item 0098 but gives the range 00-02 (the IC-705 and MK2 say 01 = 10s Hold,
  02 = ON), so code 2 shows as "2". The MK2 raw extractions were not regenerated (their typed result is the same).
- ☐ On the radios (TESTING_CHECKLIST); re-check items 0239-0362 against reference 4b on Jim's Mac.

### 2026-12-24 — Voice announce, radio NTP, CI-V output for ANT, key settings (full-control pass, group 7a)

Read the IC-705 CI-V Reference (pp.3, 15, 20, rendered), the IC-7300MK2 CI-V Reference (command table, pp.21-22,
rendered) and the IC-7300 full manual command table (p.19-3).
- ☑ 13 00 / 01 / 02 announce on all three radios (the IC-7300 manual lists the same three). Tests:
  FullCivGroup7CodecTests, FullCivGroup7TransceiverTests.Announce_IsSentOnEveryRadio.
- ☑ 1A 07 00/01 and 1A 08 (00 accessing, 01 succeeded, 02 failed) on the IC-705 and MK2 only; 1C 04 on the MK2 only.
  Tests: FullCivGroup7TransceiverTests.
- ☑ BUG: RadioMenuCatalog encoded and decoded "enum" and "signed" items as plain binary; Icom's 1A 05 data is BCD
  ("00 ~ 20"), and Hamlib's icom.c BCD-encodes them too (community). Ten items had codes of 10 or more (VOX delay,
  CW dot/dash ratio 28-45, keyer repeat time, Phones level, DV TX delay, MK2 subnet mask and others) and went out
  wrong; +5 on a signed item went out as 0x0A instead of 0x10. The old test asserted the wrong byte. Tests:
  RadioMenuTests.Encode_Decode_Enum_IsBcd_ForTwoDigitCodes, Encode_Decode_Signed_MapsMinusFiveToPlusFive.
- ☑ MK2 items 0057-0062 and 0264, IC-705 items 0074-0077 typed from their "See p." format tables (rendered page and
  text dump agree), added to the pipeline's CORRECTIONS in type_catalog.py and applied to the committed catalogs.
  Test: FullCivGroup7CodecTests.KeyCustomizeItems_AreTypedFromTheReference.
- ☐ FOUND, NOT YET FIXED: the IC-705 catalog stops at item 0238. run_pipeline.py reads PDF pages 6-11 only, and the
  IC-705 reference's table runs on to item 0362 (audio scope, decode, GPS, display). Group 7b. Validation could not
  catch it (contiguity and count were checked only within the pages read).
- ◐ Still deferred: color items (6-byte RGB), IP address and port items, and the IC-7300's deferred items (its
  manual pp.19-10 to 19-12 not yet read). Group 7b.
- ☐ On the radios (TESTING_CHECKLIST).

### 2026-12-24 — Intermittent test failure on the Mac (TransceiverScopeTests)

The Mac session caught it: 1 failure in 3 full runs on main 6acfa8d, StartScopeAsync_SendsHalfSpanForTheRequestedFullWidth
(TransceiverScopeTests.cs:152), InvalidOperationException "Collection was modified".
- ☑ Confirmed a test-only problem. FakeCivTransport.WrittenFrames was a plain List: the scope loop started by
  StartScopeAsync kept appending on a pool thread (StopScope cancels but does not wait) while Assert.Contains walked it.
  SerialCivTransport, IcomLanTransport and TcpCivTransport each hold a write gate, so the app is not affected.
  Fixed by guarding the fake's list and returning a copy on every read. Never reproduced in the Linux container (8 full
  runs earlier, 50 scope-class runs now); the new test reproduces it at once on the old fake and passes on the new one.
  Test: FakeCivTransportTests.WrittenFrames_CanBeReadWhileAnotherThreadWrites.

### 2026-12-24 — IC-705-only settings (full-control pass, group 6)

Read the IC-705 CI-V Reference command table (pp.4-5, 15, 16, rendered) and the "DV Digital code squelch setting"
format (p.23, rendered: one byte, first and second digit 0-9). The IC-7300MK2 reference has none of these commands.
- ☑ 16 5B (00 OFF / 01 DSQL / 02 CSQL), 16 5D (00-03, 06-09), 1A 0A (00-02), 22 02-05 (one BCD byte each; 22 05 is
  00-10) and 1B 07 (one BCD byte 00-99). wfview's IC-705 rig file (community) also lists 16 5D as "Tone Squelch
  Type" and 1B 07 as "CSQL Code". Tests: FullCivGroup6CodecTests.
- ☑ Nothing is sent to the IC-7300 / MK2; out-of-range CSQL codes are refused; replies update the state, and a 22
  reply (which the frame parser leaves without a sub-command) is read with its sub-command as the first data byte.
  Tests: FullCivGroup6TransceiverTests.
- ◐ 24 00 00/01 "TX output power setting" left out: the reference does not say what it switches and no second
  source uses it. 22 00 (DV TX data, goes out over the air) and 22 01 (auto DV RX data output) left out on purpose.
- ☐ On the IC-705 (TESTING_CHECKLIST).

### 2026-12-24 — TX band edges (full-control pass, group 5)

Rendered "Band edge frequency settings" in the IC-705 CI-V Reference (booklet p.16, PDF p.17) and the IC-7300MK2 CI-V
Reference (p.16) and read the twelve circled fields; the IC-7300 full manual's command table (p.19-7) lists 1E 00-03.
- ☑ 1E 01 / 1E 03 data = edge number (01-30), lower edge (5-byte frequency BCD), 2D, higher edge (5-byte BCD); the
  two references agree (the 705 allows a 100 MHz digit up to 4). Tests: FullCivGroup5CodecTests.
- ☑ Counts (1E 00 / 1E 02) are read first, then every edge; a user edge can only be set after it was read, and the
  app reads it back. Tests: FullCivGroup5TransceiverTests.
- ◐ The count reply is taken as one BCD byte (the MK2 reference says 1E 02 returns "30"); the 7300's 1E layout is taken
  from the two references (its manual page 19-8 was not read).
- ☐ On each radio (TESTING_CHECKLIST).

### 2026-12-24 — The radio's own memory keyer (full-control pass, group 4)

Read "Keyer memory character entries" / "Keyer memory content" in the IC-705 CI-V Reference (p.20) and the IC-7300MK2
CI-V Reference (p.19); the IC-7300 full manual's command table (p.19-4) lists 1A 02 and p.19-10 has the same table
(read through two web copies whose text is partly garbled, so its 70-character limit is taken from the two references).
- ☑ 1A 02 = channel byte 01-08, then the text (bytes 2-71, up to 70 characters); the two references agree.
  Tests: FullCivGroup4CodecTests.Read_Is1A02PlusChannel, Write_SendsChannelThenAscii.
- ☑ One or more spaces clears a channel; only the table's characters are sent. Tests: Write_EmptyTextIsOneSpace_WhichClears,
  Clean_KeepsOnlyTheReferenceCharacters_AndCapsAt70.
- ☑ Write replaces the radio's text (P4): the Write button stays off until that channel has been read.
- ☐ Each radio's reply for an empty channel (spaces or nothing) and the FA for a second * (TESTING_CHECKLIST).

### 2026-12-24 — Memory channels and scan (full-control pass, group 3)

Read the memory and scan rows of the IC-705 CI-V Reference (p.3), the IC-7300MK2 CI-V Reference (pp.4-5) and the
IC-7300 full manual's command table (p.156).
- ☑ 09 write, 0A memory to VFO and 0B clear carry no data; 08 0100 / 0101 are P1 / P2 on the 7300 and MK2; the
  705's 08 A0 takes a two-byte group (0100 = call channels). Tests: FullCivGroup3CodecTests.
- ☑ 0E 24 (mode select scan) is in the 705 reference only; the 705 has channel 00, the others start at 01.
  Gated. Tests: ModeSelectScan_IsIc705Only, ModelOnlyCommands_SendNothingElsewhere.
- ☑ Scan resume (0E D0/D3) has no read; the app shows what it last sent. Test: ScanResume_RemembersWhatWasSent.
- ☑ Write and Clear change the radio's memory (P4/P8): one guarded path each, a second click within four seconds.
- ☐ Every new control on each real radio (TESTING_CHECKLIST §4).

### 2026-12-23 — The radio's own scope settings (full-control pass, group 2)

Read the scope rows of the IC-705 CI-V Reference (2020-07-21, pp.15-16) and the IC-7300MK2 CI-V Reference
(p.5 table, p.25 formats); Hamlib's icom_defs.h / ic7300.c (community) as the second source.
- ☑ 27 17 hold, 27 1A sweep speed and 27 1D VBW carry two bytes (fixed 00, then the value); 27 1B, 27 1C and
  27 20 carry one. Both references agree. Test: FullCivGroup2CodecTests.SetScopeSetting_HasTheReferenceDataField.
- ☑ 27 14 02/03 (SCROLL-C/F) and 27 20 (marker position) are in the MK2 reference only; the 705 lists Center/Fixed.
  Gated to the MK2. Tests: ScrollModes_AreTheMk2Codes, ScrollMode_FallsBackOffTheMk2, EachRadioOffersOnly….
- ⏸ IC-7300: 27 1B (scope during TX) and the scroll modes are in Hamlib (community) but not confirmed in the
  7300 manual, so they are left off the 7300 until a real radio or the manual shows them.
- ☐ Every new button on each real radio (TESTING_CHECKLIST §4).

### 2026-12-21 — Every CI-V command Icom publishes, against the program (full-control pass, group 1)

Jim asked that the program operate everything the radio lets a computer operate. Read the whole command table
(pp. 3-15) of the IC-705 CI-V Reference (2020-07-21) and the IC-7300MK2 CI-V Reference, column by column
(pdftotext cropped per column; format diagrams rendered as images: 705 pp. 16 and 19, MK2 p. 20). The IC-7300
has no CI-V booklet; its full manual §19 (manualslib copy) and Hamlib `rigs/icom/ic7300.c` (community) were the
cross-checks. The gaps were sorted into seven groups (the coverage matrix, "Full-control pass" section); group 1
is built here.
- ☑ DUP−/DUP+ were sent to the IC-7300 and IC-7300MK2, which have no duplex: the MK2 table lists 0F 00/01 only,
  and the IC-7300 manual's table has split but no duplex. The row is now IC-705 only and the Transceiver sends
  nothing on the other two. — `FullCivGroup1TransceiverTests.Duplex_IsIc705Only_RegressionForThe7300Family`
- ☑ Duplex offset 0C/0D (705), split offset 1A 05 0046 (705) / 0034-0035 (MK2), tuning step 10, AGC time
  1A 04, XFC 1C 02, RX ANT 12 00, 15 01/05/07, 16 32/58/65/66, 14 05 — bytes per the pages above.
  — `FullCivGroup1CodecTests` (all), `FullCivGroup1TransceiverTests` (all)
- ☑ The catalogs were regenerated with `type_catalog.py` from the committed two-tool raw; the only change is the
  three split-offset items (now type `offset`). — `FullCivGroup1CodecTests.RadioMenu_SplitOffsetItems_…`
- ◐ The coverage matrix listed TPF as 16 58; the references say TPF is 16 4F (the code was right) and 16 58 is
  the SSB transmit bandwidth, which was missing. Matrix corrected.
- ☐ IC-7300: its FM split offset format page (manual 19-10) has not been read, so items 0031/0032 stay hidden.
  15 01/05/07 on the IC-7300 rest on Hamlib only (community).
- Not covered: a real radio. The 2020 IC-705 booklet was used; the catalogs came from version 4b.

### 2026-12-20 — The picture-taking tool changed the owner's real settings (macOS)

Found while checking the installed app on the owner's MacBook Pro: `--capture-shots` was run directly, outside
`docs/screenshots/capture.py` (which is Linux only for this reason), and closed partway.
- ☑ The tool sets Receive-Only (`TransmitInhibited`) for one picture and the program saves it, so closing the tool
  early left it on in the real settings.json. The file was restored byte for byte. — The tool now redirects every
  folder to a throw-away one before the program starts (`AppPaths.RedirectTo`, `Program.Main`) and refuses to run
  otherwise (`ShotCapture.RunAsync`).
  — `AppPathsTests.Redirected_StartsInDemoMode_AndTurningOnReceiveOnlyStaysInTheThrowawayFolder`,
  `AppPathsTests.PictureTool_RedirectsBeforeTheProgramStarts_AndRefusesOtherwise`
- ☑ It also used the saved connection mode, so with Serial or Network set it would have opened the real radio
  (P8). A redirected run has no settings file and starts in Demo. — same test
- ☑ Sixteen folder lookups in twelve files asked the operating system directly and would have slipped past a redirection. All now
  go through `AppPaths`. — `AppPathsTests.Redirected_EveryFolderIsInsideTheThrowawayFolder_AndComesBackAfter`,
  `AppPathsTests.OnlyAppPaths_AsksTheOperatingSystemForAPersonalFolder`
- ☐ On macOS the program stops at start-up when the screen is off (Avalonia "not able to start the RenderTimer",
  -6661; seen twice, 22:59). It opens normally with the screen on. Not investigated further.
- Checked for real on macOS 27.2 (MacBook Pro, Apple silicon), Demo mode: a full run (57 pictures, DONE OK) and a
  run killed with `kill -9` right after the Receive-Only picture. Checksums of every file in the owner's settings
  and Documents/IcomRigControl folders were the same before and after both.
- Not covered: the tool on Windows; capture.py stays Linux only; no real radio was connected.

### 2026-12-19 — Transmit audio over the Icom network connection (decision F, part 3b)

Read the transmit packet from wfview (`icomUdpAudio::receiveAudioData`) and kappanhang (`audiostream.go`
sendPart1/sendPart2, `controlstream.go` stream request, `txseqbuf.go`); the radio settings from the
IC-7300MK2 CI-V Reference (1A 05 00 83 LAN MOD Level; 00 84/00 85 DATA OFF MOD / DATA MOD, 05 = LAN) with the
MK2 Basic Manual p.23 (SET > Connectors > MOD Input > DATA MOD), and the IC-705 CI-V reference (0117 WLAN MOD
Level; 0118/0119, 03 = WLAN) with the IC-705 Advanced Manual p.6-4 (SET > Connectors > MOD Input).
- ☑ Packet layout agrees: ident 0x0080, send-seq big-endian @0x12, data length big-endian @0x16, at most 1364
  bytes per packet; a 20 ms frame at 48 kHz goes as kappanhang's 0x56C + 0x244 packets.
  — `IcomLanPacketsTests.TxAudio_*` (3)
- ☑ Both sources ask for both directions by default (01 01 04 04, 48000 twice); now we do too.
  — `IcomLanPacketsTests.StreamRequest_Default_AsksForBothDirections_LikeKappanhang`
- ☑ Sent at real-time pace (60 ms up front, then 20 ms frames), every sample in order, sequence counting
  up; Clear drops the rest; nothing queued while closed. — `IcomLanTransportTests.TransmitAudio_*` (3)
- ☑ Clips return only after sending plus the radio's buffer (so un-key follows the last sound); Stop drops the
  rest; live streams drop rather than lag over 2 s; routing by device name. — `NetworkTransmitAudioTests` (7)
- ☐ Not covered: a real radio; key-to-sound delay; whether 150 ms of radio buffer is enough on Wi-Fi.

### 2026-12-19 — SWR meter for antenna tuning (screwdriver antenna, Chameleon F-Loop)

Jim asked how well the SWR meter tracks SWR while he tunes a screwdriver antenna and a magnetic loop. Read the
meter path in the code (`Transceiver.PollOnceAsync`, `MeterDecoder.DecodeSwr`, `RadioPanelViewModel`).
- ☑ The meter snapshot was built right after the read requests were written, before any reply, so every
  reading on screen was one poll (0.5 s) old. The poll now waits (bounded) for the cycle's last reply. —
  `SwrTransceiverTests.MeterSnapshot_CarriesThisCyclesSwr_NotThePreviousOnes`
- ☑ The poll was fixed at 2 readings a second with no faster mode. The Antenna Tuning window switches it to
  Po + SWR every 100 ms and puts the normal poll back on close. — `SwrTransceiverTests.TunePolling_*` (3)
- ☑ The SWR guard would unkey a tune carrier on an antenna still being tuned. While the window's capped
  carrier or sweep is keyed it does not; the controller enforces the power cap itself. —
  `SwrGuardTuneTests`, `TuneCarrierControllerTests.Carrier_Unkeys_WhenPowerRisesAboveTheCap`
- ☑ Tune carrier and sweep: power lowered before keying, Receive-Only honored, band limits, no-carrier and
  no-reply checks, time limit, Stop, and mode/data/filter/power/frequency put back. — `TuneCarrierControllerTests` (10)
- ☐ Which modes give a steady carrier on a CI-V PTT (RTTY default, AM, FM) — not confirmed on hardware;
  the no-carrier check catches a silent mode. Checklist §3a.
- ☐ `26 00` mode read on the IC-7300 (the app already writes `26 00` for the FT8 preset); falls back to `04`.
- Not covered: any real radio or antenna; the tone on macOS/Windows players (Linux build only); network timing.

### 2026-12-19 — Receive audio over the Icom network connection (decision F, part 3a)

Read the audio packet from wfview (`include/packettypes.h` audio_packet, `src/radio/icomudpaudio.cpp`
dataReceived, `include/audioconverter.h` toQAudioFormat, `src/radio/icomudphandler.cpp`) and kappanhang
(`audiostream.go`, `audio-linux.go`, `controlstream.go`).
- ☑ Packet layout agrees: 16-byte header, ident @0x10, send-seq @0x12, data length (big-endian) @0x16,
  samples from 0x18 (wfview `r.mid(0x18)`, kappanhang `r[24:]`). wfview takes any non-retransmit packet of
  0x20+ bytes; kappanhang sees only 0x244/0x56C at 48 kHz. — `IcomLanPacketsTests.Audio_*` (4)
- ☑ Codec 0x04 = 16-bit PCM mono, little-endian (wfview toQAudioFormat LittleEndian; kappanhang
  SAMPLE_S16LE), 48 kHz in both. — `IcomLanPacketsTests.Audio_ByteOrder_IsLittleEndian`
- ☑ Audio reaches the program as samples; a resent duplicate is passed on once.
  — `IcomLanTransportTests.ReceiveAudio_*` (2)
- ☑ 48 kHz is converted to each feature's rate without false tones (63-tap low-pass before decimation),
  with no seams between blocks; the network audio is an input in every list in Network mode and the
  default for radio-listening features there. — `NetworkRadioAudioTests` (15)
- ☐ Not covered: a real radio; audio level and latency; packet loss on Wi-Fi (kappanhang counts lost
  packets, we just play what arrives); transmit audio (part 3b); the headless server in Network mode.

### 2026-12-18 — Icom network protocol, grounding for the network connection (decision F, part 1)

Read the protocol from wfview (gitlab.com/eliggett/wfview, `include/packettypes.h`,
`src/radio/icomudp{base,handler,civdata,audio}.cpp`) and kappanhang (github.com/nonoo/kappanhang,
`controlstream.go`, `streamcommon.go`, `pkt0.go`, `pkt7.go`, `serialstream.go`, `passcode.go`), field by field.
- ☑ Passcode table: identical in both for codes 32–126 (checked by a script). — `IcomLanPacketsTests.Passcode_MatchesBothCommunitySources`
- ☑ Header, control, ping, login, token, stream-request, status, capabilities and CI-V data layouts agree; our
  token builder reproduces kappanhang's captured PC packet byte for byte except the 0x24 field below; the
  captured IC-705 replies (login, token, capabilities, stream, status) parse. — `IcomLanPacketsTests` (25)
- ☑ The whole login → CI-V → close sequence against a fake radio on loopback, including a resend request,
  a wrong password, a refused stream, no radio, and the radio ending the session. — `IcomLanTransportTests` (9)
- ☐ Sources disagree: CI-V open magic (wfview 0x04, kappanhang 0x05; we send 0x04) and token 0x24
  (wfview 07 98, kappanhang 00 00; we send 07 98). Settle on the real radios.
- ☐ kappanhang's packets write the session ids high byte first and wfview's low byte first; both work for
  their users, so the radio treats them as opaque. Confirm on the real radios.
- Not covered: any real radio; audio (handshake only, packets discarded); the Settings choice (part 2);
  Windows/macOS sockets (Linux only, though the code uses only .NET's cross-platform UdpClient).

### 2026-12-14 — Engineering Standard 1.4.1 (sync branch)

Compared the 1.3.2 copy at `8c131f4` with the shared standard. Checked the 12 generated files against `sync_standard.py` output from Engineering-Standards commit `5cca288`. This check covers the standards files only. Application behavior was outside its scope.

### 2026-12-12 — Guide pictures made by the program (standard 1.3.2)
- ☑ The harness (`--capture-shots`) existed, but nothing recorded which window became which guide picture, the
  shot list had drifted from the chapters (the Digital Modes pictures were renamed), and on the owner's
  computer the harness would read his real settings and logs. — New shot list from the chapters' own image
  references (97 rows) with each picture matched to its harness window by image comparison (89 matched),
  `docs/screenshots/capture.py` (Linux, isolated HOME/XDG), 89 pictures retaken (default theme, HELP menu).
- ◐ The two labeled dashboard figures keep their older pictures: `annotate_dashboard.py`'s callout positions
  were measured on an older layout and its label font is missing on Linux. Re-measure, then mark them scripted.
- ☐ 6 PHOTO pictures are missing (UAC prompt, IC-7300 rear / IC-705 side USB photos, Device Manager, CI-V menu,
  WSJT-X radio settings) — the owner's to take.
- Not covered: Windows/macOS rendering; PDFs not rebuilt.

### 2026-12-12 — Web manual on the standard's template; HELP menu (standard 1.3.1)
- ☑ The web reader had its own hard-coded guide list and older colors (`#14213d`/`#c8a84b`, not Look B), and
  no PDF downloads. — Replaced by the standard's `templates/build_reader.py` + `pages.yml`, unchanged.
- ☑ No Help menu and no About window (standard 1.3.1). — HELP menu (User Manual (online), What's new,
  About IcomRigControl) + `AboutWindow`; addresses in `AppInfo`. Test: `HelpMenuTests` (4). The menu was not
  clicked in a running app here — see the test checklist.

### 2026-12-12 — Adoption audit: KE4CON Engineering Standard 1.2.2 (M0, M9 against the standard; read-only)
Scope: the whole repository against every document in `standards/`. Build 0 warnings and 1,639 tests green
(Linux only). Not covered: Windows/macOS runs, git history (shallow clone), a full M1 code audit. Fixes go
in small pull requests, one topic each; items marked **(owner)** need Jim's decision.
- ☑ Findings ledger: audit hooks filled in; the 2026-08-15 sessions moved here from the old
  `AUDIT_METHODS.md` copy (deleted — the method catalog is now `standards/QA.md`); two stale statuses corrected.
- ☐ CLAUDE.md repeats the standard in about 240 lines (Cross-Platform Lesson, Avalonia/.NET version
  decisions, most Coding Standards and What-NOT-to-do bullets, Session Start Checklist, Documentation &
  Installer Standards). Remove, keeping every rule that is stricter than the standard.
- ☐ CLAUDE.md contradicts the standard: "the .pdf needs Word" (no LibreOffice fallback; there is no
  `make_pdf.py`); its documentation rules are an older copy of `standards/DOCUMENTATION.md`.
- ☑ CI builds and tests on Linux only, builds the csproj files rather than `IcomRigControl.slnx`, and does
  not fail on a new warning — fixed: three-OS matrix on the solution, `-warnaserror` in CI (`.github/workflows/ci.yml`).
- ☑ First Windows CI run (this PR): `NAudioPlayerTests.PlayAsync_WithValidSamples_CompletesWithoutThrowing`
  failed — the runner has no audio output device (COMException 0x80070490 from GetDefaultAudioEndpoint).
  Not an app bug: every PlayAsync caller catches or releases PTT in `finally`. Fixed in the tests: the
  playback test needs a default output device, and new `PlayAsync_WithNoOutputDevice_FailsWithComException`
  covers the no-device case (it is the one that runs on CI).
- ☐ No package smoke-test job in CI.
- ☑ `python docs/build_all.py --check` rewrites every published .docx and leaves them changed (the
  standard's `templates/build_all.py` restores what a check touched). — Fixed: the check now puts back every
  published file it changed.
- ☑ Packages not listed in CLAUDE.md (P15): System.IO.Ports, AvaloniaUI.DiagnosticsSupport,
  Avalonia.Controls.DataGrid, xunit, xunit.runner.visualstudio, Microsoft.NET.Test.Sdk, coverlet.collector;
  some listed without versions. `Avalonia.Controls.DataGrid` is referenced but unused. — Fixed: all listed
  with versions; DataGrid reference removed.
- ☑ No test asserts the loaded native SQLite version (STACK-DOTNET). — Test: `NativeSqliteVersionTests`.
- ☑ A stray empty file `0` was committed in #166. — Deleted.
- ☑ House style: the Warning callout in `docs/docs_generators/style.py` (`F5B7B1·B00020·7A0012`) differs from
  the model `style.py` (`FDECEA·D9534F·A32A2A`). The model wins. — Fixed; all .docx regenerated (PDFs: rebuild with Word).
- ☐ No highlighting of acronym, symbol or reference-code definitions in the guides (DOCUMENTATION).
- ☐ Gap numbering only in the User Manual; Installation, Programming and Digital Modes guides use 01–NN. **(owner: approve the Part layout)**
- ☐ Hardware test checklist is a single `docs/internal/TESTING_CHECKLIST.md`, not per-OS PDFs in
  `docs/published/` with ★ items tied to an Unverified list; missing from the CLAUDE.md manifest and `build_all.py`.
- ☐ No "Verified on real hardware" / "Unverified on hardware" lists in CLAUDE.md (P5). **(owner: what has been confirmed on which radio, firmware and date)**
- ☐ Changelog: most headings carry no PR number; no summary of history before 2026-12-03. Phase status lines lack dates/test counts.
- ☐ Release notes in `release.yml` still say macOS ships unsigned until the Apple secrets are set — signing is set up (DISTRIBUTION.md).
- ☑ Signing account, certificate profile and local signer folder are named in this public repository
  (`release.yml` comments, `build/sign-windows.ps1`). DISTRIBUTION.md: keep them out of public repositories.
  — Fixed (Jim, decision C): removed from the current files and the Programming Guide; the shim now finds the
  signer only through `SIGN_SCRIPT` / `SIGNING_DIR` and skips unsigned otherwise. Git history keeps the old
  names (accepted, as for SDS Studio); none of them is a secret.
- ☐ The draft-release job runs `if: always()`, so a draft is created even when a build failed. **(owner)**
- ☑ Web remote can run with an empty token, bound to all interfaces (monitor and tune without a token; transmit
  is blocked). P9: never run a remote-control server with an empty token. — Fixed (Jim, decision A): a token
  is always required (window, headless, and the server itself). Tests: `Constructor_RefusesBlankToken`,
  `RejectsWebSocket_WhenTokenIsMissing_AndIgnoresItsCommands`, `GenerateToken_IsThreeGroupsOfFourUnambiguousCharacters_AndVaries`.
- ◐ rigctld LAN mode has no token at all. Accepted exception to P9, recorded in CLAUDE.md: the Hamlib protocol
  cannot carry a password; loopback by default, LAN only by explicit opt-in with a warning.
- ☑ Settings and secrets (QRZ password, Club Log key, MQTT password, remote tokens) are in `settings.json` under
  Documents, which OneDrive/iCloud can sync. Standard: the per-user app-data folder, secrets in a separate file.
  — Fixed (Jim, decision B): app-data folder, `[Secret]` properties in an owner-only secrets.json, one-time
  move with read-back check, backups route both files. Tests: `SettingsSecretsTests` (9). Not yet run on a
  real Windows or Mac profile (see the test checklist).
- ☑ IC-7300MK2 is claimed as supported but not owned yet (P3). Record it as an explicit decision. — Done (Jim,
  decision D): CLAUDE.md records it; README, the Settings hint, the User Manual welcome and the Installation
  Guide nutshell say "not yet tested on a real MK2" until his MK2 arrives.
- ☑ CLAUDE.md is mostly feature history (~1,700 lines); WORKFLOW §8 moves history that no longer guides
  decisions to the changelog or planning notes. — Done (Jim, decision E): moved verbatim to
  `docs/internal/planning/BUILD_HISTORY.md` and `BACKLOG.md` (a line-count check confirmed no line was
  dropped); CLAUDE.md went from 2,237 to 600 lines and keeps a status headline per entry, the rules still in
  force, the hardware still to confirm, and decision records A–E.

### 2026-12-12 — Registered under the standard 1.2.2 (Pass 1; tier: Full, provisional)
Registration only: `standards/`, the CLAUDE.md import, this ledger, the changelog and the version check. Not covered: everything else.
- ☑ Adoption audit — done the same day (above).

### 2026-08-15 (session 2) — M1 Multi-Lens audit of the new feature code

Second pass, run after the large "light-years-ahead" feature drop (phone/tablet web
remote, Band DVR, CW/RTTY decode + RTTY transmit, HF APRS station, DXCC award/spot
alerts, propagation, push alerts, scheduler, clock/ID timer, SWR saver, grey-line).
Five parallel lenses (concurrency, correctness, security, spec, UI/persistence);
de-duplicated to the verified findings below. Suite: 452 tests green after fixes; every
☑ has a dedicated regression test **where the Tests project can reach the code** (it
references CivEngine/RigModel/Services but **not** UI, so UI-VM logic fixes are covered
by pattern-conformance to the documented CLAUDE.md rules, noted per row).

| Date | Method | Severity | File:line | Finding | Status |
|---|---|---|---|---|---|
| 08-15 | M1/M6 | CRITICAL | WebRemoteServer.cs | Remote transmit (PTT-on / TX toggle) was **not** gated on authentication — a client with the URL but no token could key the transmitter. Safety-critical (unidentified transmission). | ☑ transmit requires a configured token match (`authed`); `txAvailable` false without it; constant-time token compare (`FixedTimeEquals`); regression tests for allow/refuse |
| 08-15 | M5 | HIGH | LiveRttyTransmitter.cs | NAudio stream output does **not** block (DiscardOnBufferOverflow), so the transmit loop spun as fast as the CPU allowed → runaway CPU and mistimed/garbled Baudot. | ☑ dedicated pump task paced to real time via `Task.Delay(chunkMs)`; pacing regression test |
| 08-15 | M1 | HIGH | BandDvrViewModel.cs / BandDvrWindow.axaml | Record ToggleButton bound **both** `Command` and TwoWay `IsChecked`; the command re-set the property, so the toggle fought itself and never recorded (the documented CLAUDE.md ToggleButton hazard). | ☑ drive recording from `OnIsRecordingChanged`, command removed (pattern-conformance; Tests can't reference UI) |
| 08-15 | M5/M6 | MEDIUM | WebRemoteServer.cs | No timeout on the TLS handshake / HTTP header read — a client that connected and stalled held the accept slot indefinitely. | ☑ 15 s linked-CTS timeout on `AuthenticateAsServerAsync` + header read |
| 08-15 | M6 | MEDIUM | PushNotifier.cs | Control characters in the notification title flowed into the ntfy HTTP header → possible header injection / malformed request. | ☑ strip chars < 32 and 127 from the title |
| 08-15 | M6 | LOW–MED | AprsReceiveViewModel.cs | Callsign interpolated into the aprs.fi URL without escaping. | ☑ `Uri.EscapeDataString` |
| 08-15 | M1 | MEDIUM | DxccResolver.cs | Portable-callsign side-selection ternary was a no-op (both branches returned `before`), so "W1AW/KH6" resolved to United States instead of Hawaii; also a wrong blanket KG4 entry and duplicate EA8/KH2 keys. | ☑ `ChooseEntityPart` (location = shorter non-qualifier side); KG4-Guantanamo only for 2-char suffix; dup keys removed; Theory tests |
| 08-15 | M2 | MEDIUM | BaudotCode.cs | CR and LF constants were swapped vs ITA2 (MSB-first CR=01000, LF=00010) → stray blank line / missing line break in decoded and transmitted RTTY. | ☑ corrected; regression test asserts the ITA2 patterns + newline encode order |
| 08-15 | M9 | MEDIUM | AdifWriter.cs | ADIF field length used the char count, not the UTF-8 **byte** count, so an accented value (e.g. a name) declared the wrong length and corrupted the record on import. | ☑ `Encoding.UTF8.GetByteCount`; regression test with "José" → `<NAME:5>` |
| 08-15 | M1/M6 | MEDIUM | SettingsService.cs | `N1mmDestinations` is `List<(string Ip,int Port)>`; ValueTuple exposes Ip/Port as **fields**, which System.Text.Json ignores by default → every saved destination round-tripped as ("", 0). | ☑ shared options with `IncludeFields=true` for both serialize + deserialize; test strengthened to assert Ip/Port survive |
| 08-15 | M2 | LOW | GreyLine.cs | Rounding-based day number + a doubled longitude term risked a 1-day-off near the date line. | ☑ ported to the tested ActivationPlanner (own code) rounding-free mean-solar-noon; added the missing +0.5 JDN conversion; longitude regression test |
| 08-15 | M5 | LOW | MainWindowViewModel.cs | `DisposeAsync` didn't dispose the app-lifetime `Scheduler`, `SwrProtection`, `ScopeRecorder`, `BandRecorder` (timers / Transceiver event subscriptions leaked on shutdown). | ☑ all four disposed before the Transceiver (pattern-conformance; Tests can't reference UI) |
| 08-15 | M1 | LOW | BandDvrViewModel.cs | The window's one-shot audio player wasn't disposed when the window closed. | ☑ `IDisposable` + `Closed` handler disposes it (shared recorders untouched) |

---

### 2026-08-15 — Six-lens audit (M1 Multi-Lens + M2 Oracle) of the whole codebase

Baseline 259 tests green → 283 tests green after fixes (+24 regression tests). Every ☑
below has a dedicated regression test. Paste-corruption/completeness lens found the code
**clean** (no truncation, duplication, or half-merged clones).

| Date | Method | Severity | File:line | Finding | Status |
|---|---|---|---|---|---|
| 08-15 | M2 | CRITICAL | Transceiver.cs:345 / BcdCodec.cs:18 / SerialCivTransport.cs:88 | Echoed read-freq request (empty data) → `DecodeFrequency` IndexOutOfRange escapes read loop → all reception dies | ☑ echo filter (`From==controller`) + 5-byte length guard |
| 08-15 | M1 | CRITICAL | MainWindowViewModel.cs:131 | Radio events mutate UI-bound props + `AxisLabels` ObservableCollection off the read thread → Avalonia invalid-thread crash | ☑ all four handlers marshaled via `Dispatcher.UIThread.Post` |
| 08-15 | M1 | CRITICAL | AprsBeaconService.cs:49 | Beacon PTT key-up outside try/finally → a failure after key-up leaves transmitter stuck ON | ☑ key-up moved inside try |
| 08-15 | M1 | HIGH | QsoLogger.cs:82 | QSO added to memory before durable file write → write failure leaves phantom in RAM only (backup-of-record violated) | ☑ write-through first, then add; whole op under lock |
| 08-15 | M1/M5 | HIGH | QsoLogger.cs:82,98 | `_qsos` List + session file unsynchronized across UI + UDP threads → lost/corrupt QSO | ☑ `_logLock` around all list/file ops; `Qsos` returns snapshot |
| 08-15 | M5 | HIGH | SerialCivTransport.cs:71 / TcpCivTransport.cs:77 | Poll, scope, and UI threads write the transport with no serialization → interleaved/corrupt frames or NetworkStream throw | ☑ per-transport `SemaphoreSlim` write gate |
| 08-15 | M1/M5 | HIGH | AprsBeaconService.cs:31 | Manual + auto beacon can overlap and cross-key PTT (no re-entrancy guard) | ☑ non-blocking `SemaphoreSlim` gate; second beacon skipped |
| 08-15 | M2 | HIGH | CivFrameParser.cs:29 | Preamble `0xFE` split across two reads is discarded → next frame lost | ☑ retain lone trailing `0xFE` |
| 08-15 | M1 | MEDIUM | MainWindowViewModel.cs:235 | Beacon has no connected/real-radio guard (transmits in Demo mode) | ☑ `IsConnected` guard added |
| 08-15 | M2 | MEDIUM | MeterDecoder.cs:27 | S-meter dBm anchor inverted (+54 dB); test locked in impossible positive dBm | ☑ true dBm (S9=−73), UI `+73` formula, tests corrected |
| 08-15 | M5 | MEDIUM | RadioInfoUdpBroadcaster.cs:71 | `async void` enumerates `_destinations` during mutation → can throw into event dispatch | ☑ lock+snapshot; whole body wrapped |
| 08-15 | M5 | MEDIUM | CivTcpServer.cs:99 | Concurrent NetworkStream writes to a client → silent CI-V data drop | ☑ per-connection write gate |
| 08-15 | M1 | MEDIUM | SettingsWindow.axaml:96,109,115 | 3 toggles reuse `LoggingButtonTextConverter` → labels read "Start Logging" | ☑ 3 dedicated converters |
| 08-15 | M1 | MEDIUM | SettingsWindow.axaml:96,109,115 | Same 3 toggles missing the three-selector style set | ☑ full style set added to each |
| 08-15 | M1 | MEDIUM | QsoLoggerViewModel.cs:277 | LoTW ✓ column doesn't refresh after Check Confirmations (MultiBinding on collection ref) | ☑ `OnPropertyChanged(nameof(ConfirmedCallsigns))` |
| 08-15 | M1 | MEDIUM | MainWindowViewModel.cs:235 | Beacon callsign only checked non-empty; placeholder/invalid could go on air (FCC ID) | ☑ `CallsignValidator` + guard + tests |
| 08-15 | M5 | LOW | Transceiver.cs / transports | CancellationTokenSources cancelled but never disposed; loop tasks not awaited | ☑ dispose on stop; await tasks in DisposeAsync; transports dispose read CTS |
| 08-15 | M1 | LOW | QsoLoggerViewModel.cs:120 | Lookup command trusts never-throw contract with no local guard | ☑ try/catch added |
| 08-15 | M7 | LOW | AxisLabelPositionConverter.cs | Orphaned converter + unused `PixelFraction` field | ☑ deleted converter; removed field |
| 08-15 | M1 | LOW | MemoryEditorViewModel.cs:54 | `memory_debug.log` debug writes shipping in a user path | ☑ removed |
| 08-15 | M2/M5 | LOW | Transceiver.cs:20,347 | Pending freq/mode TCS can be completed by an unsolicited transceive frame during a memory read | ☐ **known limitation** — CI-V has no request/response correlation; echo filter removes the echo case; the remaining case needs the operator to turn the dial mid-bulk-read. Documented, not fixed (a wrong correlation scheme adds risk for negligible gain). |
| 08-15 | M2 | MEDIUM | MeterDecoder.cs:39 (Po) / Transceiver.cs:373 (ALC) | Po/ALC meters use linear /255 instead of Icom 213/120 full-scale | ◐ **formulas fixed from the CI-V reference** (2026-12-08, meter-scaling-models, PR #111: Po 0/143=50%/213=100%, ALC full scale at raw 120; `DecodePower`/`DecodeAlc`). Was ⏸ deferred. Still to do: on-air confirmation on each real radio (CLAUDE.md, "meter scaling"). |
| 08-15 | M2 | LOW–MED | CivFrameBuilder.cs:109 (span) / ScopeDataDecoder.cs:11 (waveform) | Scope span sent as a single made-up preset byte; waveform decode ignores the `27 00` header/sequence bytes | ◐ **span fixed** (2026-12-08, scope-span-sync, PR #110: `27 15` is a 6-byte field — pad byte + 5-byte BCD half-span, read from the IC-705 reference p.28 diagram; 19 tests). Was ⏸ deferred. Still to do: confirm on a real radio; the `27 00` waveform header/sequence bytes were not re-checked in this audit. |

## 2026-12-19 | P17 operator review pending

Check a first use, repeat use and disconnected recovery on each supported platform. No operator results claimed by this documentation update.
