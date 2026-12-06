# IcomRigControl User Manual

**For:** Jim, KE4CON
**Covers:** Phases 1-10, complete on both Windows and macOS

---

## Table of Contents

1. Getting Started
2. The Main Dashboard
3. Memory Channel Editor
4. Activity Logging (CSV)
5. Spectrum Waterfall Display
6. EMMCOM Field Comms Server Integration
7. QSO Logging and Contest Mode
8. External Program Integration
9. Remote/Network Mode
10. APRS Beacon
11. Settings Window Reference
12. Troubleshooting
13. Running Alongside Other Programs (Sharing One Radio)
14. Rig Server (Use This Radio From WSJT-X, N1MM+, and Other Programs)
15. PSK31 Digital Mode (Decode and Transmit)
16. MT63 Digital Mode (Transmit)
17. Feld-Hell Digital Mode (Transmit)
18. NCDXF Beacon Monitor (Propagation by Region)
19. D-STAR (DV) — IC-705
20. GPS and D-PRS — IC-705
21. Satellite Tracking and Doppler Auto-Tune
22. SSTV Image Mode (Transmit)
23. Backup and Restore
24. Operating Profiles
25. Alerts
26. CW Trainer (Learn Morse by Sound)
27. CW Send Trainer (Practice Sending, Graded Strictly)
28. SSTV Receive (Receive and Display Pictures)
29. MT63 Receive (Decode Off the Air)
30. Feld-Hell Receive (Read Text Off the Air)
31. WSPR Transmit (Beacon Your Signal Worldwide)
32. Field / EMCOMM Deployment Notes
33. Revision History

---

## 1. Getting Started

### 1.1 What IcomRigControl Does

IcomRigControl is a cross-platform desktop application (Windows, macOS, Linux, Raspberry Pi) for controlling an Icom IC-7300 or IC-7300MK2 over its CI-V interface, locally via USB or remotely over a network. Beyond basic rig control, it provides:

- Live meter monitoring (S-meter, power, SWR, ALC, voltage, current)
- A bulk memory channel editor
- CSV activity logging
- A live spectrum waterfall display with frequency axis labels and click-to-tune
- ADIF-based QSO logging (export and import), with contest mode (nine built-in contests from an editable rules catalog), callsign lookup, LoTW upload/download, HRD Logbook integration, and N1MM/WSJT-X two-way integration
- Remote rig control over a network (including 44Net/AMPRNet), with a headless server mode for running on a Raspberry Pi at the radio
- APRS beacon transmission over HF, including automatic periodic beaconing - fully working on both Windows and macOS

### 1.2 System Requirements

- Windows, macOS, Linux desktop, or Raspberry Pi OS (ARM64)
- .NET 10 runtime
- An Icom IC-7300 or IC-7300MK2 connected via USB (for local control), or network access to a machine running IcomRigControl's headless server (for remote control)

### 1.3 First Launch

1. Launch IcomRigControl. By default it starts in Demo mode (no hardware needed) so you can explore the app safely.
2. Open Settings and set Connection Mode to Serial (for a local USB-connected radio) or Remote (to connect to a headless server elsewhere on your network). See section 9 for Remote mode details.
3. Connection mode changes require restarting the app to take effect.
4. To change how the app looks (theme style, Light/Dark, accent color, or your
   own Light-mode background), open Settings → Appearance (see section 11). A
   fresh install looks like "Soft raised · Light · Amber."

### 1.4 Radio Address Reference

IC-7300: CI-V address 0x94
IC-7300MK2: CI-V address 0xB6
IC-705: CI-V address 0xA4

---

## 2. The Main Dashboard

**In a nutshell.** The main window is now a **transceiver front panel**. Across
the top is a grouped toolbar of buttons that open every tool window (logging,
decoders, DX, remote, setup). Below that is the **VFO head**: a colored badge showing which radio
model the program is set up for, the big frequency
readout, the mode, a frequency-entry box, the transmit/power buttons, and a
round **tuning dial** on the right. The **spectrum waterfall** is the large
"hero" panel in the middle. A compact **meter strip** sits under it. At the
bottom is a wide orange **Radio Controls** bar you click to slide open a drawer
with the mode buttons, band buttons, and all of the radio's knobs (volume,
squelch, RF gain, RF power, and so on). Collapsing that drawer lets the
waterfall grow to fill almost the whole window.

### 2.1 Top Toolbar (tool windows)
Every separate tool opens from the grouped toolbar across the top of the window.
The buttons are sorted into labeled groups so they are easy to find:

| Group | Buttons |
|---|---|
| **LOGGING** | QSO Logger, Memory Editor, Awards |
| **DECODE & KEYER** | CW Decode, RTTY Decode, PSK31 Decode, MT63 Transmit, Feld-Hell Transmit, Keyer |
| **DX & PROPAGATION** | DX Cluster, Propagation, Grey Line |
| **REMOTE** | Phone / Tablet, Remote Audio, Rig Server, Companion Programs |
| **TOOLS & SETUP** | Band DVR, Scheduler, HF APRS, Settings |

Each button opens its own window, which you can leave open alongside the main
panel. The toolbar stays visible at all times, so every tool is always one click
away no matter what else is on screen.

### 2.2 Station Clock and ID Timer
In the top-right corner a small readout panel shows the local day, date, and
time (e.g. `Fri 2026-12-04 20:14:54`) stacked over the UTC time. The panel keeps
its own colors from the chosen theme, so the clock stays readable even if you
pick a custom page background (see 11, Appearance). A `⟳` button checks your PC
clock against internet time and reports the difference. An optional FCC
10-minute "identify your station" **ID timer** sits beside it; when it expires an
orange reminder banner appears across the top of the panel with an "Identified"
button to reset it.

### 2.2.1 Voice Announcements
Below the clock are a **Voice** toggle and a **🔊 Announce** button. They let the program
**speak** out loud - useful hands-free (you're not looking at the screen) or if reading the
display is hard.

- **Voice** (toggle) turns spoken announcements on or off. It is **off** until you turn it on,
  and your choice is remembered. While it is on, the program speaks your frequency and mode a
  moment after you finish tuning, and speaks the important alerts (see below).
- **🔊 Announce** (button) speaks your **current frequency, mode, and signal strength** right now,
  on demand. It does nothing while Voice is off.

In **Settings** (see 11) you choose *what* gets spoken: frequency and mode after tuning, the FCC
10-minute ID reminder, and alerts (the SWR-protection trip and a new DXCC entity). All three are on
by default once Voice itself is on.

How the speaking works on each system: **Windows** and **macOS** speak out of the box (they have a
built-in voice). On **Linux or a Raspberry Pi**, install the free `espeak` voice first - open a
terminal and run `sudo apt install espeak` - otherwise Voice has nothing to speak with and stays
silent.

### 2.3 Radio Model Badge, Frequency Display, and Mode
At the top of the VFO head, just above the frequency, a small colored badge
shows **which radio model the program is set up for** - it reads `IC-7300`,
`IC-7300MK2`, or `IC-705`. This is there so you can tell at a glance that you are
running the program for the correct radio. The badge follows the model you pick
in **Settings** (see 11); if you change the model there, the new name appears on
the badge the next time you start the program. (The model also decides which band
buttons and frequency coverage you get - see 2.9.)

The large digital readout shows the current frequency (its color follows the
chosen theme). Just beneath it the current **mode** (for example USB) is shown
next to the connection status. To **change** the mode or jump to a **band**, open
the Radio Controls drawer (see 2.9) - the mode buttons (LSB/USB/AM/CW/FM and the
rest your radio supports) and the one-click band buttons live there.

### 2.4 Tuning Dial
On the right of the VFO head is a round **tuning dial** labeled TUNE. There are
three ways to tune with it:

- **Drag the knob.** Press on the knob and drag in a circle - clockwise tunes
  **up**, counter-clockwise tunes **down**. Each roughly 15 degrees of rotation
  moves one step.
- **Nudge buttons.** The `◄` and `►` buttons below the knob move down or up
  exactly one step per click.
- **Step size.** The `10 Hz` / `100 Hz` / `1 kHz` buttons under the dial set how
  big one step is. The selected size is used by both the knob and the nudge
  buttons. (The step size is remembered for the dial only; it does not change the
  radio's own tuning-step setting.)

Tuning is clamped to your radio's frequency coverage, so the dial will not run
off the end of a band's edge into a frequency the radio cannot use.

### 2.5 Frequency Entry
Type a frequency and click Set Freq to tune the radio. Entry is forgiving about
units so trailing zeros do not matter (a decimal number is read as megahertz; a
whole number is tried as Hz, then kHz, then MHz - see 2.6 below for the full
rules). This is the quickest way to jump a long distance; the tuning dial is best
for small moves.

### 2.6 Transmit and Power Controls
A row under the frequency entry holds the transmit and power controls:

| Control | What it does |
|---|---|
| **PTT indicator** | The round dot: red = transmitting, gray = receiving. |
| **Toggle PTT** | Manually keys / unkeys the radio (keep it keyed only as long as you need). |
| **Power On** | Wakes the radio from CI-V standby (only works if the radio is in standby, not fully off). |
| **Power Off** | Powers the radio off over CI-V. |
| **TX Inhibit** | Receive-only master switch. When on, **nothing** can transmit (PTT, beacon, CW, voice, remote audio TX are all blocked) and an unmissable red banner appears across the top. Use it when another program owns transmit. |

### 2.7 Spectrum Scope / Waterfall (the hero)
The spectrum waterfall is the large panel in the middle of the window and is
meant to be the star of the show - collapse the Radio Controls drawer (see 2.9)
and it grows to fill almost the whole window. Click anywhere on it to tune there.
See section 5 for details.

### 2.8 Meter Strip
A compact strip under the waterfall shows the six meters at a glance -
**S-Meter, Power, SWR, ALC, Supply Voltage, Current Draw** - updating roughly
twice per second. These stay visible at all times, even with the Radio Controls
drawer closed, so you can watch SWR and ALC while transmitting.

### 2.9 Radio Controls Drawer (collapsible)
The wide orange **Radio Controls** bar near the bottom opens and closes a drawer
that holds the full set of radio adjustments. It starts **closed** so the
waterfall is as big as possible; click the bar to slide it open, click again to
close it. Inside the drawer:

- **Mode** buttons - change mode (LSB, USB, CW, AM, FM, and any others your radio
  supports), plus a one-touch **FT8 Setup** button.
- **Band** buttons - jump straight to the center of any band your radio covers.
  The list is radio-aware: the IC-7300 / IC-7300MK2 show HF through 6 m, and the
  IC-705 adds 2 m and 70 cm. A header names the radio.
- **Preamp** and **AGC** - click to step through the settings (Preamp
  OFF / AMP1 / AMP2; AGC FAST / MID / SLOW).
- **Function** on/off buttons - NB (noise blanker), NR (noise reduction), ANF
  (auto notch), Notch (manual notch), COMP (speech compressor), MONI (monitor),
  VOX, TPF (twin-peak filter), Dial lock, and ATT 20 dB (attenuator). A button is
  highlighted when that function is on.
- **Receive** level sliders - AF (volume), RF gain, Squelch, NR level, NB level.
- **Transmit** level sliders - RF power, Mic gain, Comp, Monitor, CW speed, CW
  pitch. Each slider shows its current value next to it.

The sliders and buttons show the radio's **current** settings when you connect,
and moving them sends the change to the radio over CI-V. **ALC is read-only** - it
is shown on the meter strip (2.8) as a meter, not a knob, because the radio does
not accept an ALC setting; for digital modes you lower the transmit **drive**
until the ALC meter barely moves. The **Calibrate Drive (ALC)** button (below the
Transmit sliders) can do that for you automatically - see 2.9.1.

> **Please note (honesty gate).** The level and function commands are sent using
> the exact CI-V bytes from Icom's official reference, but the full set has not
> yet been confirmed knob-for-knob against a real radio on the bench. If a
> particular control does not behave as expected on your rig, that is the item to
> report - the frequency, mode, PTT, meters, and waterfall paths are already
> confirmed on real hardware.

### 2.9.1 Calibrate Drive (ALC) - automatic digital-mode drive setting
**In a nutshell:** for the built-in digital modes (RTTY, PSK, MT63, Feld-Hell),
one click finds the right transmit audio level for you so your signal is clean,
instead of nudging a slider by trial and error.

**What "ALC" (Automatic Level Control) means.** ALC is the radio's own meter that
shows how hard the transmit audio is pushing the transmitter. On a digital mode
you want that meter **barely moving** - a steady tone of drive with just a flicker
of ALC. If the ALC swings up, the audio is too loud: the transmitter "flat-tops"
and splatters across the band, which other operators hear as a wide, dirty signal.
The fix is to lower the **drive** (the loudness of the audio the app sends to the
radio) until the ALC settles down. **You do not "set" the ALC** - it is a readout,
not a control. You set the drive; the ALC just tells you whether you got it right.

**What the button does.** The **Calibrate Drive (ALC)** button - in the Radio
Controls drawer under the Transmit sliders, and also in each digital-mode window
(RTTY, PSK31, MT63, Feld-Hell) - opens a small **Auto-Drive / ALC Calibration**
window. When you click **Start calibration**, the app briefly **keys your radio**
with a steady test tone, reads the ALC meter, and automatically lowers the drive
step by step until the ALC reads clean. It then **saves** that drive level, and
every built-in digital mode uses it from then on.

**Because it transmits, do this safely:**

1. Connect the radio to a **dummy load** (a device that absorbs your transmit
   power so you are not actually on the air during the test). This is the safe,
   courteous way to transmit a test tone.
2. Set the radio to a digital mode (for example **USB** for PSK/RTTY).
3. Make sure the red **TX-inhibit** banner is **off** (if it is on, the app will
   refuse to key and tell you so).
4. Open **Calibrate Drive (ALC)** and read the orange warning.
5. Click **Start calibration** and wait a few seconds. The window shows each test
   ("At 50% drive the ALC read 8%...") as it works.
6. When it finishes it shows the result, for example "Done - drive set to 42%
   (ALC ~4%)." You are done; the setting is saved.

**The other buttons.** **Cancel** stops a calibration in progress (nothing is
changed). **Reset to 100%** undoes a calibration and puts the drive back to full,
in case you want to start over. The **Current drive** number at the top shows the
level that is saved right now.

**What the results mean (Troubleshooting):**

| What you see | What it means / what to do |
| --- | --- |
| "Done - drive set to NN%..." | Success. That drive level is saved and used by all digital modes. |
| "Even 3% drive still over-drives..." | The audio reaching the radio is too hot even at the lowest setting. Turn **down** the radio's own **USB MOD** (or microphone/data input) level in its menu, then run Calibrate Drive again. |
| "Couldn't key the radio (TX is inhibited)." | The TX-inhibit guard is on. Turn it off (clear the red banner) and try again. |
| "Calibration canceled." | You pressed Cancel; nothing changed. |

> **Please note (honesty gate).** The calibration keys the radio and reads the ALC
> meter using Icom's official CI-V meter command, but the exact target level and
> test-tone settings have not yet been fine-tuned against a real radio on the
> bench. Use a dummy load, and if the result looks off for your rig, that is the
> item to report. The loop only needs to tell "ALC barely moving" from "ALC
> climbing," so it still does the right thing even before that fine-tuning.

### 2.10 Activity Log, APRS Beacon, and Integrations
Also inside the Radio Controls drawer (below the sliders) are:

- **Start Activity Log** - records a CSV of the radio's activity over time. This
  is **not** your contact log (that is the QSO Logger) and **not** audio (that is
  the Band DVR). See section 4.
- **Send Beacon** / **Auto Beacon** - the APRS beacon controls. See section 10.
- **Integrations status** - a summary line showing which external integrations
  are currently active.

---

## 3. Memory Channel Editor

### 3.1 Reading Channels
Click Read All Channels. Takes about 45 seconds on real hardware. Progress bar shows live progress.

### 3.2 The Channel Table
Shows Channel Number, Frequency, Mode, Name for every programmed channel. Uses a custom list display rather than a standard data grid due to a confirmed rendering bug in the underlying UI framework.

### 3.3 Writing Channels
Add Channel appends a blank row. Write All Channels pushes every row back to the radio.

### 3.4 Cancel
Active only during a Read or Write operation.

---

## 4. Activity Logging (CSV)

### 4.1 Starting a Logging Session
Click **Start Activity Log** (the button was previously labeled "Start
Logging"). Creates a file under IcomRigControl/Logs/ inside your Documents
folder. The status line next to the button reads "Activity log: <filename>"
while running and "Activity log off" when stopped. This log captures what the
radio is doing over time; it is separate from the QSO Logger (contacts) and the
Band DVR (audio).

Important: if your Documents folder is redirected by cloud sync (OneDrive on Windows, iCloud Drive on macOS if your user folder is under iCloud), the file lands in that synced Documents folder rather than a plain local one - check there first if a log file seems missing.

### 4.2 CSV Columns
Timestamp, FrequencyHz, Mode, SMeterS, SMeterDbm, RfPowerPercent, SwrRatio, AlcLevel, SupplyVoltage, CurrentDraw.

### 4.3 Stopping
Click Stop Activity Log.

---

## 5. Spectrum Waterfall Display

### 5.1 Reading the Display
Colors: black/dark blue = weak, progressing through blue, green, yellow, red as signal strength increases. Vertical streaks = real transmissions.

### 5.2 Frequency Axis Labels
Five frequency labels are shown above the waterfall, evenly spaced across the current span, and update live as you change frequency.

### 5.3 Click-to-Tune
Click anywhere on the waterfall to tune the radio to that frequency. The click position is mapped to a frequency based on the current center frequency and span.

---

## 6. EMMCOM Field Comms Server Integration

**Retired - this integration no longer exists.** An earlier version of IcomRigControl could push live rig status (frequency, mode, meters) to the EMMCOM Field Comms Server dashboard. That integration was removed on 2026-08-15 as program drift: the companion app (now called FieldCommand IMS) is an incident- and net-management tool that does not control radios and has no rig-status endpoint, and during real traffic the radio is owned by a dedicated program (such as Winlink/Pat), not by a status feed.

IcomRigControl and FieldCommand IMS are deliberately kept **separate**, meeting at the RF/APRS layer (see section 10) rather than through a rig-telemetry link. There is nothing to set up. This section number is kept only so the rest of the manual's cross-references stay stable.

---

## 7. QSO Logging and Contest Mode

Open the logger with the **QSO Logger** button on the dashboard. This logger is IcomRigControl's own permanent, local record of your contacts - its "backup of record." Every contact you log is saved here first, on your own computer, whether or not HRD, N1MM, LoTW, or any other program is running or reachable (see section 8).

### 7.1 Logging a Contact
The radio's current band, frequency, and mode are filled in for you from the live radio. You type the rest:

- **Callsign** - the station you worked. Click **Lookup** to fill in Name and Grid from your callsign-lookup source (section 11); the status line beside it reports what was found.
- **RST Sent / RST Rcvd** - the signal reports you gave and received.
- **Name**, **Grid**, and **St** - the worked station's name, grid square, and US state (two letters; the state feeds the Worked All States count in the Awards window).
- **Notes** - any free text.

Click **Log QSO** to save the contact. It is written to your local log immediately.

### 7.2 Contest Mode
Contest Mode lives in the **Contesting (optional)** box at the bottom of the QSO Logger, collapsed by default so the window reads as a plain logger until you opt in. Turn the toggle on, then choose a contest from the dropdown. Nine contests are built in, each with its rules taken from the official source and a **View official rules** button beside the picker (rules change year to year):

- **ARRL Field Day**, **ARRL RTTY Roundup**, **ARRL 10-Meter**, **ARRL VHF (Jan/Jun/Sep)**, **Winter Field Day** (the casual / club / VHF set)
- **ARRL International DX** and the **Illinois QSO Party** (DX and home-state)
- **CQ WW DX** and **CQ WPX** (the two biggest DX contests)

In contest mode, extra exchange fields appear - **Exch Sent** (for example `3A IL`), **Exch Rcvd**, and a **Serial #** - and a live score line is shown. **Exch Sent** is pre-filled from **Settings → My Station** (your state, section, or grid), so you don't retype your own exchange for every contact.

The score line is honest about what it can compute. Where a contest's real score is simply *points × multipliers* and both are known from the log (RTTY Roundup, 10-Meter, International DX, Illinois QSO Party) it shows a **claimed** total. Where the final score adds a power or objective multiplier (Field Day, Winter Field Day) or where per-QSO points depend on the other station's location (VHF, CQ WW, CQ WPX), it shows your true QSO and multiplier counts plus a short note rather than a misleading number - use the official rules or N1MM+ for the final score there.

**Keeping rules current:** the nine contests live in an editable text file, `contests.json`, in your `Documents\IcomRigControl` folder (with a `contests.README.txt` explaining every field). Edit a value and restart to pick it up; if the file is ever invalid the app falls back to its built-in copy, and deleting the file regenerates a fresh one.

**For a serious contest,** N1MM+ (free) is the mature choice; turn on **Settings → N1MM Receive** and the contacts you make there mirror into this log automatically, so IcomRigControl stays your backup of record either way.

### 7.3 Contest Operating Aids (dupe check, multiplier check, super-check-partial, macros)
**In a nutshell:** when Contest Mode is on, the logger helps you run faster and cleaner - it tells you *as you type* whether you have already worked a station and whether it would be a new multiplier, it suggests full callsigns from a partial copy, and it gives you eight programmable "function-key" messages so you don't retype your exchange on every contact.

These aids appear only while the **Contesting (optional)** toggle is on, so the window stays a plain logger the rest of the time.

**Live dupe and multiplier check.** As you type a callsign (and the received exchange), a colored line appears just under the exchange boxes telling you where you stand with that station *before* you log it:

| What you see | Color | What it means |
|---|---|---|
| **DUPE - W1AW already worked on 20M** | Red | You have already logged this station on this band in this contest. Most contests give no credit for a duplicate, so you can skip it. |
| **★ NEW - new multiplier!** | Gold | You have not worked this station, **and** it would bring in a new multiplier (a new section, state, grid, prefix, or country, depending on the contest). These are the contacts worth chasing. |
| **✓ new station** | Green | A new station that is not a new multiplier - still a point, just not a new mult. |

The band and mode used for this check come from your most recently logged contact (the logger fills those from the live radio when you log), so it reflects the band you are actually running. The multiplier test uses the exact same scoring logic as the running score line, so what it predicts and what the score shows always agree.

**Super-Check-Partial (SCP).** Under the live line, a row of callsign buttons appears as you type. These are full callsigns that contain what you have typed so far, drawn from two places: every station already in your own log, and - if you load one - a **MASTER.SCP** master list of tens of thousands of active contest callsigns. Click a suggestion to drop it straight into the callsign box. This is how you finish a weak or partial copy ("I got W1A...") without guessing. One typed letter is ignored (it would match almost everything); suggestions start at two characters, exact and begins-with matches first.

To load the master list, open the **Function-key macros (F1-F8)** panel (below) and use its two buttons:

| Button | What it does |
|---|---|
| **Import MASTER.SCP…** | Opens a file picker to load a `MASTER.SCP` file you already downloaded. It is copied into your `Documents\IcomRigControl` folder and loaded right away, and remembered for next time. This is the reliable path. |
| **Download MASTER.SCP** | Tries to fetch the latest master list automatically from the public super-check-partial site. If the site blocks automatic downloads, you will see a message telling you to download it by hand and use **Import** instead. |

Where to get the file by hand: open **https://www.supercheckpartial.com/MASTER.SCP** in your web browser and save it, then use **Import MASTER.SCP…**. Super-check-partial still works with no master list at all - it just suggests from your own log until you load one.

**Function-key macros (F1-F8).** Open the **Function-key macros (F1-F8)** panel to set up eight canned messages - your CQ call, your exchange, a "thank you", a repeat-the-exchange, and so on. Each macro is plain text with **placeholders** that are filled in from the contact in front of you:

| Placeholder | Fills in with |
|---|---|
| **[MYCALL]** | Your own callsign (from **Settings → My Station → Callsign**). |
| **[CALL]** | The callsign you have typed into the callsign box. |
| **[RST]** | The signal report you are sending (the **RST Sent** box). |
| **[SERIAL]** | The serial number you are sending, zero-padded to three digits (for example `007`). |
| **[NR]** | The same serial number, *not* padded (for example `7`). |
| **[EXCH]** | Your sent exchange (the **Exch Sent** box - your section, state, or grid). |
| **[NAME]** | The other operator's name, if you have looked it up or typed it. |

So a macro typed as `[CALL] 599 [SERIAL] [EXCH]` becomes, for a contact with W1AW while you are sending serial 7 from Illinois, `W1AW 599 007 IL`. Click a macro's **F-key button** to expand it and **copy the finished text to your clipboard**; it also appears in the read-only preview box. Paste it into the **RTTY Decode/Transmit** window's send box to transmit it on the air (the macros build the message; the RTTY window sends it). A placeholder you misspell - say `[CAL]` - is left exactly as typed so you can see the mistake instead of sending a blank. Edit any macro's text and click **Save macros** to keep your set between sessions.

### 7.4 Exporting, Importing, and Confirmations
- **Export ADIF** writes your log to a standard ADIF (Amateur Data Interchange Format) file that any other logging program can import; the export includes the worked state.
- **Import ADIF…** reads a log another program wrote (N1MM+, Ham Radio Deluxe, WSJT-X, or anything that exports ADIF) and adds those contacts to your own log, skipping any that are already there (same callsign, band, and mode within a minute). This keeps IcomRigControl your master record even for contacts made elsewhere, and fills the gap that the live N1MM/WSJT-X mirror can't - contacts made while this app wasn't running.
- **Upload Log** and **Check Confirmations** handle Logbook of the World (see section 8.2).

### 7.5 Per-Contact Audio
If the Band DVR is monitoring when you log a contact, a short recording of that moment is attached to the contact, and a **♪** button appears on its log row to play it back.

### 7.6 Awards and the DXCC Country File (cty.dat)
Open the **Awards** window from the top toolbar's LOGGING group. It shows how many **DXCC
(DX Century Club) entities**, **US states**, and **grid squares** you have worked - counted from
this app's log plus your Ham Radio Deluxe history (if the HRD bridge is on) - with progress toward
DXCC (100 entities) and Worked All States (50 states).

To know which entity (country) a callsign belongs to, the program needs a country lookup. Out of
the box it uses a **built-in list of about 150 common entities**, which is enough for everyday use.
For full, exact coverage of all ~340 DXCC entities - including the special cases that only an
official country file gets right - you can load a **cty.dat** file. This is the standard **AD1C
country file** used across the hobby.

In the Awards window, the **DXCC country file (cty.dat)** section shows which list is in use and
gives you two buttons:

| Button | What it does |
|---|---|
| **Import cty.dat…** | Opens a file picker so you can load a `cty.dat` file you already downloaded. The program copies it into your `Documents\IcomRigControl` folder and loads it right away. This is the reliable path. |
| **Download latest** | Tries to fetch the newest `cty.dat` automatically from the public country-file sites. If the site blocks automatic downloads (some do), you will see a message telling you to download it by hand and use **Import** instead. |

Where to get the file by hand: open **https://www.country-files.com/cty/cty.dat** in your web
browser and save the file (the N1MM contest site carries the same data). Then click **Import
cty.dat…** and pick the file you saved. Once loaded, the status line reads something like
"Full DXCC: cty.dat loaded", the entity counts and "new one!" DX-cluster alerts become exact, and
the file **reloads by itself every time you start the program** - you only import it once (refresh
it a few times a year to keep up with new entities). If you never load one, the built-in list keeps
working.

### 7.6 Logbook Analytics
Open the **Analytics** window from the top toolbar's LOGGING group to see your logbook as a set
of numbers and simple charts. Everything here is figured out from **this app's own QSO log** (your
backup of record); it needs no radio connected, so you can open it any time.

At the top is a row of **stat tiles**: total **QSOs**, **entities** (DXCC countries worked),
**states**, **grid squares**, and unique **calls**, with the date range of your log underneath. A
yellow line names your **busiest hour**, shown in both UTC (Coordinated Universal Time, the world
clock hams log in) and your own local time.

Below that are simple bar charts:

| Chart | What it shows |
|---|---|
| **QSOs by year** | How many contacts you made each year. Quiet years in the middle still appear, as empty bars, so the trend is honest. |
| **Active hours (UTC)** | 24 small bars, one per hour of the day (UTC), showing when you are most active on the air. |
| **Bands** | How many contacts on each band (for example 20M, 40M), most-used first. |
| **Modes** | How many contacts in each mode (for example SSB, CW, FT8), most-used first. |
| **DXCC entities over time** | A running total of how many countries you had worked by the end of each year - your DXCC progress climbing. |
| **Top entities** | The countries you have worked the most, with a count. |

Click **Refresh** after logging new contacts to update every number and chart. If your log is
empty, the window says so and invites you to log a contact or import an ADIF first (see 7.3).

Note: these charts cover contacts in IcomRigControl's own log. Contacts that live only in Ham Radio
Deluxe are counted in the **Awards** window (7.5) but not here yet.

---

## 8. External Program Integration

IcomRigControl connects to several outside logging programs and services. **All of these are one-way, best-effort additions on top of your local log - never a dependency.** If any of them is closed, crashed, or unreachable, your contact is still saved in IcomRigControl's own log. You enable each one in Settings (section 11).

### 8.1 Ham Radio Deluxe (HRD) Logbook
A read/write bridge to HRD's logbook database. When enabled (with the database path set in Settings), IcomRigControl can feed your HRD contact history into its Awards and "new one!" spot detection, and can write new contacts into HRD. The bridge is defensive and discovers the right contacts table at runtime, so it keeps working across HRD version changes (such as the v6.9/6.10 rewrite that renamed the table and changed the file extension).

### 8.2 Logbook of the World (LoTW)
From the QSO Logger, **Upload Log** signs and uploads your contacts to ARRL's LoTW, and **Check Confirmations** pulls back which contacts have been confirmed. IcomRigControl never handles your LoTW certificate itself - it delegates all signing to ARRL's own **TQSL** program, whose path you set in Settings.

### 8.3 N1MM Logger+ and WSJT-X
These programs exchange logged contacts over the local network as small UDP (User Datagram Protocol) broadcast messages:

- **Send** (default `127.0.0.1:12060`) broadcasts your logged contacts out in N1MM's format so other programs can pick them up.
- **Receive** (default listen port `12070`) listens for logged-contact broadcasts from N1MM / WSJT-X and records them in IcomRigControl's own log.

These links share **logged contacts only** - they do not let N1MM or WSJT-X change IcomRigControl's frequency or mode. Only send to `127.0.0.1` (this computer) or a LAN address you set on purpose.

### 8.4 Callsign Lookup
The **Lookup** button in the QSO Logger (section 7.1) looks a callsign up from the source you choose in Settings - QRZ.com, HamQTH, or a free source - and fills in the Name and Grid. Lookup credentials are stored only in your local settings file.

---

## 9. Remote/Network Mode

Remote mode lets you run IcomRigControl on one computer while the radio is physically connected to another - for example a Raspberry Pi sitting next to the radio at home, reached from a laptop elsewhere (including over 44Net/AMPRNet or a VPN). The machine at the radio runs a small **headless server** (no screen needed); your desktop app connects to it over the network and behaves just as if the radio were local.

### 9.1 What Remote Mode Is
The server program opens the real serial port to the radio and relays its CI-V control data over a TCP network connection. The client (your normal IcomRigControl app, set to Remote mode) connects to that server and reads and sets frequency, mode, meters, and PTT over the link. Only control data crosses the network in this mode; for live receive/transmit audio over the network, see the separate Remote Audio feature.

### 9.2 Starting the Headless Server
On the machine at the radio, run IcomRigControl from a terminal with the `--headless-server` switch, and tell it the radio's serial port, a TCP port to listen on, and a shared secret token:

```
IcomRigControl.UI --headless-server --port <comport> --tcpport <port> --token <authtoken> [--model IC7300|IC7300MK2|IC705]
```

For example, on a Raspberry Pi:

```
IcomRigControl.UI --headless-server --port /dev/ttyUSB0 --tcpport 7300 --token mysecret123
```

Use your radio's real serial-port name (for example `/dev/ttyUSB0` on a Pi, or `COM4` on Windows), any free TCP port (7300 is a convenient choice), and a token of your own choosing. Add `--model IC7300MK2` or `--model IC705` if the radio is one of those (it defaults to IC-7300). The server prints status to the console and runs until you press Ctrl+C.

### 9.3 Connecting a Desktop Client Remotely
On the connecting machine, open Settings, set Connection Mode to Remote, enter the server's host/IP, the same TCP port, and the same token used when starting the server. Save and restart the app.

### 9.4 Security Note
A connection token is always required - the server rejects any connection without the correct token, using a constant-time comparison to avoid leaking timing information. Never leave the token blank; the server will not run unauthenticated.

---

## 10. APRS Beacon

### 10.1 Setup
In Settings, under "APRS Beacon": enter your callsign, SSID (9 is conventional for mobile/HF APRS), symbol table/code, an optional comment, your latitude/longitude, and (on Windows) select an audio output device - this should be whatever audio interface is actually connected to your radio (its USB audio device, or an external soundcard wired to the mic/data port). Also set an Auto-Beacon Interval in minutes if you want automatic periodic beaconing (0 = manual only).

### 10.2 Sending a Beacon Manually
Click Send Beacon on the main dashboard. IcomRigControl builds an APRS position report, keys PTT, plays the generated AFSK tones through your selected audio device (or the system default on macOS), then releases PTT - guaranteed, even if something goes wrong mid-transmission, so the radio never gets stuck transmitting.

### 10.3 Automatic Periodic Beaconing
Click Auto Beacon to start automatic beaconing at the interval configured in Settings. Click it again to stop. The status text shows the current state and interval.

### 10.4 What's in the Beacon
Your configured comment, plus your radio's current live frequency and mode, are both included in every beacon's comment field automatically.

### 10.5 Technical Notes
Uses real-world HF APRS tones (1600/1800 Hz at 300 baud, matching what DireWolf and other HF APRS software actually use in practice) rather than the historical literal Bell 103 telephone-modem frequencies, which would not be decodable by real HF APRS listening stations.

### 10.6 Platform Support
Fully supported on both Windows (via NAudio/WASAPI, with output device selection) and macOS (via the built-in afplay command-line tool, using your systemwide default audio output device - macOS afplay has no device-selection capability of its own).

---

## 11. Settings Window Reference

Open via the Settings button on the main dashboard. Settings auto-close the window on successful save.

- **Appearance**: choose how the whole app looks. Three independent choices -
  **Theme Style** (11: Modern, SDR console, Hardware, Retro terminal, Minimal
  flat, High-contrast, Soft raised, Blueprint, Field / tactical, Nord, Night
  (red)), **Mode** (Light or Dark), and **Accent Color** (10). A fresh install
  defaults to Soft raised - Light - Amber. Below those is an optional **"Use my
  own background color (Light mode)"** toggle plus a color wheel: turn it on,
  pick a shade, and click Save Settings to set your own Light-mode page
  background (saved as your default). Notes: the custom background only applies
  in Light mode and changes only the page background (panels/text/accent keep
  the style's values); the Retro terminal style deliberately draws CRT scanlines
  across the screen; and Night (red) stays dim red on black and ignores the
  mode, accent, and custom background, to protect night vision. All appearance
  choices apply when you click Save Settings and persist across restarts.
- **Radio Model**: IC-7300, IC-7300MK2, or IC-705. Drives the CI-V address and
  the radio-aware band buttons (2.2). Takes effect after an app restart.
- **Radio Connection**: Demo/Serial/Remote mode, serial port, remote host/port/token.
- **APRS Beacon**: callsign, SSID, symbol, comment, position, audio device (Windows), auto-beacon interval.
- **Callsign Lookup**: source selection and credentials.
- **Logbook of the World**: TQSL executable path.
- **Ham Radio Deluxe**: direct-write bridge toggle and database path.
- **N1MM / WSJT-X Integration**: send/receive toggles, destination, listen port.
- **Voice announcements**: three toggles choosing what the spoken-announcement feature says -
  *Speak frequency & mode after tuning*, *Speak the FCC 10-minute ID reminder*, and *Speak alerts
  (SWR trip, new DXCC entity)*. These only have an effect once you turn Voice on with the **Voice**
  button on the dashboard (2.2.1). A note reminds Linux/Raspberry Pi users to install `espeak`.

---

## 12. Troubleshooting

### 12.1 Finding Your Radio's Serial Port Name
Windows: Device Manager, Ports. macOS: ls /dev/tty.usb*

### 12.2 App Won't Connect to the Radio
Check power, cable, port conflicts, baud rate, and that Connection Mode in Settings is actually set to Serial (not Demo).

### 12.3 Documents Files Not Where Expected
Check for a cloud-sync-redirected path: on Windows, look for a OneDrive-synced Documents folder; on macOS, check whether your user folder or project is under iCloud Drive.

### 12.4 Memory Editor Table Looks Different
Intentional workaround for a grid rendering bug in the underlying UI framework.

### 12.5 Waterfall Blank or Not Filling Panel
Known issue, fixed at the source.

### 12.6 An External Integration Shows Red/Error
Network endpoint unreachable, keeps retrying, never crashes.

### 12.7 Settings Don't Seem to Take Effect
As of this version, Settings auto-closes and re-applies on save for most options. Connection Mode specifically requires a full app restart, since it determines how the radio connection is set up when the app starts.

### 12.8 Auto Beacon Won't Start
Check that a callsign is configured and the Auto-Beacon Interval in Settings is greater than 0.

### 12.9 App Crashes Immediately When Opening Settings (macOS)
This was a real bug in an earlier version - a Settings component tried to use Windows-only audio APIs unconditionally. Fixed and confirmed working; if you see this on a current build, it indicates something has regressed and should be reported.

---

## 13. Running Alongside Other Programs (Sharing One Radio)

Many operators want to run several programs on the same radio at the same time - for example Ham Radio Deluxe (HRD) for everyday logging, WSJT-X for FT8, and N1MM Logger+ for contests. This chapter explains, in plain language, what is and is not possible, and the easiest way to set it up. IcomRigControl plays nicely with all of them.

**In a nutshell:** Your radio has only one control cable, and only one program can use that cable at a time. To let several programs share it you either (a) let one program "own" the radio and have the others talk to the radio through that program, or (b) add a small helper that splits the one cable into several, or (c) use an IC-7300MK2, which has two control channels built in. Separately, *sharing your log* between programs needs none of this - that already works over the network. Pick one program to be the "boss" of the radio's dial, and you will avoid almost all trouble.

### 13.1 First, Two Different Things People Mean by "at the same time"

It helps a lot to separate two needs that get mixed up:

- **Controlling the radio** - reading and setting the frequency, the mode, and keying the transmitter (this is called CAT, short for Computer Aided Transceiver control; on Icom radios the protocol is called CI-V, short for Communications Interface, version 5). This is the hard one to share, and it is what the rest of this chapter is about.
- **Sharing your contacts (the log)** - getting a logged contact (a QSO) to appear in several logging programs. This is the *easy* one and needs no special tricks - see section 13.5.

### 13.2 Why Only One Program at a Time Can Control the Radio

Your radio connects to the computer as a single serial port (on Windows it has a name like `COM4`; on macOS or Linux it looks like `/dev/tty.usbserial-XXXX`). A serial port can be opened by only **one** program at a time. The moment HRD (for example) opens `COM4`, WSJT-X and N1MM will get an "access denied" or "port in use" error if they try to open the same `COM4`. So "three programs, one port" cannot work as-is. The three approaches below get around this.

### 13.3 The Three Ways to Share the Radio's Control Port

**Approach A - Let one program own the radio (easiest, recommended).**
One program opens the real serial port, and the others are told to use *that program* as their radio instead of the port. This is the least fuss and needs no extra software.
- The most common setup: **HRD** owns the radio. In **WSJT-X**, open **File > Settings > Radio**, and in the **Rig** dropdown choose **"Ham Radio Deluxe."** WSJT-X now controls the radio *through* HRD. Done - no virtual ports, no splitter.
- This works because HRD is built to act as a control server for other programs.

**Approach B - Use OmniRig as a shared control engine.**
OmniRig is a small, free helper that opens the radio once and lets several programs share it. **WSJT-X** and **N1MM Logger+** both support OmniRig (you select "OmniRig" as the radio). The catch: **HRD does not use OmniRig**, so this approach is best when the programs you want to combine are the ones that *do* support it (for example WSJT-X plus N1MM), not when HRD is in the mix.

**Approach C - Use com0com plus a CAT splitter.**
This is the "split one cable into several" method, and it is what you were thinking of.
- **com0com** is a free Windows tool that creates pairs of pretend ("virtual") serial ports that are wired to each other.
- **Important:** com0com by itself is not enough. It only makes the virtual ports; it does not read your radio and copy the data to them. You also need a small **splitter/hub** program that opens the real radio port and mirrors everything to the virtual ports, which HRD, WSJT-X, and N1MM then open instead of the real port. There is no boxed product you buy for this - the splitter is a free (or nearly free) software utility. The two most common choices are:
  - **hub4com** - this is the actual splitter, and it comes bundled with com0com (they are the same open-source project). com0com makes the virtual ports; hub4com opens the real radio port and copies its data to all of them. Free.
  - **VSPE (Virtual Serial Ports Emulator)**, by Eterlogic - a friendlier program with a built-in "Splitter" mode that does the same job. It is free on 32-bit Windows; the 64-bit version needs a small paid license.
- Note: some **hardware** boxes are sold that look related - Icom's own **CT-17** CI-V level converter, and microHAM interfaces - but those are for connecting *several radios* to one computer, not for letting *several programs* share *one* radio, so they will not solve this particular problem.
- This approach works, but it has the most moving parts and the most to set up, so try Approach A or the MK2 (below) first.

**Approach D - Use an IC-7300MK2 (no sharing needed for two programs).**
The IC-7300MK2 provides **two independent control channels** at once. That means two programs can each have their own channel with no splitter and no virtual ports at all. (The original IC-7300 and the IC-705 have a single USB control port, so they need Approach A, B, or C.)

**Approach E - Let IcomRigControl own the radio and serve it to the others (NEW, and the one this manual now recommends for WSJT-X / N1MM+).**
This is Approach A, but with **IcomRigControl** as the one program that owns the radio. IcomRigControl opens the real serial port and then offers the radio to other programs over the network using the same standard language a dedicated "rigctld" server speaks (Hamlib). WSJT-X, N1MM Logger+, JTDX, fldigi, Log4OM, and most other ham software can use IcomRigControl as their radio - exactly the way they would use Ham Radio Deluxe. You keep IcomRigControl's waterfall, logging, decoders, and meters running the whole time, and the other programs drive the dial through it. There is nothing extra to install. See the dedicated chapter **"Rig Server (Use This Radio From WSJT-X, N1MM+, and Other Programs)"** for the step-by-step setup.

### 13.4 The One Rule That Prevents Most Problems

Even after the programs can all reach the radio, do **not** let two of them try to *change* the frequency, mode, or transmit at the same moment - they will fight, and you will see the dial jump around or the transmitter key unexpectedly. The rule: **pick one program to be the "boss" that controls the dial and transmits.** Let the others read the radio, or use them at different times (for example, run WSJT-X for an FT8 session, and N1MM only during a contest). You almost never actually need all three driving the radio in the same second.

### 13.5 Sharing Your Log Needs None of the Above

Getting your contacts into several programs is completely separate from the control-cable problem, and it is easy. Logging information travels over the local network as small broadcast messages (using UDP, short for User Datagram Protocol), and **any number of programs can listen at once.** IcomRigControl already sends and receives these (see the External Program Integration chapter). So if your real goal is "when I log a contact, I want it to show up in HRD and N1MM too," that works without com0com, without virtual ports, and without splitting the control cable at all.

Remember too that IcomRigControl keeps its **own** local log no matter what - that is the whole point of its backup-of-record design. Even if HRD, N1MM, or WSJT-X is closed, crashed, or unreachable, your contact is still saved in IcomRigControl.

### 13.6 Where IcomRigControl Fits

- IcomRigControl can be the "boss" that owns the radio, or it can be one of the participants alongside the others.
- Its **Receive-Only / TX-Inhibit** switch (the big red banner on the dashboard when it is on) is a separate coexistence tool: it blocks IcomRigControl from transmitting so another program can safely own transmit on a shared radio. That is about who gets to *key the transmitter*, not about the control cable.

### 13.7 Troubleshooting (Sharing One Radio)

| Symptom | What it means | What to do |
|---|---|---|
| A program says the port is "in use," "access denied," or "cannot open COM4" | Another program already has the radio's control port open | Close the other program, or set this program to use one of the sharing methods in 13.3 (Approach A is easiest) |
| The frequency dial jumps around on its own, or the radio keys unexpectedly | Two programs are both trying to control the radio at once | Pick one "boss" program (13.4); set the others to read-only or use them at different times |
| WSJT-X has no "Ham Radio Deluxe" option in its Rig list | HRD is not running, or its rig control is not started | Start HRD and its Radio Control first, then reopen WSJT-X's Radio settings |
| Contacts are not showing up in my other logger | This is a logging (UDP) setting, not a control-cable problem | Check the External Program Integration settings; make sure the other program is listening on the same address/port (usually `127.0.0.1`) |
| I set up com0com but nothing decodes/controls | com0com alone does not move data - the splitter/hub is missing | Add the splitter that reads the real radio and mirrors to the virtual ports - **hub4com** (bundled with com0com) or **VSPE** (see Approach C) - or switch to Approach A |

### 13.8 Using Ham Radio Deluxe's DM780, Satellite, and Logbook Alongside IcomRigControl

Many operators (including this program's author) like to keep using some of **Ham Radio Deluxe (HRD)**'s companion programs - **DM780** (its digital-modes decoder) and its **Satellite** tracking program are genuinely good - while letting **IcomRigControl** be the boss of the radio. Here is how each piece fits.

- **HRD Logbook (easy - no control cable needed).** Logbook does not need to control the radio at all, so it never fights for the port. IcomRigControl reads and writes HRD's Logbook database directly (see the External Program Integration chapter), and contact-sharing over the network works too. You can run Logbook and IcomRigControl together with no extra setup.
- **DM780 and the Satellite program (these DO want to control the radio).** Both of these expect to open the radio through **HRD's own Rig Control**, and HRD's Rig Control insists on opening a serial port itself - it will not take its radio from IcomRigControl's rig server. So to run them at the same time as IcomRigControl, HRD needs its **own, second control path** to the radio. There are two clean ways to give it one:
  - **If you have an IC-7300MK2:** use its **two built-in control channels** (Approach D). Point IcomRigControl at one channel and HRD's Rig Control at the other. No extra software.
  - **If you have an IC-7300 or IC-705 (single control port):** add **com0com + a splitter** (Approach C) so the one real port is mirrored into two virtual ports - one for IcomRigControl, one for HRD's Rig Control. Once HRD's Rig Control is connected on its own path, DM780 and the Satellite program work as they always have.
- **The one rule still applies (section 13.4):** only one program should actually *drive the dial and transmit* at a given moment. In practice you decide who is boss for what you are doing - for example, let IcomRigControl run the waterfall and logging while DM780 decodes, and avoid having both try to retune at the same instant. IcomRigControl's **Receive-Only / TX-Inhibit** switch is the safety net: turn it on and IcomRigControl will not key the transmitter, so HRD/DM780 can own transmit without a tug-of-war.

**In short:** Logbook just works; DM780 and Satellite need HRD to have its own second control path (MK2 dual ports, or com0com + splitter on a single-port radio). This is the same requirement HRD's own documentation describes - it is not a limitation unique to IcomRigControl.

---

## 14. Rig Server (Use This Radio From WSJT-X, N1MM+, and Other Programs)

**In a nutshell:** Open the **Rig Server** window, click **Start**, and IcomRigControl begins offering your radio to other ham programs over the network. In WSJT-X, N1MM Logger+, JTDX, fldigi, or Log4OM, choose the radio type **"Hamlib NET rigctl"** and type in the address the window shows you (by default `127.0.0.1` and port `4532`). That other program now tunes, changes mode, and keys your radio *through* IcomRigControl - while IcomRigControl keeps running its waterfall, meters, logging, and decoders. Nothing extra to install.

### 14.1 What This Is For

Your radio has only one control cable, and (as the previous chapter explained) only one program can hold it at a time. The Rig Server solves that by making **IcomRigControl the one program that owns the radio**, and then letting every other program talk to the radio *through* IcomRigControl over the network. It does this by speaking the same standard control language that a dedicated **Hamlib "rigctld"** server speaks - the exact language WSJT-X, N1MM+, JTDX, fldigi, and many loggers already know how to use. To those programs, IcomRigControl simply looks like a radio they can connect to, the same way they can connect to Ham Radio Deluxe.

This is the recommended way (Approach E in the previous chapter) to run FT8 in WSJT-X or a contest in N1MM+ at the same time as IcomRigControl, with no virtual ports and no splitter.

### 14.2 Opening the Rig Server Window

On the main dashboard, find the **REMOTE** group of buttons and click **Rig Server**. A window titled **"Rig Server (Hamlib / rigctl)"** opens. It has:

| Item | What it means | What to do |
|---|---|---|
| **Port** box | The network port other programs will connect to. The ham-radio standard is **4532** (the usual rigctld port), already filled in. | Leave it at 4532 unless something else on your computer already uses that port. You can only change it while the server is stopped. |
| **Allow other computers on my network** toggle | OFF = only programs on *this same computer* can connect (the safe default). ON = any computer on your network can connect. | Leave it **OFF** unless you specifically need a program on another computer to reach this radio, and only turn it ON on a network you trust (see 14.6). |
| **Start** button | Turns the server on. | Click it. The address list below fills in and the status line turns green. |
| **Stop** button | Turns the server off. | Click it when you are finished, or just close the window. |
| **Connected programs** count | How many other programs are connected right now. | Informational - it ticks up when WSJT-X (etc.) connects. |
| **Address list** | The exact address(es) to type into the other program. | Copy the one you need into the other program's rig settings (see 14.3). |
| **Status line** | Plain-language state (running, stopped, or any error). | Read it if something does not connect. |

Keep this window open while the other program is using the radio. **Closing the window stops the server**, and the other program will lose the radio.

### 14.3 Pointing WSJT-X at IcomRigControl

1. Start IcomRigControl, connect to your radio as usual, and confirm the dial reads correctly.
2. Open the **Rig Server** window (14.2) and click **Start**. Note the address it shows - by default **`127.0.0.1`** and port **`4532`**.
3. In **WSJT-X**, open **File > Settings** and click the **Radio** tab.
4. In the **Rig** dropdown, choose **"Hamlib NET rigctl"**.
5. In the **Network Server** box, type the address and port from step 2, joined by a colon - for example **`127.0.0.1:4532`**. (Use your real values; if you changed the port, use that port.)
6. Set **PTT Method** to **CAT** (so WSJT-X keys the transmitter through IcomRigControl).
7. Click **Test CAT**. The button should turn green, and WSJT-X should read your radio's frequency. Click **Test PTT** to confirm it can key and unkey (it will transmit briefly - make sure your antenna or dummy load is connected).
8. Click **OK**. WSJT-X now controls the radio through IcomRigControl.

### 14.4 Pointing N1MM Logger+ (and Others) at IcomRigControl

- **N1MM Logger+:** open **Config > Configure Ports, Mode Control, Audio, Other**, go to the **Hardware** tab, add a radio, and for the radio type choose the **Hamlib / rigctld** option, then enter the same `127.0.0.1:4532` address. N1MM then tunes and keys through IcomRigControl.
- **JTDX:** identical to WSJT-X (it shares the same settings screen) - choose **"Hamlib NET rigctl"** and enter the address.
- **fldigi:** in **Configure > Rig Control > Hamlib**, point it at the rigctld host and port.
- **Log4OM and most other loggers:** choose their **Hamlib / rigctld (network)** option and enter the host and port.

In every case the idea is the same: pick the program's **"Hamlib network" / "rigctld"** radio option, and give it the address from the Rig Server window.

### 14.5 The Companion Programs Window (Launch and Point From One Place)

Rather than opening and setting up each program by hand, the dashboard has a **Companion Programs** button (in the REMOTE group) that gathers it all in one window. It finds your station programs on your computer, launches them, and — for WSJT-X — writes its config to point at IcomRigControl automatically. As of the 2026-12-05 update it covers seven programs: **WSJT-X**, **N1MM Logger+**, **Ham Radio Deluxe**, **APRS-Command**, **ActivationPlanner**, **fldigi**, and **Pat (Winlink)**. Each has its own card with a short note on how (or whether) it shares the radio with IcomRigControl.

Open it and you will see, at the top, the exact **rig address** to enter in any program (for example `127.0.0.1:4532`), and a reminder to start the Rig Server first. Below that is one card per program:

| Control | What it means | What to do |
|---|---|---|
| **Program file** box | Where IcomRigControl thinks that program is installed. It fills in automatically if the program is in a normal location. | If it is blank (not found), paste the full path to the program's file - for example `C:\Program Files\WSJT-X\bin\wsjtx.exe` - then use the buttons. |
| **Re-detect** button | Looks again for the program on disk. | Click it after installing the program, or after pasting a path, to confirm it is found. |
| **Launch** button | Starts the program. | Click it to open that program. |
| **Point WSJT-X at IcomRigControl** button (WSJT-X card only) | Writes WSJT-X's settings so its radio is "Hamlib NET rigctl" at the rig address above. **It makes a dated backup of your WSJT-X.ini first**, and only changes the two rig lines - it never touches your other WSJT-X settings. | Close WSJT-X first (it rewrites its settings when it closes, which would undo the change), click the button, then start WSJT-X. |
| **Status** line | Plain-language result of the last action. | Read it - it tells you the backup file name, or what to fix. |

**The one manual step for WSJT-X:** the auto-configure button sets the radio and the network port, but it deliberately does **not** change WSJT-X's **PTT Method** (that setting is stored in a format that is unsafe to edit from outside WSJT-X). So the first time, open WSJT-X **Settings → Radio** and set **PTT Method** to **CAT**, then click **Test CAT** and **Test PTT**. You only ever do this once; WSJT-X remembers it.

**N1MM+ and Ham Radio Deluxe** are "launch and guide": the window starts them and shows the exact setting to enter (for N1MM+, the Hamlib/rigctld option and the rig address). For HRD, remember that its own Rig Control cannot take its radio from IcomRigControl, so DM780 and the Satellite program need HRD's own second control path - see section 13.8.

**The other programs, in plain terms:**

| Program | How it shares the radio with IcomRigControl |
|---|---|
| **APRS-Command** | Your VHF/UHF APRS program (IcomRigControl stays HF). To run both on one radio, turn on **Receive-Only** (TX-Inhibit) here so APRS-Command owns transmit, and give each program its own control cable using com0com + a splitter. The one-click com0com helper that writes those commands for you is in this window - see section 14.10. |
| **ActivationPlanner** | A planning tool - it does not control the radio at all, so it simply runs alongside with nothing to set up. Launch it and go. |
| **fldigi** | fldigi controls the radio over its own CAT (RigCAT / Hamlib / flrig), not a network rigctld, so it cannot share the Rig Server. Either give fldigi its own control cable (com0com + a splitter - see section 14.10) or let IcomRigControl keep CAT and use fldigi for audio only. See Chapter 13. |
| **Pat (Winlink)** | Pat *can* use the Rig Server directly: start the Rig Server, then in Pat's configuration add a Hamlib rig whose address is the rig address shown at the top of this window (with "network" turned on). |

As with WSJT-X, if a program's **Program file** box is blank, paste the full path to its program file and click **Re-detect**, then **Launch**. For your own programs (APRS-Command, ActivationPlanner), that path is wherever you installed or built them.

### 14.6 Running the Rig Server on a Raspberry Pi (Headless)

If you keep a Raspberry Pi next to the radio (the same headless setup used for remote control, chapter 9), you can run the rig server there with no screen attached. Start the app with the `--rigctldport` option, for example:

```
IcomRigControl.UI --headless-server --port /dev/ttyUSB0 --rigctldport 4532
```

- Replace `/dev/ttyUSB0` with your radio's actual serial device.
- Add `--rigctldlan` to let other computers on the network connect (otherwise it is limited to the Pi itself, which is rarely what you want on a headless box - so on a Pi you will usually add `--rigctldlan` **and** make sure you are on a trusted network).
- Add `--model IC705` (or `IC7300MK2`) if the radio is not the default IC-7300.
- You can run the rig server and the phone/tablet web page together by adding both `--rigctldport` and `--webport` - they share the one radio connection.

The console prints the exact address to point your other software at.

### 14.7 A Word About Security

The Hamlib rigctl language has **no password** - it was designed for a trusted local setup. That is why the Rig Server defaults to **this computer only** (`127.0.0.1`), where nothing outside your PC can reach it. If you turn on **Allow other computers on my network**, then anyone who can reach that port can retune your radio and key your transmitter. Only enable it on a network you control (your own home LAN or a VPN), never on open or public Wi-Fi. This is the same trade-off as the app's other network features.

### 14.8 Transmit Safety Still Applies

Everything that normally protects your radio still works when another program is driving it through the Rig Server, because the other program's commands go through IcomRigControl's own radio code:

- If **Receive-Only / TX-Inhibit** is on (the big red banner on the dashboard), a connected program's attempt to key the transmitter is **refused** - IcomRigControl will not key.
- If the **SWR guard** trips, transmit is cut off the same way it would be for a local transmission.

So you can safely leave TX-Inhibit on to let another program control tuning while you keep transmit locked out.

### 14.9 Troubleshooting (Rig Server)

| Symptom | What it means | What to do |
|---|---|---|
| The other program's **Test CAT** fails or times out | It cannot reach the server | Confirm the Rig Server window shows **Running**; check the address and port match exactly (`127.0.0.1:4532` by default); if the other program is on a *different* computer, you must turn on **Allow other computers on my network** and use the network address shown, not `127.0.0.1`. |
| **Test PTT** does nothing / the radio will not key | Transmit is being blocked on purpose | Check whether **Receive-Only / TX-Inhibit** is on (red banner). Turn it off if you want the other program to transmit. Also confirm the other program's **PTT Method** is set to **CAT**. |
| "Port already in use" or the server will not start | Another program is already using port 4532 | Stop the other rigctld/program, or change the **Port** box to a free port (and use that same port in the other program). |
| The frequency in the other program lags behind the real dial | Normal refresh timing | The reading catches up within about a second; it is not an error. |
| A program on another computer cannot connect | LAN access is off, or a firewall is blocking it | Turn on **Allow other computers on my network**, use the network address shown in the window, and allow the app through your firewall for that port. |
| Companion Programs says WSJT-X was "not found" | It is installed somewhere unusual | Paste the full path to `wsjtx.exe` in the Program file box (for example `C:\Program Files\WSJT-X\bin\wsjtx.exe`), click **Re-detect**, then use the buttons. |
| "Point WSJT-X at IcomRigControl" says it could not change the file | WSJT-X is open, or it has not been run yet | Close WSJT-X and try again (it overwrites its settings on exit). If it says there is no `[Configuration]` section, run WSJT-X once so it writes its settings, then try again. Your original is always backed up first. |

### 14.10 CAT Port Sharing for Serial-Only Programs (com0com)

**In a nutshell:** Most programs should share the radio through the Rig Server (the rest of this chapter). A few older programs can only talk to a **serial COM port** and cannot use a network connection - on Windows the main one is **Ham Radio Deluxe's** own Rig Control, DM780, and Satellite. For those, this helper writes the exact commands to split your one radio cable into several virtual COM ports using two free Windows tools, **com0com** and **hub4com**. You open it from the Companion Programs window with the **Advanced: CAT port sharing (com0com)...** button.

**Important - try the Rig Server first.** Virtual COM ports are fiddly and are a last resort. If a program offers a **"Hamlib NET rigctl"** or network radio option, use that with the Rig Server instead (sections 14.1-14.4) - it is simpler, needs no extra software, and works on every operating system. Use com0com only when a program genuinely has no network radio option.

**Mac and Linux:** com0com and hub4com do **not** exist on macOS or Linux (com0com is a Windows-only driver). On those computers you do not need them - use the Rig Server, or, for a serial-only program, the `socat` tool to make virtual serial ports. If you open this window on a Mac or Linux machine, it shows that advice instead of the Windows setup.

#### What com0com and hub4com do, in plain words

Your radio shows up as one COM port on your PC (for example **COM5**). Only one program can open that port at a time. These two tools get around that:

- **com0com** creates pairs of "virtual" COM ports that are wired together inside Windows - whatever goes into one end comes out the other. You give each program its own virtual port to open (for example COM14, COM15).
- **hub4com** is the traffic cop: it opens the **real** radio port once and copies everything between it and all the virtual ports, in both directions. So every program thinks it has the radio to itself, while hub4com quietly shares the one real cable.

Because every program's commands and the radio's replies all travel down one real cable, this sharing is not perfect - programs can see each other's traffic. It works for CI-V (each command is addressed), but it is exactly why the Rig Server is the better choice when a program supports it.

#### Before you start

1. Download **com0com** (choose the **signed** version) and **hub4com** from the com0com project on SourceForge, and install com0com. Installing com0com adds a Windows driver, so Windows will ask for permission - that part is yours to do; IcomRigControl never installs drivers for you.
2. Find the COM port Windows gave your radio. Open Windows **Device Manager**, expand **Ports (COM & LPT)**, and read the radio's port (for example **COM5**). Also note the radio's CI-V **baud rate** (on the radio, **Menu → Set → Connectors → CI-V**).

#### Step by step in the helper window

| Control | What it means | What to do |
|---|---|---|
| **setupc.exe** box | Where com0com's setup program is. Filled in automatically if com0com is installed in the normal place. | If it is blank, paste the full path, for example `C:\Program Files (x86)\com0com\setupc.exe`, then click **Re-detect**. |
| **hub4com.exe** box | Where the hub4com program is. hub4com installs to its own folder. | If blank, paste the full path, for example `C:\Program Files (x86)\hub4com\hub4com.exe`. |
| **Re-detect** button | Looks again for both programs on disk. | Click after installing them or after pasting a path. |
| **Radio CAT port** box | The real COM port your radio is on. | Type it exactly as Device Manager shows it, for example `COM5`. |
| **Baud** box | The CI-V speed of the radio. | Set it to match your radio's CI-V menu setting. The default, 115200, is the usual setting for these radios over USB. |
| **Program rows** | One row per program that needs its own virtual port. Each has the program's name and the virtual COM number it will open. | Edit the names, change the COM numbers if they clash with real ports you already have (COM14 and up are usually safe), and use **Add a program** / **Remove** to get one row per program. |
| **Generate the setup scripts** button | Builds the two ready-to-run scripts from your choices. | Click it. The scripts appear below. |

#### Running the two scripts

The helper makes **two** scripts, because the two tools are used differently:

1. **Install script** - creates the virtual COM port pairs. You run this **once**; the ports are then remembered by Windows forever. Because it adds ports to the system, you must run it **as Administrator**: click **Save install script (.bat)...**, then in Windows right-click the saved file and choose **Run as administrator**.
2. **Startup script** - starts hub4com, the traffic cop. This must run **every time Windows starts**, so after saving it with **Save startup script (.bat)...**, put a shortcut to it (or the file itself) in your Windows **Startup** folder. To open that folder, press **Windows key + R**, type `shell:startup`, and press Enter. While hub4com is running it keeps a small black window open; closing that window stops the sharing.

After both scripts are set up, open each program and set its radio COM port to the virtual port you gave it in the list (for example set Ham Radio Deluxe to COM14). They can then all use the radio at the same time.

#### Troubleshooting (com0com sharing)

| Symptom | What it means | What to do |
|---|---|---|
| The helper says com0com / hub4com were "not found" | They are not installed, or are in an unusual place | Install com0com (signed version) and hub4com from SourceForge, then paste the full paths to `setupc.exe` and `hub4com.exe` and click **Re-detect**. |
| The install script window flashes and closes with an error | It was not run as Administrator | Right-click the saved `.bat` file and choose **Run as administrator**. Creating COM ports needs admin rights. |
| A program says its COM port is "in use" or cannot open it | Two programs were pointed at the same virtual port, or the real radio port is still open in another program | Give each program its **own** virtual port (its own row in the list), and make sure nothing else (including IcomRigControl) is holding the real radio port - hub4com must be the only thing that opens the real port. |
| No program can control the radio | hub4com is not running | Start the startup script (the small black window must stay open). Confirm the **Radio CAT port** and **Baud** match the radio exactly. |
| It worked, then stopped after a reboot | The startup script did not run | Put the startup script (or a shortcut to it) in the `shell:startup` folder so it runs at every login. The install step does **not** need repeating - only hub4com must restart. |
| A Mac or Linux machine | com0com does not exist there | Use the Rig Server, or `socat` for serial-only programs, as the window explains. |

---

## 15. PSK31 Digital Mode (Decode and Transmit)

**Quick version:** PSK31 is the popular keyboard-to-keyboard chat mode you hear as a warbly two-tone whistle on the HF (High Frequency) bands. IcomRigControl can read it and send it with no extra software and no external modem - it decodes the radio's receive audio itself and makes the transmit audio itself. Open the **PSK31 Decode** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), tune a PSK31 signal, click **Start**, and the text scrolls on screen. Type in the box and click **Send** to transmit.

PSK31 stands for **Phase-Shift Keying, 31 baud** - it sends about 31 characters' worth of data a second by shifting the phase of a single steady audio tone. It is very narrow (about 31 Hz wide), so it gets through when voice can't, which is why it's a favorite for low-power (QRP) and marginal conditions.

There is also a **Mode** picker with four choices - **PSK31**, **PSK63**, **PSK125**, and **QPSK31**. PSK63 and PSK125 are the same mode run two and four times faster: PSK63 is twice the speed (and about twice the width), PSK125 is four times. Faster is nice when the band is quiet and signals are strong, but each step up needs a cleaner, stronger signal and takes up more room on the band.

**QPSK31** is a special version of PSK31. It runs at the same 31 baud and the same width, but it adds **error correction** - extra information in the signal that lets the decoder fix mistakes noise would otherwise cause, so it often copies better than plain PSK31 when the band is rough. There is one catch: QPSK is **sideband-sensitive**. Plain PSK31 reads the same right-side-up or upside-down, but QPSK only decodes on the correct sideband, so you must be on **USB** (which you should be anyway). Both stations must be on QPSK31 for it to work - you can't read a QPSK station with plain PSK31 or the other way around.

When in doubt, leave it on **PSK31** - that is what most stations use. Set the Mode to match the station you're working; both of you must be on the same one.

### 15.1 Opening the window

On the main dashboard, in the **DECODE & KEYER** group, click **PSK31 Decode**. A non-modal window opens, so the main dashboard - meters, the transmit indicator, the PTT (Push-To-Talk) controls, and the red TX-Inhibit banner if it's on - stays visible beside it. You can keep the PSK31 window open while you operate normally.

### 15.2 Receiving (reading PSK31)

1. Put the radio in **USB** (Upper Sideband). PSK31 is almost always operated on USB on every band, even the bands where voice would normally use Lower Sideband.
2. Tune to a PSK31 activity frequency. Common calling frequencies are 14.070 MHz (20 meters), 7.040 MHz (40 meters), 3.580 MHz (80 meters), and 21.070 MHz (15 meters).
3. Pick the **Mode** (PSK31, PSK63, PSK125, or QPSK31) to match the station you want to read. Most stations are on PSK31; leave it there if you're not sure. Use QPSK31 only when the other station is on QPSK31 too.
4. In the PSK31 window, look at the **Center** box. This is the audio tone, in Hertz (Hz), that the decoder listens on. The default is 1000 Hz, which is a typical PSK31 pitch. Set it to roughly where the signal you want sits in the receiver's audio.
5. Click **Start**. Decoded text scrolls into the black text area.
6. Watch the green **tuning hint** next to the Center box. It reads "On frequency" when you're lined up, or "Signal is N Hz above/below center" when you're a little off. Nudge the radio's tuning (or the Center value) until it reads on frequency and the text cleans up.

The decoder has a built-in **Automatic Frequency Control (AFC)** that fine-tracks a signal drifting within about 6 Hz of the Center tone, so once you're close it holds the lock for you. Beyond roughly 6-7 Hz off, retune the radio to bring the signal closer to Center - the mode is so narrow that a small dial move is all it takes.

**Controls in the receive row:**

| Control | What it does |
|---|---|
| **Start** | Begins listening on the radio's receive audio and decoding. Disabled while already receiving. |
| **Stop** | Stops decoding and releases the audio input. |
| **Clear** | Empties the decoded-text area. |
| **Save…** | Writes everything in the decoded-text area to a timestamped text file (see 15.4), ready to open and print. |
| **Mode** | PSK31, PSK63, PSK125, or QPSK31. PSK63/PSK125 are faster but wider and need a cleaner signal; QPSK31 is PSK31 with error correction (copies better in noise, but both stations must use QPSK31 and be on the correct sideband). Both stations must use the same mode. Set it before you click Start (it's locked while receiving). Saved as your default. |
| **Center (Hz)** | The audio tone the decoder centers on. Set it before you click Start (it's locked while receiving). Saved as your default. |
| **Tuning hint** | Live read-out of how far the received signal is above or below Center, so you know which way to nudge. |

### 15.3 Transmitting (sending PSK31)

1. Make sure the radio is on USB and set to the frequency and audio level you want (see the troubleshooting note on drive level below).
2. Type your text in the box at the bottom of the window.
3. Click **Send**. IcomRigControl keys the radio, plays your text as PSK audio in the **Mode** you picked, and unkeys automatically. The sent text is echoed into the window prefixed with ">>" so you can see what went out. (Make sure the station you're working is on the same mode.)

Transmit always honors the master **TX-Inhibit** safety switch and the **SWR (Standing Wave Ratio) guard** (sections 2 and 13). If transmit is inhibited, Send does nothing and the status line tells you so - nothing can key the radio while the red banner is showing.

### 15.4 Saving and printing

Click **Save…** to write the decoded text to a file named `PSK31_<timestamp>.txt` in your **Documents\IcomRigControl\Decoded** folder. Open that file in any text editor or word processor to read or print it. (This is the same approach as the CW and RTTY readers - there is no direct-to-printer button, because printing is not something the cross-platform UI framework does the same way on every operating system.)

### 15.5 Honest limitations

- **Tune close.** The AFC pulls in only about 6 Hz; it is not a substitute for tuning. The waterfall display (section 5) helps you see where signals are so you can land on one.
- **One signal at a time.** This reader decodes the single signal nearest the Center tone, not every PSK31 signal in the passband at once (some big contest programs show many at once; this is a single-channel reader, which is what a normal QSO needs).
- **Clean signals copy best.** Like any software reader, it copies strong, clean PSK31 very well and degrades on very weak signals, heavy interference (QRM), or over-driven "splattery" transmitters - the same conditions that make it hard for your ear.
- **Send is whole-buffer.** Clicking Send transmits the text you've typed as one over; it is not yet a live character-by-character "type while transmitting" terminal (that is a planned refinement, as it was for RTTY).

### 15.6 Troubleshooting

| Symptom | Fix |
|---|---|
| Nothing decodes, or only garbage | Confirm the radio is on **USB**. Check the tuning hint - if it never says "On frequency," nudge the dial or change the **Center** value to match where the signal actually is. Make sure the radio's receive audio is reaching the computer (the same USB audio device the waterfall and other decoders use). |
| Text starts as garble then cleans up | Normal - the AFC and symbol timing take a second or two to lock, especially if you started mid-over. Wait for the sender's next idle or transmission. |
| Decodes well but the first character is often wrong | Also normal at the very start of a transmission while the decoder acquires; real operators lead in with "CQ" or their call, which absorbs it. |
| Transmit does nothing / status says inhibited | The red **TX-Inhibit** banner is on (section 2), or the SWR guard tripped (section 13). Clear the inhibit once it's safe to transmit. |
| Other stations report my signal is wide or distorted | Your transmit audio drive is too high and over-driving the radio. Reduce the computer's output level and/or the radio's audio input (ACC/USB MOD) gain until the radio's ALC (Automatic Level Control) is barely moving. PSK31's narrowness depends on a clean, low-drive signal. |

---

## 16. MT63 Digital Mode (Transmit)

**Quick version:** MT63 is a rugged keyboard-to-keyboard HF (High Frequency) text mode that sounds like a wide, rushing waterfall instead of a single tone. Because it spreads your message across 64 separate tones at once and adds heavy error correction, it keeps copying through noise, fading, and interference that would wipe out narrower modes - which is why it's popular for emergency (EMCOMM) traffic nets. IcomRigControl can **send** MT63 with no extra software and no external modem - it makes the transmit audio itself. Open the **MT63 Transmit** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), pick the **Bandwidth** and **Interleave** the net is using, type a line, and click **Send**. (Reading MT63 off the air is planned for a later version; this release sends it.)

MT63 stands for the mode's design: it carries data on **63 to 64 tones** side by side. Spreading the message over many tones, plus a layer of **Forward Error Correction (FEC)** - extra information woven in so the far end can rebuild characters that noise damaged - plus **time interleaving** (smearing each character out over time so a short burst of noise only nicks it instead of erasing it) is what makes MT63 so tough. The price for that toughness is that MT63 is **wide** and **slow to start** compared with PSK31: it takes up more room on the band and has a short built-in delay. That trade is exactly why nets like it for passing written messages under bad conditions.

### 16.1 What you need to match the other station

MT63 has no single universal setting - both stations must agree on two things, or nothing decodes:

| Setting | Choices | What it means |
|---|---|---|
| **Bandwidth** | 500, 1000, or 2000 Hz | How wide the signal is. **1000 Hz** is the common general-purpose HF setting and a frequent EMCOMM choice. 500 Hz is narrower and slower (good when the band is crowded); 2000 Hz is wider and faster (good when there's room and you want speed). |
| **Interleave** | Short or Long | How far in time each character is smeared for burst protection. **Short** (32 symbols) has less delay; **Long** (64 symbols) rides through rougher conditions but adds more delay before text comes out. Many nets specify "1000 Long" or "2000 Long" for difficult paths. |

A common shorthand you'll hear on the air is "MT63-1000L" (1000 Hz bandwidth, Long interleave) or "MT63-2000S" (2000 Hz, Short). Set the two pickers to match whatever the net control station announces.

### 16.2 Opening the window

On the main dashboard, in the **DECODE & KEYER** group, click **MT63 Transmit**. A non-modal window opens, so the main dashboard - meters, the transmit indicator, the PTT (Push-To-Talk) controls, and the red TX-Inhibit banner if it's on - stays visible beside it.

### 16.3 Transmitting

1. Put the radio in **USB** (Upper Sideband). MT63 is operated on USB on every band. Tune so the net's MT63 signal sits in your receiver's passband (its low edge near about 1500 Hz audio is typical).
2. Set the **Bandwidth** picker (500 / 1000 / 2000 Hz) and the **Interleave** picker (Short / Long) to match the net. These are locked while a transmission is in progress and are saved as your defaults for next time.
3. Type your text in the box at the bottom of the window.
4. Click **Send**. IcomRigControl keys the radio, sends a short lead-in so the far end's decoder can lock, plays your text as MT63 audio, sends a short tail to flush it, and unkeys automatically. The sent text is echoed into the window prefixed with ">>" so you have a record of what went out.

**Controls:**

| Control | What it does |
|---|---|
| **Bandwidth** | 500, 1000, or 2000 Hz. Must match the other station. Locked while sending. Saved as your default. |
| **Interleave** | Short (32 symbols, less delay) or Long (64 symbols, more robust). Must match the other station. Locked while sending. Saved as your default. |
| **Clear** | Empties the sent-text area. |
| **Type box + Send** | Type a line and click Send to transmit it as one over. The text is echoed with ">>". |

Transmit always honors the master **TX-Inhibit** safety switch and the **SWR (Standing Wave Ratio) guard** (sections 2 and 13). If transmit is inhibited, Send does nothing and the status line tells you so - nothing can key the radio while the red banner is showing.

### 16.4 Honest limitations

- **Transmit only, for now.** This release sends MT63; reading MT63 off the air is a planned later version. You can run an MT63 net as a sending station today, but you will need another program (or a later IcomRigControl update) to decode what you receive.
- **Send is whole-buffer.** Clicking Send transmits the text you've typed as one over; it is not yet a live "type while transmitting" terminal.
- **Mind the drive level.** As with any audio mode, keep the computer's output and the radio's audio-input gain low enough that the radio's ALC (Automatic Level Control) is barely moving. MT63 has a high peak-to-average level; over-driving it makes it splatter and defeats its ruggedness.
- **It's wide - pick your spot.** A 2000 Hz MT63 signal is as wide as an SSB voice signal. Make sure the frequency is clear before you send, especially at 2000 Hz.

### 16.5 Troubleshooting

| Symptom | Fix |
|---|---|
| The other station can't decode me | Confirm you are both on the **same Bandwidth and Interleave** and both on **USB**. A mismatch in either setting means nothing decodes. |
| Send does nothing / status says inhibited | The red **TX-Inhibit** banner is on (section 2), or the SWR guard tripped (section 13). Clear the inhibit once it's safe to transmit. |
| My signal is reported as wide or distorted | Transmit audio drive is too high. Lower the computer's output level and/or the radio's audio-input (ACC/USB MOD) gain until ALC barely moves. |
| There's a delay before my text appears at the far end | Normal for MT63, especially on **Long** interleave - the interleaving deliberately spreads characters over time. Use Short interleave if the band is good and you want less delay. |

---

## 17. Feld-Hell Digital Mode (Transmit)

**Quick version:** Feld-Hell (also written "Feld Hell" or "Hellschreiber") is a wonderfully old-fashioned text mode that does not send letters as data at all - it *paints* them, dot by dot, the way an old fax machine draws a picture. The receiving station's screen shows the letters as little pictures made of dots, which the human eye reads straight off the screen. Because a person reads the picture, Feld-Hell stays readable in noise and interference that can defeat "smarter" modes - there is nothing to decode wrong, you just read it. IcomRigControl can **send** Feld-Hell with no extra software and no external modem. Open the **Feld-Hell Transmit** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), type a line, and click **Send**. (Reading Feld-Hell off the air is now available too — see Chapter 30, "Feld-Hell Receive.")

Feld-Hell was invented by Rudolf Hell in the 1920s-30s (the name "Hell" is the inventor's surname, not the English word). A character is drawn on a small grid - 7 dots wide by 7 dots tall - and sent one vertical column at a time, left to right, by switching a single audio tone on and off (on = a dot, off = a gap). This is called **On-Off Keying (OOK)**. The whole thing runs at a steady **245 dots per second**, which works out to about **2.5 characters per second** - deliberately slow and sturdy. Feld-Hell is about as wide as a narrow CW (Morse) signal, so it is a polite, narrow mode.

### 17.1 Opening the window

On the main dashboard, in the **DECODE & KEYER** group, click **Feld-Hell Transmit**. A non-modal window opens, so the main dashboard - meters, the transmit indicator, the PTT (Push-To-Talk) controls, and the red TX-Inhibit banner if it's on - stays visible beside it.

### 17.2 Transmitting

1. Put the radio in **USB** (Upper Sideband). Feld-Hell is operated on USB on every band. Tune so your signal lands in a clear spot - Feld-Hell is narrow, so it fits where CW does.
2. Check the **Tone** box. This is the audio pitch, in Hertz (Hz), that the dots are keyed on. The default **1500 Hz** is the usual Feld-Hell tone; the other station only needs to be roughly on the same pitch, because a human is reading the picture (there is no exact tuning to get wrong). The value is saved as your default.
3. Type your text in the box at the bottom of the window.
4. Click **Send**. IcomRigControl keys the radio, paints your text as Feld-Hell tones, and unkeys automatically. The sent text is echoed into the window prefixed with ">>" so you have a record of what went out.

**Controls:**

| Control | What it does |
|---|---|
| **Tone (Hz)** | The audio pitch the dots are keyed on. Default 1500 Hz. Locked while sending. Saved as your default. |
| **Clear** | Empties the sent-text area. |
| **Type box + Send** | Type a line and click Send to transmit it as one over. The text is echoed with ">>". |

Transmit always honors the master **TX-Inhibit** safety switch and the **SWR (Standing Wave Ratio) guard** (sections 2 and 18). If transmit is inhibited, Send does nothing and the status line tells you so - nothing can key the radio while the red banner is showing.

### 17.3 Honest limitations

- **This chapter is the transmit side.** Reading Feld-Hell off the air is covered separately in Chapter 30, "Feld-Hell Receive" — open that window alongside this one to both send and read on a Feld-Hell frequency.
- **Send is whole-buffer.** Clicking Send transmits the text you've typed as one over; it is not yet a live "type while transmitting" terminal.
- **Keep the drive low.** As with every audio mode, set the computer's output and the radio's audio-input gain so the radio's ALC (Automatic Level Control) is barely moving. Feld-Hell's clean, narrow signal depends on low, undistorted drive; over-driving it makes the dots smear and the text hard to read at the far end.

### 17.4 Troubleshooting

| Symptom | Fix |
|---|---|
| The other station says my text is hard to read | Lower your transmit audio drive until ALC barely moves. Smeared or doubled dots are almost always over-drive. |
| Send does nothing / status says inhibited | The red **TX-Inhibit** banner is on (section 2), or the SWR guard tripped (section 18). Clear the inhibit once it's safe to transmit. |
| The other station can't find my signal | Feld-Hell is narrow - make sure you told them the exact frequency. Unlike voice, there's no wide signal to stumble onto. |

---

## 18. NCDXF Beacon Monitor (Propagation by Region)

**In a nutshell:** Click **Beacons** on the main dashboard (the **DX & PROPAGATION** group of the top toolbar). A window opens that always knows which of 18 worldwide beacon stations is transmitting right now. Click a band button (**20m / 17m / 15m / 12m / 10m**) and IcomRigControl tunes your radio to that beacon frequency in CW so you can listen. As each beacon comes around, the window reads your S-meter and fills in a color-coded table: green means you're hearing that part of the world strongly, red means barely, gray means not at all. In other words, it tells you where on Earth the bands are open to, right now.

### 18.1 What the Beacon System Is

The **Northern California DX Foundation (NCDXF)** and the **International Amateur Radio Union (IARU)** jointly run the **International Beacon Project**: 18 beacon stations spread around the world, all transmitting on a shared, tightly-synchronized schedule. They take turns on five frequencies, one at a time, so that at any given second you know exactly which beacon is on the air and on which band - no decoding or guesswork needed.

Each beacon, when its turn comes, sends its callsign in Morse code at 22 words per minute, then four one-second dashes at decreasing power: 100 watts, 10 watts, 1 watt, and 100 milliwatts. So even *how much* of the sequence you can hear tells you how strong the path is - hearing only the callsign and the first dash means a marginal opening; hearing all four dashes means a very strong one.

Because the whole system is driven by GPS-disciplined clocks, it is a free, always-on, worldwide propagation probe. It answers the everyday operating question: *"If I call CQ on 15 meters right now, who will hear me?"*

### 18.2 The Five Frequencies and the Eighteen Beacons

The beacons rotate through these five frequencies (one band each):

| Band button | Frequency | Amateur band |
|---|---|---|
| **20m** | 14.100 MHz | 20 meters |
| **17m** | 18.110 MHz | 17 meters |
| **15m** | 21.150 MHz | 15 meters |
| **12m** | 24.930 MHz | 12 meters |
| **10m** | 28.200 MHz | 10 meters |

The 18 beacons, in their schedule order, and where each one is:

| # | Callsign | Location | Region |
|---|---|---|---|
| 0 | 4U1UN | United Nations (New York) | North America |
| 1 | VE8AT | Canada (Inuvik) | North America |
| 2 | W6WX | United States (California) | North America |
| 3 | KH6RS | Hawaii | Oceania |
| 4 | ZL6B | New Zealand | Oceania |
| 5 | VK6RBP | Australia | Oceania |
| 6 | JA2IGY | Japan | Asia |
| 7 | RR9O | Russia | Asia |
| 8 | VR2B | Hong Kong | Asia |
| 9 | 4S7B | Sri Lanka | Asia |
| 10 | ZS6DN | South Africa | Africa |
| 11 | 5Z4B | Kenya | Africa |
| 12 | 4X6TU | Israel | Asia |
| 13 | OH2B | Finland | Europe |
| 14 | CS3B | Madeira | Africa |
| 15 | LU4AA | Argentina | South America |
| 16 | OA4B | Peru | South America |
| 17 | YV5B | Venezuela | South America |

Each beacon transmits for **10 seconds** on a band, then steps up to the next band while the next beacon takes its place. Every beacon returns to any given band once every **3 minutes**. The whole cycle is locked to the clock, so IcomRigControl can compute exactly who is where at any instant without hearing anything.

### 18.3 Opening the Window

Click **Beacons** in the **DX & PROPAGATION** group of the top toolbar. The window is non-modal - it stays open beside your main dashboard, so your meters, PTT indicator, and TX-Inhibit banner remain visible while you watch the beacons.

At the top you will see:

- **Transmitting now** - the beacon that is on the air this second on the tuned band (or on 20 meters as a reference if you have not tuned yet), shown as callsign, location, and band, e.g. "JA2IGY (Japan) on 20m".
- **Next in** - a countdown in seconds to the next 10-second slot, so you know how long the current beacon has left.

### 18.4 Listening to a Band

Click one of the five band buttons - **20m**, **17m**, **15m**, **12m**, or **10m**. IcomRigControl tunes your radio to that beacon frequency and switches it to **CW** mode. The status line at the bottom changes to, for example, "Listening on 20m (14.100 MHz, CW)". From this point on, every beacon that comes up on that band is a chance for the window to measure your signal.

If you are not connected to the radio, the status line says so - connect first (see section 1), then click a band.

Click **Stop tuning** to stop measuring signals (the schedule display keeps running). Click **Reset signals** to clear the table and start a fresh propagation survey.

### 18.5 Reading the Table

The main table has one row per beacon. The beacon transmitting right now on the tuned band is highlighted with a soft gold background that moves down the list as the cycle advances. The columns are:

| Column | What it means |
|---|---|
| **#** | The beacon's slot number (0-17) in the schedule. |
| **Call** | The beacon's callsign. |
| **Location** | Where the beacon is (country or territory). |
| **Region** | The broad part of the world (North America, Europe, Asia, Africa, Oceania, South America) - this is what makes the table a propagation map in words. |
| **Best signal (session)** | The strongest reading your S-meter showed from that beacon since you started listening, with the time it was heard. Blank until the beacon has been heard at least once. |

The **Best signal** value is color-coded like a traffic light, matching the legend above the table:

| Color | Meaning | S-meter |
|---|---|---|
| **Green** | Strong - the band is wide open to that region | S7 and up |
| **Amber** | Fair - a workable but modest opening | S4-S6 |
| **Red** | Weak - marginal, only the strongest signals will make it | S1-S3 |
| **Gray** | Nothing heard from that beacon yet | no signal |

To avoid false readings from the Morse callsign at the start of each slot, the window only samples your S-meter during the steady middle of a beacon's 10-second turn. It keeps the *best* reading, so a brief fade does not erase a good measurement.

### 18.6 The Propagation World Map

The table tells you propagation by *region* in words. The **World map** button turns that same information into a picture. Click **🗺 World map** at the bottom of the Beacons window to open the **NCDXF Beacon Propagation Map**.

What you are looking at is a map of the world with the 18 beacon stations drawn where they actually sit on the globe. The same thing the table measures - the best signal you have heard from each beacon this session - is shown as the *color of each beacon's dot*:

| Dot | Meaning |
|---|---|
| **Green dot** | Strong path - you are hearing that part of the world well |
| **Amber dot** | Fair opening |
| **Red dot** | Weak, marginal |
| **Gray dot** | Not heard from that beacon yet |
| **White ring + callsign** | The beacon transmitting *right now* on the band you are tuned to |
| **Red diamond** | Your own station (from the latitude/longitude in Settings) |

The white ring is the live part: every 10 seconds it jumps to the next beacon, so it travels around the map as the rotation steps through all 18 stations. The colored dots fill in as you listen - after a full 3-minute cycle (or a few), the map shows your propagation footprint at a glance: which continents are green (open), which are red (marginal), and which are gray (closed) right now, on that band.

The map window carries the same explanation in a panel at the bottom ("What this map shows"), so it explains itself even away from this manual. The window is read-only - it draws the picture, it never tunes or keys the radio. The coastline is real public-domain map data, drawn plainly so it reads the same under every app theme; the map works entirely offline (there is nothing to download and no internet map service involved).

> **How to read it in one glance:** leave the Beacons window tuned to a band, open the World map, and let it run. A map that turns green across Europe and Asia means the band is open long-distance to the east; a map that stays gray except near your own red diamond means the band is short or closed.

### 18.7 How to Use It in Practice

1. Open **Beacons** and pick the band you're thinking of operating - say **15m**.
2. Let it run for one full 3-minute cycle so every beacon has had a turn.
3. Look down the **Region** and color columns. Lots of green in "Europe" and "Asia" means 15 meters is open long-distance to the east; all gray except North America means the band is short or closed.
4. Switch bands and compare. If 20m shows green everywhere but 10m is all gray, work the lower band.

### 18.8 Honest Limitations

- **The S-meter reading is relative.** It tells you strong-versus-weak-versus-nothing reliably, which is all you need to judge an opening; the exact dBm number depends on the radio's meter calibration and should not be treated as a laboratory measurement.
- **One band at a time.** The table measures signals only on the band you have tuned. The schedule display (who's on the air) is always live for all bands, but the colored signal survey applies to the tuned band.
- **The map colors come from what you have heard.** The world map shows the same session signal survey as the table, so a dot is only as good as the listening you have done on that band - give it a full cycle before reading too much into the gray dots.
- **Beacon positions are approximate to the station's grid square.** Each dot is placed from the beacon's published Maidenhead grid locator, which is accurate to within a few miles - fine for a world propagation picture.

### 18.9 Troubleshooting

| Symptom | What to do |
|---|---|
| Clicking a band does nothing / status says to connect first | You are not connected to the radio. Connect (section 1), then click the band button. |
| The table never fills in any signals | Make sure you clicked a band button (the status line should read "Listening on ..."). Also confirm the radio is actually on that frequency and in CW, and that an antenna is connected. |
| All rows stay gray even though the band sounds busy | The beacons are weak signals; bursts of other activity on the frequency won't register as a beacon unless they fall in the right 10-second slot. Give it a full cycle, and check that your S-meter is reading at all on the main dashboard. |
| The "Transmitting now" name doesn't match what I hear | The schedule is locked to UTC; if your computer's clock is off by several seconds, the displayed beacon can be one slot early or late. Check your PC clock (the dashboard clock's sync button, section 2, can tell you if it's off). |
| I want to stop it tuning my radio around | Click **Stop tuning**. The schedule keeps displaying, but the radio is left where it is and no more signal sampling happens. |

---

## 19. D-STAR (DV) — IC-705

**In a nutshell:** If your radio is an IC-705, a **D-STAR** button appears in the **DECODE & KEYER** group of the top toolbar. Click it to open a window where you type in your call signs and a short message, send them to the radio, switch the radio to **DV** (Digital Voice) mode, and see who is calling you. For a simple local D-STAR contact, click **Simplex CQ**, then **Set TX Calls**, then **Switch radio to DV mode**, and talk. This window appears only for the IC-705 because the IC-7300 and IC-7300MK2 do not have D-STAR.

### 19.1 What D-STAR Is

**D-STAR (Digital Smart Technologies for Amateur Radio)** is a digital voice-and-data mode. Instead of your voice going out as an analog signal, the radio turns it into digital data. Along with your voice, the radio also sends four **call signs** that tell the D-STAR network who you are and where you want your signal to go:

| Field | Full name | What it means |
|---|---|---|
| **MY** | My call sign | Your own call sign (plus an optional 4-character note, like a short location or radio name). |
| **UR** | Your call sign | Who you are calling. For a general call this is the special word **CQCQCQ** (a D-STAR "calling anyone"). |
| **RPT1** | Repeater 1 (access repeater) | The D-STAR repeater your radio talks to directly. Leave blank for a direct (simplex) contact. |
| **RPT2** | Repeater 2 (gateway / link) | The repeater's internet gateway or linked repeater. Leave blank for a direct contact. |

For a **direct (simplex) contact** — two radios talking to each other with no repeater — you only need MY set and UR = CQCQCQ, with RPT1 and RPT2 blank. For a **repeater contact**, you also fill in RPT1 and RPT2 (your local D-STAR repeater's documentation lists these).

### 19.2 Opening the D-STAR Window

Make sure the program is set to the IC-705 (Settings → the radio model; this takes effect on restart, and the main window's model badge at the top should read "IC-705"). Then click **D-STAR** in the **DECODE & KEYER** group. The window is non-modal, so it stays open beside your main dashboard.

At the very top is a **Switch radio to DV mode** button. D-STAR only works when the radio is in DV mode, so click this once you have your call signs set (you can also set DV mode from the main dashboard's mode controls).

### 19.3 Setting Your MY Call Sign

In the **MY call sign (your own)** box, type your call sign (for example, `KE4CON`). In the small box beside it you may type a 4-character **note** — a short label such as your state (`IL`) or radio name; it is optional and can be left blank. Click **Set MY Call**. The status line at the bottom confirms "MY call set to …".

You only need to do this once; the program remembers your entries between sessions.

### 19.4 Setting the TX Routing Call Signs

In the **TX routing call signs** area:

- **UR** — type `CQCQCQ` for a general call, or the call sign of the specific station you want to reach.
- **RPT1** — the access repeater's call sign, or leave blank for a direct/simplex contact.
- **RPT2** — the gateway/link repeater's call sign, or leave blank.

For the common case — a local simplex D-STAR contact — just click **Simplex CQ**. It fills UR with `CQCQCQ` and clears RPT1 and RPT2 for you. Then click **Set TX Calls**. The status line confirms "TX call signs set (UR=…)".

### 19.5 Setting the TX Message

In the **TX message** box, type a short message of up to 20 characters (for example, `KE4CON Illinois`). Click **Set Message**. This message rides along with your D-STAR transmissions so the stations hearing you can see it on their radios. To clear it, empty the box and click **Set Message** again.

### 19.6 Seeing Who Is Calling You (Received)

The **Received (DV)** panel shows the call signs and message from the last D-STAR signal the radio decoded:

| Row | What it shows |
|---|---|
| **Caller** | The call sign (and note) of the station transmitting. |
| **Called** | Who they were calling (often `CQCQCQ`). |
| **Repeaters** | The repeaters the call came through, if any. |
| **Message** | The short text message the calling station set. |

There are two ways to fill this in:

- **Read last RX** — click it to ask the radio for the most recently received call signs and message right now.
- **Auto RX** — turn this toggle on and the radio will push received call signs to the window automatically as D-STAR signals come in, with no clicking. Turn it off to stop the automatic updates.

A dash (`—`) in a row means nothing has been received for that field yet.

### 19.7 A Typical Simplex D-STAR Contact, Step by Step

1. Confirm the model badge reads **IC-705**, and click **D-STAR**.
2. Type your call in **MY call sign** and click **Set MY Call**.
3. Click **Simplex CQ**, then **Set TX Calls**.
4. (Optional) Type a short **TX message** and click **Set Message**.
5. Click **Switch radio to DV mode**.
6. Tune to a D-STAR simplex frequency, key up, and talk. Turn on **Auto RX** to watch who answers.

### 19.8 Honest Limitations

- **IC-705 only.** D-STAR is a feature of the IC-705; the IC-7300 and MK2 do not have it, so the button is hidden for those radios.
- **Pending hardware confirmation.** The call-sign and message commands are built exactly as Icom's official IC-705 CI-V reference specifies, but they have not yet been confirmed against a real IC-705 (that happens in the hardware testing session). The window shows a reminder of this at the bottom.
- **Repeater/reflector linking** (the DR function, linking to reflectors, gateway routing) is set up on the radio itself; this window sets the raw call signs, which covers simplex and basic repeater use. Receiving station **positions** (D-PRS) and the radio's own **GPS** are a separate, planned addition (see below).

### 19.9 Troubleshooting

| Symptom | What to do |
|---|---|
| There is no **D-STAR** button | The program is not set to the IC-705. Open Settings, choose IC-705 as the radio model, and restart. The top badge should read "IC-705". |
| Status says "Connect to the radio first" | You are not connected. Connect on the main dashboard (section 1), then try again. |
| Nothing appears in the Received panel | You must be receiving a D-STAR signal in DV mode for anything to show. Click **Read last RX**, or turn on **Auto RX**, while a D-STAR station is actually transmitting. |
| The other station can't decode me | Confirm the radio is in **DV** mode (use **Switch radio to DV mode**), that your MY call is set, and — for a repeater — that RPT1/RPT2 match the repeater's published call signs. |

### 19.10 See Also: GPS and D-PRS

The IC-705 also has a built-in GPS receiver and can report its own position and nearby stations' positions over D-STAR. That is covered in its own chapter — see **Chapter 20, "GPS and D-PRS — IC-705."**

---

## 20. GPS and D-PRS — IC-705

**In a nutshell:** If your radio is an IC-705, a **GPS / D-PRS** button appears in the **DECODE & KEYER** group of the top toolbar. Click it to open a window that does three things: shows **your own GPS position** (click **Read my GPS**); lists **other stations' positions** that the radio hears over D-STAR (turn on **Auto RX**); and sets up the radio to **beacon your own position** over D-STAR (the **Transmit — D-PRS beacon setup** section at the bottom). Each heard station has an **aprs.fi** button that opens it on the aprs.fi map in your web browser, and your own position has a **Show on map** button. Like the HF APRS window, there is no map inside the program — the map is the web link. This window appears only for the IC-705 because the IC-7300 and IC-7300MK2 do not have GPS or D-PRS.

### 20.1 What GPS and D-PRS Are

**GPS (Global Positioning System)** is the satellite system that works out where you are on the Earth. The IC-705 has a GPS receiver built in, so it can know its own latitude and longitude without any extra equipment.

**D-PRS (D-STAR Position Reporting System)** is the way a D-STAR radio sends its position to other stations along with its digital voice. It is the D-STAR cousin of **APRS (Automatic Packet Reporting System)**, the long-running ham system for sending positions over the air. When another operator's D-STAR radio sends its position, your IC-705 decodes it, and this window lists that station with where it is. Because D-PRS positions are gatewayed onto the internet by D-STAR repeaters, the same stations usually show up on the public **aprs.fi** map — which is why each station has an aprs.fi link.

This window can both **read** positions (your own and others') and **set up transmitting** your own position as a D-PRS beacon. Reading never keys the radio. Turning the beacon on (GPS TX Mode) does cause the radio to transmit on its own schedule, so that one control is blocked while Receive-Only (TX-Inhibit) is on — see section 20.6.

### 20.2 Opening the GPS / D-PRS Window

Make sure the program is set to the IC-705 (Settings → the radio model; this takes effect on restart, and the main window's model badge at the top should read "IC-705"). Then click **GPS / D-PRS** in the **DECODE & KEYER** group of the top toolbar. The window is non-modal, so it stays open beside your main dashboard.

### 20.3 Reading Your Own GPS Position

In the **My GPS position** box, click **Read my GPS**. The radio reports its current fix, and the window shows it in plain latitude and longitude, for example:

> `40.44612°N, 87.65000°W`

Below that, a details line shows any of altitude (in meters and feet), course (the direction of travel in degrees), speed, and the GPS time in UTC that the radio reported. Fields the radio does not have are simply left out.

- **Show on map** opens your position on the OpenStreetMap website at those exact coordinates, in your default web browser. This button is greyed out until you have a fix.
- If the radio has no fix yet, the box reads **"No GPS fix."** Turn the GPS on in the radio's own menu (the IC-705's **GPS** menu) and give it a minute with a clear view of the sky, then click **Read my GPS** again.

### 20.4 Seeing Other Stations (Received D-PRS)

The lower part of the window is a live list of stations the radio has heard sending D-PRS positions over D-STAR. There are two ways to fill it:

| Control | What it does |
|---|---|
| **Auto RX** | Turn this toggle on and the radio pushes received positions to the window automatically as D-STAR signals come in, with no clicking. This is the normal way to use the list. Turn it off to stop the automatic updates. |
| **Read last** | Asks the radio once for the most recent D-PRS station it decoded. Useful for a one-off check without leaving Auto RX on. |

Each row in the list shows:

| Item | What it means |
|---|---|
| **Call sign** | The station's call sign and SSID (for example `KE4CON-9`). |
| **Time** | The local time you last heard this station. The row updates in place each time the station is heard again. |
| **Position** | The station's latitude and longitude, in the same plain format as your own. |
| **Details** | Altitude, course, speed, and the station's reported UTC time, when the station sent them. |
| **aprs.fi** button | Opens that station on the aprs.fi map in your web browser. This is the "map" — there is no map inside the program. |

### 20.5 How to Use It in Practice

1. Confirm the model badge reads **IC-705**, and make sure the radio's GPS is on (radio menu).
2. Click **GPS / D-PRS**.
3. Click **Read my GPS** to confirm your own position looks right.
4. Put the radio on a D-STAR frequency in **DV** mode where D-PRS traffic is active.
5. Turn on **Auto RX**. As stations are heard, they appear in the list.
6. Click a station's **aprs.fi** button to see where it is on the map and its track history.

### 20.6 Transmitting Your Own Position (D-PRS Beacon)

The bottom section, **Transmit — D-PRS beacon setup**, configures the radio to send your own position over D-STAR, the same way the stations in the list above are sending theirs. Once it is set up and the radio is in **DV** mode, the radio beacons your position automatically on its own schedule — you do not press a key each time.

> **This makes the radio transmit.** Turning **GPS TX Mode** to anything other than **Off** lets the radio key up on its own. If **Receive-Only (TX-Inhibit)** is on (the red banner on the main dashboard), the program will refuse to enable it and tell you so; clear TX-Inhibit first.

There are three parts, top to bottom:

**GPS source** — tells the radio where its position comes from.

| Choice | What it means |
|---|---|
| **Off** | The radio has no position source (it will not beacon a position). |
| **Internal GPS** | Use the radio's own built-in GPS receiver. This is the normal choice if your IC-705 has a GPS fix. |
| **Manual position** | Use a fixed position you type in (see below). Use this for a home/fixed station, or when there is no sky view for GPS. |

Pick one and click **Apply** next to it.

**GPS TX Mode** — the beacon on/off switch.

| Choice | What it means |
|---|---|
| **Off (no beacon)** | The radio does not transmit its position. |
| **D-PRS** | The radio beacons your position as D-PRS (the amateur position format — this is what you want for showing up on aprs.fi and other operators' radios). |
| **NMEA** | The radio sends raw NMEA GPS sentences instead. Rarely needed; D-PRS is the usual choice. |

Pick **D-PRS** and click **Apply**. If TX-Inhibit is on, the picker snaps back to **Off** and the status line explains why.

**My D-PRS identity** — how you appear to others.

| Field | What it means |
|---|---|
| **Symbol** | The two-character map symbol that represents your station (the same symbols APRS uses). Examples: `/>` a car, `/-` a house, `/[` a person on foot. |
| **SSID** | A number from 0 to 15 that distinguishes your stations (for example, `-9` is the usual number for a mobile/portable station). |
| **Comment** | A short status message, up to 43 characters (for example, `KE4CON portable`). |

Fill these in and click **Set identity**. Your symbol, SSID, and comment are saved and restored the next time you open the window.

**Manual position** (only needed when GPS source is set to **Manual position**): type a **Latitude** and **Longitude** in decimal degrees — north and east are positive, south and west are negative (for example, `41.85` and `-87.65`). If you have already read your GPS fix at the top of the window, click **Use my GPS fix** to copy it into these boxes. Then click **Set manual position**.

**Putting it together — to start beaconing with the internal GPS:**

1. Make sure TX-Inhibit is off and the radio is (or will be) in **DV** mode.
2. Set your identity: Symbol, SSID, Comment → **Set identity**.
3. **GPS source** → **Internal GPS** → **Apply**.
4. **GPS TX Mode** → **D-PRS** → **Apply**.
5. The radio now beacons your position over D-STAR. To stop, set **GPS TX Mode** back to **Off**.

### 20.7 Honest Limitations

- **IC-705 only.** GPS and D-PRS are features of the IC-705; the IC-7300 and MK2 have neither, so the button is hidden for those radios.
- **Pending hardware confirmation.** Both the position decoding and the transmit-setup commands are built exactly as Icom's official IC-705 CI-V reference specifies, and the position math was verified against known coordinates, but they have not yet been confirmed end-to-end against a real IC-705 (that happens in the hardware testing session). The transmit section shows a reminder of this at the bottom.
- **The radio runs the beacon.** The program sets the radio up to beacon; the radio decides exactly when to transmit (its own beacon timer). There is no "send one beacon right now" button here — that is how the IC-705's D-PRS works.
- **No in-app map — by design.** Like the HF APRS window, positions link out to aprs.fi (for stations) and OpenStreetMap (for your own fix) rather than drawing a map inside the program.

### 20.8 Troubleshooting

| Symptom | What to do |
|---|---|
| There is no **GPS / D-PRS** button | The program is not set to the IC-705. Open Settings, choose IC-705 as the radio model, and restart. The top badge should read "IC-705". |
| Status says "Connect to the radio first" | You are not connected. Connect on the main dashboard (section 1), then try again. |
| **Read my GPS** shows "No GPS fix" | Turn on GPS in the radio's own menu and let it acquire satellites (a clear view of the sky helps). Then try again. |
| No stations appear in the list | You must be receiving D-STAR stations that are sending D-PRS positions, in DV mode, for anything to show. Turn on **Auto RX** while D-PRS traffic is actually present. D-STAR/D-PRS activity is sparse in many areas. |
| The **aprs.fi** page shows no track for a station | Not every D-PRS station is gatewayed to the internet, and a station heard only direct (not through an internet-linked repeater) may not be on aprs.fi. The position in the list is still what your radio decoded. |
| Enabling **GPS TX Mode** is refused | Receive-Only (TX-Inhibit) is on. Clear the red TX-Inhibit banner on the main dashboard, then try again. |
| The radio is set to D-PRS but not beaconing | Confirm the radio is in **DV** mode, that **GPS source** is set (Internal GPS with a fix, or Manual with a position written), and give the radio's beacon timer time to fire. |

---

## 21. Satellite Tracking and Doppler Auto-Tune

**In a nutshell:** Click **Satellites** on the main dashboard (the **DX & PROPAGATION** group of the top toolbar). A window opens where you pick an amateur satellite from a list. Click **Update elements** once (it needs internet) to download the latest orbit data. The window then shows a round "sky map" of where the satellite is overhead, a list of its next passes over your location, and the exact frequencies to listen on - already corrected for the Doppler shift that moving satellites cause. Turn on **Doppler auto-tune** and IcomRigControl will keep your receiver tuned through the whole pass by itself. It only tunes for listening - it never transmits for you. There is also a **World map** button that draws the satellite's path over the Earth, the area it can currently hear, and your own location (section 21.10).

### 21.1 What This Does and Why Doppler Matters

Amateur-radio satellites are small radios in **low Earth orbit (LEO)** - a few hundred kilometers up, circling the whole planet in about 90 minutes. For roughly 5 to 15 minutes at a time, one is above your horizon and you can talk through it. To work it you need to know two things: **where to point** (if you have a directional antenna) and **what frequency to use**.

The frequency is the tricky part. Because the satellite is moving fast - thousands of kilometers per hour - the **Doppler effect** shifts the frequency you hear, exactly the way a passing siren drops in pitch. When the satellite is coming toward you its signal arrives *higher* than its true frequency; as it moves away, *lower*. Over one pass the shift can swing several kilohertz on the 70-centimeter band - more than enough to lose the signal if you just park on the published frequency. **Doppler correction** means continuously nudging your dial to follow that swing. Doing it by hand is fiddly; this window does the arithmetic and, if you let it, the tuning.

A note on honesty: this feature predicts and tunes, but it does not aim an antenna for you (there is no rotator control in this version) and it does not transmit. For the popular **FM voice** satellites, a handheld beam pointed roughly the right way plus the corrected receive frequency is usually enough to get started.

### 21.2 Opening the Window and Loading Orbit Data

Click **Satellites** in the **DX & PROPAGATION** group of the top toolbar. The window is non-modal - it stays open beside your main dashboard, so your meters, PTT indicator, and TX-Inhibit banner remain visible.

Before anything can be tracked, the app needs **orbital elements** - a small text description of each satellite's orbit, called a **Two-Line Element set (TLE)**. These change slightly every few days as orbits drift, so they must be kept fresh.

- Click **Update elements**. IcomRigControl downloads the current amateur-satellite TLE set from Celestrak (a long-standing free public source) and saves it on your computer. The status line shows how many satellites were loaded and the date of the data, for example "Loaded 90 satellite element set(s). (elements from 2026-12-05 09:14)".
- **No internet in the field?** On a computer that does have internet, open `https://celestrak.org/NORAD/elements/gp.php?GROUP=amateur&FORMAT=tle` in a web browser and save the page as a file (for example `amateur.tle`). Copy it to the field computer, then click **Import TLE…** in the Satellite window and choose that file. This is the exact same data, loaded by hand.
- The data is cached, so the next time you open the window it loads automatically. Refresh it (click **Update elements**) every week or so, and always before an important pass - stale elements point at the wrong part of the sky.

Your location comes from **Settings → the APRS latitude and longitude** (the same location the APRS and Grey Line features use). If it is not set, the window says so and cannot compute passes; set it in Settings first. The top of the window shows the location it is using.

### 21.3 Choosing a Satellite

Pick a satellite from the drop-down list at the top. IcomRigControl ships with a curated list of satellites an IC-705 (or any 2 m / 70 cm radio) can actually work, with their published frequencies already built in:

| Satellite | Kind | Uplink (you transmit) | Downlink (you listen) | Notes |
|---|---|---|---|---|
| **SO-50** | FM voice | 145.850 MHz (67.0 Hz tone) | 436.795 MHz | The most popular beginner FM bird. |
| **AO-91** | FM voice | 435.250 MHz | 145.960 MHz | Avoid during eclipse (battery). |
| **ISS (FM repeater)** | FM voice | 145.990 MHz (67.0 Hz tone) | 437.800 MHz | The Space Station's cross-band voice repeater, when active. |
| **PO-101** | FM voice | 437.500 MHz (141.3 Hz tone) | 145.900 MHz | Active by schedule. |
| **AO-123** | FM voice | 145.850 MHz (67.0 Hz tone) | 435.400 MHz | |
| **RS-44, FO-29, AO-7, AO-73, JO-97, TO-108** | Linear (SSB/CW) | ~145 or ~435 MHz band | opposite band | Inverting transponders - a band of frequencies, not one channel. |
| **ISS (APRS)** | Packet | 145.825 MHz | 145.825 MHz | The Space Station's APRS digipeater (simplex). |

The two broad kinds matter:

- **FM voice** satellites work like a cross-band repeater in the sky: you transmit FM on the uplink (often with a sub-audible **CTCSS tone** the table lists), and you listen on the downlink. These are the easy ones.
- **Linear** satellites carry a whole slice of spectrum for SSB and CW. They are **inverting**: as your uplink frequency goes up, your downlink frequency goes *down*. The window shows the center of each band; you pick a clear spot within it.

Your choice is remembered for next time.

### 21.4 Reading the Sky Map and the Live Readout

On the left is the **sky plot** - a radar-style circular map of your sky. The center is straight up (90° elevation); the outer rim is the horizon (0°). **North is at the top**, and the compass runs clockwise (east to the right). Faint rings mark 30° and 60° elevation.

- A **bright green dot** is the satellite's position right now. When it is below the horizon, the dot is absent.
- A **faint green arc** traces the path of the *next* pass across your sky, so you can see from which direction it will rise and set.

To the right, the live readout updates every second while the satellite is up:

| Line | What it means |
|---|---|
| **Az / El** | Azimuth (compass bearing, 0-360°) and elevation (height above the horizon, 0-90°) - where to point an antenna. |
| **Range** | Distance to the satellite in kilometers, and whether it is **approaching** or **receding** and how fast. |
| **Downlink** | The frequency to set your receiver to **right now**, already Doppler-corrected, with the mode and the current shift in kHz. This is the important number. |
| **Uplink** | The frequency to transmit on so the satellite hears you on channel, also corrected. Use this to set your transmit dial by hand (the app does not transmit for you). |

### 21.5 The Next-Passes List

Below the readout is a table of the satellite's passes over your location for the next 24 hours:

| Column | What it means |
|---|---|
| **Start (local)** | When the satellite rises above your horizon (AOS, "acquisition of signal"), in your local time. |
| **Max el** | The highest elevation it reaches. A higher number means a longer, stronger, easier pass; a 10° pass skims the horizon, an 80° pass goes nearly overhead. |
| **Dir** | The compass direction it rises from and sets toward, e.g. "SW→NE". |
| **Length** | How long the satellite is above the horizon, in minutes and seconds. |

Favor the high-elevation passes - they are the ones worth setting an alarm for.

### 21.6 Doppler Auto-Tune (Receive Only)

At the bottom is the **Doppler auto-tune** toggle. Turn it on (it reads "Doppler auto-tune: ON (RX)") and, whenever the selected satellite is above the horizon and your radio is connected, IcomRigControl:

1. Sets the radio to the downlink mode (FM for the FM birds, USB for the linear ones) once, and
2. Continuously retunes the radio to the Doppler-corrected **downlink** frequency as the satellite moves, so the signal stays put in your speaker.

It re-tunes only when the correction has moved enough to matter, so it is gentle on the radio. The status line shows the frequency it last set.

**This is receive-only by design.** Auto-tune never keys your transmitter - it only moves the dial so you can listen. For the uplink you watch the **Uplink** readout and set your transmit frequency by hand (and, on the FM birds, switch on the CTCSS tone the table lists). This keeps you in control of every transmission, and means the SWR guard and TX-Inhibit are never in question here.

Turn the toggle off at any time to take the dial back.

### 21.7 How to Work Your First FM Satellite

1. In **Settings**, make sure your latitude and longitude are set.
2. Open **Satellites**, click **Update elements**, and pick **SO-50** from the list.
3. Look at the passes table and wait for one with a decent **Max el** (30° or more is comfortable).
4. A few minutes before the start time, connect the radio and turn on **Doppler auto-tune** so your receiver is ready.
5. When the pass begins you will hear activity on the (auto-tuned) downlink. To call, set your transmit frequency to the **Uplink** value shown, enable the listed CTCSS tone on the radio, and make short calls with your callsign - point your antenna toward the **Az** bearing in the readout.
6. As the pass goes on, the downlink keeps itself tuned; nudge your uplink by hand to match the **Uplink** readout if signals drift.

### 21.8 Honest Limitations

- **No antenna rotator control** in this version. The window tells you where to point (the Az/El readout and the sky map); aiming is still manual. Automatic az/el tracking of a motorized antenna is a planned future addition built on the same orbital math.
- **Receive-only auto-tune.** The uplink is shown for manual tuning; the app never transmits for you, by design.
- **LEO satellites only.** The tracker uses the near-earth orbital model, which covers essentially every workable amateur satellite. It deliberately refuses deep-space / geostationary objects (such as the QO-100 transponder, which is out of the IC-705's frequency range anyway) rather than show wrong numbers.
- **Elements must be fresh.** Orbit data more than a week or two old will point at the wrong place. Click **Update elements** regularly.
- **Not yet confirmed against a real pass.** The orbital math is verified against the official industry test vectors, and the frequencies against AMSAT's published data, but end-to-end operation against a live satellite is pending a real on-air session.

### 21.9 Troubleshooting

| Symptom | What to do |
|---|---|
| The list of satellites is empty of orbit data / "No orbital elements loaded" | Click **Update elements** (needs internet), or **Import TLE…** with a file you downloaded by hand (section 21.2). |
| A satellite I picked says "No elements found … Try Update elements" | That satellite is not in the loaded TLE file (it may be inactive, or the file is old). Click **Update elements** to refresh. |
| "Location not set" and no passes appear | Set your latitude and longitude in **Settings** (the APRS location), then reopen the window. |
| The passes list is empty even with a location set | The satellite may simply have no passes in the next 24 hours from your location, or the elements are stale - refresh them. |
| Auto-tune does nothing | Check the radio is connected, the satellite is above the horizon (the readout shows "UP"), and the satellite actually has a downlink. The status line explains which condition is not met. |
| The downlink frequency looks a few kHz off the published value | That is the Doppler correction doing its job - the shift is largest at the start and end of a pass and passes through zero at the closest point. |
| I don't want it tuning my radio | Turn **Doppler auto-tune** off. The sky map, passes, and readouts keep working. |

### 21.10 The World Map

The sky plot (section 21.4) shows the satellite *in your sky* - handy for aiming an antenna. The **World map** shows the bigger picture: where the satellite is **over the Earth**, where it is heading, and whether it can hear you at all. Click the **World map** button at the top of the Satellite window (next to **Import TLE…**). A separate window opens for the satellite you have selected; it updates once a second and is non-modal, so you can leave it open beside everything else.

The map is a flat map of the world (the common "equirectangular" view: longitude left-to-right, latitude top-to-bottom, with the equator across the middle). On it you will see four things, matching the color key at the top of the window:

| On the map | What it is |
|---|---|
| **Green dot** | The **sub-satellite point** - the spot on the ground directly beneath the satellite right now. As the satellite orbits, this dot moves. |
| **Green shaded circle** | The satellite's **footprint** - the area of the Earth that can currently hear it (and that it can hear). If your red diamond is inside this circle, the satellite is above your horizon and workable. |
| **Yellow line** | The **ground track** - the path the sub-satellite point follows over roughly one full orbit (about 90-100 minutes), so you can see where the satellite is coming from and going to. The line breaks where it runs off one edge of the map and continues on the other - that is the same orbit wrapping around the globe, not a gap. |
| **Red diamond** | **Your location** (from your latitude and longitude in Settings). If your latitude and longitude are not set, the diamond does not appear. |

The map's coastlines are drawn from public-domain world map data built into the program, so the map works with no internet connection once the orbit data is loaded.

Underneath the map, a line of text gives the exact numbers for this instant: the sub-satellite point's latitude and longitude, the satellite's altitude in kilometers, and the radius of its footprint in kilometers. For example: "Sub-point 12.4°N, 73.9°W   altitude 806 km   footprint radius 3100 km".

**How to use it:** watch the green footprint circle sweep toward your red diamond. When the circle's edge reaches your location, the satellite is rising (this is the AOS time the passes table predicts); when the circle covers you, the satellite is above your horizon and you can work it; when the circle moves past you, the pass is ending. The world map and the sky plot are two views of the same pass - the map answers "is it coming my way?", the sky plot answers "where do I point?".

**This window only draws** - it does not tune or key the radio. Close it any time; it stops updating when closed.

Troubleshooting:

| Symptom | What to do |
|---|---|
| Clicking **World map** does nothing / status says to pick a satellite first | Select a satellite that has orbit data loaded first (section 21.2-21.3), then click **World map**. |
| The map shows the grid and overlays but no continents | The built-in coastline data could not be read. The satellite dot, footprint, and track are still correct; this only affects the background. |
| My red diamond never appears | Your latitude and longitude are not set. Set them in **Settings** (the APRS location) and reopen the map. |
| The yellow track looks like it jumps across the map | That break is the orbit crossing the left/right edge of the map (the ±180° line); it is the same continuous orbit, just wrapped. |

---

## 22. SSTV Image Mode (Transmit)

**Quick version:** SSTV stands for **Slow-Scan Television (SSTV)** — a classic ham-radio way to send a *picture* over the radio as sound. It does not send video; it sends one still image, slowly, as a stream of audio tones, the way an old fax machine sends a page. IcomRigControl can **send** an SSTV image with no extra software and no external hardware. Open the **SSTV Transmit** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), pick a mode, choose a picture from your computer, and click **Send Image**. The picture goes out over the air in anywhere from about half a minute to two minutes, depending on the mode. (Receiving SSTV pictures off the air is planned for a later version; this release sends them.)

SSTV turns the brightness of each dot in the picture into an audio pitch (a low tone for dark, a high tone for bright) and sweeps across the image one line at a time, top to bottom — exactly like the electron beam in an old television set, only much slower, which is why it is called "slow-scan." A whole picture is 240 or 256 lines tall, and each line takes a fraction of a second, so the complete image takes up to about two minutes. Any ham running SSTV software (the popular free program MMSSTV, or a phone app like Robot36) can receive and display your picture.

### 22.1 What SSTV Is and How It Works

A short vocabulary, in plain words:

- **SSTV (Slow-Scan Television):** sending a single still picture over the radio as audio tones. "Slow-scan" because one image takes tens of seconds to a couple of minutes, versus ordinary (fast-scan) television's many frames per second.
- **Mode:** the exact recipe for how the picture is turned into tones — how many lines, how wide, how the colors are sent, and how fast. Both stations must use the **same mode** or the picture comes out scrambled. IcomRigControl sends the three most common amateur modes (below).
- **VIS code (Vertical Interval Signaling):** a short burst of tones at the very start of every SSTV transmission that announces which mode is coming. Receiving software reads it and switches itself to the right mode automatically, so the other operator usually does not have to pick the mode by hand.

The three modes IcomRigControl can send:

| Mode | Size (dots) | Time to send | Good for |
|---|---|---|---|
| **Martin M1** | 320 × 256 | about 1 minute 54 seconds | The most common color mode on the HF bands; excellent quality. |
| **Scottie S1** | 320 × 256 | about 1 minute 50 seconds | The other very common HF color mode; equally good quality. |
| **Robot 36** | 320 × 240 | about 36 seconds | Fast — handy when the band is busy or conditions are marginal; slightly lower color detail. |

All three are grounded on the published SSTV mode specification (JL Barber, N7CXI, "Proposal for SSTV Mode Specifications," Dayton 2000), so the tones and timing match what every other SSTV program expects.

### 22.2 Opening the SSTV Window

On the main dashboard, in the **DECODE & KEYER** group, click **SSTV Transmit**. A non-modal window opens, so the main dashboard — meters, the transmit indicator, the PTT (Push-To-Talk) controls, and the red TX-Inhibit banner if it is on — stays visible beside it.

### 22.3 The Controls

| Control | What it does |
|---|---|
| **Mode** (drop-down) | Picks which SSTV mode to send — Martin M1, Scottie S1, or Robot 36 — with each mode's pixel size shown in parentheses. The other station must use the same mode; most SSTV software reads the mode automatically from the VIS code at the start. Your choice is saved as your default. |
| **Choose Image…** | Opens a file picker to pick a picture from your computer (PNG, JPG, BMP, or GIF). The picture is scaled to fit the mode's frame and centered on black — see "Letterboxing" below. |
| **Calibrate Drive…** | Opens the shared **Auto-Drive / ALC Calibration** helper (see section 2.9.1) to set the transmit audio level so the radio's ALC reads clean. It keys the radio with a test tone — use a dummy load. |
| **Preview** (the large area) | After you choose an image, this shows **exactly** what will be transmitted, already fit to the mode and letterboxed, so there are no surprises. |
| **Send Image** | Keys the radio, sends the picture as SSTV tones, and unkeys automatically. Disabled while a picture is going out. |
| **Status line** (green text at the bottom) | Tells you what is happening — which file is loaded, how long the transmission will take, and when it has finished. |

### 22.4 Sending a Picture, Step by Step

1. Put the radio in **USB** (Upper Sideband). SSTV is operated on USB on the HF bands. Common SSTV calling frequencies include 14.230 MHz and 14.233 MHz on 20 meters; tune to a clear spot and listen first.
2. Pick a **Mode**. If you are answering someone, use the mode they are using. If you are calling, Martin M1 or Scottie S1 are the usual choices on HF; Robot 36 is a good fast option.
3. Click **Choose Image…** and pick a picture. It appears in the preview, fit to the frame. If it looks right, you are ready.
4. (First time, or after changing your audio setup) click **Calibrate Drive…** into a dummy load to set a clean transmit level. This is shared with the other digital modes, so if you have already calibrated, you can skip it.
5. Click **Send Image**. IcomRigControl keys the radio, sends the VIS code and then the picture line by line, and unkeys automatically. The status line shows roughly how long it will take.
6. **Do not touch the dial or the mode while it is sending.** SSTV is sensitive to timing; changing frequency mid-picture will tear the image at the receiving end.

### 22.5 Letterboxing (Why Your Picture May Have Black Bars)

SSTV pictures are a fixed shape — 320 dots wide by 240 or 256 tall, which is roughly a 4:3 "squarish" rectangle. Most photos from a phone or camera are a different shape (wider, or taller). Rather than stretch and distort your picture, IcomRigControl scales it to fit **inside** the frame without changing its proportions and fills the leftover space with black. This is called **letterboxing**, and it is exactly what dedicated SSTV programs do. The preview shows the final letterboxed result, so what you see is what the other station receives. If you want the picture to fill the whole frame, crop it to a 4:3 shape in any photo editor before you load it.

### 22.6 Honest Limitations

- **Transmit only, for now.** This release sends SSTV pictures; receiving and displaying incoming pictures (which needs a scrolling image display and off-air synchronization) is planned for a later version. You can send pictures today, but you will need another program (MMSSTV on a computer, or Robot36 on a phone) to see pictures sent back to you.
- **Three modes.** Martin M1, Scottie S1, and Robot 36 cover the great majority of HF SSTV activity. Other modes (Scottie S2, PD120, and so on) are not sent in this version.
- **Keep the drive low.** As with every audio mode, set the computer's output and the radio's audio-input gain so the radio's ALC (Automatic Level Control) is barely moving. Over-driving smears the tones and makes the received picture noisy and streaky. Use **Calibrate Drive…** to set this.
- **It ties up the radio for up to two minutes.** A picture is a long transmission. Make sure the frequency is clear and that you have identified your station per the rules before and after.
- **Pending a live on-air check.** The tones and timing are built to the published SSTV specification and verified by sending a test image through the app's own decoder, but sending to a real SSTV program over the air is the final confirmation and is on the hardware-testing list.

### 22.7 Troubleshooting

| Symptom | What to do |
|---|---|
| The received picture is scrambled or shows the wrong colors | The other station is decoding in a different mode. Tell them which mode you are sending, or ask them to let their software read the VIS code automatically (do not send until their program is ready). |
| The received picture is slanted or torn diagonally | Either the dial was moved during the transmission, or the two computers' sound cards differ slightly in speed. Do not touch the dial while sending; a slight slant at the far end is normal and the receiving software usually has a "slant correction" adjustment. |
| The received picture is grainy, streaky, or washed out | The transmit audio is over-driven. Lower the computer's output level or use **Calibrate Drive…** so the radio's ALC barely moves. |
| Nothing is transmitted and the status line mentions TX-Inhibit | The red **Receive-Only / TX-Inhibit** banner is on. Turn it off on the main dashboard to allow transmitting. |
| My photo has black bars around it | That is normal letterboxing (see section 22.5). Crop the photo to a 4:3 shape first if you want it to fill the frame. |
| The file will not load | Use a common image format — PNG, JPG, BMP, or GIF. Very large images load fine (they are scaled down to the mode size), but an unusual or corrupt file may not; try saving it as a PNG first. |

---

## 23. Backup and Restore

**Quick version:** Click **Backup & Restore** in the TOOLS & SETUP group. To save a copy of everything, click **Create Backup…**, pick a place (a USB stick or a cloud-synced folder is ideal), and you get one file. To bring it all back on a new PC or after a mishap, open that file with **Restore from Backup…**. That is the whole feature.

### 23.1 What this is for

Everything IcomRigControl remembers lives in one folder on your computer — your settings, your contact logs, the files you have imported, and your recordings. Hard drives fail, PCs get replaced, and a wrong click can delete the wrong thing. This window makes a single **ZIP** file (a standard compressed archive, the same kind Windows, macOS, and Linux all open) that holds a copy of that folder, so you can put it somewhere safe and get everything back later. It is the same "always have a backup plan" habit good operators use for their station applied to the program itself.

The window name is **Backup & Restore**, and the button that opens it is in the **TOOLS & SETUP** group of the toolbar across the top of the main window, right next to **Settings**.

### 23.2 Where your data lives

At the top of the window you will see a line that reads **Data folder:** followed by a path, for example `C:\Users\YourName\Documents\IcomRigControl`. That is the folder being backed up. You do not have to do anything with this path — it is shown only so you know exactly what is covered. (On Windows this folder is often inside OneDrive if you have OneDrive turned on; that is fine, the backup works the same way.)

### 23.3 Choosing what to include

The **What to include** box has five buttons. A button that is lit (highlighted blue) is included; click it to turn it off, click again to turn it on. The first four are on when you open the window; the last one is off.

| Button | What it is | On by default? |
|---|---|---|
| **Settings** | `settings.json` — every preference you have set (callsign, theme, ports, toggles). | Yes |
| **QSO logs + CSVs** | The **Logs** folder: your contact logs in **ADIF** (Amateur Data Interchange Format, the standard ham-radio log file), your activity **CSV** (Comma-Separated Values) files, and any exports. This is the data that matters most. | Yes |
| **Reference files** | Files you have imported or downloaded: the contest list, the **DXCC** (DX Century Club) country file, the Super-Check-Partial master call-sign list, and cached satellite orbit data (**TLE**, Two-Line Element sets). | Yes |
| **Decoded text** | The **Decoded** folder: CW, RTTY, and PSK text you saved from the decode windows. | Yes |
| **Recorded audio (large)** | The **Recordings** and per-QSO audio folders from the Band DVR. These can be very large (hours of audio), which is why this one is off unless you want it. | No |

For an everyday "keep my station safe" backup, leave the four defaults on and audio off. If you are moving to a brand-new computer and want *everything*, turn audio on too.

> **Keep your backup private.** A backup that includes **Settings** can contain saved passwords (your QRZ or HamQTH login, the remote-access token, and so on), exactly as they are stored on your PC. That is fine for a backup you keep on your own USB stick or drive — but do not post a Settings backup on a forum or email it to a stranger. The window reminds you of this in amber text.

### 23.4 Making a backup, step by step

1. Click **Backup & Restore** in the TOOLS & SETUP group. The window opens.
2. In **What to include**, leave the defaults on (or turn audio on if you want recordings too).
3. Click **Create Backup…**. A standard "Save As" window appears, with a suggested file name already filled in like `IcomRigControl-backup-20261205-143000.ircbackup.zip` (the numbers are the date and time, so each backup has a unique name).
4. Choose where to save it. A **USB** (Universal Serial Bus) flash drive, an external drive, or a cloud-synced folder (OneDrive, iCloud Drive, Dropbox) is ideal — the point of a backup is that it survives if your PC does not. Click **Save**.
5. The status line at the bottom turns green and reads something like **Backup complete: 37 file(s), 2.4 MB.** You are done. You now have one file you can copy anywhere.

That file is an ordinary ZIP. You can double-click it to peek inside if you are curious, but you never need to — restoring is done from this same window.

### 23.5 Restoring from a backup, step by step

1. Open **Backup & Restore**.
2. In **What to include**, tick the parts you want back. If you want a full restore, leave all the parts you need on. (You can restore just your logs, for example, by turning everything else off.)
3. Decide about **Overwrite my current files** (the toggle in the Restore box):
   - **Off (the safe default):** your current files are kept, and only files that are *missing* are filled in from the backup. Use this when you just want to recover something you lost without disturbing anything else.
   - **On:** files in the backup *replace* the ones you have now. Use this for a true "put it back exactly as it was" restore, or when setting up a new PC.
4. Click **Restore from Backup…** and pick your backup file. The file picker shows IcomRigControl backups by default.
5. The status line reports what happened, for example **Restore complete: 37 file(s), 2.4 MB. Some changes take effect after you restart IcomRigControl.**
6. **Close and reopen IcomRigControl.** Settings and some reference files are read when the program starts, so a restart makes everything take hold cleanly.

### 23.6 Honest limitations

- **It backs up data, not the program.** The backup holds your settings and files; it does not include IcomRigControl itself. On a new PC, install IcomRigControl first, then restore.
- **Audio backups are big.** Turning on **Recorded audio** can make the file hundreds of megabytes or more, and it will take longer to write. That is expected — it is a lot of audio.
- **A restart is needed for settings.** Settings and cached reference files load at startup, so restored settings show up after you restart, not instantly.
- **Open files on another machine.** If IcomRigControl is running while you restore, close and reopen it so it does not overwrite a just-restored file when it next saves.

### 23.7 Troubleshooting

| Symptom | What to do |
|---|---|
| "That file is not a valid IcomRigControl backup." | You picked a file that is not a backup ZIP, or the file is damaged. Pick the `.ircbackup.zip` file you created earlier. |
| The backup is huge / takes a long time. | You have **Recorded audio** turned on. Turn it off for a quick everyday backup; leave it on only when you specifically want your recordings. |
| Status says "Kept your existing file (not overwritten)". | That is the safe merge working as intended — **Overwrite my current files** was off, so your current file was left alone. Turn Overwrite on and restore again if you want the backup's version to replace it. |
| Restored settings did not change anything. | Close and reopen IcomRigControl — settings are read at startup. |
| "Skipped an unsafe path in the backup." | The backup contained an entry that tried to write outside your data folder; IcomRigControl refused it on purpose. Your real files are untouched. Use a backup you made yourself. |
| I want the backup somewhere automatic. | Save it into a cloud-synced folder (OneDrive, iCloud Drive, Dropbox). Each backup has a date-stamped name, so new ones sit alongside old ones rather than replacing them. |

---

## 24. Operating Profiles

**In a nutshell:** An **operating profile** is a one-click saved setup — a name, a frequency, a mode, and optionally a filter. Click **Apply** and the radio jumps straight there. Use profiles for the spots you visit often: "40m FT8", "20m SSB DX", "2m FM calling". Open the window with the **Profiles** button in the TOOLS & SETUP group of the toolbar.

Operating profiles are **not** the same as the radio's memory channels (Chapter 3). A memory channel is stored inside the radio and can hold repeater tones and offsets; an operating profile lives in IcomRigControl, takes effect the instant you click Apply, and only changes the live VFO (the frequency and mode you are tuned to). Think of profiles as your personal "favorites" list for jumping around the bands quickly.

### 24.1 Opening the Window

On the toolbar, find the **TOOLS & SETUP** group and click **Profiles**. A window titled **Operating Profiles** opens. It has two parts: an **Add a profile** form at the top, and your saved **profile list** below it. The window is non-modal, so you can leave it open beside the main dashboard and click Apply whenever you want to jump somewhere.

### 24.2 What a Profile Holds

| Field | What it means |
|---|---|
| **Name** | A label you choose, shown in bold in the list. If you leave it blank when adding, IcomRigControl names the profile for you from its mode and frequency (for example "USB 14.074.000"). |
| **Frequency** | The dial frequency, in megahertz (MHz). Type it with a dot, for example **14.074** for 14.074 MHz, or **146.52** for the 2-meter calling frequency. The full grouped form **14.074.000** also works. |
| **Mode** | The radio mode to switch to: LSB, USB, CW, CW-R, RTTY, RTTY-R, AM, FM, or DV (D-STAR, IC-705 only). For the digital modes that ride on a sideband (FT8, PSK31, RTTY on audio), pick **USB**. |
| **Filter** | Which receive filter width to select: **0** means "leave the filter alone" (the usual choice), while **1**, **2**, or **3** switch to the radio's FIL1 / FIL2 / FIL3 (whatever widths you set up in the radio's own menus). |
| **Note** | Optional free text, shown after the frequency in the list — a reminder like "FT8 dial frequency" or "club net". |

### 24.3 Adding a Profile Three Ways

There are three buttons under the form, each a different way to build your list:

| Button | What it does | When to use it |
|---|---|---|
| **Add profile** | Creates a profile from what you typed in the form (name, frequency, mode, filter, note). If you did not type a frequency, it reminds you to. | When you know the exact frequency and mode you want to save. |
| **Save current radio setup** | Captures the radio's **current** frequency and mode as a new profile, right now. Type a name first if you want one; otherwise it auto-names it. | When you have tuned to a good spot on the radio and want to remember it without retyping the numbers. |
| **Add starter FT8 presets** | Adds four ready-made profiles for the standard FT8 calling frequencies — 40m (7.074 MHz), 20m (14.074 MHz), 15m (21.074 MHz), and 10m (28.074 MHz), all USB. It skips any whose name you already have, so clicking it twice does no harm. | When you are new to the window and want a few useful entries to start from. You can edit or delete them afterward. |

Every change is saved automatically, so your profiles are still there the next time you open IcomRigControl.

### 24.4 Using a Profile

Each row in the list shows the profile's **Name** in bold and, underneath, a plain-language summary — the frequency, the mode, the filter (if any), and your note. Two buttons sit on the right of each row:

- **Apply** — tunes the radio to that profile immediately: it sets the frequency, then the mode, then the filter if the profile specifies one. The status line at the bottom confirms what it did. Applying a profile only **receives** — it never keys the transmitter, so it is always safe to click.
- **Delete** — removes that profile from the list (after which it is gone; there is no undo, but you can always add it again).

### 24.5 Honest Limitations

- A profile stores a frequency, a mode, and an optional filter — not every radio setting. It does not change power, filter passband edges, or menu items; it is a fast way to get to a spot, not a full station snapshot.
- The starter FT8 frequencies are the standard dial frequencies used worldwide, but they are only a convenient starting point. They do not know your license privileges or your region's band plan — check that you are allowed to operate there before you transmit.
- "Save current radio setup" needs the radio connected and tuned; if there is no current frequency yet, the status line tells you to connect first.

### 24.6 Troubleshooting

| Symptom | What it means | What to do |
|---|---|---|
| Clicking **Apply** does nothing visible | The radio is not connected, or the command could not be sent | Confirm the radio is connected on the main dashboard (you can see the frequency change there). The status line at the bottom of the window reports any error. |
| "Enter a frequency, for example 14.074" | The frequency box was blank or unreadable when you clicked **Add profile** | Type the frequency in MHz with a dot, such as **14.074**, then click **Add profile** again. |
| "No current frequency yet" after **Save current radio setup** | The app has not read a frequency from the radio yet | Connect to the radio and tune it so the dashboard shows a frequency, then click **Save current radio setup** again. |
| A profile I deleted is gone | Delete is immediate and has no undo | Add it again using the form, or **Save current radio setup** if you are tuned there now. |
| The mode did not change | The chosen mode name was not one the radio understands | Pick the mode from the drop-down list rather than typing it; the list only shows modes the radio supports. |

---

## 25. Alerts

**In a nutshell:** An **alert rule** watches one of the radio's meters and tells you the moment a value crosses a limit you set — a rising SWR, a sagging battery, a strong signal on the band. It can warn you three ways: a message **on-screen**, a push to your **phone**, or a **spoken** announcement. Open the window with the **Alerts** button in the TOOLS & SETUP group of the toolbar. Alert rules only *watch and warn* — they never key the transmitter or change a single radio setting.

This is different from the **SWR guard** (Settings → Protection). The SWR guard is a safety cutout: if SWR goes dangerously high while you are transmitting, it instantly unkeys the radio and locks out transmit to protect the finals. An alert rule does not act on the radio at all; it just notifies you. Use the SWR guard to *protect* the radio and an alert rule to *keep an eye* on things you care about.

### 25.1 Opening the Window

On the toolbar, find the **TOOLS & SETUP** group and click **Alerts**. A window titled **Alerts** opens. It has three parts: an **Add a rule** form at the top, your list of **rules** in the middle, and an **Alerts fired this session** log at the bottom that fills in as rules trigger. The window is non-modal — leave it open beside the dashboard, or close it; your rules keep working either way, because the watching happens in the background, not in the window.

### 25.2 What a Rule Holds

| Field | What it means |
|---|---|
| **Name** | A label you choose, shown in bold in the list. If you leave it blank when adding, IcomRigControl names the rule after the meter it watches (for example "SWR"). |
| **When** (metric) | Which meter value to watch: **SWR**, **Signal (dBm)**, **S-meter (S-units)**, **Power (%)**, **ALC**, **Supply voltage**, or **Current draw**. |
| **When** (comparison) | **at or above (≥)** fires when the value rises to the threshold or higher; **at or below (≤)** fires when it falls to the threshold or lower. |
| **Threshold** | The number the value is compared against — for example **2.0** for an SWR rule, or **11.0** for a low-supply-voltage rule (in volts). |
| **Notify** | How you want to be told, one or more of: **On-screen** (a message on the dashboard status line), **Phone** (a push via ntfy — see below), **Voice** (spoken aloud). |
| **Cooldown (s)** | The shortest time, in seconds, before the same rule can fire again. This stops a value that hovers right at the limit from alerting over and over. The default is 60 seconds. |
| **Message** | Optional free text shown and spoken when the rule fires. If you leave it blank, IcomRigControl writes a plain-language line for you, such as "SWR at or above 2.0 — now 2.3". |

### 25.3 How a Rule Fires

A rule fires **once** when the value first crosses into the alerting range — not continuously while it stays there. For example, an "SWR ≥ 2.0" rule fires the instant SWR climbs past 2.0; it will not fire again until SWR has dropped back below 2.0 and then crossed up again (and never sooner than the cooldown). This is deliberate: you get told when something *changes*, without a storm of repeat alerts while the condition persists.

### 25.4 Getting Notified

- **On-screen** shows the alert on the main dashboard's status line with a 🔔 bell. This needs nothing set up.
- **Phone** sends a push notification through **ntfy** (a free, no-signup push service). You must first turn on push in **Settings** and set your ntfy **topic** there, and install the ntfy app on your phone subscribed to that same topic. If push is off or no topic is set, a Phone alert simply does nothing (the on-screen and voice parts still work).
- **Voice** speaks the alert aloud. This uses the same **Voice announcements** feature as the rest of the app, so the Voice toggle (by the dashboard clock) must be on and its "alerts" option enabled, and your computer must have a working text-to-speech voice.

### 25.5 Adding and Managing Rules

Two buttons sit under the form:

| Button | What it does |
|---|---|
| **Add rule** | Creates a rule from what you typed (name, metric, comparison, threshold, notify choices, cooldown, message). If the threshold box is blank or not a number, it reminds you. |
| **Add starter rules** | Adds two ready-made, editable rules — **High SWR** (SWR ≥ 2.0, spoken) and **Low supply voltage** (supply ≤ 11.0 V, pushed to phone). It skips any whose name you already have. These thresholds are sensible starting points for a 12-volt station, not fixed rules — edit them to taste. |

Each row in the list shows the rule's **Name** in bold and, underneath, a plain-language summary of what it watches and how it notifies. A rule you have switched off shows "(disabled)". Two buttons sit on the right of each row:

- **Enable / Disable** — switches the rule on or off without deleting it. A disabled rule never fires.
- **Delete** — removes the rule for good (no undo, but you can add it again).

Every change is saved automatically and takes effect on the live radio immediately — you do not have to restart the app.

### 25.6 Honest Limitations

- Alert rules watch the radio's **meters**, which the app reads a few times a second. A very brief spike between readings can be missed; this is a monitor, not a protection circuit. For transmit safety, use the SWR guard, which acts on the radio.
- Threshold values are your own preferences. The starter rules assume a nominal 12-volt station and a 2:1 SWR concern; your radio and setup may call for different numbers.
- Meter *scaling* (the exact numbers behind SWR, ALC, and so on) depends on the radio; alerts on "crosses a level" are reliable, but treat an exact ALC or dBm figure as approximate until confirmed on your hardware.
- Phone alerts need Settings → push turned on with a topic; voice alerts need the Voice feature on. Without those, the matching notify choice silently does nothing.

### 25.7 Troubleshooting

| Symptom | What it means | What to do |
|---|---|---|
| A rule never fires | The value never actually crosses the threshold, or the rule is disabled, or it is still inside its cooldown | Check the live meter on the dashboard against your threshold; confirm the row does not say "(disabled)"; lower the cooldown if you are testing. |
| "Enter a threshold number" | The threshold box was blank or unreadable when you clicked **Add rule** | Type a plain number such as **2.0** or **11.0**, then click **Add rule** again. |
| On-screen alerts appear but my phone gets nothing | Push is off, no ntfy topic is set, or the phone is not subscribed | In **Settings**, turn on push and set a topic; install the ntfy app and subscribe to the same topic. |
| Nothing is spoken for a voice alert | The Voice feature is off, or the computer has no text-to-speech voice | Turn on the **Voice** toggle by the dashboard clock and enable its alerts option; confirm your OS has a working voice. |
| The same rule keeps alerting repeatedly | The cooldown is very short and the value is flapping around the threshold | Raise the **Cooldown (s)** value for that rule, or move the threshold away from where the value normally sits. |

---

## 26. CW Trainer (Learn Morse by Sound)

**In a nutshell:** The **CW Trainer** teaches you to copy Morse code (CW) by **sound**, the way the Long Island CW Club (LICW) teaches it. You press **Play**, listen to a few characters, and type what you hear. The dots and dashes are **never shown** — you learn each character as a sound, not as a picture. Characters are introduced a few at a time in the LICW order, and the trainer sends them at a fast per-character speed with extra space between characters (called Farnsworth timing) so you hear each letter's real rhythm while still having time to think. Open it with the **CW Trainer** button in the DECODE & KEYER group of the toolbar. It uses your computer's speakers only — it does not touch the radio and never transmits.

Learning Morse by **sound** is the whole idea. If you memorize a chart of dots and dashes and then try to "decode" each letter in your head, you hit a speed wall almost immediately. If instead you learn what each letter *sounds like* as a single rhythm, you can copy much faster. That is why this trainer never shows you the pattern.

### 26.1 Opening the Window

On the toolbar, find the **DECODE & KEYER** group and click **CW Trainer**. A window titled **CW Trainer (LICW method)** opens. It is non-modal, so you can leave it open or close it freely. Nothing here connects to the radio.

### 26.2 Choosing a Lesson

At the top, the **Lesson** drop-down lists the Long Island CW Club learning order:

| Group | What it covers |
|---|---|
| **Beginners Carousel 1 (BC1), Lessons 1–6** | The first 18 letters, three new letters per lesson, in the LICW order (Lesson 1 is R, E, A). |
| **Beginners Carousel 2 (BC2), Lessons 1–9** | The remaining letters, all ten numbers, the common punctuation (comma, period, question mark, slash), and the four beginner **prosigns** (AR, SK, BT, BK). By the end you have met all 44 characters. |
| **BC3 — Review & On-Air** | No new characters — a review of everything, used for word and on-air practice. |

Under the drop-down, **Characters so far** lists the letters, numbers, and signals unlocked up to the lesson you picked. This tells you *which* characters to expect — but notice it never shows you their dot/dash pattern. (A **prosign** is two letters run together into one sound, such as **AR** for "end of message"; it is written here in angle brackets, like `<AR>`.)

**The method:** stay on one lesson until you can copy it at about **90%** or better, then move to the next lesson. The trainer tells you your percentage after every group, and says "ready to advance" once you reach 90%.

### 26.3 Choosing a Practice Mode

The **Mode** drop-down picks what the trainer sends:

| Mode | What it sends | When to use it |
|---|---|---|
| **Echo (one at a time)** | Single characters, one per group, drawn from the unlocked set. | When a lesson's characters are brand new and you want to name each sound on its own. |
| **Groups** | Random groups of characters (like "KMRKE MRKKM"). | The main practice. Random groups stop your ear from guessing what comes next. |
| **Words & signals** | Common on-air words, abbreviations, and prosigns (CQ, DE, 73, RST, 599, `<AR>`, `<SK>`…). | Once you know the characters, to start hearing whole words as single sounds (head-copy). |

### 26.4 Setting the Speed and Shape

| Control | What it means |
|---|---|
| **Character WPM** | How fast each individual letter is sent, in words per minute. Keep this **fast** (18–25) even as a beginner — it is what trains the sound. |
| **Effective WPM** | Your overall copy speed. The trainer adds extra silence between characters to hit this slower number, giving you thinking time. Start low (5–9) and raise it as you improve. |
| **Pitch (Hz)** | The tone pitch you hear. Set it to whatever is comfortable (many operators like 600 Hz). |
| **Groups** | How many groups (or words, or single characters) to send in one Play. |
| **Group length** | How many characters are in each group (used in Groups mode). |

All of these are saved, so the trainer reopens where you left off.

### 26.5 A Practice Round, Step by Step

1. Pick a **Lesson** and a **Mode**, and set the speeds.
2. Click **▶ Play**. You will hear the characters. **Do not read anything — just listen and type** the letters into the **Type what you hear** box as you recognize them.
3. If you missed some, click **↻ Play again** to hear the exact same group once more.
4. When you are done typing, click **Reveal & check**. The trainer shows:
   - **Sent** — what was actually played.
   - **Your copy, checked** — your answer with any mistakes marked, for example `KMR[A≠E]T` means you typed E where an A was sent, and `[R?]` means an expected R was not typed.
   - A **score** line, such as "18 / 20 correct · 90% ✓ ready to advance".
5. Click **Practice my misses** to immediately drill only the characters you got wrong, or **▶ Play** for a fresh group.

### 26.6 Tips for Learning by Sound

- **Never look up the dots and dashes.** If you catch yourself picturing a pattern, you are not copying by sound. Trust your ear; it learns fast with repetition.
- **Keep the character speed up.** A slow character speed tempts you to count beeps. A fast character speed forces you to hear the whole letter at once — that is the skill you want.
- **Aim for 90% before advancing.** It is better to truly own a few characters than to half-know many.
- **When you start *sending*,** the Long Island CW Club suggests learning on a **straight key** first to build clean timing, and moving to a paddle later. (This trainer is for *copying*; the companion **CW Send Trainer** — Chapter 27 — grades your sending by sound.)

### 26.7 Honest Limitations

- This is a **copy** trainer — you listen and type. It does not listen to *you* send; that is the companion **CW Send Trainer** (Chapter 27), which grades your keying strictly through the app's own CW reader.
- The lessons cover the LICW Beginners Carousels (the full character set). Intermediate and Advanced LICW work is about speed, head-copy, and real QSOs on the same characters; the **Words & signals** mode and higher effective speeds serve that, but the trainer does not reproduce every Intermediate/Advanced lesson.
- The LICW per-lesson character order is taken from the club's published curriculum. One lesson's list in the public source had an obvious typo (a repeated letter with another letter missing); the trainer uses the only ordering consistent with the club's own "all letters covered" statement. If a future LICW guide differs, the guide wins.
- Prosigns (`<AR>`, `<SK>`, `<BT>`, `<BK>`) are practiced by sound in **Words & signals** mode; they are not part of the random-group typing drills.

### 26.8 Troubleshooting

| Symptom | What it means | What to do |
|---|---|---|
| I hear nothing when I press Play | The computer has no audio output selected, or the volume is down | Check your system volume and default playback device; other app sounds (the APRS beacon, SSTV) use the same output. |
| "Nothing to send yet" | A mode needs characters that the chosen lesson has not unlocked | Pick a lesson (BC1 Lesson 1 or later); for Words & signals, any lesson works. |
| The audio sounds too fast to catch | Character speed is fine, but effective speed is too high for you yet | Lower **Effective WPM** (try 5–7); leave **Character WPM** where it is. |
| My score seems harsh on one wrong letter | Scoring compares position by position, so one missed letter can shift the rest | Use **Play again** and copy carefully; the per-character marks show exactly where it diverged. |
| The code looks reversed or clipped | Pitch or speed is uncomfortable | Adjust **Pitch** and the speeds to taste; they are saved for next time. |

---

## 27. CW Send Trainer (Practice Sending, Graded Strictly)

**In a nutshell:** The **CW Send Trainer** is the sending companion to the CW Trainer. It gives you a target, plays its rhythm so you know what it should sound like, and then **you key it back** — on an on-screen key (or the space bar), or on a real straight key or paddle through your sound card. Your sending is read back by the **same CW reader the app uses to copy real stations off the air**, so the grade is strict and honest: if your keying is sloppy, it decodes to the wrong letters and the trainer shows you exactly that — it never pretends bad code is good. This mirrors how a dedicated hardware trainer like the Morserino-32 works. Open it with the **CW Send Trainer** button in the DECODE & KEYER group of the toolbar. It uses your computer's speakers and (optionally) microphone/line input only — it does **not** transmit and never keys the radio.

The Long Island CW Club (LICW) teaches that you should learn to **send** on a **straight key** first — keying every dot and dash by hand builds the timing in your muscle memory — and move to a paddle later. This trainer is built around that advice: the default input is a straight key (on-screen or space bar), and it measures your timing against the real Morse standard.

### 27.1 Opening the Window

On the toolbar, find the **DECODE & KEYER** group and click **CW Send Trainer**. A window titled **CW Send Trainer (LICW method)** opens. It is non-modal, so you can keep it open alongside other windows. Nothing here connects to or keys the radio.

### 27.2 Choosing a Lesson and an Input

| Control | What it means |
|---|---|
| **Lesson** | The same Long Island CW Club learning order used by the CW Trainer (BC1 Lessons 1–6, BC2 Lessons 1–9, BC3 review). Targets are drawn only from the characters unlocked up to the lesson you pick, so you practice sending exactly what you are learning to hear. |
| **Input** | How you key: **Keyboard (straight key)** — hold the on-screen **KEY** pad or the space bar; or **Sound card (real key / paddle)** — key a real straight key or paddle into a code-practice oscillator or the radio's CW sidetone, with that audio on your selected input device. |

Under the drop-downs, **Characters so far** lists the letters, numbers, and signals unlocked up to the chosen lesson.

### 27.3 Setting the Speed and Target

| Control | What it means |
|---|---|
| **Character WPM** | The speed the target is **played** at, in words per minute, and the speed the reader expects you to send near. Start where you are comfortable (18 is a good default). |
| **Pitch (Hz)** | The tone pitch for the played target. In **Sound card** mode, set this to the tone of your oscillator or the radio's CW sidetone so the reader hears your keying. |
| **Characters per target** | How many characters are in each target you are asked to send. Start at **1** (one character at a time) and raise it as you get comfortable. |

All of these are saved, so the trainer reopens where you left off.

### 27.4 A Practice Round, Step by Step (Keyboard Straight Key)

1. Pick a **Lesson**, leave **Input** on **Keyboard (straight key)**, and set the speed.
2. Click **▶ New target**. A character (or short group) appears under **Send this**, and you hear it played. Click **↻ Hear it again** to replay it.
3. **Key it back**: press and hold the blue **KEY** pad (with the mouse or a touchscreen) or the **space bar** — holding makes a dot or dash, releasing ends it. Send the same rhythm you heard: a dash is three times as long as a dot, with a one-dot gap inside a letter and a three-dot gap between letters.
4. When you stop keying, the trainer checks your sending automatically after a short pause (or click **Check my sending**). It shows:
   - **The reader heard** — exactly what your keying decoded to, in plain letters.
   - A checked line marking any difference from the target.
   - A green **✓** result if it matched, or a red **✗** result naming what it heard instead.
   - A **Fist quality** score out of 100 with plain-language timing notes (for example "dahs a touch short").
5. Click **Start over** to resend the same target, or **▶ New target** for a fresh one.

### 27.5 Using a Real Straight Key or Paddle (Sound Card)

1. Set **Input** to **Sound card (real key / paddle)**.
2. Key your straight key or paddle into a **code-practice oscillator** (a small tone box), or into the radio so you hear its **CW sidetone**, and make sure that audio reaches the computer on the input device the app uses (the same input used by CW Decode).
3. Set **Pitch (Hz)** to match the oscillator/sidetone tone.
4. Click **▶ New target**, then **● Start listening**.
5. Send the target on your key, then **pause**. After the pause the trainer grades the attempt just like the keyboard path and shows what the reader heard. Send again or get a new target. Click **■ Stop** when you are done.

### 27.6 How the Grading Works (and Why It Is Strict)

The trainer does **not** use a lenient, forgiving checker. It feeds your keying through the identical streaming reader (`MorseDecoder`) that copies live CW off the radio. That means:

- If a dash is too short, the reader hears a **dot**, and the letter changes — exactly as a human operator would mishear it. "R" (dot-dash-dot) sent with a short middle element becomes a different letter, and the trainer tells you so.
- When (and only when) your sending decodes to the **exact** target, the trainer then measures your timing against the Morse standard — a dash should be **3** times a dot, the gap inside a letter **1** dot, the gap between letters **3** dots — and gives you the **Fist quality** score and specific advice.
- The result is never adjusted to let bad code pass. A clean copy is earned.

### 27.7 Honest Limitations

- This is a **transmit-nothing** trainer — it listens to you locally and grades; it never keys the radio.
- The keyboard straight-key path is the most precise, because it times your presses directly. The **sound card** path depends on a clean tone: set **Pitch** to your oscillator/sidetone, and avoid background noise on the input. As with any CW reader, a single very short character can occasionally misread until the reader locks onto your speed — send a slightly longer group if so.
- There is no live **sidetone** for the keyboard key yet (you do not hear your own on-screen keying). Use the sound-card path with a real key/oscillator if you want to hear yourself as you send. This is a planned refinement.
- The **Fist quality** score's standard ratios (3:1 dash-to-dot, even spacing) come straight from the Morse timing standard; how harshly a deviation is marked is a chosen teaching tuning, not a physical measurement.

### 27.8 Troubleshooting

| Symptom | What it means | What to do |
|---|---|---|
| The KEY pad does nothing | No target yet, or the attempt was already graded | Click **New target** first; after a grade, click **Start over** to key again. |
| It graded before I finished | You paused mid-send long enough to look like the end | Send a bit more steadily, or click **Start over** and key the whole target without a long gap; the auto-check waits about 1.3 seconds of silence. |
| The space bar also clicks a button | A button had keyboard focus | Click an empty part of the window once, then use the space bar; the trainer intercepts the space bar for keying. |
| Sound-card mode hears nothing | The oscillator/sidetone tone is not on the input device, or Pitch is wrong | Set **Pitch** to the exact tone you hear, and confirm the key's audio reaches the same input device CW Decode uses. |
| Everything reads as the wrong letter | Your dots and dashes are the wrong length, or your speed is far from Character WPM | Match the played rhythm closely; set **Character WPM** near the speed you can send, and watch the Fist quality notes. |

---

## 28. SSTV Receive (Receive and Display Pictures)

**Quick version:** This is the other half of SSTV (Slow-Scan Television) — now IcomRigControl can **receive** pictures off the air, not just send them. Open the **SSTV Receive** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), tune to an SSTV signal (14.230 MHz on 20 meters is the usual calling spot), and click **Start**. You do **not** pick a mode — the program listens for the short burst of tones at the start of every SSTV transmission and sets itself to the right mode automatically. The picture then builds on screen line by line as it comes in. When it is finished, click **Save Image…** to keep it as a picture file on your computer.

Receiving is a natural companion to the SSTV Transmit window (Chapter 22) and uses the same radio audio the CW, RTTY, and PSK readers use — nothing extra to install and no external hardware. Receiving never transmits, so it is always safe to leave running.

### 28.1 What SSTV Receive Does and How It Works

A short vocabulary, in plain words:

- **SSTV (Slow-Scan Television):** sending or receiving a single still picture over the radio as audio tones, slowly — one image takes from about half a minute to two minutes. "Slow-scan" because, unlike ordinary (fast-scan) television, it sends one frame very slowly rather than many frames a second.
- **VIS code (Vertical Interval Signaling):** a short burst of tones at the very start of every SSTV transmission that announces which mode is coming. IcomRigControl reads it and switches itself to the right mode automatically, so you never have to guess the mode by hand.
- **Mode:** the exact recipe for how a picture is turned into tones — how many lines, how wide, how the colors are sent, and how fast. IcomRigControl receives the same three common modes it sends (below).
- **Sync pulse:** a brief low tone (1200 Hz) at a fixed spot in every scan line. The receiver uses it to keep each line lined up with the one above, so the picture stays straight even if the timing drifts a little.

The receiver turns each incoming audio pitch back into a dot's brightness (a low tone is dark, a high tone is bright), fills the picture one line at a time from the top, and shows it as it arrives. The three modes it can receive:

| Mode | Size (dots) | Time to receive | Notes |
|---|---|---|---|
| **Martin M1** | 320 × 256 | about 1 minute 54 seconds | The most common HF color mode. |
| **Scottie S1** | 320 × 256 | about 1 minute 50 seconds | The other very common HF color mode. |
| **Robot 36** | 320 × 240 | about 36 seconds | Fast, slightly lower color detail. |

All three are grounded on the published SSTV mode specification (JL Barber, N7CXI, "Proposal for SSTV Mode Specifications," Dayton 2000), so IcomRigControl decodes the same tones and timing every other SSTV program uses.

### 28.2 Opening the SSTV Receive Window

On the main dashboard, in the **DECODE & KEYER** group, click **SSTV Receive**. A non-modal window opens, so the main dashboard — meters, the waterfall, and the tuning controls you need to find the signal — stays visible beside it. Because the window is non-modal, you can tune the radio on the dashboard while the receive window keeps listening.

### 28.3 The Controls

| Control | What it does |
|---|---|
| **Start** | Begins listening to the radio's receive audio. The program hunts for an SSTV VIS header and, once it hears one, locks to that mode and starts drawing. |
| **Stop** | Stops listening. Any picture already on screen stays visible so you can still save it. |
| **Mode** (green text) | Shows the mode the program detected from the signal — "—" until a picture starts, then "Martin M1," "Scottie S1," or "Robot 36." You do not set this; it is read from the signal. |
| **Progress** (blue text) | Shows how much of the current picture has arrived, as a line count and percentage (for example "128 / 256 lines (50%)"). |
| **Picture area** (the large panel) | The received picture, built scan line by scan line from the top as the audio comes in. |
| **Save Image…** | Saves the picture currently on screen as a PNG file in your Documents, under `IcomRigControl/SSTV`. Enabled once a picture has started. |
| **Status line** (green text at the bottom) | Tells you what is happening — listening, which mode it locked, when an image is complete, and where a saved file went. |

### 28.4 Receiving a Picture, Step by Step

1. Put the radio in **USB** (Upper Sideband). SSTV is operated on USB on the HF bands. On 20 meters, tune to the SSTV calling frequency **14.230 MHz** (14.233 MHz is also common). You should hear the warbling, fluttering tones of SSTV.
2. Use the **waterfall** on the dashboard to center the signal — SSTV fills the audio passband, so aim for the signal sitting squarely in the filter, not off to one edge. Good tuning gives the cleanest picture.
3. Click **Start**. The status line says it is listening. Nothing appears until a transmission actually begins — SSTV pictures start with the VIS header, so the picture only starts drawing when a new one begins. If a picture is already halfway through when you start, wait for the next one.
4. When a transmission begins, the **Mode** shows what was detected and the picture starts filling from the top. The **Progress** readout climbs toward 100%.
5. When the picture is complete, the status line says so. Click **Save Image…** to keep it. The window keeps listening for the next picture automatically.
6. Click **Stop** when you are done.

### 28.5 Where Saved Pictures Go

**Save Image…** writes a PNG file to `Documents/IcomRigControl/SSTV`, named with the mode and the date and time (for example `SSTV_Martin_M1_2026-12-05_143212.png`). You can open these in any picture viewer, email them, or print them. On Windows the Documents folder may be redirected into OneDrive; if you cannot find the file, search your computer for the file name shown in the status line.

### 28.6 Honest Limitations

- **Tune carefully — slant is not auto-corrected.** The receiver re-aligns every line to its own sync pulse, so pictures stay straight under normal conditions. But if your computer's sound card and the sending station's run at slightly different speeds, the picture can lean very slightly (a "slant"). Automatic slant correction is a planned future refinement; for now, a clean signal and careful tuning give the best result.
- **Three modes.** Martin M1, Scottie S1, and Robot 36 cover the great majority of HF SSTV activity. Other modes (Scottie S2, PD120, and so on) are not received in this version.
- **One signal at a time.** The receiver locks to the first clear SSTV transmission it hears on the frequency you are tuned to. If several stations are close together, tune the one you want in cleanly.
- **A noisy or weak signal gives a noisy picture.** Like any SSTV decoder, static, fading, and interference show up as speckles, streaks, or torn lines in the picture. This is inherent to receiving a weak picture over the radio.
- **Pending a live on-air check.** Decoding is built to the published SSTV specification and verified by receiving the app's own test images (including with lead-in silence and the mode hidden from the decoder), but receiving a real station over the air is the final confirmation and is on the hardware-testing list.

### 28.7 Troubleshooting

| Symptom | What to do |
|---|---|
| Nothing appears after clicking Start | The picture only starts drawing when a new SSTV transmission begins (with its VIS header). Wait for the current over to end and the next picture to start. Confirm you actually hear SSTV tones and that the radio is on USB. |
| The Mode stays "—" and no picture starts | The program is not hearing a clean VIS header. Tune the signal in better on the waterfall, check that the receive audio is reaching the same input device the other decoders use, and make sure the signal is strong enough to copy. |
| The picture is slanted or leaning | A slight sound-card speed difference between you and the sender. This version does not auto-correct slant (see the limitations); tune carefully and try again on a stronger signal. |
| The picture is speckled or streaky | The signal is weak or noisy, or there is interference. SSTV shows this as picture noise; there is no fix other than a better signal. |
| The colors look wrong | Usually a weak or mistuned signal. If the whole picture's colors are swapped, the sender may be using a mode this version does not receive. |
| **Save Image…** is greyed out | No picture has started yet. It becomes available as soon as a picture begins arriving. |
| I cannot find the saved picture | It is in `Documents/IcomRigControl/SSTV`. On Windows this may be inside OneDrive; search for the file name shown in the status line. |

---

## 29. MT63 Receive (Decode Off the Air)

**Quick version:** This is the receive half of MT63 — now IcomRigControl can **decode** MT63 text off the air, not just send it. Open the **MT63 Receive** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), set **Bandwidth** and **Interleave** to match the station you are listening to (just as you do when transmitting), tune the signal in, and click **Start**. When the program locks onto the signal the **LOCKED** indicator lights and the decoded text scrolls into the window. Click **Save…** to keep the text as a file you can open and print.

Receiving is the natural companion to the MT63 Transmit window (Chapter 16) and uses the same radio audio the CW, RTTY, PSK, and SSTV readers use — nothing extra to install and no external modem or hardware. Receiving never transmits, so it is always safe to leave running.

### 29.1 What MT63 Receive Does and How It Works

A short vocabulary, in plain words:

- **MT63:** a rugged text-over-radio mode that spreads each character across **64 tones** at once, so it keeps copying even when the band is noisy or part of the signal is wiped out by interference. It is a favorite for EMCOMM (emergency communications) traffic because it is so hard to knock out.
- **Bandwidth:** how wide the block of 64 tones is — **500, 1000, or 2000 Hz**. A wider signal sends text faster; a narrower one squeezes into less room. Both stations must use the same bandwidth.
- **Interleave:** how far each character is smeared out in time — **Short** (32 symbols) or **Long** (64). Long interleave rides over longer bursts of noise but adds more delay before text appears. Both stations must use the same setting.
- **Lock:** MT63 has no "push to start" marker, so the receiver has to find the signal on its own — where its tone grid sits in time and how far off your tuning is — before it can decode. When it has done that it is **locked**, and text begins to appear.

Because MT63 carries no start-of-message marker, the receiver listens continuously and locks onto the signal by itself: it finds the signal's timing, measures how many hertz off your tuning is and corrects it, then copies the text from there on. There is nothing to click at the right moment — just leave it running and it copies whatever MT63 it hears on the frequency you are tuned to.

The three bandwidths, each in Short or Long interleave, are the standard MT63 set and are decoded exactly as every other MT63 program sends them — the tone layout and the error-correction maths are grounded on Pawel Jałocha (SP9VRC)'s original MT63 code as carried in the widely used fldigi program, so IcomRigControl copies the same signals on the air.

### 29.2 Opening the MT63 Receive Window

On the main dashboard, in the **DECODE & KEYER** group, click **MT63 Receive**. A non-modal window opens, so the main dashboard — meters, the waterfall, and the tuning controls you need to find the signal — stays visible beside it. Because the window is non-modal, you can tune the radio on the dashboard while the receive window keeps listening.

### 29.3 The Controls

| Control | What it does |
|---|---|
| **Start** | Begins listening to the radio's receive audio and hunting for an MT63 signal to lock onto. |
| **Stop** | Stops listening. Any text already decoded stays in the window so you can still save it. |
| **Bandwidth** | 500, 1000, or 2000 Hz. Set this to match the sending station before you click Start (it is locked while receiving). |
| **Interleave** | Short (32) or Long (64). Set this to match the sending station before you click Start (it is locked while receiving). |
| **LOCKED / Listening…** (green text) | The lock indicator. "Listening…" while it is still hunting for the signal; "● LOCKED — copying" once it has locked and is decoding. |
| **Tuning hint** (blue text) | Once locked, shows how far off your tuning is — "On frequency ✓," or for example "Signal is 2 Hz above center." The program corrects small offsets itself; this just tells you how close you are. |
| **Clear** | Empties the decoded-text area. |
| **Save…** | Writes the decoded text to a timestamped `.txt` file in your Documents, under `IcomRigControl/Decoded`, ready to open and print. |
| **Status line** (gray text at the bottom) | Tells you what is happening — which mode it is decoding, when it stopped, and where a saved file went. |

### 29.4 Receiving MT63, Step by Step

1. Put the radio in **USB** (Upper Sideband). MT63 is operated on USB on the HF bands.
2. Find out (or agree with the other station) the **bandwidth and interleave** being used — commonly **MT63-1000 Long** for EMCOMM nets. Set the **Bandwidth** and **Interleave** boxes to match. If you set them wrong, you will not copy anything, so this is the first thing to check.
3. Use the **waterfall** on the dashboard to tune the MT63 signal into the audio passband. MT63 looks like a solid rectangular block of tones; aim to sit it squarely in your filter. You do not have to be perfect — the program corrects small tuning errors on its own — but closer is better.
4. Click **Start**. The indicator reads "Listening…" while it hunts for the signal.
5. When it locks, the indicator changes to **"● LOCKED — copying"** and text begins to scroll in. The **tuning hint** tells you how far off you were. Because MT63 spreads characters out in time (especially in Long interleave), expect a short delay before text appears after the lock.
6. Click **Save…** at any time to keep the decoded text. Click **Stop** when you are done.

### 29.5 Where Saved Text Goes

**Save…** writes a plain-text file to `Documents/IcomRigControl/Decoded`, named with the mode and the date and time (for example `MT63_2026-12-05_143212.txt`). You can open it in any text editor or word processor, print it, or attach it to an email. On Windows the Documents folder may be redirected into OneDrive; if you cannot find the file, search your computer for the file name shown in the status line.

### 29.6 Honest Limitations

- **Bandwidth and interleave must match the sender.** There is no auto-detect for these — if your Bandwidth or Interleave is set differently from the sending station, you will copy nothing. Confirm both before you start.
- **Tune reasonably close.** The program measures and corrects a few hertz of mistuning on its own (about ±2.5 Hz at the 1000 Hz bandwidth, less at 500 Hz and more at 2000 Hz). Beyond that it will not lock, so tune the signal in on the waterfall first.
- **It locks once and holds.** For this first version the receiver locks onto the signal's timing and frequency once and then copies; it does not continuously re-track a drifting signal. If conditions change a lot and it stops copying, click Stop and Start to re-lock.
- **One signal at a time.** It locks onto the clearest MT63 signal on the frequency you are tuned to. If several are close together, tune the one you want in cleanly.
- **A weak or garbled signal gives garbled text.** MT63's error correction is strong, but a very weak or badly interfered signal will still produce wrong characters. This is inherent to copying a weak signal.
- **Pending a live on-air check.** Decoding is built to the MT63 specification and verified by decoding the app's own transmitted signal — including after lead-in silence, fed in live-sized chunks, and with a deliberate few-hertz tuning error — but copying a real station over the air is the final confirmation and is on the hardware-testing list.

### 29.7 Troubleshooting

| Symptom | What to do |
|---|---|
| It never leaves "Listening…" | It is not finding a signal to lock. Check that you actually hear MT63 (a steady block of tones) and that the radio is on USB. Make sure **Bandwidth** and **Interleave** match the sender. Tune the signal into the passband on the waterfall. |
| It locks but the text is garbage | Almost always a Bandwidth or Interleave mismatch — stop, fix them to match the sending station, and start again. If they are correct, the signal may be too weak or interfered to copy. |
| Text appears, then stops | The signal may have drifted or faded. Click Stop and Start to re-lock. A fading or drifting signal is harder to hold; try again when it is stronger. |
| The tuning hint shows a large offset | You are mistuned near the edge of what it can correct. Nudge the radio so the hint reads closer to "On frequency ✓" and it will copy more reliably. |
| No audio is reaching the decoder | Confirm the receive audio is going to the same input device the other decoders use (the one set in Settings). |
| I cannot find the saved text file | It is in `Documents/IcomRigControl/Decoded`. On Windows this may be inside OneDrive; search for the file name shown in the status line. |

---

## 30. Feld-Hell Receive (Read Text Off the Air)

**Quick version:** This is the receive half of Feld-Hell — now IcomRigControl can **show** the letters off the air, not just send them. Open the **Feld-Hell Receive** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB), tune the Feld-Hell signal so its tone sits at the **Center** frequency shown (1500 Hz by default), and click **Start**. The text scrolls across a strip as a picture, and you read it with your own eyes — Feld-Hell is a picture mode, so there is no "decoded text" to copy and nothing to type.

Receiving is the natural companion to the Feld-Hell Transmit window (Chapter 17) and uses the same radio audio the CW, RTTY, PSK, MT63, and SSTV readers use — nothing extra to install and no external modem or hardware. Receiving never transmits, so it is always safe to leave running.

### 30.1 What Feld-Hell Receive Does and How It Works

A short vocabulary, in plain words:

- **Feld-Hell:** a "fuzzy" picture text mode. Instead of sending letters as data to be decoded, it *paints* each letter as a little pattern of dots, the way an old fax machine draws a picture, by switching a single audio tone on and off. Because a person reads the picture, Feld-Hell stays readable in noise that defeats "smarter" modes — there is nothing to decode wrong, you just read it.
- **Center (frequency):** the audio pitch, in Hertz (Hz), that the dots are keyed on. Tune the radio so the signal's tone lands on this value. The common default is **1500 Hz**.
- **The strip:** the scrolling grey picture the letters appear on. Newest dots come in on the right and scroll left, exactly like a ticker tape.
- **Signal present:** a simple hint that a clear tone is being heard — it is not a "lock" (Feld-Hell has nothing to lock onto), just a sign that something is coming in.

Feld-Hell has **no sync and no character decoder** — that is the whole point of the mode. So "receiving" is simply measuring how strong the tone is in each tiny time slot (245 of them per second), turning that into light or dark, and scrolling it across the strip. The strip is drawn **twice-tall** — each line of text is painted once and then repeated just below it — so that however the dots happen to line up top-to-bottom, a full, readable line always appears in one of the two bands. This is the same trick the popular fldigi program uses, and it is why you never have to adjust any vertical alignment by hand.

Why go to the trouble of a mode a computer cannot even read for you? Because a human eye is a remarkably forgiving decoder. A "smart" digital mode has to get every bit right or it prints nothing; Feld-Hell just paints dots, and your brain fills in a letter even when several dots are missing or smeared by noise. That makes it one of the most reliable ways to pass short text — a call sign, a signal report, a quick message — when the band is poor and faster modes have given up. It is also narrow (about as wide as a Morse signal) and completely self-contained here: the same radio audio that feeds the CW, RTTY, PSK, and MT63 readers feeds this window, with nothing else to install.

One more thing worth knowing: because the program is not trying to recognize letters, it never "guesses wrong." What you see on the strip is exactly the pattern of tone-strong and tone-weak moments it heard. A clean signal paints crisp, dark letters on a light background; a weak one paints fainter, grainier letters. There is no hidden interpretation step that can turn a good signal into wrong text — the honesty of the picture is part of why experienced operators trust the mode.

### 30.2 Opening the Feld-Hell Receive Window

On the main dashboard, in the **DECODE & KEYER** group, click **Feld-Hell Receive**. A non-modal window opens, so the main dashboard — meters, the waterfall, and the tuning controls you need to find the signal — stays visible beside it. Because the window is non-modal, you can tune the radio on the dashboard while the receive window keeps listening.

### 30.3 The Controls

| Control | What it does |
|---|---|
| **Start** | Begins listening to the radio's receive audio and painting the strip. |
| **Stop** | Stops listening. Whatever is on the strip stays visible. |
| **Clear** | Wipes the strip clean so you can start a fresh line. |
| **Center (Hz)** | The audio pitch the Feld-Hell tone sits on — 300 to 3000 Hz, 1500 Hz by default. Tune the radio so the signal lands here; the value is saved as your default. It is locked while receiving. |
| **Signal present / No signal** (green text) | A hint that a clear tone is being heard. It is not a lock — just a sign that something is coming in. |
| **The strip** (light panel) | The scrolling picture of the incoming text. Read the letters off it by eye. |
| **Status line** (green text at the bottom) | Tells you what is happening — listening, stopped, or any problem starting up. |

### 30.4 Receiving Feld-Hell, Step by Step

1. Put the radio in **USB** (Upper Sideband). Feld-Hell is operated on USB on every band.
2. Set the **Center (Hz)** box to the tone you expect — **1500 Hz** is the usual value. You do not have to be exact, because a human reads the picture; close is good enough.
3. Use the **waterfall** on the dashboard to tune the Feld-Hell signal in. It is a narrow signal, about as wide as a CW (Morse) note; aim to put its tone at the Center pitch you set.
4. Click **Start**. The strip begins scrolling. When a clear signal is present the hint reads **"Signal present."**
5. **Read the letters off the strip** as they scroll by. If the letters look too high or too low, that is normal — the strip is drawn twice-tall so a full line is always readable in one band or the other.
6. Click **Clear** to wipe the strip for a fresh line, or **Stop** when you are done.

### 30.5 There Is No "Save" — and Why

Feld-Hell receive deliberately has no Save button. Unlike the CW, RTTY, PSK, and MT63 readers — which produce actual text that can be written to a file — Feld-Hell never turns the picture into letters inside the program; **you** are the reader. There is nothing in text form to save. If you want to keep what you saw, use your operating system's screenshot feature to capture the strip (on Windows, press the **Windows key + Shift + S**).

### 30.6 Honest Limitations

- **It shows a picture; it does not type text.** There is no decoded-text box and no Save-to-file, by design — Feld-Hell is read by eye. This is not a missing feature; it is how the mode works.
- **Tune the tone onto Center.** The receiver listens on the one Center pitch you set. If the signal's tone is well away from it, the dots will be faint or missing — tune it in on the waterfall.
- **Noise shows as speckle.** A weak or noisy signal paints grainy dots, exactly as it does in every Feld-Hell program. A clear signal reads cleanly; a poor one you squint at — which is still often more readable than a "smart" mode gives up on.
- **One signal at a time.** It paints whatever tone sits on the Center frequency. If several signals are close, tune the one you want onto Center.
- **Pending a live on-air check.** The display is built to the Feld-Hell timing (245 dots/second, 14 rows per column) grounded on fldigi's own figures, and verified by painting the app's own transmitted signal back onto the strip — one shot, in live-sized chunks, and after lead-in silence through the automatic gain control. Reading a real station over the air is the final confirmation and is on the hardware-testing list.

### 30.7 Troubleshooting

| Symptom | What to do |
|---|---|
| The strip stays blank | Nothing is being heard. Check the radio is on USB, that you actually hear the Feld-Hell "buzz," and that receive audio reaches the input device the other decoders use (set in Settings). |
| The letters are faint or broken up | The tone is off the Center pitch, or the drive is low. Tune the signal onto Center on the waterfall; a stronger, cleaner signal paints darker dots. |
| The letters sit high or low on the strip | That is normal and nothing to fix — the strip is drawn twice-tall so a full line is always readable in one of the two bands. |
| It says "Signal present" but I see speckle | The signal is weak or noisy. Feld-Hell shows noise as grain; read what you can, or wait for the signal to improve. |
| I want to keep what I received | There is no Save (Feld-Hell is a picture you read). Use a screenshot — on Windows, **Windows key + Shift + S**. |

---

## 31. WSPR Transmit (Beacon Your Signal Worldwide)

**Quick version:** WSPR (pronounced "whisper," short for Weak Signal Propagation Reporter) is a tiny beacon mode. You send one short, fixed message — your callsign, your 4-character grid square, and how much power you are using — over and over, and automated listening stations all over the world report back where your signal landed and how strong it was. It is the easiest way to see, on a map, which bands are open to where right now, even with a fraction of a watt. IcomRigControl can **send** WSPR with no extra software and no external modem. Open the **WSPR Transmit** button in the DECODE & KEYER group on the main dashboard, set your radio to Upper Sideband (USB) on a WSPR dial frequency, type your callsign, grid, and power, and click **Transmit**. The app waits for the next even minute on the clock and then beacons for about one minute and fifty-one seconds. To see who heard you, open your web browser and go to **wsprnet.org** (click Database, then enter your callsign). This chapter is the transmit side; receiving and decoding other stations' WSPR is a later addition.

### 31.1 What WSPR Transmit Does and How It Works

WSPR is a *one-way* mode. You are not having a conversation — you are putting out a beacon and letting the network tell you where it went. A WSPR transmission is always the same length and always carries the same three pieces of information:

- **Your callsign** — a plain callsign such as K1ABC or W8ZLW. (Callsigns with a slash, like a portable or prefix call, use a different internal format that this transmit window does not build yet. Use your plain callsign.)
- **Your grid square** — the first **4 characters** of your Maidenhead locator, such as FN42 or EN52. Four characters is all WSPR sends; it is enough to place you on the map to within about 70 miles.
- **Your power** — the power you are actually feeding the antenna, given in **dBm** (decibels relative to one milliwatt). The window shows the common levels with the watt equivalent next to each, so you do not have to do the math: 37 dBm is 5 watts, 30 dBm is 1 watt, 23 dBm is 200 milliwatts, and so on. Report it honestly — the whole point of WSPR is a fair comparison of how far a known power reaches, and other people's propagation conclusions depend on your number being true.

Under the hood the app turns those three items into a fixed sequence of **162 tones** (a four-tone signal only about six hertz wide) and plays them into the radio's transmit-audio input while it keys the radio, exactly the way the other in-app digital modes work. The whole transmission takes about **1 minute 51 seconds**. WSPR is strict about timing: every transmission must start **one second into an even-numbered minute** on the UTC clock, because the listening stations all line up their decoders to that same boundary. The app handles this for you — when you click Transmit it shows a countdown and waits for the next even minute before it keys the radio.

The message you are about to send is shown in the **Beacon message** box in plain text (for example `K1ABC FN42 37`) so you can check it before you transmit. If the box shows a warning instead, the callsign or grid cannot be encoded — fix it before sending (see Troubleshooting).

### 31.2 Opening the WSPR Transmit Window

On the main dashboard, in the **DECODE & KEYER** group, click **WSPR Transmit**. A non-modal window opens, so the main dashboard — the meters, the waterfall, and the tuning controls you need to get on the right frequency — stays visible beside it. Because the window is non-modal, you can tune the radio on the dashboard while the WSPR window is open.

### 31.3 The Controls

| Control | What it does |
| --- | --- |
| **Callsign** | Your plain callsign (for example K1ABC). Lower case is accepted and converted. If you leave it blank, the app uses the callsign from Settings → My Station. Slashed/compound callsigns are not supported here. |
| **Grid (4)** | The first 4 characters of your Maidenhead grid (for example FN42). If you leave it blank, the app uses the first 4 characters of the grid from Settings → My Station. |
| **Power** | A dropdown of common power levels, each shown in dBm with the watt equivalent (for example "37 dBm (5 W)"). Pick the one that matches the power you are really transmitting. |
| **Tone (Hz)** | The audio pitch of the lowest WSPR tone inside USB. Leave this at **1500**, the standard value — it places your ~6 Hz signal in the middle of the 1400–1600 Hz window every WSPR receiver listens across. Only change it if you have a specific reason. |
| **Start on even minute** | On by default. Leave it on: WSPR transmissions must begin on an even UTC minute or no one will decode them. Turn it off only for a bench test into a dummy load, where you just want to hear the tones. |
| **Beacon message** | A read-only preview of the exact message that will be sent (callsign, grid, power), or a plain-language warning if it cannot be encoded. |
| **Transmit** | Builds the message, waits for the next even minute (unless you turned that off), then keys the radio and sends the beacon. Honors Receive-Only (TX-Inhibit) and the SWR guard, so if transmitting is blocked the radio will not key. |
| **Cancel** | Stops a beacon that is waiting for its even-minute window, or in progress. |
| **Calibrate Drive…** | Opens the shared ALC/drive calibration window so your transmit audio level is set correctly. Keys the radio with a test tone — use a dummy load. |

### 31.4 Sending a WSPR Beacon, Step by Step

1. **Set the radio to USB on a WSPR dial frequency.** WSPR has a standard dial frequency on each band (see §31.5). For 20 meters, set the radio to **14.0956 MHz, USB**. These are the *dial* frequencies — the actual tones sit about 1500 Hz above them, inside the standard WSPR window.
2. **Make sure your transmit drive is set.** If you have not already, click **Calibrate Drive…** once (into a dummy load) so the radio's ALC reads clean. WSPR must be a clean, low-distortion signal — do not overdrive it.
3. **Fill in Callsign, Grid, and Power.** Check the **Beacon message** box shows your message correctly, for example `K1ABC FN42 37`.
4. **Leave "Start on even minute" on.**
5. **Click Transmit.** The status line shows a countdown — "Waiting for the even-minute start window — 23 s…" — while it waits. You can click **Cancel** during the wait.
6. **The beacon sends.** When the even minute arrives the radio keys and the status line shows "Transmitting… (about 1 min 51 s)." Leave it alone until it finishes and unkeys itself.
7. **See where you were heard.** Open a web browser and go to **wsprnet.org**. Click **Database**, enter your callsign, and look at the list of stations that reported you, with their distances and signal levels. Reports usually appear within a couple of minutes of your transmission.

A common practice is to beacon once every ten or twenty minutes rather than every two, so you are not hogging the frequency — WSPR is shared by many stations taking turns.

### 31.5 WSPR Dial Frequencies (USB)

Set the radio to the **dial** frequency below, in USB. The WSPR activity sits in a 200 Hz window starting 1400 Hz above the dial.

| Band | Dial frequency (USB) |
| --- | --- |
| 160 m | 1.836600 MHz |
| 80 m | 3.568600 MHz |
| 40 m | 7.038600 MHz |
| 30 m | 10.138700 MHz |
| 20 m | 14.095600 MHz |
| 17 m | 18.104600 MHz |
| 15 m | 21.094600 MHz |
| 12 m | 24.924600 MHz |
| 10 m | 28.124600 MHz |

If you are not sure which band is worth trying, 20 meters (14.0956 MHz) is active almost all day and is the usual place to start.

### 31.6 Honest Limitations

- **Transmit only, for now.** This window sends WSPR. It does not yet decode other stations' WSPR off the air — to see who you reached, use wsprnet.org in a browser. Receiving WSPR in the app is a planned later addition.
- **Plain callsigns only.** Compound or slashed callsigns (portable, prefix) use WSPR's separate hashed message format, which this window does not build yet. Use your plain home callsign.
- **Your clock must be right.** WSPR depends on accurate time. If your computer's clock is more than about a second off, your beacon will start in the wrong place and decoders may miss it. Keep your PC clock synced to internet time (Windows does this automatically; the dashboard clock has a check button too).
- **Keep it clean and low.** WSPR is a weak-signal mode designed for tiny power. Overdriving it spreads the signal and spoils it for everyone on the frequency. Calibrate your drive and resist the urge to run high power.
- **Grounded but pending a live on-air check.** The message encoding is built exactly to the published WSPR specification and verified against known reference values, but a real over-the-air decode by the WSPRnet network is the final confirmation.

### 31.7 Troubleshooting

| Symptom | Fix |
| --- | --- |
| The Beacon message box shows a warning instead of a message. | The callsign or grid cannot be encoded. Use a plain callsign (no slash) whose number is the 2nd or 3rd character, and a 4-character grid (two letters A–R then two digits, for example FN42). |
| I clicked Transmit but nothing happens for a while. | That is normal — it is waiting for the next even UTC minute. Watch the countdown in the status line. It can be up to two minutes. |
| The radio never keys when the countdown reaches zero. | Check that Receive-Only (TX-Inhibit) is off and that the SWR guard has not tripped — both block keying on purpose. The dashboard shows a red banner when Receive-Only is on. |
| No one reports hearing me on wsprnet.org. | Confirm your PC clock is accurate; confirm the radio is in USB on the correct dial frequency for the band; make sure the band is actually open (try 20 m); and check your transmit audio drive is reaching the radio. Low reports in a dead band are normal — try a different band or time of day. |
| The tones sound distorted or the SWR meter jumps. | Your drive is too high. Click Calibrate Drive… into a dummy load, or lower the transmit audio level, and send again. |
| I want to beacon automatically on a schedule. | This window sends on demand. For unattended repeated beaconing, leave the window open and click Transmit each cycle, or use the Scheduler for a Beacon action. |

## 32. Field / EMCOMM Deployment Notes

- Resilient local QSO logging is deliberate EMCOMM-style redundancy - your log is never dependent on any external program being available.
- The headless server mode (section 9) is designed for exactly this kind of deployment: a Pi at the radio, reachable over 44Net/AMPRNet or a local mesh/VPN, with the operator's desktop app connecting remotely.
- Recommended deployment: Raspberry Pi 5, 8GB RAM.
- Use an A2-rated microSD card for sustained write performance.
- APRS beaconing works identically whether you're running on a Windows laptop or a MacBook in the field.

---

## 33. Revision History

2026-12-06: Added Chapter 31, "WSPR Transmit (Beacon Your Signal Worldwide)" - a new **WSPR Transmit** button in the DECODE & KEYER toolbar group opens a non-modal window that sends WSPR (Weak Signal Propagation Reporter) beacons off the radio's transmit audio, with no external software or modem. WSPR sends a fixed message — callsign + 4-character grid + power in dBm — as a ≈1 min 51 s four-tone signal that the worldwide WSPRnet network decodes and maps, so the operator can see which bands are open to where even at a fraction of a watt. Documents what WSPR is and the beacon message, the Callsign/Grid/Power/Tone/even-minute controls and the live message preview, a step-by-step send (the app waits for the even-minute start window, then keys and beacons), the standard per-band WSPR dial frequencies, how to see reports on wsprnet.org, the honest limitations (transmit only for now, plain callsigns only, accurate-clock requirement, keep it clean and low, pending a live on-air decode), and a troubleshooting table. Transmit honors TX-Inhibit and the SWR guard. The message encoding is grounded on the WSJT-X WSPR specification (callsign/grid/power packing, the K=32 rate-1/2 convolutional code, the bit-reversal interleave, and the pr3 sync vector) and verified against published reference values (9H1SIX → 67152074, "JM75" 37 dBm → 1905381) and a full end-to-end reference vector (W8ZLW AA00 3 → its known 162-symbol sequence). Chapters 32 (Field / EMCOMM) and 33 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 30, "Feld-Hell Receive (Read Text Off the Air)" - a new **Feld-Hell Receive** button in the DECODE & KEYER toolbar group opens a non-modal window that shows incoming Feld-Hell off the radio's receive audio, the companion to the Feld-Hell Transmit window (Chapter 17), with no external software or modem. Feld-Hell is a picture mode with no sync and no character decoder, so the window measures the tone in each 1/245 s slot, turns it into light or dark, and scrolls it across a strip the operator reads by eye; the strip is drawn twice-tall so a full line is always readable whatever the vertical alignment (the same approach fldigi uses). Documents what Feld-Hell receive is and the Center/strip/signal-present vocabulary, the Start/Stop/Clear/Center controls and the signal-present hint, a step-by-step receive, why there is no Save (it is a picture you read — use a screenshot), the honest limitations (shows a picture not text, tune the tone onto Center, noise shows as speckle, one signal at a time, pending a live on-air check), and a troubleshooting table. Receive-only — it never keys the radio. The display timing is grounded on fldigi's Feld-Hell figures (245 dots/second, 14 rows per column) and verified by painting the app's own signal back onto the strip one shot, in live-sized chunks, and after lead-in silence through the AGC. Chapters 31 (Field / EMCOMM) and 32 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 29, "MT63 Receive (Decode Off the Air)" - a new **MT63 Receive** button in the DECODE & KEYER toolbar group opens a non-modal window that decodes MT63 text off the radio's receive audio, the companion to the MT63 Transmit window (Chapter 16), with no external software or modem. The receiver acquires the signal on its own — it finds the signal's symbol timing and measures and corrects a few hertz of mistuning before copying (MT63 carries no start marker) — so the operator only matches the Bandwidth + Interleave to the sending station and tunes the signal in; a LOCKED indicator and a tuning hint show when it is copying, and text scrolls into the window. **Save…** keeps the text as a .txt file under Documents/IcomRigControl/Decoded. Documents what MT63 receive is and the bandwidth/interleave/lock vocabulary, the Start/Stop/Bandwidth/Interleave controls plus the lock indicator and tuning hint, a step-by-step receive, where saved text goes, the honest limitations (bandwidth/interleave must match, tune within a few Hz, locks once and holds, one signal at a time, weak signal garbles, pending a live on-air check), and a troubleshooting table. Receive-only — it never keys the radio. Decoding is grounded on Pawel Jałocha (SP9VRC)'s MT63 code as carried in fldigi and verified by decoding the app's own signal after lead-in silence, in live-sized chunks, and with a deliberate tuning offset. Chapters 30 (Field / EMCOMM) and 31 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 28, "SSTV Receive (Receive and Display Pictures)" - a new **SSTV Receive** button in the DECODE & KEYER toolbar group opens a non-modal window that receives Slow-Scan Television pictures off the radio's receive audio, the companion to the SSTV Transmit window (Chapter 22), with no external software or hardware. It auto-detects the mode from the incoming VIS header (no mode picker), re-aligns each scan line to its own sync pulse, and paints the picture line by line as it arrives; **Save Image…** keeps it as a PNG under Documents/IcomRigControl/SSTV. Documents what SSTV receive is and the sync/VIS vocabulary, the three supported modes (Martin M1, Scottie S1, Robot 36), the Start/Stop/Mode/Progress/Save controls, a step-by-step receive, where saved pictures go, the honest limitations (three modes, one signal at a time, slant not auto-corrected yet, noise shows as picture speckle, pending a live on-air check), and a troubleshooting table. Receive-only — it never keys the radio. Decoding is grounded on the N7CXI Dayton SSTV specification and verified by receiving the app's own test images with the mode hidden. Also corrected the Table of Contents, which was missing the Chapter 27 (CW Send Trainer) entry. Chapters 29 (Field / EMCOMM) and 30 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 27, "CW Send Trainer (Practice Sending, Graded Strictly)" - a new **CW Send Trainer** button in the DECODE & KEYER toolbar group opens the sending companion to the CW Trainer. It gives you a target, plays its rhythm, and you key it back — on an on-screen KEY pad or the space bar (keyboard straight key), or on a real straight key / paddle through the sound card — and grades your keying through the **same CW reader the app uses to copy real stations**, so sloppy sending decodes to the wrong letters and is shown honestly, never a free pass. Documents choosing a lesson and input, the speed and target-length controls, step-by-step rounds for both the keyboard and sound-card paths, how and why the grading is strict (standard 3:1 dash-to-dot and 1/3/7 spacing, with a Fist quality score), the honest limitations (no transmit, no keyboard sidetone yet, sound-card path needs a clean tone), and a troubleshooting table. Follows LICW's straight-key-first advice and the Morserino-32 strict-echo model. Chapters 28 (Field / EMCOMM) and 29 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 26, "CW Trainer (Learn Morse by Sound)" - a new **CW Trainer** button in the DECODE & KEYER toolbar group opens a sound-first Morse copy trainer built on the Long Island CW Club (LICW) method. It plays characters (never showing the dots and dashes) and you type what you hear; characters are introduced a few at a time in the LICW learning order (BC1 Lessons 1–6, BC2 Lessons 1–9, BC3 review), sent with Farnsworth timing (fast character speed, slower effective speed). Documents choosing a lesson and the "characters so far" display, the three modes (Echo / Groups / Words & signals), the speed and group controls, a step-by-step practice round with Reveal & check and Practice-my-misses, learn-by-sound tips (including LICW's straight-key-first advice for when you later learn to send), the honest limitations (copy trainer only — a strict sending trainer is the planned companion — and the documented LICW source typo correction), and a troubleshooting table. Uses the computer's speakers only; never touches the radio. Chapters 27 (Field / EMCOMM) and 28 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 25, "Alerts" - a new **Alerts** button in the TOOLS & SETUP toolbar group opens a window for operator-defined meter watchers. Each rule watches one meter value (SWR, signal dBm, S-units, power %, ALC, supply voltage, or current draw) and, when it crosses an at-or-above / at-or-below threshold, notifies on-screen, by phone push (ntfy), and/or by spoken voice. Documents what a rule holds, the fire-once-on-the-edge behavior with a cooldown, the three notify paths and what each needs set up, **Add rule** / **Add starter rules** (editable High SWR ≥2.0 and Low supply voltage ≤11.0 V), per-row Enable/Disable and Delete, a live "alerts fired this session" log, how this differs from the transmit-protecting SWR guard, the honest limitations, and a troubleshooting table. Rules are read-only — they only watch and warn, never key or tune. Chapters 26 (Field / EMCOMM) and 27 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 24, "Operating Profiles" - a new **Profiles** button in the TOOLS & SETUP toolbar group opens a window for one-click saved operating setups (name + frequency + mode + optional filter). Documents what a profile holds versus a radio memory channel, the three ways to add one (**Add profile** from the form, **Save current radio setup** to capture the live VFO, and **Add starter FT8 presets** for the standard 40/20/15/10m FT8 dial frequencies), using **Apply** (receive-only, never keys) and **Delete**, the honest limitations, and a troubleshooting table. Chapters 25 (Field / EMCOMM) and 26 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 23, "Backup and Restore" - a new **Backup & Restore** button in the TOOLS & SETUP group opens a window that saves the whole IcomRigControl data folder (settings, QSO logs + CSVs, reference files, decoded text, and optionally the large recorded-audio folders) into one standard ZIP file you can copy to a USB stick, cloud folder, or another PC, and restores it later. Documents what each include-toggle covers, the keep-your-backup-private warning for Settings (saved passwords), the safe-merge vs. overwrite choice on restore, step-by-step backup and restore, the honest limitations (data not the program, large audio, restart needed for settings), and a troubleshooting table. Chapters 24 (Field / EMCOMM) and 25 (Revision History) renumbered accordingly.
2026-12-05: Added Chapter 22, "SSTV Image Mode (Transmit)" - a new **SSTV Transmit** button in the DECODE & KEYER group opens a non-modal window that sends a still picture over the air as Slow-Scan Television audio, with no external software or hardware. Documents what SSTV is, the three supported modes (Martin M1, Scottie S1, Robot 36) with their sizes and send times, the Mode / Choose Image / Calibrate Drive / Send controls, a step-by-step send, how letterboxing fits a photo to the frame, the honest limitations (transmit only for now, three modes, low-drive requirement, pending a live on-air check), and a troubleshooting table. Transmit honors TX-Inhibit and the SWR guard, and the tones/timing are grounded on the N7CXI Dayton SSTV specification. Chapters 23 (Field / EMCOMM) and 24 (Revision History) renumbered accordingly.
2026-12-05: Added section 7.3, "Contest Operating Aids" - documents the new RTTY/CW contesting ergonomics in the QSO Logger's Contest Mode: a live **dupe / new-multiplier** banner that updates as you type the callsign and received exchange (red for a duplicate, gold for a new multiplier, green for a new station), **super-check-partial** callsign suggestions drawn from your own log plus an optional MASTER.SCP master list (with Import / Download buttons and the download-by-hand fallback), and eight editable **function-key macros (F1-F8)** with placeholders ([MYCALL] [CALL] [RST] [SERIAL] [NR] [EXCH] [NAME]) that expand against the live contact and copy to the clipboard to paste into the RTTY transmit box. Added a **Callsign** field to Settings → My Station (used by [MYCALL]). Renumbered the following Chapter 7 subsections (Exporting/Importing → 7.4, Per-Contact Audio → 7.5, Awards → 7.6).
2026-12-05: Added section 21.10, "The World Map" - a new **World map** button at the top of the Satellite window opens a flat world map for the selected satellite showing the sub-satellite point (green dot), the current footprint (green circle), the ground track over one orbit (yellow line, broken at the map edges where the orbit wraps), and the operator's own location (red diamond), with a live readout of sub-point latitude/longitude, altitude, and footprint radius. Coastlines are built-in public-domain world data, so it works offline. Receive-only (draws, never tunes/keys). Updated the chapter nutshell and removed the "world map is a planned follow-up" item from the 21.8 limitations (now shipped). Includes a how-to-use note and a troubleshooting table.
2026-12-05: Added Chapter 21, "Satellite Tracking and Doppler Auto-Tune" - a new **Satellites** button in the DX & PROPAGATION toolbar group opens a non-modal window that tracks amateur LEO satellites for your location. Documents loading orbit data (Update elements from Celestrak, or Import a TLE file by hand for field use), the curated satellite list with built-in uplink/downlink frequencies (FM voice, inverting linear, and APRS birds), the circular sky plot (current position + next-pass arc), the live Az/El/range and Doppler-corrected downlink/uplink readout, the 24-hour next-passes table, and the receive-only Doppler auto-tune toggle (it tunes the downlink through a pass but never transmits). Includes a first-FM-satellite walkthrough, the honest limitations (no rotator control, receive-only auto-tune, LEO-only, elements must be fresh, pending a live on-air pass, world map is a follow-up), and a troubleshooting table. Chapters 22 (Field / EMCOMM) and 23 (Revision History) renumbered accordingly.
2026-12-05: Extended Chapter 20 with section 20.6, "Transmitting Your Own Position (D-PRS Beacon)" - the GPS / D-PRS window now also sets up the IC-705 to beacon your own position over D-STAR: a GPS source picker (Off / Internal GPS / Manual position, command 1A 05 0281), a GPS TX Mode picker (Off / D-PRS / NMEA, 1A 05 0287) that is refused while TX-Inhibit is on, a D-PRS identity section (symbol / SSID / comment, 1A 05 0290-0297, persisted), and a manual-position entry (1A 05 0286) with a "Use my GPS fix" helper. Documents the step-by-step to start beaconing, the "this makes the radio transmit" warning, and two new troubleshooting rows. The honest-limitations list dropped "receive only" and now notes the transmit frames are byte-correct per the reference but pending real-hardware confirmation. Section 20.7 (Honest Limitations) and 20.8 (Troubleshooting) renumbered within the chapter.
2026-12-05: Added Chapter 20, "GPS and D-PRS — IC-705" - a new **GPS / D-PRS** button in the DECODE & KEYER group (shown only when the radio model is IC-705) opens a window that reads the radio's own built-in GPS position (plain latitude/longitude plus altitude, course, speed, and UTC time, with a Show-on-map link to OpenStreetMap) and shows a live list of other stations heard sending D-PRS positions over D-STAR, each with an aprs.fi map link and updated in place as they are heard (Auto RX toggle, or a one-off Read last). Documents what GPS and D-PRS are, reading your own fix, the received-station list, step-by-step use, the honest limitations (IC-705 only, position math byte-correct per the IC-705 CI-V reference but pending real-hardware confirmation, no in-app map by design), and a troubleshooting table. Chapters 21 (Field / EMCOMM) and 22 (Revision History) renumbered accordingly.
2026-07-14: Initial manual created, covering Phases 1 through 8f.
2026-07-17: Full rewrite covering Phase 8's complete state, Phase 9, and Phase 10.
2026-08-15: Added Section 13, "Running Alongside Other Programs (Sharing One Radio)" - CAT/CI-V port-sharing options (own-the-radio, OmniRig, com0com + splitter, IC-7300MK2 dual ports) and the separate UDP log-sharing path. Named the concrete splitter tools (hub4com, VSPE) and clarified that CT-17/microHAM hardware solves a different problem.
2026-12-03: Contest expansion, ADIF import, and My Station. Section 7.2 now documents the nine built-in contests (Field Day, RTTY Roundup, 10-Meter, VHF, Winter Field Day, International DX, Illinois QSO Party, CQ WW DX, CQ WPX), the editable `contests.json` catalog + "View official rules" link, the honest claimed-vs-tally scoring, and the Settings → My Station pre-fill; section 7.3 adds the new **Import ADIF…** button. Illinois is the station's home state (set in My Station), so the home-state party and exchange examples use IL.
2026-12-03: UI theming + dashboard updates. Documented the new Settings → Appearance section (11 theme styles, Light/Dark mode, 10 accents, and the optional custom Light-mode background color wheel); the forgiving frequency entry and radio-aware one-click band buttons (2.2); the station clock with day/date/time on a readable panel (2.1); the renamed "Start Activity Log" button (2.7, 4); and the IC-705 CI-V address (1.4). Also restored sections 6, 7, 8, and 9.1-9.2, which a prior truncation had silently dropped (section 5.3 had been spliced onto the tail of 9.2): section 6 (EMMCOM Field Comms Server Integration) is restored as a short note that the integration was retired 2026-08-15, and sections 7 (QSO Logging and Contest Mode), 8 (External Program Integration), and 9.1-9.2 (Remote/Network Mode overview and starting the headless server) are rewritten from the current app and source.
2026-07-18: Discovered the prior revision had been silently truncated (missing sections 1 through most of 9, both locally and on GitHub) - full rewrite from scratch to restore complete content, plus updates for Phase 10's macOS completion (afplay-based audio, confirmed working live) and the ARRL RTTY Roundup contest addition.
2026-12-04: Added Chapter 14, "Rig Server (Use This Radio From WSJT-X, N1MM+, and Other Programs)" - IcomRigControl can now act as a Hamlib NET rigctl server (default `127.0.0.1:4532`, localhost-only by default), so WSJT-X, N1MM+, JTDX, fldigi, Log4OM, and similar programs can use it as their radio while it keeps running its waterfall, logging, and decoders. Documents the Rig Server window, the step-by-step setup for WSJT-X and N1MM+, the headless `--rigctldport` Pi option, the localhost-default security posture, and that TX-Inhibit / the SWR guard still protect transmit. Also added section 13.8 on using HRD's DM780, Satellite, and Logbook alongside IcomRigControl (Logbook needs no control cable; DM780/Satellite need HRD's own second CAT path via the MK2's dual ports or com0com + a splitter), and a new "Approach E" in 13.3 pointing to the rig server as the recommended way to share the radio with WSJT-X/N1MM+.
2026-12-04: Added Chapter 19, "D-STAR (DV) — IC-705" - a new **D-STAR** button in the DECODE & KEYER group (shown only when the radio model is IC-705) opens a window to set the DV MY / UR / RPT1 / RPT2 call signs and TX message, switch the radio to DV mode, and watch the received call signs + message (Read last RX, or an Auto RX toggle). Documents what D-STAR and the four call signs are, the simplex and repeater cases, the step-by-step for a simplex contact, the honest limitation that the transmit frames are byte-correct per the IC-705 CI-V reference but pending real-hardware confirmation, and that GPS/D-PRS is the next addition. This reverses the earlier "D-STAR left out" scope note at the user's request. Chapters 20 (Field / EMCOMM) and 21 (Revision History) renumbered accordingly.
2026-12-04: Added Chapter 18, "NCDXF Beacon Monitor (Propagation by Region)" - a new **Beacons** button in the DX & PROPAGATION toolbar group opens a non-modal window that follows the 18-station NCDXF/IARU International Beacon Project on its UTC-synced 3-minute schedule. Documents the five frequencies and 18 beacons, the live "transmitting now" display with countdown, one-click band tuning (tunes the radio to the beacon frequency in CW), and the color-coded best-signal-by-region table (green strong / amber fair / red weak / gray none) that reads as a propagation snapshot. Notes the honest limitations (relative S-meter, one band at a time) and that a visual world map is a planned follow-up. Chapters 19 (Field / EMCOMM) and 20 (Revision History) renumbered accordingly.
2026-12-04: Added Chapter 17, "Feld-Hell Digital Mode (Transmit)" - a new **Feld-Hell Transmit** button in the DECODE & KEYER group opens a non-modal keyboard-transmit window that sends classic Feld-Hell (the dot-raster "fuzzy" mode) off the radio's transmit audio with no external software or modem. Documents the single Tone (Hz) control, the send steps, the honest limitations (transmit only for now - receive needs a picture display and is a later version - whole-buffer Send, low-drive requirement), and a troubleshooting table. Transmit honors TX-Inhibit and the SWR guard. Chapters 18 (Field / EMCOMM) and 19 (Revision History) renumbered accordingly.
2026-12-04: Added Chapter 16, "MT63 Digital Mode (Transmit)" - a new **MT63 Transmit** button in the DECODE & KEYER group opens a non-modal keyboard-transmit window that sends MT63 (the rugged 64-tone EMCOMM text mode) off the radio's transmit audio with no external software or modem. Documents the Bandwidth (500/1000/2000 Hz) and Interleave (Short/Long) pickers that must match the other station, the send steps, the honest limitations (transmit only for now - receive is a later version - whole-buffer Send, high peak-to-average drive, wide signal), and a troubleshooting table. Transmit honors TX-Inhibit and the SWR guard. Chapters 17 (Field / EMCOMM) and 18 (Revision History) renumbered accordingly.
2026-12-04: Chapter 15 - added **QPSK31** to the mode picker (the control, formerly labeled "Speed", is now "Mode"). QPSK31 is PSK31 with convolutional error correction, Viterbi-decoded, so it copies better in noise; documented that it is sideband-sensitive (USB, both stations on QPSK31) in the chapter intro, the receive steps, and the controls table.
2026-12-04: Chapter 15 - added the **Speed** picker (PSK31 / PSK63 / PSK125) to the PSK window. The same decode-and-transmit engine now runs at 2x (PSK63) and 4x (PSK125) the symbol rate; documented in the chapter intro, the receive steps, the controls table (new Speed row), and the transmit section (both stations must use the same speed; higher speeds are wider and need a cleaner signal). Saved as a default (`PskBaud`).
2026-12-04: Added Chapter 15, "PSK31 Digital Mode (Decode and Transmit)" - the new **PSK31 Decode** button in the DECODE & KEYER group opens a non-modal reader/terminal that decodes BPSK31 off the radio's receive audio (no external software or modem) with a built-in AFC and live tuning hint, and transmits typed text as PSK31 (honoring TX-Inhibit and the SWR guard). Documents receiving, the Center tone and tuning hint, transmitting, Save-to-file, the honest limitations (~6 Hz AFC pull-in, single-signal, whole-buffer Send), and a troubleshooting table. Chapters 16 (Field / EMCOMM) and 17 (Revision History) renumbered accordingly.
2026-12-04: Added section 14.5, "The Companion Programs Window" - a new dashboard button (REMOTE group) that detects WSJT-X, N1MM+, and Ham Radio Deluxe, launches them, and for WSJT-X writes its config to point at the rig server automatically (backing up WSJT-X.ini first, and changing only the two rig lines - PTT Method is still set once by hand in WSJT-X because its stored format is unsafe to edit externally). N1MM+ and HRD are launch-and-guide. Added matching rows to the Chapter 14 troubleshooting table.