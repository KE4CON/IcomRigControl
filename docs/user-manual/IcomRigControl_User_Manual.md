# IcomRigControl User Manual

*The complete guide to operating IcomRigControl — every window, every control, step by step.*

*Generated December 03, 2026 · Markdown is the living source of truth.*


---


# 1. Welcome to IcomRigControl

*What the program is, what it can do, the one rule that keeps you safe, and how to use this manual.*

> **In a nutshell** — IcomRigControl turns your computer into a full control head, logger, and remote for an Icom IC-7300, IC-7300MK2, or IC-705. It shows your frequency and a live band waterfall, reads your meters, logs your contacts, decodes CW and RTTY, and — once you deliberately set it up — transmits, beacons, and lets you operate from another room, a phone, or across the internet. Out of the box it only listens; nothing goes on the air until you choose to make it.


## What IcomRigControl Is

IcomRigControl is a desktop program that controls an Icom radio from your computer over a single USB cable. It replaces squinting at the radio's small screen with a large, clear display: your frequency in big digits, the mode, a live spectrum **waterfall** (a scrolling picture of activity across the band), and your meters all at once. It also does the things the radio alone cannot — keeping a permanent log of your contacts, decoding Morse and teleprinter signals, tracking your awards progress, and letting you operate the radio from somewhere else entirely.

It runs on Windows, macOS, Linux, and the Raspberry Pi, and it is free. Your contact log is stored on your own computer, so it keeps working no matter what other software is or isn't running.

> **A note on terms.** — This manual spells out every piece of jargon the first time it appears in a chapter. For example, **CI-V** (Computer-to-transceiver, version 5) is Icom's name for the language the computer and radio use to talk to each other over the USB cable. You will rarely need to think about it — IcomRigControl handles it — but when a term like this appears, its plain meaning is right there with it.


## The Three Radios It Controls

IcomRigControl supports exactly three radios, by design — only radios that can be properly tested against real hardware, so its control of them is trustworthy:

| Radio | Notes |
| --- | --- |
| Icom IC-7300 | The most common of the three; the original SDR-scope HF radio. |
| Icom IC-7300MK2 | Nearly identical to the IC-7300 for control purposes; it also offers two USB serial ports, handy when sharing with another program. |
| Icom IC-705 | The portable QRP radio; controlled the same way over its USB cable. |

All three share the same spectrum-scope hardware, so the headline waterfall display works on every one. If you own one of these, everything in this manual applies to you. Other Icom models are not supported.


## What It Can Do

Here is the whole feature set at a glance. Every one of these has its own chapter later; this is the map of what's ahead.

- **See and tune the band** — a big frequency readout, all the modes, and a live spectrum scope and waterfall you can click to tune.
- **Read every meter** — signal strength (S-meter), transmit power, **SWR** (Standing Wave Ratio, how well power is reaching the antenna), **ALC** (Automatic Level Control, a measure of drive), supply voltage, and current draw.
- **Transmit safely** — push-to-talk, a one-touch FT8 setup, remote power on/off, and a master Receive-Only switch — with a 10-minute identification reminder and an automatic high-SWR cut-out.
- **Log every contact** — a permanent local log, automatic callsign look-ups, contest modes, and a recording of each contact's audio.
- **Decode digital modes** — read CW (Morse) and RTTY (radioteletype) from the received audio, with automatic tuning aids, and transmit RTTY and CW from the keyboard.
- **Chase DX** — a DX cluster with a band map, click-to-tune spots, and 'new one!' highlighting against your own log; propagation data; and grey-line timing.
- **Work HF APRS** — receive and message on the High-Frequency (HF) Automatic Packet Reporting System (APRS), and beacon your own position.
- **Record the band** — a 'DVR' that lets you rewind and replay the last minute of audio and waterfall, and save each contact's audio.
- **Operate remotely** — from another computer over the network, from a phone or tablet browser, or hands-off on a schedule — with live audio both ways.
- **Track awards** — DX Century Club (DXCC) entities, grid squares, and Worked All States (WAS), drawn from your log.


## The Safety-First Promise

IcomRigControl can key your transmitter — it can put a real signal on the air. Two things are built in so that never happens by accident.

**First, the program does not transmit on its own.** From the moment you install it, everything that could transmit is off. It listens, shows the band, and lets you tune and log — but it will not beacon, will not connect as a sender, and will not key the radio until you deliberately press a transmit control you set up on purpose.

**Second, there is a master Receive-Only switch.** On the main screen, one toggle puts the whole program into receive-only. When it is on, a red banner reads **TRANSMIT INHIBITED — RECEIVE ONLY**, and nothing — not push-to-talk, not a beacon, not the keyer, not the remote, not the phone — can key the radio. Turn it on whenever you want to be certain you're only listening.

> **You are the licensed operator.** — When you do enable transmitting, legal operation is your responsibility: your callsign, identifying at least every ten minutes, your frequency privileges, and your local rules. IcomRigControl helps — it has an identification reminder and an SWR safety cut-out — but the responsibility is yours. When in doubt, flip Receive-Only on.

> _[Figure: The main dashboard at first launch (Demo mode), with the big green frequency readout, the spectrum waterfall, the meters panel, and the row of feature buttons across the bottom]_


## What You Need

To use IcomRigControl with a real radio you need one of the three supported radios, one USB cable, and a computer running Windows, macOS, Linux, or a Raspberry Pi. Connecting the radio — the cable, the radio's own menu settings, and picking the radio in the program — is covered start to finish in the separate **Installation Guide**. This manual assumes the radio is already connected (or that you are exploring in Demo mode, which needs no radio at all).

> **You can learn the whole program with no radio.** — IcomRigControl starts in **Demo mode**, which invents a frequency, meters, and a moving waterfall so you can click through every window safely. Nothing in Demo mode touches a real radio or goes on the air. It is the perfect way to follow along with this manual before your radio is connected.


## The Words This Manual Uses

To keep things clear, this manual uses one consistent name for each part of the program:

- The main screen you land on is the **dashboard**.
- A feature that opens in its own movable window (the logger, the keyer, the DX cluster, and so on) is a **window**, opened from a labeled **button** along the bottom of the dashboard.
- A **toggle** (or toggle button) is a button that stays pushed in when on and pops out when off — its label usually tells you its state, such as 'HRD Bridge: ON'.
- A **field** is a box you type into; a **dropdown** is a box you pick a value from.

When a control has an exact on-screen label, this manual prints it exactly, so 'click **Set Freq**' means the button that literally says Set Freq.


## How to Use This Manual

You can read straight through or jump to the chapter for the feature you want — each feature has its own chapter, and each one stands on its own. Every chapter opens with a short 'In a nutshell' summary, names every control exactly, tabulates the options, and ends with a **Troubleshooting** section matching common symptoms to fixes. At the back you'll find reference chapters: a full Settings reference, a combined Troubleshooting & FAQ, a Glossary, a keyboard/mouse reference, and where your files live.

Along the way you'll see four kinds of colored boxes:

> **IMPORTANT** — Something you must not skip — usually about safety, or a setting that has to be right.

> **NOTE** — A helpful clarification, or a plain-words explanation of a term.

> **TIP** — A shortcut or a better way once you're comfortable.

> **WARNING** — An action that can put a signal on the air, or otherwise have a real-world consequence.

Dashed boxes marked **SCREENSHOT** show where a picture of the screen will appear in the finished manual; each describes exactly what it shows, so you can follow along even before the images are added.

> **Who this manual is for.** — It assumes you're a licensed amateur who knows the basics of operating a radio, but it does **not** assume you know this program or anything about computers beyond clicking buttons and typing in boxes. Brand-new operators can read it front to back; experienced hams can jump straight to the chapter for the feature they want. Either way, nothing is left unexplained — if a button, field, or reading is on the screen, there's a plain-language explanation of it somewhere in here.

With the introductions done, the next chapter gives you a guided tour of the dashboard — naming every part of the main screen you'll use.


# 2. The Main Dashboard — A Guided Tour

*Every region and control on the main screen, named top to bottom, so the rest of the manual always makes sense.*

> **In a nutshell** — The dashboard is one tall, scrolling window. From the top: warning banners, a clock (with the day, date, and 10-minute ID timer), a frequency entry box, the big frequency/mode display with the mode buttons, FT8 Setup, and one-click band buttons, the spectrum scope, the transmit row (PTT, Power On/Off, Receive-Only), the meters panel, a logging row, an APRS beacon row, and finally a row of buttons that open every other feature. This chapter names each one.


## The Dashboard at a Glance

When IcomRigControl opens, you land on the **dashboard** — the main screen. It is a single window that scrolls top to bottom, so on a shorter display you may need to scroll to see the lower sections. Everything is laid out in the order you tend to use it: what's going on (banners and clock), where you are (frequency and scope), transmitting (PTT and power), how you're doing (meters), logging, beaconing, and then the doorways to every other feature.

> _[Figure: The full dashboard from top to bottom with each region labeled: banners, clock/ID row, frequency entry, frequency+mode display, spectrum scope, transmit row, meters panel, logging row, APRS beacon row, and the feature-button grid]_

> **The colors mean something.** — Across the dashboard, bright green numbers are live readings from the radio, blue text is secondary information, and gray text is a label or a quiet status message. Red always means transmit is blocked; orange means 'do something now' (identify).


## The Two Warning Banners

At the very top, two banners appear only when they're relevant — most of the time you see neither.

- **The red Receive-Only banner** reads **TRANSMIT INHIBITED — RECEIVE ONLY** (with a ⛔ symbol on each side). It appears whenever the master Receive-Only switch (down in the transmit row) is on, and it means nothing can key the radio. It is deliberately impossible to miss.
- **The orange identify banner** reads **📢 IDENTIFY YOUR STATION — 10-minute FCC ID is due** and carries an **Identified** button. It appears when the station-ID timer counts down to zero, reminding you to identify. Click **Identified** once you have, and it resets.


## The Clock and ID-Timer Row

Just below the banners is a row with the time on the left and the identification timer on the right.

| Control | What it shows / does |
| --- | --- |
| Local time (green) | Your computer's local **day, date, and time**, updating every second (for example `Wed 2026-12-03  14:32:07`), on a small readable panel whose colors come from the theme — so it stays legible even over a custom background. |
| UTC time (blue) | The same moment in Coordinated Universal Time (UTC) — the worldwide standard time hams log in. |
| The ⟳ button | Checks your computer's clock against internet time and reports how far off it is (e.g. 'PC clock is 0.4s behind'). |
| Sync status (gray) | The result of that last check. |
| ID countdown (gray) | The time left until the next identification reminder (shown only while the ID timer is on). |
| ID timer (toggle) | Turns the 10-minute identification reminder on or off. |

The clock and the ID timer have their own chapter later; here you only need to know where they live.


## The Status Line

A single gray line of text sits beneath the clock. It's the dashboard's quiet narrator — it shows the latest message about what just happened, such as a connection result, a saved setting, or a warning. Glance here when you want to know what the program just did.


## Entering a Frequency

Next is a box you can type a frequency into, with a **Set Freq** button beside it. It is forgiving about how you write the number, so you don't have to count zeros.

1. Click the box (it shows a faint example, `14.074 (MHz)`) and type the frequency you want. The easy way is **megahertz with a decimal point** — so 14.074 MHz is just `14.074`.
2. Click **Set Freq**. The radio jumps to that frequency and the big display updates.

> **You can type it several ways.** — A number **with a decimal point** is always read as megahertz, so `14.074`, `14.0740`, and `14.074000` all mean the same thing — trailing zeros no longer matter. A plain whole number still works too (it is tried as hertz, then kilohertz, then megahertz), so `14074000` and `14074` also land on 14.074 MHz. If what you type can't fall inside the selected radio's range, the program says so instead of tuning somewhere wrong. You can also just click the waterfall to tune, which is often easiest (see the scope chapter).


## The Frequency, Mode, and FT8 Area

The centerpiece is a black panel with your frequency in large green digits and the current **mode** below it in blue. Under those are the controls to change mode:

- **The mode buttons** — a row of buttons, one per available mode (such as USB, LSB, CW, FM, AM, and the data modes). Click one to switch the radio to that mode.
- **FT8 Setup** — a one-touch button that puts the radio into the right setup for FT8 (a popular weak-signal digital mode): it selects the USB-Data mode and a wide filter in one press. The actual FT8 decoding is still done by the separate WSJT-X program; this just gets the radio ready.
- **The band buttons** — a row of buttons under the mode buttons, one per amateur band, headed with the radio's name (for example **Bands — IC-705**). Click one to jump straight to the middle of that band. The list is radio-aware: the IC-7300 and IC-7300MK2 show HF through 6 meters, while the IC-705 also shows 2 meters and 70 centimeters, because it has that hardware.

> **FT8 Setup doesn't decode FT8.** — The **FT8 Setup** button only configures the radio (mode and filter). You still run WSJT-X to decode and transmit FT8, and you should set noise blanker, noise reduction, and automatic gain control off on the radio yourself, as the button's own tooltip reminds you.


## The Spectrum Scope

Below the frequency panel is the **spectrum scope**, labeled **Spectrum Scope (click to tune)**. A thin strip of blue frequency labels runs across the top, and beneath it a tall **waterfall** scrolls downward, painting signals as colored streaks so you can see activity across the band at a glance. Click anywhere on it to tune the radio there. The scope and waterfall have their own chapter.


## The Transmit Row (PTT, Power, Receive-Only)

A panel with a round indicator lamp and four controls handles transmitting and power:

| Control | What it does |
| --- | --- |
| Indicator lamp + 'PTT: …' | A colored dot and label showing whether the transmitter is keyed (push-to-talk active) right now. |
| Toggle PTT | Keys or unkeys the transmitter (push-to-talk). Respects Receive-Only. |
| Power On | Wakes the radio from CI-V standby. Works only if the radio is in standby, not fully off (see the transmit chapter). |
| Power Off | Powers the radio off over the control link. |
| Receive-Only (toggle) | The master switch. When on, it blocks ALL transmit and shows the red banner. Its label changes to show the state. |

> **Toggle PTT puts you on the air.** — The **Toggle PTT** button keys a real transmitter. It (and every other transmit path) obeys the **Receive-Only** switch — so if Receive-Only is on, PTT does nothing until you turn it off.


## The Meters Panel

A black panel shows six live readings in a tidy grid of big green numbers. Each has its own chapter section later; here is what each one is:

| Meter | What it reads |
| --- | --- |
| S-Meter | Received signal strength (how strong the station you're hearing is). |
| Power | Transmit power output, as a percentage of full. |
| SWR | Standing Wave Ratio while transmitting — how well power is reaching the antenna (lower is better; 1.0:1 is ideal). |
| ALC | Automatic Level Control — a measure of transmit drive; a rough guide to not over-driving. |
| Supply Voltage | The radio's DC supply voltage. |
| Current Draw | The current the radio is drawing, in amperes. |


## The Logging Row

Next is a small panel with an indicator lamp, a status label, and a button whose text reads **Start Activity Log** or **Stop Activity Log**. This controls the background **activity log** — a running CSV (comma-separated values) record of the radio's activity over time (frequency, mode, S-meter, power, SWR, and so on), saved to `Documents\IcomRigControl\Logs`. It is **not** your contact log (that is the QSO Logger) and **not** an audio recording (that is the Band DVR); the button was named 'Activity Log' to keep those three apart. The lamp is lit and the status shows the file name while it's running.


## The APRS Beacon Row

A panel for the position beacon shows the current beacon status in blue and gives you two controls: **Send Beacon** (transmit your position once) and an auto-beacon toggle (start or stop beaconing on a timer). Both obey Receive-Only. The APRS beacon has its own chapter; by default it is off and sends nothing until you set it up.


## The Feature Buttons

Finally, a grid of buttons opens every other feature in its own window. Each opens a non-modal window, meaning the dashboard stays visible and working beside it — so your meters, PTT, and the Receive-Only banner are always in view while you use another feature. Here is every button and the chapter that covers it:

| Button | Opens | Chapter |
| --- | --- | --- |
| Open Memory Editor | The bulk editor for the radio's memory channels | Memory Channels |
| QSO Logger | The contact logbook | The QSO Logger |
| Keyer | The CW keyer and voice-memory sender | The CW Keyer |
| DX Cluster | DX spots, band map, and posting | The DX Cluster |
| CW Decode | Live Morse decoding and Zero Beat | CW Decode & Zero Beat |
| RTTY Decode | Live teleprinter decode and keyboard transmit | RTTY Decode & Transmit |
| Phone / Tablet | The web remote for a phone or tablet browser | The Web Remote |
| Band DVR | Record and rewind the band | The Band DVR |
| Awards | DXCC, grids, and WAS progress | Awards Tracking |
| Propagation | Solar and band-condition data | Propagation |
| Scheduler | Timed and unattended actions | The Station Scheduler |
| Grey Line | Sunrise/sunset DX timing | Grey-Line DX Timing |
| Remote Audio | Live audio to/from the radio over the network | Remote Audio |
| HF APRS | The HF APRS receive/message station | The HF APRS Station |
| Settings | All program settings | The Settings Window |

> **You can open several at once.** — Because each feature opens in its own window and the dashboard keeps running, you can have, say, the DX Cluster, the QSO Logger, and the waterfall all open together and arrange them around your screen however suits you.


## Troubleshooting

- **"The numbers are all zero or not moving."** You're either in Demo mode without a radio, or not connected. Check the status line, and see the Getting Connected chapter.
- **"A button does nothing / a transmit control seems dead."** If the red **TRANSMIT INHIBITED** banner is showing, Receive-Only is on and all transmit is blocked — turn it off in the transmit row.
- **"I can't see the lower sections."** The dashboard scrolls; use the scroll bar or your mouse wheel to reach the meters, logging, beacon, and feature buttons.
- **"A feature window disappeared behind the dashboard."** It's still open — bring it back with your system's window switcher, or close and reopen it from its button.
- **"The frequency box didn't change the radio."** Type the frequency (megahertz with a decimal is easiest, e.g. `14.074`) and click **Set Freq**; confirm you're connected to a real radio, not in Demo mode, and that the frequency is one the selected radio can reach.

Now that every part of the dashboard has a name, the next chapter makes sure you're connected to your radio — or comfortable in Demo mode — before we start operating.


# 3. Getting Connected

*Making sure IcomRigControl is really talking to your radio — or exploring safely in Demo mode.*

> **In a nutshell** — IcomRigControl connects one of three ways, chosen in Settings: **Demo** (no radio, a safe simulator), **Serial** (a radio on this computer's USB), or **Remote** (a radio on another computer over the network). You'll know it's working when the big frequency readout shows your radio's real frequency and follows the dial. First-time cabling and setup are in the Installation Guide; this chapter is about confirming the connection and finding your way around it.


## The Three Connection Modes

How IcomRigControl reaches the radio is set once, in **Settings → Radio Connection**, by the **Connection Mode** dropdown. There are three choices:

| Mode | What it means | When to use it |
| --- | --- | --- |
| Demo | A built-in simulator — no radio, no cable. | Learning the program; following this manual before your radio is set up. |
| Serial | A radio connected to this computer by USB cable. | The normal case: your radio is plugged into this computer. |
| Remote | A radio on another computer, reached over the network. | Operating a radio that lives elsewhere (e.g. a Raspberry Pi at the antenna). |

> **This manual works the same in any mode.** — Every feature behaves identically whether the radio is local (Serial) or remote (Remote) — the program hides the difference. Demo mode behaves the same too, except the readings are invented and nothing goes on the air.


### Serial mode — a radio on this computer

**Serial** is the everyday case: your radio is plugged into this computer with a USB cable. In this mode you also tell IcomRigControl which **Serial Port** the radio appears on (a name like `COM3` on Windows or `/dev/tty.usbserial-XXXX` on a Mac) and which **Radio Model** you have (IC-7300, IC-7300MK2, or IC-705). The program then opens that port at startup and controls the radio directly. This is the mode to use whenever the radio and the computer are in the same place.


### Remote mode — a radio somewhere else

**Remote** is for operating a radio that lives on a *different* computer — classically a small Raspberry Pi sitting at the antenna, which you reach over your home network or a Virtual Private Network (VPN). In this mode you give IcomRigControl the server's **Remote Host** (its address), **Remote Port**, and a shared **Remote Auth Token** (a password), instead of a serial port. Everything you do then travels over the network to the radio. Setting up the server end is covered in the Installation Guide; once it's running, Remote mode operates exactly like a local radio, just with a little network delay.

> **Demo needs nothing; Serial needs a port; Remote needs an address.** — The three modes differ only in *what* IcomRigControl opens at startup: Demo opens nothing (it simulates), Serial opens a COM/tty port, and Remote opens a network connection. Everything above that — the dashboard, logging, the scope, the decoders — is identical.


## Exploring in Demo Mode

Out of the box, IcomRigControl is in **Demo** mode. It invents a frequency, meters, and a moving waterfall so you can click through every window and learn the layout with no radio attached. Nothing in Demo mode touches real hardware or transmits. It is the ideal companion while you read this manual.

If you just installed the program and haven't connected a radio yet, you're almost certainly in Demo mode right now — open a few feature windows and get comfortable. When you're ready for the real radio, the Installation Guide walks through the cable and settings, and the next section tells you how to confirm it's working.


### What Demo mode can and can't do

- **It does** show a believable frequency, moving meters, and a scrolling waterfall, and it lets you open and explore every window, change frequency and mode, and practice logging.
- **It doesn't** touch any real radio, read real signals, or put anything on the air — the numbers are invented and transmit is meaningless.
- **It's safe to leave in** while you learn — you cannot cause any real-world effect from Demo mode.

> **Keep Demo mode as a practice room.** — Even after your radio is set up, you can switch back to Demo any time (Settings → Connection Mode → Demo, then restart) to practice a feature or follow this manual without tying up the radio. Switch back to Serial or Remote when you want the real thing.


## How to Tell You're Connected

Once a real radio is set up (Serial or Remote) and you restart the program, it connects automatically — there is no 'Connect' button to press. You can tell it worked by four signs on the dashboard:

- **The frequency readout shows a real, sensible frequency** — your radio's actual frequency, not a made-up Demo value.
- **Turning the radio's tuning dial moves the on-screen number.** This proves the radio is reporting to the program.
- **The meters move** when signals come and go — the S-meter in particular.
- **The status line confirms it** — a message such as 'Connected'. If something is wrong, it reads 'Connection failed' instead.


## A Two-Way Control Test

To be completely sure control works both directions, do this quick test:

1. Turn the radio's dial by hand and watch the on-screen frequency follow it. That confirms radio → program.
2. On the dashboard, type a nearby frequency into the box in hertz (for example `14074000`) and click **Set Freq**. The radio should jump to it. That confirms program → radio.
3. If both work, you have full two-way control and you're ready to operate.

> **If the dial doesn't move the screen.** — If setting a frequency works but turning the dial doesn't update the screen, the radio's 'CI-V Transceive' menu setting is off. Turn it on at the radio (the Installation Guide's radio-menu chapter covers it). Everything else still works; you just won't see front-panel tuning reflected.


## Reading the Status Line

A single line of gray text near the top of the dashboard is your connection narrator — it reports what the program just did, including the result of connecting. Glance at it whenever you want to know the current state:

| Status shows | What it means | What to do |
| --- | --- | --- |
| Connected | The program reached the radio successfully. | Nothing — you're ready to operate. |
| Connection failed | It could not reach the radio (wrong port, radio off, wrong settings, or an unreachable remote server). | Work through the Troubleshooting list below. |
| A settings or action message | Confirmation of something you just did (saved a setting, started a feature). | Informational — no action needed. |

> **No news is good news on a steady connection.** — Once connected, the status line mostly stays quiet, updating only when something happens. The live proof you're connected is the frequency readout and moving meters, not a constant status message.


## Changing the Radio or Mode Needs a Restart

> **Restart after changing Radio Model or Connection Mode.** — IcomRigControl builds its link to the radio when it starts up. So if you change the **Radio Model** or the **Connection Mode** in Settings, you must fully close and reopen the program for the change to take effect. Clicking Save alone is not enough. (Changing most other settings takes effect right away — it's specifically the radio model and connection mode that need the restart.)


## Where First-Time Setup Lives

This manual assumes the radio is already connected. If it isn't yet, the separate **Installation Guide** covers every first-time step in detail: which USB cable and where it plugs in, the exact settings to change on the radio itself (its CI-V address, baud rate, and so on), picking your radio model and serial port in the program, and setting up remote/network operation. Come back here once the dashboard shows your radio's real frequency.


## Troubleshooting

- **"The frequency is a made-up number and the dial does nothing."** You're in Demo mode. Open **Settings → Radio Connection**, set **Connection Mode** to **Serial** (or **Remote**), choose your port, Save, and restart.
- **"The status line says Connection failed."** The program can't reach the radio. Confirm the right **Serial Port** and **Radio Model** are chosen, the radio is on, and (for a real radio) its CI-V settings match — see the Installation Guide.
- **"I changed the radio model but nothing changed."** Close and reopen the program; the model only takes effect on restart.
- **"It connected yesterday but not today."** On Windows a different USB socket can change the port name; reopen Settings, re-pick the port, Save, and restart. Using the same socket each time keeps it stable.
- **"Everything reads zero on a remote radio."** Confirm the remote server is running and the host, port, and token match — see the Installation Guide's network chapter.
- **"The frequency connects but the mode is wrong or won't change."** Confirm you picked the correct **Radio Model** — a mismatched model can misread the radio. Restart after changing it.
- **"On Linux/macOS it says permission denied opening the port."** Your user isn't allowed to open serial ports yet. Add yourself to the `dialout` group (Linux) and log out and back in — the Installation Guide's USB chapter has the exact command.
- **"I'm connected but there's a lag between the dial and the screen (Remote mode)."** A small delay is normal over a network; it isn't a fault. If it's severe, check your network/VPN — see the Installation Guide's Remote Audio and network chapters.

With the radio talking, the next chapter covers the most basic operating skill: tuning — setting your frequency and mode.


# 4. Tuning — Frequency, Modes, and FT8 Setup

*The three ways to set your frequency, how to change mode, and the one-touch FT8 preset.*

> **In a nutshell** — Tune four ways: click a **band button** to jump to the middle of a band, click on the waterfall, type a frequency and click **Set Freq**, or turn the radio's own dial. Typing is forgiving — `14.074` means 14.074 MHz, and trailing zeros don't matter. Change mode with the row of mode buttons (**LSB, USB, AM, CW, FM**). For FT8, press **FT8 Setup** once to put the radio in the right mode and filter — then run WSJT-X to actually decode.


## Four Ways to Tune

IcomRigControl gives you four ways to change frequency, and you can mix them freely:

- **Click a band button** — the fastest way to change bands. One click jumps you to the middle of a whole band (covered below).
- **Click the waterfall** — the quickest way to pounce on a signal you can see. Click it on the spectrum scope and the radio jumps there. Covered fully in the next chapter.
- **Type a frequency** — the way to go to an exact, known spot, using the entry box and **Set Freq**. Typing is forgiving about units (below).
- **Turn the radio's dial** — the old-fashioned way still works, and the on-screen display follows along.


## Typing a Frequency

The dashboard has a frequency entry box near the top, with a **Set Freq** button beside it. It is forgiving about how you write the number, so you never have to count zeros.

1. Click the box. It shows a faint example, `14.074 (MHz)`, to remind you of the easy format.
2. Type the frequency you want. The simplest way is **megahertz with a decimal point** — `14.074` for 14.074 MHz.
3. Click **Set Freq**. The radio tunes there instantly and the big display updates.

A number **with a decimal point** is always read as megahertz, so you can add or drop trailing zeros freely — these all mean the same frequency:

| You want | You can type any of these |
| --- | --- |
| 14.074 MHz (the 20-meter FT8 frequency) | `14.074`, `14.0740`, or `14074000` |
| 7.200 MHz (40-meter phone) | `7.2`, `7.200`, or `7200000` |
| 3.573 MHz (80-meter FT8) | `3.573` or `3573000` |
| 28.400 MHz (10-meter phone) | `28.4` or `28400000` |
| 146.520 MHz (2-meter calling — IC-705) | `146.52` or `146520000` |

> **How the box reads what you type.** — A number **with a decimal point** is megahertz (so `14.074` is 14.074 MHz). A **plain whole number** is tried as hertz first, then kilohertz, then megahertz, so both `14074000` and `14074` also reach 14.074 MHz. Because a decimal number is always megahertz, typing a VHF frequency like `146.52` on an HF-only IC-7300 is clearly **rejected with a message** instead of tuning somewhere wrong — the box only accepts a frequency the selected radio can actually reach. If typing ever feels fussy, just click the waterfall or a band button instead.


## One-Click Band Buttons

Under the mode buttons is a row of **band buttons**, headed with the selected radio's name (for example **Bands — IC-705**). Click any one and the radio jumps straight to the **center of that band** — a fast way to change bands without typing anything.

The list is **radio-aware**: it shows only the bands the chosen radio actually covers. The IC-7300 and IC-7300MK2 show HF through 6 meters; the **IC-705 additionally shows 2 meters and 70 centimeters**, because it has that hardware. The band edges follow the US (ARRL) amateur allocations.

| Band button | Approximate range | Jumps to (center) |
| --- | --- | --- |
| 160 m | 1.800–2.000 MHz | 1.900 MHz |
| 80 m | 3.500–4.000 MHz | 3.750 MHz |
| 60 m | channelized | 5.3570 MHz (the middle channel — a real, usable frequency, not the arithmetic midpoint) |
| 40 m | 7.000–7.300 MHz | 7.150 MHz |
| 30 m | 10.100–10.150 MHz | 10.125 MHz |
| 20 m | 14.000–14.350 MHz | 14.175 MHz |
| 17 m | 18.068–18.168 MHz | 18.118 MHz |
| 15 m | 21.000–21.450 MHz | 21.225 MHz |
| 12 m | 24.890–24.990 MHz | 24.940 MHz |
| 10 m | 28.000–29.700 MHz | 28.850 MHz |
| 6 m | 50.000–54.000 MHz | 52.000 MHz |
| 2 m (IC-705 only) | 144–148 MHz | 146.000 MHz |
| 70 cm (IC-705 only) | 420–450 MHz | 435.000 MHz |

> **A band button lands you in the band, not on a station.** — The band buttons drop you in the middle of the band so you can then tune around with the dial or the waterfall to find activity. They are about changing bands quickly, not landing on a specific calling frequency — for a known exact spot, type it into the frequency box instead.

> **Stay inside your privileges.** — The ranges above are the full band edges; your license class and country permit only part of each band, and phone/data/CW have their own sub-bands. A band button drops you at the band center regardless of your privileges, and IcomRigControl will send the radio wherever you tell it — getting the frequency and your privileges right is the operator's responsibility.


## The Big Frequency and Mode Display

The black centerpiece panel shows your current frequency in large green digits, with the current **mode** beneath it in blue. This is the authoritative 'where am I' readout — it always reflects what the radio is actually set to, whether you tuned by clicking, typing, or turning the dial.


### Which tuning method, and how precise

The four methods suit different needs:

- **A band button** is the broadest — it moves you to a whole new band in one click, landing in the middle of it. Best for changing bands quickly before you home in.
- **Typing + Set Freq** is exact — you land on the precise frequency you entered. Best when you know the frequency (a net, a calling frequency, a spot).
- **Clicking the waterfall** is fast and visual — you land near what you clicked. How fine each click is depends on the scope's span (a narrow span means each click is a very small step; see the next chapter). Great for pouncing on a signal you can see.
- **The radio's dial** gives you smooth, fine control for zeroing in, and the screen follows along. Ideal for the last little nudge onto a station.

> **Combine them.** — A common rhythm: click a band button to get onto the right band, click the waterfall to jump roughly onto a signal, then use the radio's dial to fine-tune — or type an exact frequency to go straight to a known spot. All four keep the big readout in sync.


## The Five Mode Buttons

Under the frequency display is a row of five mode buttons. Click one to switch the radio's mode:

| Button | Mode | Typically used for |
| --- | --- | --- |
| LSB | Lower Sideband | Voice on 160, 80, and 40 meters (below 10 MHz). |
| USB | Upper Sideband | Voice on 20 meters and up, and most data modes. |
| AM | Amplitude Modulation | AM voice and listening to broadcast-style signals. |
| CW | Continuous Wave (Morse) | Morse code operating. |
| FM | Frequency Modulation | FM voice, repeaters (especially on the IC-705's VHF/UHF). |

> **LSB below 10 MHz, USB above — the convention.** — By long-standing habit, hams use lower sideband (LSB) on the lower bands (160/80/40 m) and upper sideband (USB) on 20 m and higher. IcomRigControl doesn't force this — you can pick either — but the buttons make the usual choice one click away.


## Modes Beyond the Five Buttons

The radio supports a few more modes than the five quick buttons, and IcomRigControl reaches them where they're actually needed rather than cluttering the dashboard:

- **USB-D (USB Data)** — the data variant of USB used for FT8 and other sound-card digital modes. The **FT8 Setup** button selects it for you (see below).
- **CW-R (CW Reverse)** — the reverse-sideband variant of CW. The CW Decode window has a Reverse control for zero-beating on either sideband (see the CW Decode chapter).
- **RTTY and RTTY-R** — radioteletype and its reverse. These are handled in the RTTY Decode window, which has its own Reverse control (see the RTTY chapter).


## FT8 Setup

FT8 is a very popular weak-signal digital mode. Getting the radio ready for it normally means choosing the right data mode and opening up the filter — fiddly to do by hand each time. The **FT8 Setup** button, just below the mode buttons, does it in one press: it sets the radio to USB-Data with a wide filter, matching the radio's own FT8 preset.

1. Tune to an FT8 frequency (for example `14074000` on 20 meters).
2. Click **FT8 Setup**. The radio switches to USB-Data with a wide filter.
3. Switch to **WSJT-X** (the separate program that decodes and transmits FT8) to actually work the mode.

> **FT8 Setup prepares the radio; WSJT-X does the mode.** — The button only configures the radio. The decoding and transmitting of FT8 is done by WSJT-X. Also, as the button's tooltip notes, turn the radio's noise blanker, noise reduction, and automatic gain control (AGC) off yourself for best FT8 results — those aren't part of the one-touch preset.


## Watching the Radio Tune Itself

If someone (or something — a scheduled action, a click on a DX spot) changes the frequency, the big display follows along, because the radio continuously reports its state back to the program. Turning the front-panel dial updates the screen the same way. This is the 'CI-V Transceive' feature doing its job; if the screen ever stops following the dial, that radio setting has been turned off (see the Getting Connected chapter).


## Troubleshooting

- **"Set Freq didn't move the radio."** Make sure you typed a frequency the radio can reach (megahertz with a decimal is easiest, e.g. `14.074`), clicked **Set Freq**, and are connected to a real radio rather than in Demo mode.
- **"The radio won't go to a frequency I typed."** The radio only tunes within the bands it's built for; a frequency outside its range, or outside a band it can transmit on, may be refused or show as receive-only on the radio itself.
- **"A mode button didn't seem to change anything."** Watch the blue mode line under the frequency — it should change. On some bands the radio may constrain which modes are sensible.
- **"FT8 Setup didn't decode anything."** FT8 Setup only prepares the radio; you still need WSJT-X running to decode. Confirm the mode line now reads a USB-Data mode and that WSJT-X is set to the same radio.
- **"The display won't follow my dial."** Turn on 'CI-V Transceive' at the radio (Installation Guide). Setting frequency from the program still works regardless.
- **"I typed a frequency and it went to the wrong place (or was refused)."** Remember a number with a decimal point is read as megahertz (`14.074`), while a plain whole number is tried as hertz, then kilohertz, then megahertz. Don't use commas. If the frequency is outside the selected radio's range it's refused with a message rather than tuned. When in doubt, click a band button or the waterfall instead.
- **"The mode keeps changing back when I switch bands."** Some radios remember a preferred mode per band and apply it when you change frequency across a band edge; set the mode again after you land, and it will stick while you stay on that band.

The next chapter covers the most powerful way to tune and to see the whole band at once: the spectrum scope and waterfall.


# 5. The Spectrum Scope & Waterfall

*See the whole band at a glance, and tune by clicking the signal you want.*

> **In a nutshell** — The black panel labeled **Spectrum Scope (click to tune)** shows a live picture of activity across a slice of the band. Signals appear as bright vertical streaks; the brighter the streak, the stronger the signal. The blue numbers across the top are the frequencies. Click anywhere on it and the radio tunes straight to that spot — the fastest way to work a signal you can see.


## What the Scope Shows

The **spectrum scope** is the headline feature of these radios, and IcomRigControl shows it full-size. It is a real-time view of a slice of the band around your frequency: instead of hunting blindly with the dial, you can *see* where the signals are and go straight to them. The display has two parts stacked together — a thin strip of frequency labels along the top, and a tall **waterfall** beneath it.

The label just above it reads **Spectrum Scope (click to tune)**, which is also the one thing to remember about it: whatever you see, you can click to reach.

> _[Figure: The spectrum scope panel: the blue frequency-label strip across the top and the waterfall below it, with several signals showing as bright vertical streaks against the dark background]_


## The Frequency Axis

Across the top of the scope is a row of blue numbers, evenly spaced. These are the frequencies the scope is currently showing, from the low end on the left to the high end on the right, with your center frequency in the middle. They tell you, at a glance, what part of the band you're looking at — so when you see a streak sitting under a particular number, you know roughly where it is before you even click.

> **The span is set on the radio.** — How wide a slice the scope shows — the 'span' — is chosen on the radio itself (its own scope menu), and IcomRigControl displays whatever the radio is set to. A narrow span zooms in on a few kilohertz; a wide span shows a big stretch of the band. The frequency labels update to match whatever span the radio is using.


### Center frequency and span, in plain terms

Two ideas describe what the scope is showing: the **center frequency** (the middle of the display, normally your operating frequency) and the **span** (how many kilohertz wide the whole picture is). Together they decide what you see and how fine a click is:

- **A wide span** (say ±25 kHz or more) shows a lot of the band at once — great for surveying activity — but each click covers more frequency, so a click lands you approximately on a signal.
- **A narrow span** (a few kHz) zooms in — fewer signals shown, but each click is a very fine step, so you can place yourself precisely.
- **The center** follows your frequency, so as you tune, the whole display re-centers around where you are.


## Reading the Waterfall

The **waterfall** is the tall area below the labels. It works like a paper chart rolling off a machine: the newest moment is drawn at the top, and as time passes each line scrolls downward, so you're always looking at the last several seconds of the band with history flowing down the screen.

- **A vertical streak** is a signal holding steady on one frequency — the longer the streak, the longer that signal has been on.
- **Brightness means strength** — a bright, bold streak is a strong signal; a faint one is weak. The coloring adjusts automatically so both strong and weak signals stay visible.
- **A blank, dark column** is a quiet frequency — nobody there right now.
- **Where a streak sits left-to-right** tells you its frequency; line it up with the blue labels across the top.


### Recognizing what you're looking at

With a little practice the shapes on the waterfall tell you what *kind* of signal each one is, before you even listen:

| Looks like | Probably is |
| --- | --- |
| A thin streak that blinks on and off in short/long pulses | CW (Morse) — the dits and dahs show as breaks in the line. |
| Two closely-spaced parallel lines flickering | RTTY — the mark and space tones sit side by side. |
| Regular, evenly-spaced short blocks on a cycle | FT8 or another structured digital mode (transmit/receive periods). |
| A fuzzy, flickering band a couple of kHz wide | SSB voice — energy spread across the voice bandwidth. |
| A steady solid vertical line that doesn't blink | An unmodulated carrier (a tuning signal, a beacon, or interference). |
| A dark, empty column | A clear frequency — nobody there. |

> **The waterfall is a band-finder.** — Use the shapes to decide where to go: a row of evenly-spaced FT8 blocks tells you the digital watering hole is busy; scattered voice smears show an active phone band; a dead-dark scope says the band is closed. You can size up conditions in seconds without turning the dial.


## Click to Tune

This is the scope's most useful trick. See a signal you want to hear? Click it.

1. Find a streak on the waterfall you want to listen to.
2. Click directly on it (left-to-right position is what matters — that's the frequency).
3. The radio tunes to that frequency immediately, and the big frequency readout updates to match.

Click position maps across the displayed span: clicking at the far left tunes to the low end of what's shown, the middle tunes to your center frequency, and the far right tunes to the high end. Because the radio follows instantly, you can 'walk' across a busy band by clicking from streak to streak.

> **Click near the streak, then fine-tune.** — A click gets you right onto the signal in one move. If you land a little off, nudge with the radio's dial, or click again slightly left or right. On a narrow span each click is a very fine step; on a wide span each click moves you farther.


## Where the Picture Comes From

The waterfall isn't computed by your computer from audio — it's the **radio's own spectrum scope data**, sent over the control link and drawn on screen. That's why it shows the whole span (not just the one signal you're tuned to) and why it matches what you'd see on the radio's own screen. It also means the same live waterfall is available in the phone/tablet web remote and can be rewound in the Band DVR (both covered in their own chapters).


## Tips for Using It Well

- **Widen the span to survey, narrow it to work.** A wide span on the radio lets you scan a whole band for activity; a narrow span helps you place yourself precisely on a signal.
- **Watch for patterns.** Steady carriers, the dits-and-dahs of CW, the two-tone look of RTTY, and the structured blocks of FT8 all have recognizable shapes once you've watched a while.
- **Pair it with the DX Cluster.** When a spot comes in, you can often see the station appear on the waterfall and click straight onto it.
- **Use the Band DVR's rewind.** If something interesting scrolls past before you catch it, the Band DVR can replay recent waterfall history (see its chapter).

> **The scope only receives — it never transmits.** — Watching the waterfall and clicking to tune are receive-side actions; they change only what you're listening to. Nothing about the scope puts a signal on the air, so you can explore the band freely, even with Receive-Only on.


## A Note on Brightness and the Reference Level

How bright signals appear — and how much of the faint background 'grass' you see — depends partly on IcomRigControl's automatic coloring (which keeps both strong and weak signals visible) and partly on the radio's own scope **reference level** and sensitivity settings. If the whole waterfall looks washed out and bright, or so dark that you can't see weak signals, adjust the reference level on the radio's scope menu; IcomRigControl then draws whatever the radio sends. There's nothing to set for this inside IcomRigControl itself — the picture is the radio's, shown faithfully.


## Troubleshooting

- **"The waterfall is blank or frozen."** The radio's scope may not be running, or you may be between signals on a quiet band. On a real radio, make sure its scope is on; in Demo mode the waterfall is simulated and always moving.
- **"Clicking doesn't tune the radio."** Confirm you're connected to a real radio (not just watching a Demo waterfall), and that the red **TRANSMIT INHIBITED** banner isn't masking a connection problem. Clicking changes receive frequency only; it never transmits.
- **"My click landed on the wrong frequency."** On a wide span each click covers more frequency, so a small sideways error is bigger. Switch the radio to a narrower span for fine placement, or nudge with the dial after clicking.
- **"The frequency labels don't match where signals really are."** The labels follow the radio's span and center; if you just changed span on the radio, give it a moment to update, and re-check your center frequency.
- **"It's laggy over the network or on a phone."** The waterfall is live data over the link; a slow network adds delay. See the Remote Audio and Web Remote chapters for what to expect remotely.
- **"The whole band looks solid bright / all noise."** You may have a very strong local signal or high noise, or the radio's reference level/span is set wide. Adjust the scope's reference level and span on the radio; the display shows whatever the radio produces.
- **"I can't see weak signals next to a strong one."** Narrow the span on the radio to zoom in, which spreads the signals out and makes weak ones easier to spot and click.

The next chapter reads the other half of the dashboard's live data — the meters — and covers the SWR safety cut-out that protects your radio while transmitting.


# 6. The Meters and SWR Protection

*Reading the six live meters, and the automatic high-SWR cut-out that protects your radio.*

> **In a nutshell** — The meters panel shows six live readings: S-Meter (received signal strength), Power, SWR, and ALC (all about transmitting), plus Supply Voltage and Current Draw. The one to respect is **SWR** — if it's high while you transmit, power isn't reaching the antenna. Turn on **SWR protection** in Settings and the program will automatically stop transmitting if SWR crosses a limit you set, protecting your radio's finals.


## The Meters Panel

Below the transmit row, a black panel shows six readings in big green numbers, arranged in a grid. They update live from the radio. Three concern receiving and your power supply; three concern transmitting. Here is the whole panel at a glance:

| Meter | Shown as | Meaning |
| --- | --- | --- |
| S-Meter | e.g. 'S9' or 'S9+20' | How strong the station you're hearing is (receive). |
| Power | a percentage | Transmit power output, as a percentage of full. |
| SWR | e.g. '1.5:1' | Standing Wave Ratio while transmitting — how well power reaches the antenna. |
| ALC | a percentage | Automatic Level Control — a measure of transmit drive. |
| Supply Voltage | e.g. '13.8V' | The radio's DC supply voltage. |
| Current Draw | e.g. '2.0A' | The current the radio is drawing, in amperes. |

> _[Figure: The meters panel showing the six readings in a 2-by-3 grid of large green numbers: S-Meter, Power, SWR, ALC, Supply Voltage, and Current Draw]_


## S-Meter (Receive)

The **S-Meter** (signal-strength meter) shows how strong the station you're currently receiving is. Hams read it in 'S-units', where S9 is a strong signal and values like 'S9+20' mean 20 decibels stronger than S9. It only reads while receiving, and it responds to whatever you're tuned to — so it falls to the noise floor on a quiet frequency and jumps up when a signal arrives. It's the meter you watch most in day-to-day listening, and it pairs naturally with the waterfall: a bright streak there shows as a high S-meter reading here when you tune to it.

As a rough guide to what the readings mean when you give a signal report:

| S-meter reads | In words | You'd report |
| --- | --- | --- |
| S1–S3 | Weak — down near the noise. | Readability depends; e.g. `3 3` |
| S4–S6 | Moderate — easy copy. | `5 5` / `5 6` |
| S7–S9 | Strong. | `5 7` to `5 9` |
| S9+ (e.g. S9+20) | Very strong — well above S9. | `5 9` plus the 'plus' (e.g. '59 plus 20') |

> **The S-meter and your signal report.** — The signal-strength half of an RST report (the 'S' digit, 1–9) comes straight from what the S-meter shows. A reading of S9 is a '9'; readings above S9 are reported as '9 plus' (for example 'five nine plus twenty'). You enter the report you give in the QSO Logger's RST Sent box.


## Power, SWR, and ALC (Transmit)

These three come alive only while you're transmitting:

- **Power** — your transmit output as a percentage of the radio's full power. Useful for confirming you're putting out what you intend (for example, running reduced power on a mode that needs it).
- **SWR (Standing Wave Ratio)** — the single most important transmit meter. It measures how well your transmitted power is actually getting into the antenna. **1.0:1 is perfect**; up to about **1.5:1 is fine**; **above roughly 2:1 to 3:1** means a lot of power is being reflected back instead of radiated, which stresses the radio. A sudden high SWR usually means an antenna problem (a bad connection, the wrong band, a fault).
- **ALC (Automatic Level Control)** — a rough measure of how hard you're driving the transmitter. On digital modes especially, you generally want ALC low; high ALC can mean you're over-driving and distorting your signal.

> **Reading Power and ALC together.** — On voice, aim for the power you intend with ALC just flickering — that's clean drive. On digital modes (FT8, RTTY) keep ALC near zero and set your level with the computer's audio output, not by pushing drive; low ALC there is correct, not a problem. If power is low and ALC is pinned, you're over-driving — back off the audio/mic gain.

> **Watch SWR before you lean on the transmitter.** — If SWR reads high the instant you key up, stop and check your antenna and band before transmitting at full power — high SWR is the classic way to stress or damage a radio's output stage. The next section sets up an automatic guard so you don't have to catch it by eye every time.


## Supply Voltage and Current Draw

The bottom two readings watch your power supply. **Supply Voltage** should sit near 13.8 volts for a typical station supply; if it sags badly on transmit, your supply or wiring may be undersized. **Current Draw** shows how much current the radio is pulling — low on receive, rising on transmit in step with your power. Together they're a quick health check on the DC side of the station, handy for spotting a weak battery (especially on a portable IC-705) or an overloaded supply.


## SWR Protection (the Rig-Saver)

IcomRigControl can watch the SWR for you and automatically cut transmit if it crosses a limit — a 'rig-saver' that protects the radio's output transistors (the 'finals') from a bad antenna match. It's off by default; you turn it on in Settings and choose the limit.


## Turning On SWR Protection

1. Open **Settings** (the Settings button on the dashboard).
2. In the **Radio Connection** section, find **SWR protection (rig-saver)**.
3. Click the **Auto-inhibit TX above** toggle to turn the guard on.
4. Set the number beside it — the SWR limit — to your chosen threshold. The default is **3.0**, read as '3.0:1 SWR'.
5. Click **Save Settings**.

> _[Figure: The Settings window SWR protection row: the 'Auto-inhibit TX above' toggle on, a number box set to 3.0, and the ':1 SWR' label beside it]_

> **Choosing a threshold.** — 3.0 is a sensible, forgiving default. Set it lower (say 2.0) to be more protective, or a little higher if you knowingly run an antenna that sits above 2:1. The guard only acts while you're actually transmitting and the SWR meets or exceeds your limit.


## What Happens When It Trips

If the SWR reaches your limit while you're transmitting, the guard does two things at once, immediately:

- **It unkeys the transmitter** — stops transmitting right away to protect the radio.
- **It engages Receive-Only** — the master TX-Inhibit turns on (the red **TRANSMIT INHIBITED — RECEIVE ONLY** banner appears), so nothing can key up again until you've dealt with the problem. The status line tells you the guard tripped.

This is deliberate: after a high-SWR event you should *fix the cause* (check the antenna, the connector, the band) before transmitting again. Once you've sorted it, turn the **Receive-Only** switch back off to re-enable transmit.

> **A trip means something is wrong — don't just override it.** — When the rig-saver trips, treat it as a real warning, not a nuisance. Clearing Receive-Only and keying straight back up into the same high SWR is exactly what the guard is trying to prevent. Find and fix the antenna problem first.


## Watching Power on Battery (Especially the IC-705)

The Supply Voltage and Current Draw readings are most useful when you're running from a battery — classic for the portable IC-705. A healthy 12-volt battery sits around 12.6–13.8 V at rest; under transmit it will sag, and how far it sags tells you how the battery and wiring are holding up. If the voltage dips sharply on transmit or drops toward ~11 V, the battery is getting low or the wiring is undersized, and the radio may cut its power output to protect itself.

> **A quick field health check.** — On battery power, glance at Supply Voltage between transmissions (rested voltage) and during a transmission (loaded voltage). A small dip is normal; a big dip means a tired battery or thin/long power leads. Current Draw rising with your power setting confirms the radio is actually drawing what you'd expect.


## Troubleshooting

- **"The transmit meters (Power/SWR/ALC) read zero."** They only read while you're actually transmitting. On receive they sit at zero — that's normal.
- **"SWR protection never trips even with a bad antenna."** Confirm the **Auto-inhibit TX above** toggle is on and you clicked **Save Settings**, and that your threshold isn't set higher than the SWR you're seeing.
- **"It tripped and now I can't transmit at all."** That's the guard holding transmit off via Receive-Only. Fix the antenna issue, then turn the **Receive-Only** switch off on the dashboard.
- **"Supply voltage sags a lot on transmit."** Your power supply or DC wiring may be undersized for the current the radio draws at full power — check the Current Draw reading against your supply's rating.
- **"The S-meter seems stuck."** It follows what you're tuned to; on a dead-quiet frequency it rests at the noise floor. Tune to a known signal (or watch the waterfall) to confirm it responds.

The next chapter covers transmitting itself — push-to-talk, powering the radio on and off remotely, and the master Receive-Only switch that all of this safety depends on.


# 7. Transmitting Safely — PTT, Power, and Receive-Only

*Keying the transmitter, powering the radio on and off, and the master switch that blocks all transmit.*

> **In a nutshell** — The transmit row on the dashboard has a PTT indicator, a **Toggle PTT** button, **Power On** / **Power Off**, and the master **Receive-Only** switch. Receive-Only is your safety switch: turn it on and nothing in the program can key the radio, and a red **TRANSMIT INHIBITED — RECEIVE ONLY** banner appears. Leave it on whenever you just want to listen, or when another program is doing the transmitting.


## The Transmit Row

One panel on the dashboard gathers everything that can put you on the air, plus powering the radio. From left to right it has: a round **indicator lamp** with a **PTT:** label, the **Toggle PTT** button, **Power On**, **Power Off**, and the **Receive-Only** toggle. This chapter covers each, and the safety discipline that ties them together.

> _[Figure: The dashboard transmit row: the PTT indicator lamp and 'PTT:' label, then the Toggle PTT, Power On, Power Off buttons, and the Receive-Only toggle]_


## The PTT Indicator and Toggle PTT

**PTT** stands for **push-to-talk** — keying the transmitter so it goes on the air. The round lamp and the **PTT:** label show your current state at a glance: dark/again when receiving, lit when the transmitter is keyed.

The **Toggle PTT** button keys and unkeys the transmitter. Click it once to key (go to transmit); click again to unkey (return to receive). It is a toggle, not a hold-down button — so you are responsible for unkeying when you're done.

> **Toggle PTT puts a real signal on the air.** — This keys your actual transmitter. Make sure you are on a frequency and mode you intend, your antenna is connected, and you are ready to transmit before you click it. And remember it toggles — click it again to stop transmitting.

> **How IcomRigControl keys the radio.** — Keying is sent over the control link (the CI-V command the radio uses for transmit), so you do not need any extra wiring or a separate push-to-talk cable for the program to key the rig. Every transmit path in the program — PTT, the keyer, a beacon, the remote — keys this same way and obeys the Receive-Only switch below.


## The Master Receive-Only Switch

The **Receive-Only** toggle (also called TX-Inhibit) is the single most important safety control in the program. When it is **on**, the whole program is locked to receive — nothing can key the radio. You'll know it's on three ways: the button reads **RX ONLY (transmit blocked)**, a big red **TRANSMIT INHIBITED — RECEIVE ONLY** banner sits across the top of the dashboard, and the status bar shows transmit disabled. When it is off, the button reads **TX Inhibit: OFF** and normal transmitting is allowed.

1. To lock out all transmit: click the toggle so it reads **RX ONLY (transmit blocked)** and the red banner appears.
2. To allow transmitting again: click it so it reads **TX Inhibit: OFF** and the red banner disappears.

> _[Figure: The red 'TRANSMIT INHIBITED — RECEIVE ONLY' banner across the top of the dashboard, with the Receive-Only toggle reading 'RX ONLY (transmit blocked)']_

> **Your setting is remembered.** — Receive-Only stays as you left it between sessions. If you closed the program with it on, it comes back on — a deliberate safety choice. If you ever find you 'can't transmit,' this is the first thing to check (see Troubleshooting).


## What Receive-Only Blocks (and Doesn't)

When Receive-Only is on, it blocks **every** way the program could key the radio:

- **Toggle PTT** — does nothing.
- **The APRS beacon** — Send Beacon and auto-beacon are blocked.
- **The CW keyer** — sending CW macros is blocked.
- **Voice-memory playback** — blocked.
- **RTTY transmit** — blocked.
- **Remote-audio transmit** and the **phone 'Hold to Talk'** — blocked.
- **The scheduler's beacon/transmit actions** — blocked.

What it never blocks is anything that makes you *safer*: un-keying and stopping are always allowed, so turning on Receive-Only while you happen to be transmitting simply drops you back to receive. Tuning, reading meters, logging, and every receive feature keep working normally — you lose only the ability to transmit.

> **Use it to share the radio.** — Receive-Only is also how you let another program (for example a digital-mode or APRS program) own transmit while IcomRigControl watches and logs. Turn it on, and IcomRigControl can't cross-key the other program. This is covered in the Installation Guide's 'Running Two Programs on One Radio' chapter.


## Power On and Power Off

The **Power Off** and **Power On** buttons turn the radio off and on over the control link — handy for a remote or unattended station.

- **Power Off** turns the radio off (it sends the radio's power-off command). This always works while you are connected.
- **Power On** wakes the radio back up. Because the radio has to be listening to hear the wake-up, Power On only works when the radio is in a low-power **standby** — not when it is fully switched off (see the limits below).

> _[Figure: The Power On and Power Off buttons in the transmit row, with the tooltip explaining Power On wakes the radio from CI-V standby]_


## The Limits of Remote Power

> **Power On can only wake a radio that's in standby.** — Powering the radio ON over the link works only if the radio was left in a low-power standby with its control brain still awake. It cannot power on a radio that is fully switched off at the front panel, unplugged, or whose USB connection has dropped. This is the same limitation Icom's own remote software has — it's physics, not a shortcoming of IcomRigControl.

There is also one setting on the radio that makes remote power-on possible at all. In the radio's own menu, the **Power OFF Setting (for Remote Control)** must be set to allow **Standby** (often shown as 'Standby/Shutdown') rather than 'Shutdown only'. With that set, a remote Power Off leaves the radio in standby, so a later Power On can wake it. The Installation Guide's radio-menu chapter walks through this.

> **For an unattended or remote station.** — If you operate the radio remotely, leave it in standby (not fully off) when you step away, and set the radio's remote power-off menu to allow Standby. Then you can power it down and back up from your operating position or the Scheduler.


## Everyday Safe-Operating Habits

- **Glance at the top of the dashboard before transmitting.** No red banner means transmit is allowed; a red banner means you're locked to receive.
- **Turn on Receive-Only while setting up** — a new antenna, a new band, or testing — so nothing goes out before you're ready.
- **Confirm frequency and mode first.** Transmitting on the wrong frequency or out of band is the operator's responsibility.
- **Identify at least every ten minutes** — use the ID timer (next chapter) so you don't forget.
- **Let the SWR guard protect you** — enable it (previous chapter) so a bad antenna match cuts transmit automatically.


## Every Way the Program Can Transmit

It's worth knowing all the ways IcomRigControl can key the radio, because every one of them obeys the Receive-Only switch. If Receive-Only is on, none of these can go on the air:

| Transmit path | What it does | Where it's covered |
| --- | --- | --- |
| Toggle PTT | Keys the transmitter directly. | This chapter |
| The CW keyer | Sends CW macros / voice memories. | The CW Keyer |
| RTTY transmit | Sends typed RTTY. | RTTY Decode & Transmit |
| The APRS beacon | Beacons your position / messages. | The APRS Beacon; HF APRS |
| Remote audio / phone Talk | Your voice over the network or phone. | Remote Audio; The Web Remote |
| The Scheduler | A timed beacon or transmit action. | The Station Scheduler |

> **One switch covers them all.** — You don't have to disable each feature individually to be sure you're off the air — the single Receive-Only switch blocks every path at once. That's what makes it a trustworthy master safety control.


## Troubleshooting

- **"Nothing I do will transmit — PTT, beacon, keyer, all dead."** Receive-Only is on. Look for the red **TRANSMIT INHIBITED — RECEIVE ONLY** banner and click the toggle so it reads **TX Inhibit: OFF**.
- **"I can't transmit and I didn't turn Receive-Only on."** It may have tripped automatically — the SWR guard engages Receive-Only after a high-SWR event (previous chapter). Fix the antenna issue, then turn Receive-Only off.
- **"The radio won't Power On from the program."** It must have been in standby (not fully off), and the radio's remote power-off menu must allow Standby. A fully-off or unplugged radio cannot be woken.
- **"I keyed with Toggle PTT and it stayed transmitting."** Toggle PTT latches — click it again to unkey. (Turning on Receive-Only also drops you back to receive immediately.)
- **"The PTT lamp shows transmit but no power is going out."** Check that you're not in Receive-Only, that the mode and audio source are right for what you're sending, and your antenna/SWR.

The next chapter covers the dashboard clock and the 10-minute identification timer that keeps your operating legal.


# 8. The Station Clock & FCC 10-Minute ID Timer

*Local and UTC time, a one-click internet time check, and a reminder to identify your station.*

> **In a nutshell** — The top of the dashboard shows your **local day, date, and time** (green) and the **UTC** time (blue) on a small readable panel, with a **⟳** button to check your computer's clock against internet time. The **ID timer** toggle starts a 10-minute countdown; when it reaches zero, an orange banner reminds you to identify your station, and you click **Identified** to reset it. It helps you meet the FCC's requirement to identify at least every ten minutes.


## The Clock Row

Across the top of the dashboard, just below any warning banners, is the clock row. On the left it shows the time (local and UTC) with a time-check button; on the right it shows the identification timer and its on/off toggle. Both are always visible while you operate.

> _[Figure: The dashboard clock row: the green local day/date/time and blue UTC time together on their readable panel, the ⟳ time-check button and its status, and on the right the ID countdown and the 'ID timer' toggle]_


## Local Time and UTC

Two clocks tick once a second:

- **Local time** (in green) — your computer's local time, in your own time zone, now shown as the **day of the week, the date, and the time** together (for example `Wed 2026-12-03  14:32:07`). The date is there so a screenshot or a log note always carries the full day, not just the clock time.
- **UTC** (in blue, labeled 'UTC') — Coordinated Universal Time, the single worldwide standard time. Hams log contacts in UTC so that everyone, everywhere, records the same moment regardless of time zone.

> **The clock sits on its own readable panel.** — The day/date/time and the UTC time are drawn on a small built-in panel whose colors come from your chosen theme — not from the page background. This is deliberate: if you set a custom Light-mode background color (see the Appearance settings), the clock stays easy to read against its own panel rather than fading into whatever background shade you picked. The **⟳** sync button and its status message sit just outside that panel.

> **Why UTC?** — Coordinated Universal Time (UTC) is the same all over the world — it doesn't shift with time zones or daylight saving. Logging in UTC means your log matches the other station's log and the awards databases. The QSO Logger records times in UTC automatically; this display just keeps it in front of you.


## Checking Your PC Clock Against Internet Time

An accurate clock matters for digital modes (FT8 in particular needs your clock within about a second) and for correct log times. The small **⟳** button next to the clock checks how far off your computer's clock is from internet time.

1. Click the **⟳** button.
2. IcomRigControl asks an internet time server for the exact time and compares it to your computer's clock.
3. The result appears next to it — for example 'PC clock is 0.4s behind' — so you know whether your clock is good enough.

> **It checks, it doesn't change your clock.** — The ⟳ button only *reports* the difference; it does not set your computer's clock. If it shows your clock is off by more than about a second, fix it in your operating system's date/time settings (turn on 'set time automatically', or sync manually). The check needs internet access; with none, it simply reports that it couldn't reach a time server.

> **For FT8 and other digital modes.** — Weak-signal digital modes decode by precise timing, so keep your clock within a second. A quick ⟳ check before a digital session confirms you're good; if not, enable automatic time sync in your operating system.


### Keeping your clock accurate

The surest fix is to let your operating system keep the clock set automatically from the internet. Here's where that lives:

| System | Turn on automatic time |
| --- | --- |
| Windows | **Settings → Time & language → Date & time** → turn on **Set time automatically**, then click **Sync now**. |
| macOS | **System Settings → General → Date & Time** → turn on **Set time and date automatically**. |
| Linux / Raspberry Pi | Time is usually synced automatically; if not, enable NTP (for example `sudo timedatectl set-ntp true`). |

> **How far off is too far?** — For voice and CW, a few seconds doesn't matter. For FT8 and other timed digital modes, aim to stay within about **one second** — beyond that, decoding falls off quickly. The ⟳ check tells you where you stand; automatic sync keeps you there.


## Time Zones, UTC, and Daylight Saving

The two clocks can look confusing until you remember what each is for. **Local time** is your wall-clock time — it shifts with your time zone and with daylight saving. **UTC** never shifts: it is the same instant worldwide, all year round. That's exactly why hams log in UTC — it sidesteps every time-zone and daylight-saving mix-up, so your log lines up with the other station's and with the awards databases.

> **If your times look an hour or several hours off.** — That's almost always a **time-zone or daylight-saving** setting on the computer, or confusing local time with UTC — not a bug. Confirm your computer's time zone is set correctly (automatic time, above, usually gets the zone right too). Remember the QSO Logger records contact times in **UTC**, which will differ from your local clock by your zone's offset.


## The 10-Minute ID Timer

Amateur rules require you to identify your station (give your callsign) at least every ten minutes during a contact and at the end. It's easy to lose track of time in a long rag-chew or net, so IcomRigControl offers a countdown reminder.

When the **ID timer** is on, a countdown appears next to the toggle, ticking down from ten minutes. It doesn't transmit anything or identify for you — it simply reminds you when it's time to say your call.


## Turning the ID Timer On

1. Find the **ID timer** toggle at the top-right of the dashboard.
2. Click it so it's on. A countdown (minutes and seconds) appears beside it and begins counting down from 10:00.
3. Click it again to turn the reminder off.

> **Ten minutes is the default.** — The reminder is set to ten minutes to match the identification rule. Your on/off choice is remembered between sessions, so if you like the reminder it's there every time you start up.


## The 'Identify Now' Banner

When the countdown reaches zero, IcomRigControl makes it impossible to miss: an orange banner appears across the dashboard reading **📢 IDENTIFY YOUR STATION — 10-minute FCC ID is due**, with an **Identified** button.

1. When the orange banner appears, **give your callsign on the air** (by voice, CW, or however you're operating).
2. Click **Identified**. The banner clears and the countdown restarts for another ten minutes.

> _[Figure: The orange 'IDENTIFY YOUR STATION — 10-minute FCC ID is due' banner with the Identified button]_

> **The banner stays until you acknowledge it.** — The reminder latches on when it's due — it won't quietly disappear. It stays until you click **Identified**, so a glance at the dashboard always tells you whether you still owe an identification. Clicking Identified is your 'done, restart the clock' step; it does not transmit your call for you.


## Why This Matters

In the United States, FCC rule §97.119 requires you to transmit your station identification at least once every ten minutes during a communication, and at its end. Other countries have equivalent rules. Identifying is a basic, legally-required courtesy that lets others know who is on frequency. The timer is a safety net so a long conversation or a busy net never causes you to drift past the ten-minute mark by accident — but the responsibility to actually identify is always yours.


## Troubleshooting

- **"The countdown isn't showing."** The ID timer is off. Click the **ID timer** toggle so it's on; the countdown appears beside it.
- **"The orange banner won't go away."** That's by design — it stays until you click **Identified**. Give your call on the air, then click Identified to clear it and restart the ten minutes.
- **"The ⟳ time check says it couldn't reach a server."** The check needs internet access and an open path to a time server. On a network that blocks it, the check simply reports failure; your clock is unaffected. Set your clock via your operating system instead.
- **"My logged times look an hour off."** That's usually a time-zone or daylight-saving issue on your computer, or confusing local time with UTC. Logs are kept in UTC; confirm your computer's time zone is set correctly.
- **"Does clicking Identified transmit my callsign?"** No. It only resets the reminder. You still identify on the air yourself.
- **"The ⟳ check says my clock is several seconds off and won't fix."** The button only reports the offset. Fix the clock in your operating system (turn on automatic time, shown above) — then re-check. If auto-sync is on but the clock is still off, your firewall or network may be blocking the time service; allow it, or set the time manually.
- **"My digital-mode decodes dropped off suddenly."** A drifting clock is a common cause. Run a ⟳ check; if you're more than about a second off, re-sync. A battery-backed real-time clock can drift on a Raspberry Pi that's been offline, so let it sync after it comes back online.
- **"I set the ID timer but there's no banner after ten minutes."** Confirm the toggle is actually on (the countdown should be visible and decreasing). If the countdown is running, the orange banner appears the moment it reaches zero and stays until you click Identified.

That completes the everyday operating controls. The next part of the manual moves into logging — starting with the QSO Logger, where your contacts are recorded.


# 9. The QSO Logger

*Recording every contact you make — the fields, automatic look-ups, contest mode, per-contact audio, and exporting.*

> **In a nutshell** — Open the **QSO Logger**, type the other station's **Callsign** (click **Lookup** to auto-fill their name and grid), add the signal reports, and click **Log QSO**. The frequency, band, mode, and time are filled in from the radio automatically. Every contact is saved permanently on your computer; you can **Export ADIF**, **Import ADIF** (pull in a log from another program), or **Upload Log** to Logbook of the World anytime. A **Contest Mode** adds exchange fields and live scoring for nine built-in contests — Field Day, RTTY Roundup, 10-Meter, VHF, Winter Field Day, International DX, the Illinois QSO Party, CQ WW DX, and CQ WPX — with a **View official rules** link beside each. Your own state and section are set once in **Settings → My Station** and pre-filled for you.


## What the Logger Is

A **QSO** (the old telegraph code for 'I am in contact with…') is a two-way contact with another station. The **QSO Logger** is IcomRigControl's logbook: it records each contact with the callsign, time, frequency, band, mode, signal reports, and any extra details you add, and keeps a running, permanent list. From here you can also send your contacts on to Logbook of the World and export them to a standard file other programs can read.

The logger is tied to the live radio, so the things that change contact-to-contact — your frequency, band, mode, and the time — are captured for you; you only type what the computer can't know, like the other operator's callsign and the reports you exchanged.


## Your Log Is the Backup of Record

> **Every contact is saved locally, no matter what.** — IcomRigControl's own log is the reliable record of every QSO, kept on your computer independently of Ham Radio Deluxe, Logbook of the World, N1MM, or any other program. If one of those is closed, missing, or unreachable, your contact is still logged here — nothing is ever lost because an external program wasn't available. Uploading to LoTW and writing to HRD are one-way bonuses layered on top of this local log; they are never something the log depends on.


## Opening the Logger

On the dashboard, click the **QSO Logger** button. A window titled **QSO Logger** opens. It stays open alongside the dashboard, so you can watch your meters and the waterfall while you log. It has three parts, top to bottom: the **entry form** (where you enter a contact), the **logged-contacts table** (everything you've logged this session), and a **count** of how many you've logged.

> _[Figure: The QSO Logger window: the entry form at the top (Callsign, Lookup, RST fields, Name, Grid, State, Notes, Log QSO), the Logbook of the World buttons, and the logged-contacts table below]_


## A Tour of the Entry Form

The entry form is a row of boxes you fill in for the station you're working. Each box shows a faint hint of what goes in it. Here is every field and what to put in it:

| Field | What to enter | Notes |
| --- | --- | --- |
| Callsign | The callsign of the station you worked. | The one thing you must enter. The **Lookup** button beside it fills in details for you. |
| RST Sent | The signal report you gave them. | RST = Readability, Strength, Tone — e.g. `59` for voice, `599` for CW/digital. |
| RST Rcvd | The signal report they gave you. | Same format as RST Sent. |
| Name | The other operator's name. | Filled automatically by Lookup when available. |
| Grid | Their Maidenhead grid square. | e.g. `FN31`. Filled by Lookup when available; used for awards. |
| St | Their US state, two letters. | e.g. `CT`. Used for the Worked All States award; leave blank for non-US. |
| Notes | Anything else you want to remember. | Free text — rig, antenna, weather, a comment about the QSO. |

> **RST in plain words.** — **RST** is the standard signal report: **R**eadability (1–5), **S**trength (1–9), and **T**one (1–9, used on CW/digital only). On voice you give two digits (readability + strength), like `59` ('five nine'); on CW and digital you give three, like `599`. A perfect report is `59` or `599`.


## What's Filled In for You Automatically

You do not type the frequency, band, mode, or time — IcomRigControl reads them from the live radio and the clock at the moment you log, so they're always correct and in the right format:

- **Frequency** — taken from the radio's current frequency.
- **Band** — worked out from the frequency (for example 14.074 MHz → 20M).
- **Mode** — the radio's current mode (USB, CW, FM, and so on).
- **Time** — the moment you click Log QSO, recorded in **UTC** (the worldwide standard time).

> **Log at the time of the contact.** — Because the time, frequency, mode, and band are captured when you click **Log QSO**, log each contact at the time you make it, while the radio is still on that frequency and mode. If you log later after moving the dial, those automatic fields will reflect where the radio is *now*, not where you were during the contact.


## Logging a Contact, Step by Step

1. In the **Callsign** box, type the station's callsign.
2. Optionally click **Lookup** to fill in the **Name** and **Grid** from an online directory (see the next section).
3. Enter **RST Sent** (the report you gave) and **RST Rcvd** (the report you got).
4. Add any of **Name**, **Grid**, **St**, or **Notes** you want to record.
5. Click **Log QSO**. The contact is saved — with the frequency, band, mode, and UTC time filled in automatically — and it appears at the top of the logged-contacts table. The status line confirms it, and the entry boxes clear for the next contact.

The green status line next to the buttons reports what happened (for example that the contact was logged), and the count at the bottom ticks up.


## Looking Up a Callsign

The **Lookup** button next to the Callsign box fetches the other operator's details — typically their name and grid square — from an online callsign directory and fills those fields in for you, so you don't have to ask for or type them. The small status line beside it shows what happened ('found', 'not found', and so on).

Which directory it uses, and setting up an account where one is needed, is covered in the next chapter, 'Callsign Lookup.' If lookup is turned off or a call isn't found, nothing breaks — you just type the details yourself, and logging works exactly the same.

> **Lookup never blocks logging.** — A lookup that fails — no internet, no account, an unlisted call — never stops you logging the contact. Fill in what you know and click Log QSO; the lookup is only a convenience.


## Contest Mode

During a contest you exchange and log extra information, and you want a running score. **Contest Mode** adds those fields and a live score to the logger. It lives in the **Contesting (optional)** box at the bottom of the window, collapsed by default so the logger reads as a plain logbook until you opt in.

1. In the **Contesting (optional)** box, click the toggle so it reads **Contest Mode: ON**. The contest picker, the exchange fields, a **View official rules** button, and a live score line appear.
2. Pick your contest from the dropdown (the nine built-in contests are listed in the next section).
3. Log contacts as usual; the exchange fields, duplicate check, and score follow the selected contest's rules.
4. Turn the toggle back to **Contest Mode: OFF** for ordinary operating.

> **For a serious contest, use N1MM+.** — IcomRigControl's built-in contesting suits casual, club, and EMCOMM-style events. For a serious, all-out contest effort, **N1MM+** (free) is the mature choice — and if you turn on **Settings → N1MM Receive**, the contacts you make in N1MM+ are mirrored straight into this log, so IcomRigControl stays your backup of record either way.


## The Contests You Can Log

Nine contests are built in, grouped roughly from the most casual to the two biggest DX contests. Pick the one you're entering from the dropdown. Each one's exact rules — exchange, points, and multipliers — were taken from the official source, and a **View official rules** button opens that source so you can confirm the current year's rules (they do change).

| Contest | What you exchange | Scoring in short |
| --- | --- | --- |
| ARRL Field Day | Class + ARRL/RAC Section (e.g. `3A IL`) | Phone 1 pt, CW/digital 2 pts; final score adds a power multiplier + bonuses. |
| ARRL RTTY Roundup | RST + State/Province, or serial (DX) | 1 pt per QSO; multipliers are states/provinces/countries. Score = QSOs × multipliers. |
| ARRL 10-Meter | RST + State/Province (or serial/ITU region) | Phone 2 pts, CW/digital 4 pts; multipliers counted once per mode. Score = points × multipliers. |
| ARRL VHF (Jan/Jun/Sep) | Your 4-character grid (e.g. `EN52`) | Points rise by band; multipliers are grids per band. (Claimed score not auto-computed — points vary by band.) |
| Winter Field Day | Class/Category + Section | Phone 1 pt, CW/digital 2 pts; final score adds power + objective multipliers. |
| ARRL International DX | RST + your State/Province (you work DX) | 3 pts per QSO; multipliers are DXCC entities per band. Score = points × multipliers. |
| Illinois QSO Party | RS(T) + county (IL) or State/Prov/Country | Phone 1 pt, CW/digital 2 pts; multipliers are counties/states/provinces/countries. Score = points × multipliers. |
| CQ WW DX | RST + CQ Zone | Multipliers are zones + countries per band. (Claimed score not auto-computed — per-QSO points depend on continent.) |
| CQ WPX | RST + serial number | Multipliers are distinct call-sign prefixes. (Claimed score not auto-computed — per-QSO points depend on continent and band.) |

> **An honest score, not a wrong one.** — Where a contest's real score is simply *points × multipliers* and the logger can work out both (RTTY Roundup, 10-Meter, International DX, Illinois QSO Party), the score line shows a **claimed** total. Where the real score adds a power or objective multiplier (Field Day, Winter Field Day) or where the per-QSO points depend on where the other station is in the world (VHF, CQ WW, CQ WPX), the logger shows your honest QSO and multiplier tallies plus a short note instead of inventing a number. For those, use the official rules or N1MM+ to compute the final claimed score.


## My Station — Pre-Filling Your Sent Exchange

In a contest you send the *same* information to everyone — your section, your state, or your grid. So you don't retype it for every contact, IcomRigControl pre-fills the **Exch Sent** box from your own station details, which you set once in **Settings → My Station**:

- **State** — your two-letter US state (for example `IL`). Used as your sent exchange in state/province contests like the 10-Meter, International DX, and RTTY Roundup.
- **ARRL/RAC Section** — your section abbreviation (often the same as your state, for example `IL`). Used in Field Day and Winter Field Day (you add your class in front, e.g. `3A`).
- **Grid square** — your Maidenhead locator (for example `EN52`). Used as your sent exchange in the VHF contests.

> **Set your location yourself.** — My Station is set by hand in Settings, not guessed from your callsign — a call issued in one part of the country can belong to an operator who lives somewhere else entirely (KE4CON is a '4' call, but the station is in Illinois). The pre-fill only fills an empty **Exch Sent** box; anything you've already typed is left alone, so you can always override it for a particular contact.


## Keeping Contest Rules Up to Date (the Editable Catalog)

Contest rules change from year to year — points, bands, and multipliers all get tweaked. Two things keep you on the current rules:

- **View official rules** — the button beside the contest picker opens that contest's official rules page in your web browser, so you can check this year's rules against what's built in. A small line shows the date the built-in rules were last verified.
- **The editable catalog** — all nine contests live in a plain text file, `contests.json`, in your `Documents\IcomRigControl` folder. You can open it in any text editor and change a value — say, a points figure or an added band — save, and restart IcomRigControl to pick up the change. A short `contests.README.txt` next to it explains every field.

> **You can't break it.** — If `contests.json` is ever missing or has a typo that makes it invalid, IcomRigControl quietly falls back to its built-in copy of the rules — the logger keeps working. To start over with a fresh, correct file, just delete `contests.json` and restart; it is written out again from the built-in defaults. To add a whole new contest, copy one of the blocks in the file, change its values, and keep the file a valid list (it begins with `[` and ends with `]`).


## The Contest Exchange Fields

When Contest Mode is on, these extra boxes appear in the entry form:

| Field | What to enter | Example |
| --- | --- | --- |
| Exch Sent | The exchange you send (its format depends on the contest). Pre-filled from My Station. | `3A IL` (Field Day class + section) |
| Exch Rcvd | The exchange the other station sends you. | `4A SC` |
| Serial # | The serial number you sent, where the contest uses running numbers. | `001`, `002`, … |

A bold green **score** line shows your running contest tally, updated as you log, so you always know where you stand. It reads, for example, `ARRL RTTY Roundup: 42 QSOs · 42 pts · 18 states/provinces/countries · claimed 756`. For a contest whose final score can't be computed from the log alone (see 'An honest score, not a wrong one' above) it shows the QSO and multiplier counts plus a short note in place of the claimed total, rather than a misleading number.


## The Logged-Contacts Table

Below the entry form, every contact you've logged this session is listed, newest at the top. The columns are:

| Column | Shows |
| --- | --- |
| Time | The contact's time in UTC, as hours:minutes (e.g. `18:30`). |
| Callsign | The station you worked. |
| Band | The band the contact was on (e.g. `20M`). |
| Mode | The mode used (e.g. `USB`, `CW`). |
| RST S/R | The signal reports — Sent / Received. |
| LoTW | A check mark (✓) once the contact is confirmed via Logbook of the World (after you Check Confirmations). |
| Name | The other operator's name, plus a ♪ play button when the contact has saved audio (see below). |


## Per-Contact Audio (the ♪ Button)

If you were monitoring with the Band DVR when you logged a contact, IcomRigControl automatically saves a short recording of that QSO's audio and attaches it to the log row. Those rows show a **♪** button in the Name column; click it to play the contact back — useful for confirming a call you weren't sure of, or just reliving a nice QSO.

> **Audio comes from the Band DVR.** — Per-contact audio is captured only while the Band DVR is monitoring (see the Band DVR chapter). If you weren't monitoring, the contact simply logs with no ♪ button — the log entry itself is never affected. Saving the audio can never block or delay logging the contact.


## Exporting to ADIF

**ADIF** (Amateur Data Interchange Format) is the standard file format every logging program understands. Click **Export ADIF** to write your contacts to an `.adi` file you can import into another logger, submit for an award, or keep as a backup. The status line tells you where the file was written.

> **ADIF is your portable backup.** — Exporting ADIF now and then gives you a standard, program-independent copy of your log that you can import anywhere. It's a good habit alongside IcomRigControl's own permanent log.


## Importing Contacts (ADIF Import)

The **Import ADIF…** button does the reverse of Export: it reads contacts from an ADIF file another program wrote — a log exported from **N1MM+**, **Ham Radio Deluxe**, **WSJT-X**, or anything else that writes ADIF — and adds them to IcomRigControl's own log. This keeps this program your backup and master record even for contacts you made in another program.

1. Click **Import ADIF…**. A file picker opens.
2. Choose the `.adi` or `.adif` file you want to bring in, and click Open.
3. The contacts are read and added to your log; the blue status line reports how many were found, how many were imported, and how many were skipped as duplicates. The imported contacts appear in the table immediately.

> **Duplicates are skipped automatically.** — A contact that is already in your log — same callsign, band, and mode within a minute of each other — is not added again. So you can safely re-import the same file, or import a file that overlaps contacts already mirrored in live from N1MM+/WSJT-X, without creating double entries. Imported contacts are written to your permanent session file just like any other, so they become part of the backup of record. If a file can't be read, the status line says so and your existing log is untouched.

> **The missing half, now filled in.** — The live N1MM+/WSJT-X link (Settings → N1MM Receive) only captures contacts made *while IcomRigControl is running*. ADIF import is how you fold in everything else — a contest run done entirely in N1MM+, your existing Ham Radio Deluxe logbook, a digital session in WSJT-X — so your one local log ends up complete.


## Uploading to Logbook of the World

The logger has a **Logbook of the World** section with two buttons. **Upload Log** signs and sends your contacts to ARRL's Logbook of the World (LoTW) for award credit; **Check Confirmations** fetches which of your contacts the other stations have confirmed, and marks those with a ✓ in the LoTW column. The status line reports progress.

LoTW needs a one-time setup (ARRL's TQSL program and your certificate), covered fully in its own chapter, 'Uploading to Logbook of the World.' Until that's set up, these buttons simply report that TQSL isn't configured — your log is unaffected.


## Where Your Log Is Stored

Your contacts are saved on your own computer, under your **Documents** folder in an **IcomRigControl** folder, so they persist between sessions and survive closing any other program. The count at the very bottom of the window — '**N QSOs logged this session**' — shows how many you've added since you opened the program. Backing up that Documents\IcomRigControl folder backs up your whole log (see the Installation Guide's 'Troubleshooting, Files & Keeping It Running' chapter).


## Troubleshooting

- **"Log QSO did nothing."** The **Callsign** box must have a callsign in it. Enter the call, then click Log QSO.
- **"The frequency/band/mode on a logged contact is wrong."** Those are captured from the radio at the moment you click Log QSO. Log contacts at the time you make them; if you're connected in Demo mode, they reflect the simulated radio, not a real one.
- **"Lookup isn't filling in the name or grid."** Lookup needs to be set up (next chapter) and the call has to be listed. If it isn't found, type the details by hand — logging still works.
- **"The contest exchange boxes aren't showing."** Open the **Contesting (optional)** box at the bottom of the window and turn **Contest Mode** on (the toggle should read 'Contest Mode: ON'), then pick a contest from the dropdown.
- **"My sent exchange isn't pre-filled."** Set your **State**, **ARRL/RAC Section**, and **Grid** in **Settings → My Station**, then Save. The pre-fill only fills an empty **Exch Sent** box — if you've typed something there, it's left as-is.
- **"A contest's rules look out of date."** Click **View official rules** to check this year's rules, then edit `contests.json` in your Documents\IcomRigControl folder to match and restart. Delete that file to regenerate a fresh built-in copy.
- **"The score shows no claimed total, just counts and a note."** That's deliberate for contests whose final score can't be computed from the log alone (Field Day, Winter Field Day, VHF, CQ WW, CQ WPX). The QSO and multiplier counts shown are correct; use the official rules or N1MM+ for the final claimed score.
- **"Import ADIF didn't add anything."** If every contact in the file is already in your log, all of them are skipped as duplicates — the status line will say so. Check you picked the right file; a file that can't be read reports an error and changes nothing.
- **"No ♪ button on my contacts."** Per-contact audio is saved only while the Band DVR is monitoring. Start monitoring in the Band DVR before working the contacts.
- **"The LoTW column shows no check marks."** You must set up LoTW/TQSL, Upload your log, then Check Confirmations — and the other station must also have uploaded. See the LoTW chapter.
- **"Will closing the program lose my log?"** No. Every contact is written to your permanent local log as you log it; the 'this session' count just resets to zero next time you open the window.

The next chapter covers setting up callsign look-ups — Callook, HamQTH, and QRZ — so the Lookup button can fill in names and grids for you.


# 10. Callsign Lookup

*Filling in a station's name, grid, and location automatically from an online directory.*

> **In a nutshell** — Callsign lookup fills in the other operator's **name** and **grid square** for you when you log a contact, by querying an online directory. In **Settings → Callsign Lookup**, pick a **Lookup Source** — **Callook** (free, US, no account), **HamQTH** (free worldwide, free account), or **QRZ.com** (worldwide, needs a paid subscription) — and enter the username/password for the one you chose. Then the **Lookup** button in the QSO Logger does the rest. It's purely a convenience; if it's off or a call isn't found, you just type the details yourself.


## What Callsign Lookup Does

When you work a station, their name, location, and grid square aren't something the radio can tell you — traditionally you'd ask on the air or look them up by hand. Callsign lookup automates that: IcomRigControl asks an online **callsign directory** for the details behind a callsign and drops them straight into your log entry. It saves typing, reduces mistakes, and means your log carries the grid square that awards like VUCC and the grid maps rely on.

You choose which directory it uses. Three are built in, differing in cost, coverage, and whether they need an account — the rest of this chapter walks through each and how to set it up.


## Where You Use It

Lookup lives in the **QSO Logger** (its own chapter covers the full logging workflow). Next to the **Callsign** box there is a **Lookup** button and a small status line. You type a callsign, click **Lookup**, and the result fills the logger's **Name** and **Grid** fields; the status line beside the button reports what happened ('found', 'not found', and so on).

> _[Figure: The QSO Logger's Callsign box with the Lookup button beside it and the lookup status line, with Name and Grid filled in after a successful lookup]_


## What It Fills In

A successful lookup typically fills:

- **Name** — the operator's name.
- **Grid** — their Maidenhead grid square (for example `FN31`), used for grid/VUCC awards and distance.
- Other location details the directory returns may be used to help classify the contact.

> **Lookup fills fields — you stay in control.** — Whatever lookup returns lands in the entry boxes, where you can still edit it before you click Log QSO. If the operator tells you a different name or grid than the directory has, just type over it. Lookup is a starting point, not the last word.


## The Three Sources at a Glance

| Source | Cost | Coverage | Account needed? |
| --- | --- | --- | --- |
| Callook | Free | US callsigns only | No — nothing to set up |
| HamQTH | Free | Worldwide | Yes — free registration |
| QRZ.com | Paid | Worldwide | Yes — paid XML subscription |

Pick the one that matches how you operate: Callook if you work mostly US stations and want zero setup; HamQTH for free worldwide data; QRZ if you already pay for its data feed and want the most complete worldwide coverage.


## Callook — Free, US, No Account

**Callook** (callook.info) looks up **US** callsigns from public FCC data. It needs no account, no username, and no password — choose it and you're done. It's the simplest option and a great default for US operators, but it only knows US calls; a DX station won't be found.

> **The zero-effort choice.** — If you mostly work US stations, set the Lookup Source to Callook and forget about it — there's nothing to sign up for or maintain. Switch to HamQTH or QRZ only when you want worldwide coverage.


## HamQTH — Free, Worldwide

**HamQTH** (hamqth.com) is a free, worldwide callsign directory. It covers DX as well as US stations. It does require a **free account** so the service knows who's asking.

1. Go to `hamqth.com` and create a **free** account (the Settings field notes 'free, requires registration').
2. In IcomRigControl, set **Lookup Source** to **HamQTH**.
3. Enter your HamQTH login in **HamQTH.com Username** and **HamQTH.com Password**.
4. Click **Save Settings**.

> **Why an account for a free service?** — HamQTH uses your free login to issue a session for your look-ups. You set it up once; after that, look-ups are automatic. There's no cost — just the one-time registration.


## QRZ.com — Paid, Worldwide

**QRZ.com** has the most complete worldwide data, but automatic look-ups through its data feed require a **paid XML subscription** — a free QRZ web account is not enough for this.

1. Make sure your QRZ.com account has the **paid XML / data subscription**.
2. In IcomRigControl, set **Lookup Source** to **QRZ**.
3. Enter your QRZ login in **QRZ.com Username** and **QRZ.com Password**.
4. Click **Save Settings**.

> **QRZ look-ups need the paid XML subscription.** — This is the single most common QRZ snag: a free QRZ web login works on the website but **not** for the automatic data feed IcomRigControl uses. If QRZ look-ups fail with your credentials, check that the XML/data subscription is active on your account.


## Choosing Your Source in Settings

1. On the dashboard, click **Settings** and scroll to the **Callsign Lookup** section.
2. Click the **Lookup Source** dropdown and choose **Callook**, **QRZ**, or **HamQTH**.
3. Fill in the username and password boxes for the source you picked (Callook needs none). Passwords display as dots.
4. Click **Save Settings**. Lookup is ready immediately — no restart needed.

| Settings field | For which source | What to enter |
| --- | --- | --- |
| Lookup Source | all | Callook, QRZ, or HamQTH |
| QRZ.com Username / Password | QRZ | Your QRZ login (paid XML sub) |
| HamQTH.com Username / Password | HamQTH | Your free HamQTH login |

> **You can switch sources anytime.** — Your Lookup Source isn't a one-time decision — change it in Settings whenever you like, and it takes effect right away (no restart). Some operators keep Callook for a quick US-only session with no login, then switch to HamQTH or QRZ when chasing DX. If you've entered credentials for more than one service, switching the source is all it takes to change which one is used.


## Using Lookup While You Log

In practice, lookup folds right into logging:

1. In the QSO Logger, type the station's callsign in the **Callsign** box.
2. Click **Lookup**. The **Name** and **Grid** fill in (if the call is found), and the status line confirms it.
3. Finish the entry — reports, notes — and click **Log QSO**.

> **Let it do the typing.** — For a quick contact you can often just enter the callsign, click Lookup, add the signal reports, and log — name and grid come in on their own. On a DX station not in your chosen directory, type what you need; logging works the same either way.


## Your Credentials Stay on Your Computer

> **Your passwords are kept locally.** — The QRZ and HamQTH usernames and passwords you enter are saved only in IcomRigControl's own settings file on your computer, which is deliberately kept out of any shared or source-controlled location. They are used solely to sign in to the look-up service you chose, and never sent anywhere else. (If your Documents folder syncs to a cloud service, see the Installation Guide's note about keeping that settings file private.)


## When Lookup Can't Find a Call

Look-ups never get in the way of logging. If lookup is turned off, you have no internet, your account isn't set up, or the callsign simply isn't listed, the lookup quietly reports that and nothing else happens — you type the name and grid yourself and log the contact exactly as normal. A failed lookup can never block, delay, or lose a contact.

> **Common 'not found' reasons.** — A call may be missing because the directory doesn't cover that country (Callook is US-only), because the operator hasn't filled in their directory entry, or because a special-event or portable call isn't listed. None of these are errors in IcomRigControl — just gaps in the directory. Enter the details by hand.


## Troubleshooting

- **"Lookup fills in nothing."** Confirm you chose a **Lookup Source** and entered the matching username/password, clicked **Save Settings**, and have an internet connection.
- **"QRZ isn't returning data even though my login works on the website."** QRZ automatic look-ups need the **paid XML/data subscription**, not just a free web account. Verify the subscription is active.
- **"A DX (non-US) station isn't found."** Callook is **US-only**. Switch the Lookup Source to **HamQTH** (free) or **QRZ** (paid) for worldwide coverage.
- **"HamQTH says my login is wrong."** Re-enter your HamQTH username and password exactly (they're case-sensitive) and confirm your free account is active at hamqth.com.
- **"Lookup worked earlier, now it doesn't."** The service may be briefly unavailable, or your internet dropped. It will resume on its own; meanwhile type details by hand.
- **"A lookup failed — did it ruin my log entry?"** No. Lookups never interrupt logging; the entry is untouched and you can finish and log it normally.
- **"The name or grid that came in looks wrong."** Directories can hold outdated or incomplete entries. Trust what the operator tells you on the air over the directory, and just type over the field before you log — lookup only pre-fills it.

The next chapter covers the Memory Channel Editor — reading, editing, and writing your radio's stored memory channels in bulk.


# 11. Memory Channels — The Bulk Editor

*Read your radio's stored channels onto the computer, edit them all at once, and write them back.*

> **In a nutshell** — Open the **Memory Channel Editor**, click **Read All Channels** to pull your radio's stored channels onto the computer, edit the **Frequency (Hz)**, **Mode**, and **Name** right in the table (and **Add Channel** for new ones), then click **Write All Channels** to send them back to the radio. Reading first is also a handy way to back up what's in your radio before you change anything. For emergency communications, you can also **Import an ICS-205** radio communications plan (CSV or fillable PDF) straight into the channel list — see 'Importing an ICS-205 plan' below.


## What Memory Channels Are

Your radio can store a list of **memory channels** — preset frequencies, each with a mode and a short name — so you can recall a favorite repeater, net frequency, or calling frequency without dialing it in. On the radio's own front panel, editing these one at a time is slow and fiddly. The Memory Channel Editor lets you work with the whole list at once, on a big screen, with a proper keyboard.

Each channel holds three things you'll edit here: a **frequency**, a **mode**, and a **name** (a label like 'W1AW' or '2m Call'). The editor shows them in a table, one row per channel.


## Why Edit Them on the Computer

- **Speed** — type a dozen channels in the time it takes to thumb in one on the radio.
- **Clarity** — see all your channels together, spot duplicates, and keep them tidy.
- **Backup** — reading the channels onto the computer gives you a copy of what's in the radio before you change anything.
- **Bulk changes** — add a batch of net or contest frequencies at once, then write them all back together.


## Opening the Editor

On the dashboard, click **Open Memory Editor**. A window titled **Memory Channel Editor** opens. It has a row of buttons across the top, a progress line, the channel table in the middle, and a channel count at the bottom. It stays open alongside the dashboard.

> _[Figure: The Memory Channel Editor window: the Read All Channels / Write All Channels / Add Channel / Cancel buttons across the top, the progress line, and the channel table with Ch, Frequency (Hz), Mode, and Name columns]_


## A Tour of the Window

The window is deliberately simple: buttons to move channels between the radio and the computer, a table you edit, and a count. The next two sections name every button and column.


## The Buttons

| Button | What it does |
| --- | --- |
| Read All Channels | Pulls every stored channel from the radio into the table. Do this first. A progress line shows how it's going. |
| Write All Channels | Sends the channels in the table back to the radio, overwriting the radio's memories with what's shown here. |
| Add Channel | Adds a new, empty row to the table for you to fill in. |
| Import ICS-205… | Opens a file picker to load an ICS-205 Incident Radio Communications Plan (CSV or fillable PDF) as channels. See 'Importing an ICS-205 plan' below. |
| Cancel | Stops a Read (or Write) that's in progress — useful if you started it by mistake or it's taking too long. |

The **progress line** (just below the buttons) reports what's happening during a read or write — for example how many channels have transferred so far.


## The Channel Table

Each row is one memory channel. The columns are:

| Column | What it is | How to set it |
| --- | --- | --- |
| Ch | The channel number. | Identifies the memory slot; read from the radio. |
| RX Freq (Hz) | The channel's receive frequency, in hertz. | Type the full number of hertz — e.g. `146520000` for 146.520 MHz. |
| TX Freq (Hz) | The transmit frequency, if different (a split or repeater pair). Blank for simplex. | Filled in by an ICS-205 import; shown in amber. See the note below about writing it to the radio. |
| Mode | The mode stored for that channel. | Set it to the mode you want for that frequency (USB, FM, CW, and so on). |
| Tone | The CTCSS sub-audible tone, if any (e.g. 156.7). Blank for none. | Filled in by an ICS-205 import; shown in amber. |
| Name | A short label for the channel. | A name that helps you recognize it — '2m Call', 'W1AW', 'TAC 2'. |

> **Frequency is in hertz here too.** — Like the dashboard's frequency box, the Frequency (Hz) column takes the plain number of hertz — no dots or commas. 146.520 MHz is `146520000`; 14.074 MHz is `14074000`. This keeps the value exact.

The count at the very bottom shows how many channels are loaded — for example '**40 channels loaded**' — so you can see the list filled in after a read.


## Reading Your Radio's Channels

1. Click **Read All Channels**.
2. Watch the progress line as the channels transfer from the radio into the table. A radio with many memories takes a few moments.
3. When it finishes, the table is filled and the count shows how many channels loaded.

> **Read first — it's your backup.** — Always Read before you edit. It both fills the table with your real channels (so you edit the truth, not a blank slate) and gives you a copy of what the radio currently holds, in case you want to put it back.


## Editing a Channel

Once the table is filled, edit any channel right in place:

1. Click the cell you want to change — **Frequency (Hz)**, **Mode**, or **Name**.
2. Type the new value (remember frequency is in hertz).
3. Move to the next cell or channel and repeat. Your edits stay in the table until you write them back — the radio isn't changed yet.

> **Editing the table doesn't change the radio — yet.** — Changes you make in the table live only on the computer until you click **Write All Channels**. That means you can edit freely, review the whole list, and only commit when you're happy. It also means closing the window without writing discards your edits (but not the radio's actual memories, which are untouched until a write).


## Adding a Channel

1. Click **Add Channel**. A new empty row appears in the table.
2. Fill in its **Frequency (Hz)**, **Mode**, and **Name**.
3. Add as many as you like, then write them all back together.


## Importing an ICS-205 Plan (EMCOMM)

If you take part in emergency or event communications, the net's channels usually arrive as an **ICS-205** — an **Incident Radio Communications Plan**, the standard form that lists every channel's function, frequencies, tones, and mode. Rather than key all that in by hand, you can import the ICS-205 straight into the channel list with the **Import ICS-205…** button.

Each row of the plan becomes a channel: its receive frequency, transmit frequency (for repeaters), CTCSS tone, mode, and a name taken from the plan's channel name or function. This is the fast way to get an incident's whole channel set into the radio's memories.


### What file to use

- **CSV (recommended)** — a spreadsheet export of the ICS-205. This is the most reliable format. A ready-made template, `samples/ICS-205-template.csv`, ships with the program; fill it in (or match its columns) and import it. The columns are matched flexibly by name, so a plan exported from most tools works.
- **Fillable ICS-205 PDF** — the program reads the form fields from a fillable FEMA-style ICS-205 PDF. Because different agencies use different form templates, this is best-effort: if the program can't recognize the fields, it tells you so and asks you to use CSV instead. A **scanned or printed** PDF has no form fields and can't be read — use CSV for those.


### How to import

1. Click **Import ICS-205…**. A file picker opens.
2. Choose your ICS-205 file (a `.csv` or a fillable `.pdf`).
3. The channels load into the table, and an **import report** appears below it: how many channels were loaded, and any notes (see below).
4. Review the table, then click **Write All Channels** to send the channels to the radio (read the note just below about what gets written).

> _[Figure: The Memory Channel Editor after an ICS-205 import: the table filled with channels showing RX Freq, TX Freq (amber), Mode, and Tone (amber) columns, and the import-report panel beneath listing the count and any notes]_

> **What the radio actually receives.** — Writing channels to the radio sends each channel's **receive frequency and mode**, and — for channels that have them — the **repeater PL tone** and the **transmit frequency** (as a split, which is how a repeater's offset is stored). Plain simplex channels with no tone send just the frequency and mode, as before. **This tone-and-split writing is new.** It was built against Icom's official command reference, but it has not yet been confirmed on a real radio, so before you rely on it in the field, write one known repeater channel from a plan and check on the radio's own display that the offset and PL tone came out right. If anything looks off, you can always set that channel's offset and tone on the radio by hand. The import report shows this same reminder each time.

> **How the plan maps to channels.** — Frequencies in the plan (MHz) become hertz automatically. Mode 'A' (analog) becomes FM, 'D' (digital) becomes DV/D-STAR — which only the IC-705 supports — and 'M' (mixed) becomes FM; named modes (USB, CW, FM…) pass through. Only CTCSS tones are kept; DCS or P25 'NAC' codes are noted in the report and left off, since these radios don't use them. Channel numbers come from the plan, or are assigned automatically (1-99). Anything the importer couldn't map is listed in the import report so nothing is silently lost.

> **VHF/UHF channels need the IC-705.** — Many ICS-205 plans use 2-meter and 70-centimeter FM repeaters and simplex channels. Those are tunable on the **IC-705** (which covers VHF/UHF); the IC-7300 and IC-7300MK2 are HF/6-meter radios, so VHF/UHF rows will import and display but can't be tuned there. HF rows (like a 40-meter voice net) work on any of the three radios.


## Writing Your Changes Back

When the table looks right, click **Write All Channels** to send everything to the radio. The progress line shows it transferring.

> **Write All Channels overwrites the radio's memories.** — Writing replaces the radio's stored channels with what's in the table. If you deleted or changed rows, those changes take effect on the radio. This is exactly why you **Read first** — so the table starts as a faithful copy and you only change what you mean to. If in doubt, Read, make one small change, Write, and confirm on the radio before doing a big batch.


## What People Store in Memories

Memory channels shine for anything you return to often, so you can jump straight there instead of remembering and dialing a frequency. Common uses:

- **Repeaters** — especially on the IC-705's VHF/UHF, where a channel can hold the output frequency, mode (FM), and a name like 'W1AW 2m'.
- **Nets** — the weekly net frequencies you check into, each named so you recognize it at a glance.
- **Calling frequencies** — the FT8 watering holes, the SSB calling frequencies, the QRP calling frequencies you like to monitor.
- **Contest or special-event frequencies** — a batch you load before an event and clear afterward.
- **Beacons or reference signals** — WWV and standard-frequency stations, or a local beacon you use to gauge propagation.

Because the editor lets you work the whole list at once, it's easy to keep a tidy, well-named set of memories — and to re-load a different set for a different activity — far faster than editing them one by one on the radio's front panel. Naming each channel clearly is the secret to a memory list you'll actually use: 'FT8 20m' tells you far more at a glance than a bare frequency does.


## A Safe Way to Work

- **Read first**, always — so the table reflects the radio and you have a copy.
- **Make your edits** in the table and review the whole list.
- **Write** when you're satisfied — and remember it overwrites the radio's memories with the table.
- **Verify** a change or two on the radio's own front panel after the first write, so you're confident before doing more.
- **Use Cancel** if a read or write was started by mistake or seems stuck.


## Troubleshooting

- **"The table is empty."** You haven't read yet (or you're in Demo mode with no real radio). Click **Read All Channels**; on a real radio the channels fill in.
- **"Read or Write seems stuck."** Click **Cancel**, confirm the radio is connected and on, and try again. A flaky USB connection or a busy CI-V bus (several programs sharing the radio) can slow transfers.
- **"My edits didn't appear on the radio."** You must click **Write All Channels** — editing the table alone doesn't change the radio.
- **"A channel went to the wrong frequency."** Check the Frequency (Hz) value is the full number of hertz with no dots (e.g. `146520000`, not `146.520`).
- **"I overwrote channels I wanted to keep."** If you had Read earlier and didn't close the window, the earlier values may still be in the table's history on screen; otherwise re-enter them. This is why reading first (your backup) matters before a big write.
- **"Nothing happens in Demo mode."** Demo has no real memories to read or write; connect a real radio (Serial or Remote) to use the editor for real.
- **"My ICS-205 PDF imported nothing."** It may be a scanned or flattened PDF (no fillable form fields), or an agency template whose field names the importer doesn't recognize. The import report will say so — export the plan as CSV (use the `samples/ICS-205-template.csv` template) and import that instead.
- **"The TX frequency / tone didn't come out right on the radio."** Write All Channels now sends the repeater PL tone and the transmit frequency (as a split) for channels that have them, in addition to receive frequency and mode. This tone-and-split writing is new and not yet hardware-confirmed, so if a repeater channel's offset or tone looks wrong on the radio, set that channel's offset and tone on the radio by hand, and let the author know which radio and channel so it can be checked. Simplex channels (frequency and mode only) are unaffected.
- **"An ICS-205 channel imported with the wrong mode."** Plans use A/D/M for analog/digital/mixed; the importer maps A and M to FM and D to DV (D-STAR). If a row needs a specific mode, edit the Mode cell after importing. The import report flags any mode it had to guess.

The next chapter covers the Awards window — tracking your DXCC entities, grid squares, and Worked All States progress.


# 12. Awards Tracking

*See your progress toward DXCC, Worked All States, and grid-square totals — from your own log and HRD.*

> **In a nutshell** — Click the **Awards** button to see three live tiles — **DXCC entities**, **US states**, and **grid squares** — plus goal lines for DXCC (100 entities) and Worked All States (50 states), and a list of the entities you've worked. The totals come from your own IcomRigControl log, and from Ham Radio Deluxe too if you've enabled the HRD bridge. Click **Refresh** to recount after logging.


## What These Awards Are

Chasing awards is a big part of the hobby. IcomRigControl tracks progress toward the common ones:

- **DXCC** (DX Century Club) — work 100 different **DXCC entities** (countries/territories, by the ARRL's list). The classic HF achievement.
- **WAS** (Worked All States) — work all **50 US states**.
- **Grid squares** — the count of distinct Maidenhead grid squares you've worked, the basis of VHF/UHF grid awards like VUCC and a fun number to watch grow.

The Awards window doesn't apply for awards for you or replace the official confirmation process (that's LoTW and the awarding body) — it tells you where you stand, so you know what you still need and which new ones to chase.


## Opening the Awards Window

On the dashboard, click **Awards**. A window titled **Awards** opens, headed **Award progress**. At the top are three big number tiles, below them two goal lines, then a **Refresh** button and a scrolling list of the entities you've worked, with a status line at the bottom.

> _[Figure: The Awards window: three tiles (DXCC entities, US states, grid squares) across the top, the DXCC and WAS goal lines below, a Refresh button, and the worked-entities list]_


## The Three Progress Tiles

Each tile is a big green number with a label:

| Tile | Counts | Toward |
| --- | --- | --- |
| DXCC entities | How many distinct DXCC entities (countries) you've worked. | DXCC (goal 100) |
| US states | How many of the 50 US states you've worked. | Worked All States (goal 50) |
| grid squares | How many distinct Maidenhead grid squares you've worked. | Grid awards (VUCC, etc.) |


## The DXCC and WAS Goal Lines

Just below the tiles, two gold status lines turn the raw counts into plain progress against the goals:

- **DXCC** — reads like **'72 / 100 entities for DXCC (28 to go)'** while you're working toward it, and **'100 / 100 entities — DXCC achieved! 🎉'** once you reach 100.
- **WAS** — reads like **'38 / 50 states for WAS (12 to go)'**, and **'50 / 50 states — WAS achieved! 🎉'** when you complete all fifty.

> **The 'to go' number is your shopping list.** — The '(N to go)' tells you exactly how many more entities or states you need — a handy nudge when you're deciding whether to chase a particular station on the DX cluster. The 'new one!' highlighting in the DX Cluster window is the live companion to these totals.


## The Worked-Entities List

Below the goal lines is a scrolling list of the DXCC entities you've already worked. It's your at-a-glance record of what's in the bag — scan it to see whether you still need a particular country before you spend time chasing a spot for it.


## Where the Numbers Come From

The totals are computed from your logged contacts — specifically from each contact's callsign (which gives the DXCC entity), its grid square, and its US state. Two sources feed in:

- **IcomRigControl's own log** — every contact you've logged here.
- **Ham Radio Deluxe (HRD)** — your HRD logbook history too, **if** you've turned on the HRD bridge in Settings.

The status line at the bottom tells you which sources were counted — for example 'From 1,240 contacts (this app + 1,100 from HRD).' If the HRD bridge is off, it says so and invites you to enable it to include your HRD history.


## Including Your HRD History

If most of your operating history lives in Ham Radio Deluxe, enable the **HRD bridge** so the Awards window counts those contacts too — otherwise it only sees contacts logged in IcomRigControl. Turn it on in **Settings → Ham Radio Deluxe** (set the HRD Bridge toggle on and point it at your HRD logbook file); the Installation Guide's HRD chapter walks through it. Then your Awards totals reflect your whole operating life, not just contacts made in this program.

> **Your own log always counts; HRD is a bonus.** — IcomRigControl's own log is always included. Adding HRD simply folds in your HRD history on top. If HRD is off, unavailable, or its database can't be read, the Awards window still works — it just counts this app's contacts only.


## How a Contact Earns Credit

For a contact to count toward each award, the relevant detail has to be in the log:

- **DXCC entity** is worked out from the **callsign's prefix**, so every logged contact contributes automatically.
- **Grid square** counts only if the contact has a **grid** logged — so fill in the Grid field (callsign lookup does this for you) when you log.
- **US state** counts toward WAS only if the contact has a **state** logged — use the logger's two-letter **St** field for US contacts.

> **Log the grid and state to get the credit.** — The DXCC count takes care of itself from callsigns, but grids and states only count if you record them. Let callsign lookup fill in the grid, and type the two-letter state for US stations, and your WAS and grid totals will climb as they should.


## Refreshing

The **Refresh** button recounts everything from the current log(s). Click it after logging new contacts (or after enabling the HRD bridge) to bring the tiles, goal lines, and list up to date. The window loads your worked history when it opens, and Refresh re-reads it on demand.


## A Little About DXCC, WAS, and Grids

**DXCC** — the DX Century Club — is amateur radio's best-known operating award: contact 100 different 'DXCC entities' and you've earned it. An entity is usually a country, but the list also counts certain islands, territories, and other separately-recognized places, so it's a bit larger and more particular than a simple country count. Working the first hundred is a milestone many operators chase for years; after that, people pursue DXCC 'Honor Roll' by working nearly all of the roughly 340 entities.

**Worked All States (WAS)** is exactly what it sounds like: confirm contacts with all 50 US states. It's a popular, achievable goal on HF — and a satisfying first award for many operators — because every state is active, so it's more about patience and band conditions than chasing rare DX.

**Grid squares** come from the Maidenhead locator system, which carves the world into lettered-and-numbered squares (like `FN31`). On VHF and UHF especially, working many grids is its own pursuit — the VUCC award counts them — and even on HF the running total is a fun measure of your reach. This is why logging the grid for each contact matters: it's the raw material for these totals.

> **Use the window to plan, not just to admire.** — Before a contest or a band opening, glance at the goal lines and the worked-entities list to see what you still need. Then the DX cluster's 'new one!' highlighting points you straight at spots that would advance a total — the Awards window and the cluster are designed to work hand in hand.


## A Note on the Entity List

> **The DXCC country list is a curated set.** — IcomRigControl identifies DXCC entities from a built-in prefix table covering the common entities — not yet the full, exception-perfect official list. For everyday tracking this matches what you'd expect, but a few unusual prefixes or special cases may resolve differently than the official DXCC list. Treat the count as an excellent running guide; the official award still comes from the awarding body's confirmation. (A full country-file import is on the future list.)


## Troubleshooting

- **"The numbers look low / don't include my old contacts."** Those contacts are probably in HRD, not IcomRigControl's log. Enable the **HRD bridge** (Settings → Ham Radio Deluxe) and click **Refresh**; the status line will then show the HRD count.
- **"My grid or state total isn't going up."** Grids and states only count when logged. Fill in the **Grid** (lookup does this) and the two-letter **St** field when you log, then **Refresh**.
- **"I just logged a new one but the tile didn't change."** Click **Refresh** to recount.
- **"A country I worked isn't shown / an entity looks wrong."** The entity list is a curated set (see the note above); unusual prefixes can resolve differently. The official award relies on LoTW/awarding-body confirmation regardless.
- **"The status line says it couldn't read HRD."** Check the HRD Logbook database path and that the bridge is on — see the Installation Guide's HRD chapter. Your own log still counts in the meantime.
- **"My worked total is higher than my confirmed total elsewhere."** That's normal and expected: this window counts what you've **worked** from your log, while confirmations (for the official award) come from LoTW once the other station uploads too. Use this window to see what you've worked; use LoTW to turn those into confirmed credit.

The next chapter covers uploading your contacts to ARRL's Logbook of the World for award confirmation.


# 13. Logbook of the World (LoTW)

*Signing and uploading your contacts to ARRL's confirmation system, and seeing which are confirmed.*

> **In a nutshell** — **Logbook of the World (LoTW)** is ARRL's free system for confirming contacts electronically. Once you've installed ARRL's **TQSL** program and pointed IcomRigControl at it (Settings → Logbook of the World), the QSO Logger's **Upload Log** button signs and sends your contacts, and **Check Confirmations** marks the ones the other stations have confirmed with a ✓. Setting up TQSL is a one-time job covered in the Installation Guide.


## What LoTW Is

**Logbook of the World (LoTW)** is a free service run by the ARRL (the US national amateur-radio association) where operators upload their logs and the system finds matching contacts — a 'confirmation' when both stations agree they worked each other. Those confirmations count toward awards like DXCC and Worked All States without mailing paper cards. To stop anyone uploading contacts in your name, every upload must be digitally **signed** with your personal certificate.

ARRL provides a free program called **TQSL** (Trusted QSL) that holds your certificate and does the signing. IcomRigControl doesn't reinvent any of that — it simply hands your contacts to TQSL to sign and upload, and later asks LoTW which ones were confirmed.


## The One-Time TQSL Setup

Before any of this works, TQSL has to be installed and set up with your identity — a one-time process you do in TQSL and on the LoTW website:

1. Install **TQSL** from ARRL's LoTW site and request a **Callsign Certificate** for your call (ARRL verifies your identity).
2. In TQSL, load the certificate they issue and create a **Station Location** (your grid, state, and so on).
3. In IcomRigControl, open **Settings → Logbook of the World** and set the **TQSL executable path** to where TQSL is installed (for example `C:\Program Files (x86)\TrustedQSL\tqsl.exe`), then **Save Settings**.

> **The full walkthrough is in the Installation Guide.** — Getting the LoTW certificate and setting the TQSL path are covered step by step in the Installation Guide's 'Uploading to Logbook of the World' chapter. This chapter is about *using* LoTW from the logger once that setup is done. If the Upload/Check buttons report that TQSL isn't configured, finish that setup first.


## Where the Controls Are

The LoTW controls live in the **QSO Logger** window, in a section headed **Logbook of the World**. There are two buttons — **Upload Log** and **Check Confirmations** — and a status line that reports progress. The logger's contacts table also has a **LoTW** column where confirmations are marked.

> _[Figure: The QSO Logger's Logbook of the World section: the Upload Log and Check Confirmations buttons with the LoTW status line, and the LoTW column in the contacts table]_


## Uploading Your Log

**Upload Log** sends your contacts to LoTW for matching:

1. Click **Upload Log** in the QSO Logger.
2. IcomRigControl writes your contacts to a file and hands it to **TQSL**, which **signs** it with your certificate (producing a signed file) and sends it to LoTW.
3. The status line reports the result (for example, how many contacts were uploaded).

> **TQSL does the signing — you may see it work.** — Because the actual signing and sending is TQSL's job, TQSL may briefly appear or run in the background when you upload. That's expected. All the cryptography and your private certificate stay inside TQSL; IcomRigControl only starts it with the right file.


## Checking Confirmations

**Check Confirmations** asks LoTW which of your contacts have been confirmed by the other station, and marks them in your log:

1. Click **Check Confirmations**.
2. IcomRigControl fetches your confirmed-contact records from LoTW and matches them against your log.
3. Each confirmed contact gets a check mark (✓) in the **LoTW** column, and the status line summarizes what came back.

> **A confirmation needs both stations.** — A contact is only confirmed when the **other** operator has also uploaded their log to LoTW and it matches yours. So a fresh contact may show no ✓ until the other station uploads — sometimes minutes, sometimes weeks later. Re-run Check Confirmations now and then to pick up new matches. A missing ✓ doesn't mean you did anything wrong.


## The LoTW Column in Your Log

In the logged-contacts table, the **LoTW** column shows a ✓ for each contact LoTW has confirmed (after you've run Check Confirmations). It's an at-a-glance view of which contacts are 'in the books' for award credit and which are still waiting on the other station. Contacts with no mark simply aren't confirmed yet.


## How It Ties to Awards

LoTW confirmations are what the awarding body counts toward DXCC, WAS, and the rest. The Awards window (previous chapter) shows your *worked* totals from your log; LoTW is how those worked contacts become *confirmed* and therefore credited. The two work together: the Awards window tells you what you've worked and still need; LoTW turns the worked ones into confirmed credit.


## What IcomRigControl Does and Doesn't Do

- **It does** hand your contacts to TQSL to sign and upload, and fetch confirmations to mark your log.
- **It doesn't** hold your certificate or do the signing itself — that's entirely TQSL's, exactly as ARRL intends.
- **It doesn't** change your local log based on LoTW — uploading and checking are one-way bonuses; your own log is the record and is never altered or risked by LoTW activity.


## LoTW, Paper Cards, and Why It's Worth It

Traditionally, confirming a contact meant mailing a paper **QSL card** to the other operator and waiting for theirs to come back — often months later, sometimes never, and at real cost in postage for DX. Awards like DXCC then required you to collect and submit those physical cards. Logbook of the World replaces that whole slow, expensive loop with an electronic match: both operators upload their logs, LoTW notices the contact appears in both, and the confirmation is instant and free. For a DX chaser working toward DXCC, that's the difference between years of card-chasing and same-week credit.

LoTW doesn't make paper cards pointless — many operators still enjoy collecting them, and some awards or stations are paper-only — but for the major ARRL awards it is the fast, no-cost path, and it's why uploading your log regularly pays off. Every contact you upload sits ready to match the moment the other operator uploads theirs, so the more diligently you upload, the more confirmations quietly accumulate in your favor without any further effort.

Because the matching happens on ARRL's servers, nothing about it touches your radio or your local log — it's purely a records service. IcomRigControl's role is just to make the upload and the confirmation-check one click each, so you never have to wrestle with files or the website by hand once TQSL is set up.


## Good Habits

- **Upload regularly** — after a session or at least now and then — so your contacts are in LoTW waiting to match the other stations'.
- **Check Confirmations periodically** — confirmations trickle in as others upload, so a weekly check keeps your ✓ marks current.
- **Keep TQSL current** — if your certificate expires, renew it in TQSL; IcomRigControl just calls TQSL, so a valid certificate there keeps uploads working.
- **Remember your own log is the master** — LoTW is for credit, not for safekeeping; back up your Documents\IcomRigControl folder for that.


## Troubleshooting

- **"Upload Log does nothing / says TQSL isn't configured."** The **TQSL executable path** in Settings is wrong or TQSL isn't installed. Set the exact path to the TQSL program and confirm TQSL opens on its own. See the Installation Guide's LoTW chapter.
- **"TQSL opens but the upload is rejected."** Your TQSL setup is incomplete or expired — the callsign certificate or station location is missing. Fix it inside TQSL (sign a test contact there), then upload again.
- **"No contacts are showing ✓ after Check Confirmations."** Confirmations require the other station to have uploaded too. Give it time and re-check; also confirm your upload actually succeeded.
- **"My certificate expired."** Renew it in TQSL (ARRL's process). IcomRigControl will work again as soon as TQSL has a valid certificate.
- **"Did LoTW change my log?"** No. LoTW upload and confirmation-checking never alter your local log; Check Confirmations only adds the ✓ marks.
- **"I uploaded the same contacts twice — is that a problem?"** No. LoTW ignores duplicates, matching each real contact once, so re-uploading an overlapping batch is harmless. When in doubt, upload again; you cannot create double confirmations.
- **"Some old contacts never confirm no matter how long I wait."** The other operator may simply not use LoTW, or may have uploaded under a slightly different callsign, date, or band than you logged. That's outside IcomRigControl and TQSL; those contacts stay unconfirmed here, which doesn't affect your own log at all.
- **"Can I still use paper QSL cards?"** Absolutely — LoTW and paper cards are independent. Use LoTW for fast, free electronic credit toward ARRL awards, and collect paper cards too if you enjoy them.

The next chapter covers the other logging integrations — Ham Radio Deluxe, N1MM Logger+, and WSJT-X.


# 14. Ham Radio Deluxe, N1MM & WSJT-X

*Sharing your log with other popular programs — reading HRD, and exchanging contacts over the network.*

> **In a nutshell** — IcomRigControl can share your log with three popular programs. The **Ham Radio Deluxe (HRD)** bridge reads your HRD logbook (feeding Awards and 'new one!' alerts) and writes new contacts into it. The **N1MM / WSJT-X** links use the network: one copies contacts those programs log *into* IcomRigControl's log, the other broadcasts your rig's frequency/mode out. All are one-way bonuses on top of your own local log, and you switch each on in Settings. Full setup is in the Installation Guide; this chapter is what they do day to day.


## What These Integrations Do

Most operators already use a logging or digital-mode program. Rather than replace them, IcomRigControl plays nicely alongside them, sharing contact data so you don't have to keep two logs by hand:

- **Ham Radio Deluxe (HRD)** — a popular logging suite. IcomRigControl reads your HRD logbook (to know what you've worked) and adds new contacts to it.
- **N1MM Logger+** — a widely-used contest logger. Contacts you make in N1MM can be copied into IcomRigControl's log.
- **WSJT-X** — the standard FT8/digital program. QSOs you complete in WSJT-X can likewise be copied into IcomRigControl's log.


## Your Own Log Is Always the Record

> **Every contact is kept locally, no matter what.** — IcomRigControl's own log is the reliable record of your contacts, independent of HRD, N1MM, or WSJT-X. These integrations are one-way, best-effort **additions** — reading from or copying to the other program. If one is closed, unreachable, or misconfigured, your own log is unaffected and nothing is lost. None of them is ever something your log depends on.


## Ham Radio Deluxe — the Logbook Bridge

The HRD bridge connects to Ham Radio Deluxe's **Logbook** database two ways. It **reads** your worked history — the callsigns, bands, grids, and states you've logged in HRD — which feeds the **Awards** window and the DX cluster's **'new one!'** highlighting so they reflect your whole operating life, not just contacts made here. And it **writes** each contact you log in IcomRigControl into HRD too, so both logs stay in step.

> **It reads a local HRD database file.** — The bridge reads HRD Logbook's local database file (a `.hrdsql` file on current HRD). It works with current HRD (v6.x) and older versions — IcomRigControl finds the right data automatically. If your HRD uses a networked server database instead of a local file, the bridge doesn't apply, and you simply rely on IcomRigControl's own log plus ADIF/LoTW.


## Turning the HRD Bridge On

1. Open **Settings → Ham Radio Deluxe**.
2. Put the full path to your HRD Logbook database file in **HRD Logbook database path** (find it in HRD under Tools → Configure → Databases).
3. Click the **HRD Bridge** toggle so it reads **HRD Bridge: ON**.
4. Click **Save Settings**.

The Installation Guide's 'Logging to Ham Radio Deluxe' chapter walks through finding the database path in detail.


## What the HRD Bridge Gives You

- **Awards reflect your HRD history** — open the Awards window and your DXCC/grid/state totals include your HRD contacts (the status line shows the HRD count).
- **'New one!' is smarter** — the DX cluster flags a spot as new against your whole HRD history, not just this session.
- **New contacts flow into HRD** — a contact logged here is added to your HRD logbook as a bonus, so you don't double-enter.


## N1MM and WSJT-X — the Two UDP Links

N1MM and WSJT-X exchange data with IcomRigControl over the network using UDP (a simple one-way messaging method). There are two independent links, in opposite directions:

| Link | Direction | What it carries |
| --- | --- | --- |
| Receive (main) | N1MM / WSJT-X → IcomRigControl | Each contact you log there is copied into IcomRigControl's log. |
| Send (optional) | IcomRigControl → N1MM / WSJT-X | Your rig's live frequency, mode, and transmit state, for another program to display. |

Most people only need the **Receive** link, so that contacts logged in a contest (N1MM) or a digital session (WSJT-X) also land in IcomRigControl's own log. The **Send** link is optional and only useful if another program can display your rig's state.


## Turning the N1MM/WSJT-X Links On

1. Open **Settings → N1MM / WSJT-X Integration**.
2. To receive contacts, turn **N1MM Receive** on and note the **Listen Port** (default `12070`).
3. In N1MM (or WSJT-X), point its contact broadcast at this computer and that **same** port number — the ports must match, which is the whole trick.
4. Optionally, to broadcast your rig state outward, enter a **Destination (IP:Port)** and turn **N1MM Send** on.
5. Click **Save Settings**.

> **The port numbers must match.** — A UDP link only works when both programs use the same port number and the right address (use `127.0.0.1` when they're on the same computer). If IcomRigControl listens on 12070, the other program must broadcast to 12070. The Installation Guide's 'Sharing Contacts with N1MM Logger+ and WSJT-X' chapter has the exact settings on each program's side.


## They Share Data, They Don't Control the Radio

> **These links can't change IcomRigControl's frequency or mode.** — The N1MM/WSJT-X UDP links are logging and status only — nothing they send changes IcomRigControl's frequency or mode. Those programs change bands by controlling the **radio directly** over a CAT connection, not through IcomRigControl. If you run them sharing the one radio (see the Installation Guide's 'Running Two Programs on One Radio'), IcomRigControl simply follows the radio and shows the new frequency — it reflects the radio, it isn't controlled by the other program.


## Which Integration Should You Use?

You don't need all of them — pick what matches how you operate:

- **If Ham Radio Deluxe is your main logbook**, turn on the **HRD bridge** so IcomRigControl sees your whole history (Awards and 'new one!' become accurate) and adds new contacts to HRD. This is the most common choice for HRD users.
- **If you run contests in N1MM**, turn on the **Receive** link so those contacts also land in IcomRigControl's log — a safety net in case anything happens to the contest log.
- **If you run FT8/digital in WSJT-X**, turn on the **Receive** link the same way, so your FT8 contacts are captured here too.
- **If you use none of these**, that's fine — IcomRigControl's own logger stands completely on its own.

You can combine them freely: HRD for your master logbook while N1MM or WSJT-X feeds in session contacts, for instance. Each is an independent toggle in Settings.


## Why Keep a Separate Local Log At All?

If you already log in HRD or N1MM, it's fair to ask why IcomRigControl keeps its own log too. The reason is resilience, borrowed from emergency-communications practice: always have a backup that doesn't depend on anything else. External programs crash, get closed, have database problems, or aren't running when you make a quick contact. IcomRigControl's own log is written the instant you click Log QSO, on your own disk, with no dependency on any other program being healthy or even present. The integrations then layer convenience on top — but if every one of them failed at once, you would still have a complete, trustworthy log. That's a deliberate safety-first design, and it's why none of these integrations can ever be a point of failure for recording a contact.


## Where Setup Lives

This chapter is about what the integrations do once they're running. The step-by-step setup — finding the HRD database file, the exact N1MM and WSJT-X settings, matching the ports, and running everything alongside IcomRigControl — is in the **Installation Guide**: the 'Logging to Ham Radio Deluxe' and 'Sharing Contacts with N1MM Logger+ and WSJT-X' chapters, plus 'Running Two Programs on One Radio' for sharing the rig.


## Troubleshooting

- **"Awards and 'new one!' don't include my HRD contacts."** Turn the **HRD Bridge** on and set the correct **HRD Logbook database path** (Settings → Ham Radio Deluxe), then Refresh the Awards window.
- **"Contacts logged in N1MM/WSJT-X don't appear in IcomRigControl."** The ports don't match. Confirm **N1MM Receive** is on, note the **Listen Port**, and point the other program's broadcast at that exact port (and the right address — `127.0.0.1` if same computer).
- **"WSJT-X is sending on port 2237 but nothing arrives."** 2237 is WSJT-X's own protocol, which IcomRigControl doesn't read. Use WSJT-X's N1MM-style contact broadcast on its Reporting tab instead (Installation Guide).
- **"Can N1MM/WSJT-X change my radio through IcomRigControl?"** No — the links are data-only (see the note above). To change bands from those programs, share the radio's CAT per the Installation Guide.
- **"A contact didn't copy to HRD."** The write is best-effort and never blocks your own log. Confirm the HRD bridge is on and the database path is writable; your contact is safely in IcomRigControl's log regardless.
- **"I stopped using one of these programs."** Just turn its toggle off in Settings and Save. IcomRigControl keeps logging to its own file as always.

That completes Part III. The next part covers the digital modes — the CW keyer, CW and RTTY decode, and saving decoded text.


# 15. The CW Keyer

*Sending Morse-code messages and voice memories at the click of a button, using the radio's own keyer.*

> **In a nutshell** — Open the **Keyer** window, type your standard CW messages into the memory slots (your CQ call, a signal report, '73', and so on), put the radio in a **CW mode**, and click **Send** next to a message to have the radio send it in Morse. The same window also fires the radio's **voice memories (T1-T8)** you recorded on the radio. **Stop CW** / **Stop Voice** halt sending. Each CW message holds up to 30 characters.


## What the Keyer Is

In CW (Morse-code) operating, you send the same things over and over — your call in a CQ, a signal report, 'thanks, 73'. A **keyer memory** stores those once so you can send them perfectly, at the right speed, with a single click, instead of tapping them out by hand each time. IcomRigControl's **Keyer** window gives you a set of these CW memories, plus buttons to play back the voice messages your radio has stored.

It's a real time-saver for calling CQ, running a pileup, or just resting your hand during a long session — and because the radio sends the Morse, it's clean and exactly timed every time.


## The Radio Does the Sending

When you click Send, IcomRigControl doesn't generate Morse audio itself — it tells the **radio's own keyer** to send the text, over the control link. That means the Morse is as clean and well-timed as the radio can make it, at the radio's set keyer speed. Two things follow from this:

- **The radio must be in a CW mode** (CW or CW-Reverse) for a CW message to go out — the keyer sends Morse on the CW carrier, not as audio.
- **The keyer speed is the radio's** — set your words-per-minute on the radio (or its menu) as usual; the memories play at that speed.

> **Why that's a good thing.** — Letting the radio key itself means your sent CW is machine-perfect and uses the radio's own keying shaping — no computer-audio artifacts, no extra latency. It's the cleanest way to send canned CW.


## Opening the Keyer

On the dashboard, click **Keyer**. A window titled **Keyer Memories** opens. Its note at the top reminds you of the essentials: CW macros are sent as Morse via the radio (it must be in a CW mode), voice memories must have been recorded on the radio first, and each CW message is capped at 30 characters. The window has two sections — **CW Keyer** and **Voice TX Memory** — and a status line.

> _[Figure: The Keyer Memories window: the CW Keyer section with memory slots M1-M8 (each a text box and a Send button), Save Messages and Stop CW, and below it the Voice TX Memory section with T1-T8 buttons and Stop Voice]_


## A Tour of the Window

The window is split into the two kinds of memory:

| Section | What it sends | How |
| --- | --- | --- |
| CW Keyer | Morse-code text messages you type (M1-M8). | The radio keys the Morse (CI-V command 17). |
| Voice TX Memory | Spoken messages you recorded on the radio (T1-T8). | The radio plays back its stored voice memory (CI-V command 28). |


## The CW Memories

The **CW Keyer** section has a row of memory slots labeled **M1** through **M8**. Each slot is a text box holding one message, with a **Send** button beside it. You type your message into the box, and clicking **Send** keys the radio and sends that text in Morse.

> **30 characters per message.** — Each CW memory holds up to 30 characters — plenty for a CQ call, a report, or a sign-off. Keep them short and standard; that's exactly what memories are for.


## Editing Your CW Messages

The memories come pre-filled with common messages that use a placeholder callsign. Make them yours:

1. Click in a memory's text box (M1, M2, …).
2. Type your message, substituting your own callsign where a placeholder like `MYCALL` appears (for example, change `CQ CQ CQ DE MYCALL MYCALL K` to use your call).
3. Click **Save Messages** to keep your edits so they're there next time.

> **Replace MYCALL with your callsign.** — The default messages contain `MYCALL` as a stand-in. Edit each one to use your real callsign before you send it — otherwise you'll transmit the literal word 'MYCALL' in Morse. Click **Save Messages** after editing so you only have to do it once.


## Sending and Stopping CW

1. Make sure the radio is in a **CW mode** (use the dashboard's CW mode button).
2. Click **Send** next to the message you want. The radio keys up and sends it in Morse at your keyer speed.
3. To stop partway through — for example if someone comes back to your CQ — click **Stop CW**.

> **Running a CQ.** — Put your CQ call in M1 and a short 'thanks/73' in another slot. Click M1 to call; when someone answers, stop if needed, work them, then fire the 73 memory. It turns repetitive sending into single clicks and keeps your fist fresh.


## The Default Messages

Out of the box the first few memories are filled with typical CW messages to get you started (you'll edit the callsign in each):

| Slot | Default message | Use |
| --- | --- | --- |
| M1 | `CQ CQ CQ DE MYCALL MYCALL K` | Calling CQ |
| M2 | `MYCALL` | Just your call (answering, tail-ending) |
| M3 | `R TU 73 GL` | Roger, thanks, 73, good luck — a sign-off |
| M4 | `QRZ? DE MYCALL` | 'Who's calling me?' after a CQ |

The remaining slots start empty for you to fill with whatever you send often — a contest exchange, a name/QTH macro, or a 'please copy' message. Edit them all to use your callsign and click **Save Messages**.


## Voice Memories (T1-T8)

The **Voice TX Memory** section plays back the spoken messages stored in the radio — a recorded CQ or 'please copy', for phone operating. The buttons are labeled **T1** through **T8**, matching the radio's voice-memory slots. Click one to play it (the radio transmits it); click **Stop Voice** to halt.

> **Record voice memories on the radio first.** — IcomRigControl can *trigger* the radio's voice memories, but it cannot record them — you record T1-T8 on the radio itself (using its microphone and menu), as its manual describes. Once they're recorded, the T1-T8 buttons here fire them. A button for a slot you never recorded will simply send nothing.


## Putting the Memories to Work

A little thought about what you put in each slot turns the keyer into a genuine operating aid. A few common setups:

- **Calling CQ.** Put your full CQ in M1. Click it, listen, click it again if no one answers — you can call for ages without tiring, and every call is identical and clean.
- **Running stations.** Keep a short 'TU 73' or 'TU DE MYCALL' in one slot to sign off each contact, and 'QRZ?' in another to ask who's next in a pileup. Working a run becomes a rhythm of clicks.
- **Contesting.** Store your exchange (for example a signal report and serial or section) so you send it the same way every time, quickly, without fumbling under pressure.
- **Casual chatting.** A 'name/QTH' macro ('OP JIM QTH GA') saves re-sending the basics in every ragchew.
- **Answering.** Just your callsign in a slot lets you tail-end or answer a CQ with one click.

Because the radio sends the Morse at your set speed, everything above comes out crisp and consistent — which is easier for the other operator to copy than hand-sent CW, especially at speed. Spend a few minutes filling the slots the way you like to operate, click **Save Messages**, and they're ready every time you open the keyer.


## Receive-Only Still Applies

> **The keyer transmits — and Receive-Only blocks it.** — Both CW memories and voice memories key the transmitter, so they obey the master **Receive-Only** switch. If Receive-Only is on (the red 'TRANSMIT INHIBITED' banner), Send does nothing — turn it off to send. As always, you are responsible for identifying and operating legally.


## Troubleshooting

- **"I clicked Send but no CW went out."** The radio must be in a **CW mode** — set it with the dashboard's CW button. Also confirm **Receive-Only** is off (no red banner).
- **"It sent the word 'MYCALL' in Morse."** You didn't edit the default message. Change `MYCALL` to your real callsign in the memory box and click **Save Messages**.
- **"The CW is too fast or too slow."** Speed is the radio's keyer speed, not a program setting — adjust words-per-minute on the radio.
- **"A voice memory button does nothing."** That slot hasn't been recorded on the radio. Record T1-T8 on the radio itself first; then the buttons play them.
- **"My edited messages were gone next time."** Click **Save Messages** after editing so they persist.
- **"How do I stop a long message mid-send?"** Click **Stop CW** (for Morse) or **Stop Voice** (for a voice memory). Turning on Receive-Only also halts transmit immediately.

The next chapter covers decoding CW you receive — reading Morse on the screen, and the Zero Beat and CW Auto tuning aids.


# 16. CW Decode & Zero Beat

*Reading Morse code on the screen, and letting the program tune you exactly onto a signal.*

> **In a nutshell** — Open the **CW Decode** window, tune in a Morse signal, and click **Start** — the decoded letters scroll across the screen. Set **Pitch (Hz)** to the tone you like to listen to (600 is typical); the **WPM** readout shows the sending speed. **Zero Beat** nudges the radio so the signal lands exactly on your pitch; **CW Auto** does that *and* narrows the filter. Use **Save…** to keep the text. Decoding is from the received audio, so it copies clean CW well and struggles with poor sending or heavy noise.


## What CW Decode Is

CW (Continuous Wave) is Morse code. CW Decode listens to the Morse you're receiving and prints the letters on the screen in real time, so you can read a contact even if your own Morse copying is rusty. It also measures the sending speed and helps you tune precisely onto the signal.

The decoding is done from the **received audio** — IcomRigControl listens to the tone the radio produces, the same tone you hear, and turns the dits and dahs into text. (The radio doesn't send its own decoded text over the control link, so decoding from audio is the only way — and it's how every software CW reader works.)


## An Honest Word on Software CW Readers

> **A good ear still beats the software.** — Software CW readers copy **clean, machine-sent CW** (like a keyer or a computer) very well. They **degrade on poor sending** — an uneven 'fist', bad spacing — and on **QSB** (fading) and **QRM** (interference). Expect excellent copy on strong, well-sent signals and imperfect copy on weak or sloppy ones. Treat the decoded text as a helpful aid, not gospel; your ears, with practice, still outperform it on difficult signals. This is inherent to the problem, not a limitation unique to IcomRigControl.


## Opening the Window

On the dashboard, click **CW Decode**. A window titled **CW Decode** opens. Across the top are its controls — **Start**, **Stop**, **Clear**, **Save…**, a **Pitch (Hz)** box, the **WPM** readout, **Zero Beat**, **CW Auto** (with a **Filter** box), a **Reverse** toggle, and a tuning hint. Below is the scrolling decoded-text area, with a status line at the bottom.

> _[Figure: The CW Decode window: Start/Stop/Clear/Save controls, the Pitch (Hz) box and WPM readout, the Zero Beat and CW Auto buttons with the Filter box, the Reverse toggle, and the scrolling decoded text]_


## Starting and Stopping Decode

1. Tune in a CW signal (the radio should be in a CW mode, and you should hear the Morse tone).
2. Click **Start**. The program begins listening and decoded letters start appearing in the text area.
3. Click **Stop** to pause decoding, **Clear** to empty the text area, and **Save…** to write the text to a file (see the Saving chapter).

> **Decode uses the radio's audio.** — For decode to work, the program needs the radio's received audio (its USB sound device). On Windows this shares with other audio features; on a Raspberry Pi the audio device may be exclusive, so run one audio feature at a time there. See the Installation Guide if decode never shows anything on a Pi.


## Setting the Pitch

The **Pitch (Hz)** box is the tone you prefer to hear a CW signal at — most operators use something around **600 Hz**. It matters for two reasons: it's the tone the decoder expects to find, and it's the target the Zero Beat function tunes the signal onto. Set it to the CW pitch (sometimes called 'CW tone' or 'sidetone') you've set on your radio, so the decoder and the radio agree.

> **Match the pitch to your radio.** — Whatever CW pitch your radio is set to (often 600 Hz by default), enter the same number here. Then a signal you've tuned to sound 'right' to your ear is also where the decoder and Zero Beat expect it — everything lines up.


## The Speed (WPM) Readout

As it decodes, the window shows the sending speed in **WPM** (words per minute) — for example '22 WPM'. It tracks the speed of whatever you're copying and adapts as it changes. It's handy for knowing whether a station is sending faster than you can comfortably copy by ear, and for matching your own sending speed to theirs.


## Zero Beat — Tune Me Onto the Signal

Getting exactly onto a CW signal by ear takes practice — too high or too low and you're off frequency, which matters for a clean contact. **Zero Beat** does it for you: it measures the tone you're actually receiving, compares it to your **Pitch** setting, and nudges the radio's frequency so the signal lands precisely on your pitch.

1. Tune roughly onto the CW signal so you can hear it.
2. Click **Zero Beat**. The program measures the received tone and retunes the radio to put it exactly on your set pitch.
3. The signal is now zero-beat — on your intended frequency — ready to answer.

> **The tuning hint helps too.** — A small tuning hint near the buttons shows how far off you are (which way to nudge), so even without clicking Zero Beat you can fine-tune by hand. Zero Beat just does that last step automatically.


## CW Auto — Zero Beat Plus Filter

**CW Auto** goes one step further than Zero Beat: it tunes you onto the signal *and* narrows the radio's receive **filter** to cut interference and noise around it, in a single click — handy on a crowded band. Next to it is a **Filter** box where you choose which of the radio's filter settings (1, 2, or 3) CW Auto selects; the default is 2.

1. Set the **Filter** number to the radio filter you want CW Auto to use (1, 2, or 3).
2. Tune roughly onto the signal, then click **CW Auto**.
3. The program zero-beats the signal onto your pitch and switches the radio to that filter — leaving you tuned in and filtered in one move.

> **Zero Beat vs CW Auto.** — Use **Zero Beat** when you only want to tune onto the signal and leave your filter as it is; use **CW Auto** when you also want the narrower filter applied automatically. Zero Beat never changes your filter; CW Auto does.


## The Reverse Toggle

The **Reverse** toggle handles CW-Reverse operation (listening on the opposite sideband of the CW signal). It flips the direction Zero Beat tunes, so that zero-beating works correctly whether you're in normal CW or CW-Reverse. If Zero Beat ever seems to tune you the *wrong* way, toggling Reverse corrects it.

> **The one thing to confirm on your radio.** — Which way is 'normal' depends on your radio's CW setup. If a Zero Beat moves the signal away from your pitch instead of onto it, flip the **Reverse** toggle — that matches the program to your radio's CW sideband. Once it's right for your setup, leave it.


## Reading and Saving the Text

Decoded letters scroll through the main text area as they're copied. Use **Clear** to start fresh (for a new contact, say), and **Save…** to write the decoded text to a file you can keep or print — covered in the 'Saving & Printing Decoded Text' chapter. The text is yours to copy out of the window as well.

> **Use it as a safety net, not a crutch.** — The best way to use CW decode is alongside your own copying: read by ear, and glance at the decoded text to catch a callsign you missed or confirm a number. That pairing — ears plus screen — gives you the best of both, and it steadily improves your own copying because you can check yourself against the decode on the signals it handles well. On a difficult signal where the decode falters, trust your ears; on a clean one, let the screen carry the routine parts.


## Troubleshooting

- **"Nothing is decoding."** Click **Start**; confirm the radio is in a CW mode, you can hear the Morse, and the program has the radio's audio (on a Pi, run only one audio feature at a time).
- **"The text is garbage."** The signal may be weak, fading, in noise, or poorly sent — software readers struggle with those. Try Zero Beat/CW Auto to center and filter it, and check the **Pitch** matches your radio's CW tone.
- **"Zero Beat tunes the wrong way."** Flip the **Reverse** toggle to match your radio's CW sideband.
- **"CW Auto didn't narrow the filter."** Set the **Filter** box to a valid filter number (1, 2, or 3) your radio supports, then try again. Zero Beat alone never changes the filter — that's CW Auto's job.
- **"The WPM looks wrong."** It adapts to what's being sent; on garbled or very weak copy the speed estimate wanders. It settles on clean, steady signals.
- **"Decode works on Windows but not on my Pi."** ALSA often gives the audio device to one program at a time; close other audio features (web remote, Band DVR, RTTY) and try again.

The next chapter covers RTTY — decoding radioteletype and transmitting it from the keyboard.


# 17. RTTY Decode & Transmit

*Reading radioteletype, auto-measuring a signal's shift and speed, and typing RTTY on the air.*

> **In a nutshell** — Open the **RTTY Decode** window and click **Start** to read radioteletype on the screen. If a signal won't resolve, click **Reverse** (mark/space swapped) or **Auto** (measures the signal's shift and speed and sets the profile for you). To transmit, type in the box and click **Send**, or turn on **Live TX** to key the radio and type live like a teleprinter. RTTY is a rigid machine standard, so it copies more reliably than CW — the usual gotchas are tuning and mark/space reversal.


## What RTTY Is

RTTY (radioteletype) is one of the oldest keyboard-to-keyboard digital modes — teleprinters sending text as two alternating tones (a 'mark' and a 'space'). It uses the Baudot/ITA2 code at a standard 45.45 bauds with a 170 Hz shift between the tones. IcomRigControl decodes it from the received audio and can also transmit it, turning the RTTY window into a full send-and-receive terminal.

Because RTTY follows a rigid machine standard (fixed speed and tone spacing), it generally copies **more reliably than CW** — there's no 'fist' to vary. The two things that trip people up are **tuning** (getting the two tones landed right) and **mark/space reversal** (hearing the tones swapped), both of which the window has a control for.


## Opening the Window

On the dashboard, click **RTTY Decode**. A window titled **RTTY Decode** opens. Across the top: **Start**, **Stop**, **Clear**, **Save…**, a **Reverse** toggle, and an **Auto** button, with a **profile line** showing the current speed and shift. The middle is the scrolling decoded text. Near the bottom is a **send box** with a **Send** button and a **Live TX** toggle, and a status line.

> _[Figure: The RTTY Decode window: Start/Stop/Clear/Save, the Reverse toggle and Auto button, the profile line, the scrolling decoded text, and the send box with Send and the Live TX toggle]_


## Starting and Stopping Decode

1. Tune in a RTTY signal (you'll hear the characteristic two-tone 'diddle').
2. Click **Start**. Decoded text begins scrolling across the window.
3. Use **Stop** to pause, **Clear** to empty the text, and **Save…** to write it to a file (see the Saving chapter).

> **Decode uses the radio's audio.** — Like CW decode, RTTY decode listens to the radio's received audio (its USB sound device). On Windows it shares with other audio features; on a Raspberry Pi the device may be exclusive, so run one audio feature at a time there.


## The Reverse Toggle

RTTY's two tones can be received the right way round or swapped, depending on sideband and how the other station is set up. If a signal sounds like RTTY but decodes as gibberish, the mark and space are probably reversed. Click the **Reverse** toggle to swap them; the text should snap into readable words. Reverse can be flipped live while decoding, so just try it if copy looks wrong.

> **Gibberish? Try Reverse first.** — Reversed mark/space is the single most common RTTY snag. Before assuming a signal is too weak, toggle **Reverse** — a huge fraction of 'it won't decode' cases are simply the tones swapped.


## Auto — Measure Shift and Speed

Most RTTY is 45.45 baud / 170 Hz shift, but not all — some stations use other speeds (50, 75 baud) or shifts (425, 850 Hz). The **Auto** button measures the signal you're receiving: it finds the two tones actually present (giving the shift) and times the bits (giving the baud), then switches the decoder to match.

1. Tune in the RTTY signal and let it run for a second or two.
2. Click **Auto**. The program listens briefly, measures the shift and speed, and switches the decoder's profile to fit.
3. The profile line updates to show what it found, and decoding continues on the new settings.

> **What Auto is good for.** — If a station won't resolve at the standard settings — maybe it's a wide-shift or faster RTTY — Auto adapts the decoder to it without you knowing the exact numbers. For ordinary 45.45/170 RTTY you rarely need it, but it's there for the odd one out.


## The Profile Line

A line near the top shows the **current RTTY profile** — the speed and shift the decoder is using, for example '45.45 baud · 170 Hz shift'. It updates live when **Auto** changes the settings, so you can always see exactly what the decoder is set to. If it doesn't match the signal, that's your cue to run Auto (or check Reverse).


## Reading and Saving the Text

Decoded text scrolls through the main area. **Clear** starts a fresh page; **Save…** writes the decoded text to a file you can keep or print (see the 'Saving & Printing Decoded Text' chapter). You can also select and copy text straight out of the window.


## Transmitting RTTY

The RTTY window is a full terminal — you can send as well as receive. There's a **send box** (it hints 'Type to transmit (RTTY)') with a **Send** button, plus a **Live TX** toggle for a continuous keyboard mode.

1. Make sure the radio is set up to transmit RTTY (typically a data mode with USB audio as the transmit source).
2. Type your text in the send box.
3. Click **Send** to transmit the whole line at once, or use **Live TX** (below) to type live.

> **What you send is echoed.** — Text you transmit is echoed into the window (marked so you can tell your sent text from received text), so the window reads like a true back-and-forth teleprinter conversation.


## Send Versus Live TX

There are two ways to transmit, for two styles of operating:

| Control | How it works | Best for |
| --- | --- | --- |
| Send | Transmits the whole line you typed, then returns to receive. | Prepared overs — type it, check it, send it. |
| Live TX (toggle) | Keys the radio and keeps it keyed, sending each character as you type it (like a real teleprinter), with idle tone between. | A live, conversational ragchew. |

> **Turn Live TX off to stop transmitting.** — With **Live TX** on, the radio stays keyed so your typing goes out immediately. When you're done sending, turn Live TX off to drop back to receive. For a one-shot over, **Send** keys only for the length of the message and unkeys itself.


## Receive-Only Still Applies

> **RTTY transmit obeys Receive-Only.** — Both **Send** and **Live TX** key the transmitter, so they respect the master **Receive-Only** switch. If Receive-Only is on (the red 'TRANSMIT INHIBITED' banner), nothing transmits — turn it off to send. Live TX also always drops the key when you turn it off or close the window, so the radio is never left keyed.


## Tuning Tips

- **Watch the waterfall.** RTTY shows as two close parallel lines; center them in the radio's RTTY passband for best copy.
- **If it's gibberish, toggle Reverse** before anything else — swapped tones are the usual cause.
- **If the speed/shift look unusual, click Auto** to match a non-standard signal.
- **Keep your transmit level clean** — set RTTY transmit audio so the radio's ALC stays low (see the Meters chapter), which keeps your signal readable at the other end.

> **Where to find RTTY.** — RTTY clusters in well-known parts of each band — commonly the lower end of the digital segments (for example around 14.080-14.100 MHz on 20 meters), and it's very active during the big RTTY contests (like the ARRL RTTY Roundup, which IcomRigControl's logger has a contest mode for). The waterfall makes RTTY easy to spot — look for the pair of close parallel lines — so sweep the digital sub-bands, watch for that signature, and click onto one to start copying.


## Troubleshooting

- **"It won't decode / it's gibberish."** Toggle **Reverse** first (swapped mark/space is the usual cause). If still wrong, click **Auto** to match the signal's shift and speed, and make sure you're tuned so both tones are in the passband.
- **"Nothing decodes at all."** Click **Start**, confirm you can hear the RTTY, and that the program has the radio's audio (on a Pi, run only one audio feature at a time).
- **"Send does nothing."** Confirm **Receive-Only** is off, and that the radio is set to transmit RTTY audio (a data mode with USB as the modulation source).
- **"My RTTY sounds distorted to others."** Transmit audio level is too high — lower it so the radio's ALC barely moves (Meters chapter).
- **"Live TX left the radio keyed."** Turn the **Live TX** toggle off (or turn on Receive-Only) to unkey; it also unkeys automatically when you close the window.
- **"The profile line says 45.45/170 but this signal is different."** Click **Auto** while the signal is coming in to measure and switch to its actual shift and speed.
- **"Letters are fine but numbers/punctuation come out as letters (or vice-versa)."** RTTY switches between a 'letters' and a 'figures' character set with shift codes; if a shift code is missed in noise, the text can land in the wrong set until the next shift. Copy usually re-syncs within a word or two — a brief, normal artifact of weak RTTY, not a setting you need to change.
- **"There's a gap, then my receive text resumes mid-word after I transmit."** That's expected: while you transmit you aren't decoding. Finish your over, drop back to receive, and copy continues.

The next chapter covers saving and printing the decoded CW and RTTY text you've captured.


# 18. Saving & Printing Decoded Text

*Keeping a copy of the CW and RTTY you've decoded — and getting it onto paper.*

> **In a nutshell** — Both the CW Decode and RTTY Decode windows have a **Save…** button that writes everything in the text area to a plain-text file under **Documents → IcomRigControl → Decoded**, named for the mode and the time. To print, open that file in any text editor (Notepad, TextEdit, and so on) and use its **Print** command. There's no direct 'Print' button in the program, because plain-text files print cleanly from any editor on any system.


## What the Save Button Does

As you decode CW or RTTY, the text builds up in the window's text area. The **Save…** button (in both the CW Decode and RTTY Decode windows) takes whatever is currently shown and writes it to a file on your computer, so you have a permanent copy you can reopen, keep, email, or print. It's the answer to 'I decoded that — can I keep it?' and 'can the RTTY messages be printed out?'.

Saving doesn't stop or clear the decode — it just captures the current contents to a file. You can keep decoding and Save again later to capture more.


## Where the Files Are Saved

Saved decode files go in a tidy, predictable place: your **Documents** folder, in an **IcomRigControl** folder, in a **Decoded** sub-folder:

```
Documents\IcomRigControl\Decoded\
```

The program creates that folder for you the first time you save. Because it's under your own Documents, it's easy to find, back up, and reach from any other program (a text editor, your email, a word processor).

> **Your Documents may be in the cloud.** — On many Windows PCs Documents lives in OneDrive, and on a Mac it can be in iCloud Drive. That's fine — your saved decode files just sync along with the rest of your Documents. If you don't want them in the cloud, move or exclude the folder, as covered in the Installation Guide's files-and-backups chapter.


## How the Files Are Named

Each save gets a name that tells you the mode and when it was made, so files never overwrite each other and are easy to sort:

| Decoded from | File name looks like |
| --- | --- |
| CW Decode | `CW_<timestamp>.txt` — for example `CW_2026-12-02_1830.txt` |
| RTTY Decode | `RTTY_<timestamp>.txt` — for example `RTTY_2026-12-02_1830.txt` |

The **CW_** or **RTTY_** prefix tells you which mode it came from at a glance, and the timestamp (date and time) keeps every save as its own file in chronological order.


## The File Format

The files are **plain text** (`.txt`) — just the decoded characters, nothing else. Plain text is the most universal, future-proof format there is: every computer can open it, it never goes out of date, it's tiny, and it prints cleanly from any program. There's no special reader needed and nothing proprietary about it.


## Opening a Saved File

Open a saved file the way you'd open any text file:

| System | How to open it |
| --- | --- |
| Windows | Double-click the file (it opens in Notepad), or open it from within Notepad / WordPad / any editor. |
| macOS | Double-click it (it opens in TextEdit), or open it from within TextEdit. |
| Linux / Raspberry Pi | Open it in your text editor (gedit, Mousepad, nano, and so on). |

You can also browse to the **Documents\IcomRigControl\Decoded** folder directly in your file manager and open any save from there.


## Printing It

To get a decode onto paper, open the saved file and print from the editor:

1. Open the `.txt` file in any text editor (see the table above).
2. Use the editor's **File → Print** command (or press **Ctrl+P** on Windows/Linux, **Command+P** on a Mac).
3. Choose your printer and print as you would any document.

> **Printing a net or message log.** — Decoding a net's check-ins or a formal message and need a paper copy for the record? Save it, open the file, and print — you get a clean, dated transcript on paper. Because it's plain text, it prints exactly what was decoded, with no formatting surprises.


## Why There's No Direct Print Button

> **Save-then-print is deliberate.** — IcomRigControl runs on Windows, macOS, Linux, and the Raspberry Pi, and printing works very differently on each — there's no single, reliable way to print directly from the program on all of them. Saving to a plain-text file sidesteps that entirely: every one of those systems already has a dependable way to open and print a `.txt` file. So 'Save… then print from your editor' is the cross-platform answer, and it also leaves you a permanent copy, not just a one-off printout.


## Clear Versus Save

The two buttons do opposite things, so it's worth being clear:

- **Save…** writes the current text to a file — a copy you keep. The on-screen text stays where it is.
- **Clear** empties the on-screen text area to start fresh — it does **not** save anything first.

> **Save before you Clear.** — If you want to keep what's on screen, click **Save…** first, then **Clear**. Clearing discards the on-screen text and can't be undone — but any files you already saved are untouched. A good habit is to Save at the end of a contact or net, then Clear for the next one.


## What Exactly Gets Saved

A save captures the **decoded characters currently in the window** — the running text you've been reading — exactly as decoded. A few things worth knowing about what that includes:

- **It's what's on screen now.** If you Cleared earlier, only the text since then is saved; if you've been decoding a long while, the whole scrollback is saved.
- **It's the decode, warts and all.** If a weak or sloppy signal produced garbled letters, those are saved too — the file is a faithful copy of what was decoded, not a cleaned-up version.
- **For RTTY, your transmitted text is part of the conversation.** Because the RTTY window echoes what you send into the same text area, a save of a two-way RTTY contact captures both sides as they appeared.

If you want a tidy file, decode the part you care about, Save it, and edit out any garble afterward in your text editor — it's plain text, so it's easy to trim. And since each Save is a fresh timestamped file, you can save repeatedly through a session without ever losing an earlier capture.


## Good Uses for Saved Text

- **A record of a contact** — keep the decoded exchange from an interesting CW or RTTY QSO.
- **Formal messages** — save and print a decoded message for the paper trail, handy in traffic handling and emergency communications.
- **Net logs** — capture a net's check-ins or bulletins and print them for the net control's records.
- **Practice and review** — save a decode and compare it against your own copying to improve your CW.
- **Troubleshooting a signal** — keep a sample of a troublesome decode to study tuning or Reverse settings later.


## Keeping the Folder Tidy

Because every Save makes a new, timestamped file, the Decoded folder gradually fills up — which is fine (the files are tiny), but you may want to prune it now and then. Just open **Documents\IcomRigControl\Decoded** in your file manager and delete the files you no longer need, the same as any other files. There's nothing special about them, so housekeeping is ordinary file management. Backing up your **Documents\IcomRigControl** folder (Installation Guide) captures these along with your log.


## Troubleshooting

- **"Save… didn't seem to do anything."** It writes silently to the Decoded folder and the status line notes it. Open **Documents\IcomRigControl\Decoded** to find the newest `CW_` or `RTTY_` file.
- **"I can't find the file."** It's under **Documents → IcomRigControl → Decoded**. Remember Documents may be redirected into OneDrive (Windows) or iCloud (Mac) — look there if your Documents sync to the cloud.
- **"The file is empty."** You saved when the text area was empty (or just after Clear). Decode some text first, then Save.
- **"There's no Print button in the window."** By design — Save the file, open it in a text editor, and print from there (see above).
- **"I cleared the window and lost the text."** Clear doesn't save first. If you hadn't saved, that on-screen text is gone; make a habit of Save-before-Clear. Previously-saved files are unaffected.
- **"Can I edit a saved file?"** Yes — it's plain text. Open it in any editor, change or annotate it, and save it like any document.
- **"Which time is in the file name?"** The timestamp uses your computer's local time at the moment you saved — so files sort in the order you made them. (The contact times inside your QSO log, by contrast, are in UTC.)
- **"The text runs together with odd line breaks in an old editor."** Very old editors can mishandle line endings; open the file in a current editor (Notepad, TextEdit, or any modern one) and it displays correctly.

That completes Part IV. The next part moves into chasing DX — the DX Cluster, spot alerts, propagation, grey-line timing, and push alerts.


# 19. The DX Cluster

*A live feed of who's on the air where — with one-click tuning, 'new one!' highlighting, and spot posting.*

> **In a nutshell** — A **DX cluster** is a shared, live list of stations other operators are hearing right now. Open the **DX Cluster** window, enter a cluster **Host** and your **Login call**, click **Connect**, and spots stream in. Click **Tune** on any spot to jump the radio straight to it. A gold **★** marks spots that would be a 'new one' for you, and you can post your own spots with the **Spot It** button.


## What a DX Cluster Is

A DX cluster is a worldwide network where operators post 'spots' — short reports saying 'I'm hearing this station on this frequency right now.' Connect to one and you get a live stream of what's active across the bands, contributed by hams everywhere. It's the fastest way to find rare DX, see which bands are open, and pounce on a station the moment someone hears it — without endlessly tuning around yourself.

IcomRigControl connects to a cluster over the internet, shows the spots in a table, lets you click straight onto any of them, highlights the ones you still need, and lets you contribute spots back to the network.


## Opening the Window

On the dashboard, click **DX Cluster**. A window titled **DX Cluster** opens. Along the top are the connection controls; below them a 'report a spot' row; then the live spots table; and a spot count at the bottom. It stays open beside the dashboard so you can watch the waterfall and your meters while spots roll in.

> _[Figure: The DX Cluster window: the Host/Port/Login call connection row with Connect, the ★ New only filter and new count, the 'Report a spot' row, and the spots table with UTC/kHz/DX/Comment/Spotter columns and Tune buttons]_


## Connecting to a Cluster

1. In the **Host** box, enter a cluster address (for example `dxc.nc7j.com`), and set the **Port** if needed.
2. In **Login call**, enter your callsign — clusters identify you by your call.
3. Click **Connect**. Spots begin appearing in the table as they come in.
4. Click **Disconnect** when you're done.

> **Your cluster settings are remembered.** — The host, port, and login call are saved, so next time you just click Connect. You can also set them ahead of time in Settings. If you don't have a favorite cluster, a public one like the example host is a fine place to start.


## The Connection Fields

| Field | What to enter |
| --- | --- |
| Host | The cluster's internet address (e.g. `dxc.nc7j.com`). This is the server you connect to. |
| Port | The cluster's port number (clusters use a telnet port; the default is filled in for you). |
| Login call | Your callsign — the cluster uses it to log you in and attribute any spots you post. |


## The Spots Table

Each row is one spot — someone, somewhere, reporting a station they're hearing. The columns are:

| Column | Shows |
| --- | --- |
| UTC | The time the spot was posted (in UTC). |
| kHz | The frequency the spotted station is on, in kilohertz. |
| DX | The callsign of the station being spotted — with a gold ★ in front if it's a 'new one' for you. |
| Comment | The spotter's note (mode, signal, split info, and so on). |
| Spotter | The callsign of the operator who posted the spot. |
| Tune | A button that jumps your radio to this spot's frequency. |

Spots scroll in newest-first as they arrive, so the top of the table is always the latest activity.


## Reading a Spot

The **Comment** field is where spotters pack useful detail in shorthand. Learning to read it saves you time and tells you *how* to work the station, not just where:

- **A mode** — 'FT8', 'CW', 'SSB', 'RTTY' — tells you what you'll need to be set up for before you tune there.
- **'UP' or 'up 2' / 'QSX 5'** means the DX is working **split** — listening higher than their transmit frequency. You'd transmit up by that amount, not on their frequency. (Rare DX almost always runs split to manage the pileup.)
- **A signal note** — '599', 'loud', 'weak', 'building' — hints at whether it's workable from your area.
- **'NOW', 'QRT', 'gone'** — whether it's active this moment or has stopped.
- **The Spotter's call and location** hint at whether the station is reaching your part of the world — a spotter near you hearing it is encouraging.

> **Split operation, in brief.** — If a comment says 'UP', don't call on the DX's frequency — they're listening higher up. Set your radio to split and transmit in their listening range. Working split correctly is the key to cracking a big pileup; a spot's comment is often how you learn they're running it.


## Click Tune to Jump to a Spot

The window's reminder says it all: **'Click Tune on any spot to QSY the radio to it.'** ('QSY' is ham shorthand for 'change frequency.') When a spot looks interesting, click its **Tune** button and the radio jumps straight to that station's frequency — no typing, no dialing. It's the fastest path from 'someone's hearing a rare one' to 'I'm listening to it too.'

1. Spot a station you want in the table.
2. Click its **Tune** button.
3. The radio QSYs to that frequency; check the big readout and start listening. Fine-tune by ear or with Zero Beat (for CW) as needed.

> **Tune, then look at the waterfall.** — After clicking Tune, glance at the spectrum waterfall — you'll often see the spotted station right there, and can nudge exactly onto it. The cluster tells you where to look; the waterfall confirms it.


## The ★ 'New One!' Markers

A gold **★** in front of a spot's callsign means working that station would be a **'new one'** for you — a DXCC entity you haven't worked yet, based on your own log (and your Ham Radio Deluxe history if the HRD bridge is on). It turns the firehose of spots into a focused list: the ★ spots are the ones worth chasing for award progress. The next chapter, 'Smart DX Spot Alerts,' explains this detection in detail.


## Filtering to New Ones Only

When you're hunting new countries, you don't want to wade through spots for entities you already have. The **★ New only** toggle hides everything except the new ones, so the table shows just what would advance your DXCC. A live count, **'★ N new'**, tells you how many new ones are currently spotted.

1. Click the **★ New only** toggle to show only new-one spots.
2. Watch the **★ N new** count to see how many are up right now.
3. Click the toggle again to go back to all spots.


## Reporting a Spot of Your Own

When you hear something worth sharing, post it to the cluster so others can find it. The 'Report a spot' row has everything you need:

1. Enter the station's **Call** (for example `JA1XYZ`).
2. Enter the frequency in **kHz** — or click **Use radio** to fill it in from your current frequency.
3. Add a short **Comment** if you like (mode, signal — 'FT8, nice sig').
4. Click **Spot It**. Your spot goes out to the cluster, attributed to your login call, and everyone connected can see it.

> **Use radio fills the frequency for you.** — If you're listening to the station you want to spot, just click **Use radio** and the kHz box fills with exactly where you're tuned — no need to read and type the frequency. Then add the call and click Spot It.


## Clearing and the Spot Count

The spots table fills up over a session. **Clear** empties it to start fresh — handy after a band change or when the list gets long. A count at the bottom shows how many spots are currently listed (for example '**120 spots**'), so you can see activity at a glance.


## Troubleshooting

- **"No spots are appearing."** Confirm you clicked **Connect**, the **Host** address is correct and reachable, and your **Login call** is filled in. A wrong host or no internet means nothing arrives.
- **"It connected but then stopped."** Clusters occasionally drop connections. Click **Disconnect** then **Connect** again; if one host is flaky, try another cluster address.
- **"Clicking Tune didn't move the radio."** Make sure you're connected to a real radio (not Demo mode), and that the spot's frequency is within the radio's range.
- **"No ★ markers at all."** Either you've worked everything spotted (unlikely on a busy band) or your worked history isn't loaded — enable the HRD bridge to include your full log (see the next chapter and the Awards chapter).
- **"My Spot It didn't seem to post."** Confirm you're connected and your Login call is set; some clusters restrict posting to logged-in users. Check the station call and frequency are valid.
- **"The table is overwhelming."** Turn on **★ New only** to focus on new ones, and use **Clear** to reset the list.
- **"I tuned to a spot but can't work the station."** Check the comment for **split** operation ('UP') — if they're listening off their transmit frequency, calling on top of them won't be heard. Also, a spotted station may have moved on, or there may be a big pileup between you and them.

The next chapter goes deeper into the 'new one!' detection — how IcomRigControl decides what's new, and the phone alerts it can send when one appears.


# 20. Smart DX Spot Alerts & "New One!" Detection

*How IcomRigControl decides a spot is worth chasing — and tells you the moment one appears.*

> **In a nutshell** — IcomRigControl compares every incoming DX cluster spot against the countries (DXCC entities) you've already worked — from your own log plus your Ham Radio Deluxe history — and flags the ones you still need with a gold **★**. You can filter to just those, see a live count, and get a **phone alert** when a genuinely new country is spotted. It turns a flood of spots into a short list of the ones that advance your DXCC.


## What 'a New One' Means

In DX chasing, 'a new one' is a station whose **DXCC entity** (country/territory) you haven't worked before — the contact that moves your DXCC total up by one. Among hundreds of spots, only a few are new ones for any given operator, and they're the ones you don't want to miss. IcomRigControl's job here is to pick those out automatically so you don't have to remember which of the ~340 entities you still need.


## How the Detection Works

For each spot that arrives on the DX cluster, IcomRigControl:

1. Reads the spotted station's **callsign** and works out its **DXCC entity** from the callsign's prefix.
2. Checks that entity against the set of entities you've **already worked**, built from your logs.
3. If you haven't worked that entity, it flags the spot as new — the gold **★** — and counts it.

All of this happens live, as spots stream in, so the ★ marks and the 'new' count always reflect your current standing.


## Why It Checks the DXCC Entity

The detection is **entity-based**, not just callsign-based — and that's deliberate. For DXCC, what matters isn't whether you've worked that exact operator, but whether you've worked that **country**. If you need, say, Mongolia, then *any* Mongolian station spotted is a new one for you, even one you've never seen before; and a station in a country you already have isn't new even if the specific call is unfamiliar. Flagging by entity matches how the award actually works, so the ★ points at genuine DXCC progress.

> **Prefix to country.** — IcomRigControl maps a callsign's prefix to its DXCC entity using a built-in table of the common entities. That's how a spot for 'JA1XYZ' is recognized as Japan, or 'ZL...' as New Zealand, and compared against what you've worked. See 'the honest limits' below for the edges of that table.


## Where Your Worked History Comes From

The 'entities you've already worked' set is built from your logs, so the more complete your logged history, the more accurate the flagging. Two sources feed it:

- **IcomRigControl's own log** — every contact you've logged here counts immediately.
- **Ham Radio Deluxe** — your whole HRD logbook history, **if** the HRD bridge is enabled in Settings.


## Including Your HRD History

> **Enable the HRD bridge for accurate 'new one' flags.** — If most of your DXCC history lives in Ham Radio Deluxe but the HRD bridge is off, IcomRigControl only knows about contacts logged in this program — so it may flag countries you've actually already worked (in HRD) as 'new'. Turn on the HRD bridge (Settings → Ham Radio Deluxe) so the detection sees your real history and the ★ marks are trustworthy. The Awards chapter and the Installation Guide's HRD chapter cover the setup.


## The ★ Marker, Filter, and Count

The detection surfaces in the DX Cluster window three ways (also described in the previous chapter):

| Element | What it tells you |
| --- | --- |
| Gold ★ on a spot | This spot is a new DXCC entity for you — worth chasing. |
| ★ New only toggle | Hides everything except the new ones, so you see only what advances your DXCC. |
| ★ N new count | How many new-one spots are currently up, at a glance. |


## It Updates as You Operate

The detection recalculates as you go, so working a new one takes it off the 'need' list right away. Log a contact with that country, and subsequent spots for it stop being flagged — the count and the ★ marks reflect what you still need *now*, not what you needed when you opened the window. This keeps the list honest during an active session, so you're never chasing something you just worked.


## Phone Alerts for New Ones

You don't have to be staring at the cluster window to catch a new one. If you enable **phone push alerts**, IcomRigControl sends a notification to your phone when a genuinely new DXCC entity is spotted — something like 'New one! <country> — <call> on <kHz>'. So you can be across the room or in another app and still get the tap on the shoulder that a needed country is on the air.

> **One alert per entity per session.** — To avoid a buzzing phone, the alert fires once per new entity per session — you get told the first time a given country shows up, not for every repeat spot of it. Setting up push alerts (the free ntfy app and a topic) is covered in the 'Phone Push Alerts' chapter.


## A Typical New-One Workflow

Here's how the pieces come together in real operating, from alert to logged contact:

1. You're doing something else; your phone buzzes — 'New one! …' — because a needed country was spotted.
2. You open (or glance at) the DX Cluster window, optionally flip on **★ New only** to cut to the chase, and find the ★ spot.
3. You click **Tune** to QSY straight to it, and confirm it on the waterfall.
4. You work the station, then log it in the QSO Logger (callsign lookup fills the name/grid).
5. The ★ for that country disappears from new spots, your Awards DXCC count ticks up, and later you upload to LoTW to turn the contact into confirmed credit.

That loop — alert, tune, work, log — is the whole point of the smart detection: it compresses 'is this worth my time?' into a glance at a gold star, so your attention goes to the contacts that actually grow your totals. On a big DXpedition day, when the cluster is a blur, the ★ and the 'new only' filter are what keep you focused on the handful of spots that matter to *you*.


## Worked Here, Confirmed at LoTW

It's worth keeping two ideas separate. 'New one' here means a country you haven't **worked** — it's about deciding what to chase. Getting official DXCC *credit* is a separate step: the contact has to be **confirmed**, which happens through Logbook of the World (or cards). So the ★ helps you work new ones; LoTW (its own chapter) turns those worked contacts into confirmed credit. The Awards window shows your worked totals; the ★ shows which spots would add to them.


## Same Country, Different Band

One subtlety worth understanding: DXCC is counted per entity overall, but many operators also chase each entity on *each band* (a '5-band DXCC', for example). The 'new one!' detection here flags a spot when the **entity** is one you haven't worked at all — it's aimed at the core DXCC chase. So a country you've worked on 20 meters won't be flagged when it's spotted on 40, even though it might be a new *band-country* for you. If per-band tracking matters to you, use the logger and Awards totals to see what you've worked where; the ★ is tuned to 'a country I still need,' which is the most common daily goal.


## The Honest Limits

> **A curated country table, and 'worked' not 'confirmed'.** — The prefix-to-entity table covers the common DXCC entities but isn't yet the full, exception-perfect official list, so a few unusual prefixes or special cases may be classified differently than the official DXCC list. And 'new one' is based on what you've *worked* in your logs, not on official *confirmations*. Treat the ★ as an excellent, practical guide to what to chase — not as a substitute for the awarding body's records. (A full country-file import is on the future list.)


## Troubleshooting

- **"Countries I've already worked are flagged as new."** Your worked history isn't complete in IcomRigControl. Enable the **HRD bridge** so your HRD contacts count, and the flags will correct themselves.
- **"Nothing is ever flagged."** On a quiet band there may be no new ones up; or your logged history already covers what's spotted. Toggle **★ New only** to confirm, and check the HRD bridge is feeding in your history.
- **"A rare prefix wasn't recognized as new."** The entity table is a curated set (see the limits above); an unusual prefix may classify differently. You can still work and log it — the official award relies on confirmations regardless.
- **"I worked a new one but it's still flagged."** Log the contact (and Refresh the Awards window); the detection updates from your log. If it was logged only in another program not bridged in, IcomRigControl won't know yet.
- **"I'm not getting phone alerts for new ones."** Push alerts must be set up and enabled — see the 'Phone Push Alerts' chapter. The ★ marks in the window work regardless.

The next chapter covers the Propagation window — the solar and band-condition data that tells you which bands are likely open.


# 21. Propagation & Band Conditions

*The solar numbers and band outlook that tell you which bands are likely open right now.*

> **In a nutshell** — Click **Propagation** to see the current solar numbers — **SFI** (solar flux), **Sunspots**, **A index**, and **K index** — and a per-band day/night conditions list. In short: higher solar flux and sunspots mean the higher bands are more likely open, while high A/K numbers (geomagnetic disturbance) hurt propagation, especially on the low bands and near the poles. Click **Refresh** to pull the latest. The data comes from a public solar-data service over the internet.


## What This Tells You

Which bands are 'open' — usable for long-distance contacts — depends heavily on the Sun. Solar activity energizes the ionosphere, the upper-atmosphere layer that reflects HF signals back to Earth. The Propagation window gathers the key solar numbers and a band-by-band outlook so you can decide where to operate before you spend time tuning around: if 10 meters is wide open, that's where the DX is; if conditions are disturbed, you might drop to a lower band.

It's an at-a-glance operating assistant that pairs naturally with the DX cluster (what's being heard) and the grey-line window (when the low bands peak).


## Opening the Window

On the dashboard, click **Propagation**. A window titled **Propagation** opens, headed **Band conditions & solar data**. At the top are four big solar-number tiles; below them a list of bands with their conditions; and at the bottom a **Refresh** button and a status line.

> _[Figure: The Propagation window: the SFI, Sunspots, A index, and K index tiles across the top, the per-band conditions list below, and the Refresh button with its status line]_


## The Four Solar Numbers

| Tile | Full name | What it measures |
| --- | --- | --- |
| SFI | Solar Flux Index | Overall solar radio energy — the headline 'how good are the high bands' number. |
| Sunspots | Sunspot number | How many sunspots — more sunspots generally means better HF, especially up high. |
| A index | Geomagnetic A index | A daily measure of geomagnetic disturbance (averaged) — lower is calmer. |
| K index | Geomagnetic K index | A near-real-time measure of geomagnetic disturbance — lower is calmer. |


## Reading the Solar Numbers

You don't need to be a space-weather scientist — a few rules of thumb cover most operating:

- **Higher SFI is better for the high bands.** Roughly: below ~70 the upper bands (15/12/10 m) are often poor; around 100+ they come alive; 150+ is excellent.
- **More sunspots, better HF** — they go hand in hand with solar flux and signal an active Sun.
- **Lower A and K is better.** A and K measure how *disturbed* the Earth's magnetic field is. Calm (low) numbers mean steady propagation; high numbers (K of 5+ / A in the tens) mean a geomagnetic storm — noisy bands, weak or fluttery signals, and especially poor paths over the poles and on the low bands.
- **Put together:** high SFI/sunspots with low A/K is the best combination — open high bands and quiet conditions.

> **Conditions change through the day.** — Even with fixed solar numbers, which bands are open shifts with the clock — high bands favor daytime, low bands favor night. That's why the per-band list below distinguishes day and night, and why the grey-line window (next chapter) matters for the low bands.


## The Band-Conditions List

Below the tiles is a list that turns the raw solar numbers into a plain outlook per band. Each row shows:

| Column | Shows |
| --- | --- |
| Band | The band or band group (e.g. 80-40m, 30-20m, 17-15m, 12-10m). |
| Time of day | Whether the outlook is for day or night — bands behave very differently between them. |
| Condition | A plain rating (such as Poor / Fair / Good) of how that band is expected to perform. |

Scan it to pick a band: a 'Good' daytime rating on the higher bands says go chase DX up high; 'Good' night ratings on the low bands say that's where to be after dark.


## Where the Data Comes From

The solar numbers and band outlook are fetched over the internet from a public ham-radio solar-data service (the same kind of data behind the familiar solar-conditions banners). IcomRigControl reads it and lays it out in tiles and a list. Because it's fetched live, it reflects current space weather — and because it's an internet fetch, it needs a connection (see 'If no data appears').


## Refreshing

Solar conditions change through the day, so click **Refresh** to pull the latest numbers whenever you want an update — at the start of a session, or when a band suddenly seems better or worse than the window last said. The status line reports the fetch (and tells you if it couldn't reach the service).


## Putting the Numbers to Use

Here's how operators actually turn these numbers into a decision about where to call:

- **High flux, quiet field (SFI 150+, low A/K):** the upper bands (10, 12, 15 m) should be alive in the daytime — chase DX up high, where signals are strong and the bands are wide open to distant stations.
- **Moderate flux (SFI ~90-120):** 20 and 17 m are usually the workhorses by day; the very high bands may open to favored paths but be patchy.
- **Low flux (SFI below ~80):** the high bands are often dead; drop to 40 and 80 m, especially around dawn and dusk, and lean on the grey line (next chapter).
- **Disturbed field (K of 4-5+, A in the tens):** expect weak, fluttery signals, noise, and poor paths over and near the poles — polar DX suffers most. Low bands get noisy; try paths that avoid high latitudes, or wait a day for the field to settle.
- **Calm after a storm:** right after a disturbance passes (K dropping back to 0-2), conditions can be excellent — worth watching for.

None of this is a guarantee — real openings can beat the forecast — but it tells you where to point your attention first, instead of tuning every band blindly. Check the numbers at the start of a session and again if a band suddenly changes character.

> **Season matters as much as the Sun.** — The solar numbers set the ceiling, but the time of year shapes which bands deliver: the low bands (160/80/40 m) are at their best in the long, cool nights of winter, while the high bands reward the long daylight of summer and the peak years of the ~11-year solar cycle. So read these numbers together with the season — great flux in midsummer still won't make 160 m behave like a January night. The band-conditions list already splits day and night for exactly this reason.


## Using It with the Cluster and Grey Line

Propagation data is most powerful alongside the other tools. Use it to **choose a band**, the DX cluster to **find who's on it**, and the waterfall to **see and work them**. For the low bands especially, pair it with the **grey-line** window (next chapter): grey-line timing tells you *when* the low-band path peaks, while the solar numbers tell you how disturbed conditions are. Together they answer 'where, when, and how good?'


## If No Data Appears

> **It needs the internet, and fails gracefully.** — The solar data is fetched online, so with no internet (or if the service is briefly down) the window simply shows no data and the status line says it couldn't fetch — nothing breaks, and the rest of the program is unaffected. Try **Refresh** again later, or check your connection. Everything else in IcomRigControl works offline; only this live data needs a connection.


## Troubleshooting

- **"The tiles are blank or the list is empty."** The data hasn't been fetched yet or couldn't be reached. Click **Refresh**; if it still fails, check your internet connection — this window needs one.
- **"The numbers look old."** Click **Refresh** to pull current data. Solar numbers update periodically at the source, not every second.
- **"A band says Poor but I'm working stations on it."** The outlook is a general model, not a guarantee — real openings (sporadic-E, a brief enhancement) can beat the forecast. Trust the cluster and the waterfall for what's actually happening; use the outlook as a guide.
- **"The status line reports a fetch error."** The solar-data service may be momentarily unavailable or your connection is down. Wait and Refresh; the rest of the app is unaffected.
- **"What's a 'good' SFI?"** As a rough guide, 100+ is good for the high bands and 150+ is excellent; below ~70 the upper bands are often poor. Pair it with low A/K for the best conditions.
- **"The band list disagrees with what I'm hearing."** The list is a broad model; local effects, time of day, and short-lived openings (like summer sporadic-E on 10/6 m) can beat it in either direction. Treat it as a starting point and let the cluster and waterfall show you what's truly open.
- **"High SFI but the bands still seem dead."** Check the A and K numbers — a geomagnetic storm (high A/K) can flatten propagation even when the solar flux is high. Give the field a day to settle, and favor paths that avoid high latitudes meanwhile.

The next chapter covers grey-line timing — using sunrise and sunset to catch the enhanced low-band DX window.


# 22. Grey-Line DX Timing

*Catching the enhanced propagation window along the sunrise/sunset line.*

> **In a nutshell** — The **grey line** is the band of twilight that circles the Earth at sunrise and sunset, where low-band (160/80/40 m) propagation is briefly enhanced and DX can be worked that's impossible at other times. The **Grey Line** window shows your sunrise and sunset, tells you whether a grey-line window is **active now** (or how long until the next one), and reminds you the low bands are the place to be. It uses your location from Settings, so set your latitude and longitude there first.


## What the Grey Line Is

As the Earth turns, there's always a line where day meets night — the **terminator**, or 'grey line'. Right along that twilight band, the ionosphere is in a special state: the layer that absorbs low-band signals by day (the D layer) fades just as the reflecting layers are still up, so for a window of roughly half an hour around your sunrise and sunset, signals on 160, 80, and 40 meters can travel enormous distances with little loss.

The practical upshot: at your sunrise or sunset you can often work low-band DX — especially stations whose own sunrise/sunset lines up with yours — that simply isn't reachable in full daylight or the dead of night. The grey line is a favorite trick of low-band DX chasers, and this window tells you when yours is happening.


## Opening the Window

On the dashboard, click **Grey Line**. A window titled **Grey Line**, headed **Grey-line DX timing**, opens. It shows your location, your sunrise and sunset times, a live status line, a low-band note, and a **Refresh** button.

> _[Figure: The Grey Line window: your location, the Sunrise and Sunset times, the gold live-status line (grey line now, or next in …), and the low-band DX note]_


## Your Location

At the top the window shows **'Your location: …'** — the latitude and longitude it's using to compute your sunrise and sunset. These come from the position you set in Settings (the same latitude and longitude used for the APRS beacon). Sunrise and sunset are location-specific, so the times are only right if your location is set correctly.

> **Set your location first.** — If your location shows as zero/zero or an obviously wrong place, the sunrise and sunset times will be wrong too. Set your latitude and longitude in Settings (see 'Setting your location' below) so the grey-line times match where you actually are.


## Sunrise and Sunset

The window lists your **Sunrise** and **Sunset** times, computed for your location. These are the centers of your two daily grey-line windows — the enhanced propagation runs for roughly half an hour on either side of each. Times are shown so you can plan: if sunset is coming up, that's your cue to be on a low band shortly before and after.

> **Times are about the clock, not the calendar of DX.** — Sunrise and sunset shift through the year, so your best low-band DX times move with the seasons. The window always shows today's, computed fresh — no need to look them up.


## The Live Grey-Line Status

A gold status line tells you, right now, where you stand relative to the grey line:

- **During a window**, it reads that the grey line is active (and how much of the window is left) — your signal to get on a low band immediately.
- **Between windows**, it counts down to the next one — for example 'next in 3h 20m' — so you know how long until the next opening.

Because it's live, you can glance at the window any time to know whether now is a grey-line moment or when the next will be — without doing any sunrise/sunset math yourself.


## The Low-Band Note

A short note in the window reminds you that the grey line most benefits the **low bands** (160, 80, and 40 meters). That's the practical takeaway: when a window is active, drop to a low band to take advantage of it. On the higher bands the grey line matters far less, because their propagation is driven more by the daytime Sun than by the twilight transition.


## Why the Grey Line Works

It helps to know what's happening up above. The ionosphere has several layers; two matter here. The **D layer**, low down, *absorbs* low-band (160/80/40 m) signals during the day — it's why those bands are short-range in daylight. The higher **F layer** is what *reflects* signals back to Earth for long-distance work. The D layer depends on direct sunlight and fades quickly after sunset (and hasn't yet built up before sunrise), while the F layer lingers.

So in the twilight window around your sunrise and sunset, you get a brief, favorable overlap: the absorbing D layer is weak or gone, but the reflecting F layer is still up. Low-band signals that would be soaked up at midday can suddenly travel thousands of miles with little loss. The effect sweeps around the planet with the terminator, which is why it's called the grey line — and why timing it matters: miss the window and the D layer is back (daytime) or the F layer has thinned (deep night).

> **Short-lived by nature.** — The enhancement is a transition effect, so it doesn't last — roughly half an hour either side of sunrise/sunset is the rule of thumb. That's why the live status and the countdown are useful: the window is real but brief, and being on the band *when* it's open is the whole game.


## How to Work the Grey Line

1. Open the Grey Line window and note whether a window is active now or coming soon.
2. A little before your sunrise or sunset, go to a **low band** (40, 80, or 160 m).
3. Listen and call toward areas that are also near their own sunrise/sunset — long-path and 'both-ends-grey' openings can be remarkable.
4. Watch the live status; when it says the window is closing, the enhancement is fading.
5. Pair it with the DX cluster to see who's being heard on the low bands during your window, and the Propagation window to gauge how disturbed conditions are.

> **Both ends grey is magic.** — The strongest grey-line contacts often happen when both you and the other station are near your respective sunrise/sunset at the same time. If you know a region you want is at its sunrise as you hit sunset (or vice-versa), aim there — that's when the low-band path can really open up.


## Setting Your Location

The grey-line times depend entirely on your latitude and longitude, which you set once in Settings:

1. Open **Settings** and find the **APRS Beacon** section (it holds your station's latitude and longitude).
2. Enter your **Latitude** and **Longitude** in decimal degrees (negative for South latitude and West longitude).
3. Click **Save Settings**, then open (or Refresh) the Grey Line window — your location and times update.

> **It shares your beacon location.** — The grey-line window uses the same latitude and longitude as the APRS beacon, so if you've already set those for beaconing, the grey line is ready to go. If not, setting them here benefits both features at once.


## Refreshing

Click **Refresh** to recompute — for example after you set or change your location, or if you've left the window open across a grey-line boundary and want the status updated. The times and status recalculate for your current location and the current time.


## Troubleshooting

- **"The sunrise/sunset times are clearly wrong."** Your location isn't set correctly. Enter your real latitude and longitude in Settings (APRS Beacon section), Save, and Refresh.
- **"Location shows zero/zero."** No location has been set. Set your latitude and longitude in Settings as above.
- **"The status didn't update as time passed."** Click **Refresh** to recompute the live status; it reflects the moment it was calculated.
- **"I'm on a low band at my grey line but hear nothing special."** The grey line enhances the path, but there still has to be someone on the other end and overall conditions matter — check the Propagation window (high A/K can spoil it) and the DX cluster for who's active.
- **"Negative numbers for latitude/longitude?"** Yes — use negative values for South latitudes and West longitudes (most of the Americas are negative longitude). The window needs the correct sign to place you.
- **"Does the grey line help on 20 m and up?"** Much less — the higher bands are driven by the daytime Sun, not the twilight transition, so grey-line timing is really a low-band (160/80/40 m) tool. Use the Propagation window for the high bands.
- **"The window shows no window active and a long countdown."** That just means you're in the middle of the day or night, well away from a terminator crossing. The countdown tells you when your next sunrise or sunset window arrives.

The next chapter covers phone push alerts — getting a notification on your phone when something you care about happens, like a new one being spotted.


# 23. Phone Push Alerts

*Getting a notification on your phone when a needed country is spotted — even when you're away from the radio.*

> **In a nutshell** — IcomRigControl can send a notification to your phone when a **new one** (a DXCC country you still need) is spotted on the DX cluster. Install the free **ntfy** app on your phone, subscribe it to a **topic** (a secret name you choose), then in **Settings** turn on **Push 'new one!' alerts** and enter that same topic. Now your phone buzzes when a needed country shows up — no account, no fees, nothing to run on the phone but the free app.


## What Push Alerts Are

A push alert is a notification that pops up on your phone — the same kind of pop-up you get from any phone app. IcomRigControl can send these so you don't have to sit watching the DX cluster: when something worth knowing happens at the radio, your phone lets you know, wherever you are in the house (or beyond, if your phone has internet).

It works through a free, no-signup service called **ntfy** (pronounced 'notify'). IcomRigControl sends a short message to ntfy; the ntfy app on your phone, subscribed to your chosen topic, shows it. There's no account to create and nothing to pay.


## What Triggers an Alert

The alert is tied to the DX cluster's 'new one!' detection (see the Smart DX Spot Alerts chapter). When a **genuinely new DXCC entity** — a country you haven't worked — is spotted while you're connected to the cluster, IcomRigControl sends a push alert so you can go chase it.

> **One alert per new country, per session.** — So your phone doesn't buzz nonstop, the alert fires once per new entity per session — you're told the first time a needed country appears, not on every repeat spot of it. (The alerting service is general-purpose, so other kinds of alerts may be added over time; today it's the 'new one!' notification.)


## How the Pieces Fit

Three things work together, and you set each up once:

| Piece | Its job |
| --- | --- |
| IcomRigControl | Sends a short message to ntfy when a new one is spotted. |
| A topic name | A private channel name you choose; the message is sent to this topic. |
| The ntfy phone app | Subscribed to that same topic, it receives the message and shows the notification. |

The topic name is the link between them: IcomRigControl sends to it, your phone listens to it. They must match exactly.


## Step 1 — Install ntfy on Your Phone

1. On your phone, install the free **ntfy** app from your app store (it's open-source and available for both major phone platforms).
2. Open it. You don't need to create an account or sign in for basic use.


## Step 2 — Pick a Topic and Subscribe

1. Think of a **topic name** — a unique, hard-to-guess word or phrase (see 'Choosing a safe topic name' below).
2. In the ntfy app, **subscribe** to that topic (there's an 'add/subscribe' button; type the topic name).
3. The app will now receive any message sent to that topic.


## Step 3 — Turn It On in Settings

1. In IcomRigControl, open **Settings** and find the push-alerts controls (the **Push 'new one!' alerts** toggle and a topic box).
2. Enter the **same topic name** you subscribed to on the phone (the box hints 'a secret topic name').
3. Turn the **Push 'new one!' alerts** toggle on.
4. Click **Save Settings**.

> **The topic must match exactly.** — The topic you type in Settings must be identical to the one you subscribed to in the ntfy app — same spelling, same capitalization. If they differ, IcomRigControl sends to one channel and your phone listens to another, and no alert arrives. This mismatch is the most common reason alerts don't show up.


## What You'll Receive

When a new one is spotted, your phone shows a notification along the lines of **'New one! <country> — <call> on <kHz>'** — telling you which country, which station, and where on the band. That's enough to decide whether to head to the radio, and where to tune when you get there (the DX Cluster window will have the spot, ★-marked, ready to click Tune).


## Choosing a Safe Topic Name

> **A topic name is like a password — keep it private.** — ntfy topics aren't protected by an account; anyone who knows your topic name can receive its messages (and could send to it). So **don't** use something guessable like your callsign or 'dxalerts'. Use a long, random-ish phrase — for example 'ke4con-newones-7h3k9x' — and don't share it publicly. The messages themselves only say what country was spotted, so the privacy risk is small, but a unique topic keeps your alerts yours.


## Why ntfy

IcomRigControl uses ntfy because it fits this project's spirit: it's **free**, needs **no account or sign-up**, is **open-source**, and works on any phone. There's nothing to buy, no login to manage, and no personal information required — just a topic name and the free app. It's the simplest way to get a phone notification out of a desktop program without tying you to a paid push service.


## Getting the Most from Alerts

The real value of push alerts is that they free you from watching the cluster. A few ways operators use them:

- **Leave the shack, stay in the chase.** Start the program, connect to the cluster, and go about your day — mow the lawn, cook dinner — knowing your phone will buzz if a country you need pops up. You come back only when it's worth it.
- **Overnight low-band DX.** Leave it running overnight on a low band during a DX season; a new-one alert can get you to the radio for an opening you'd otherwise sleep through.
- **Unattended / remote stations.** If your radio runs on a Raspberry Pi at a remote site (see the remote chapters), alerts are how you keep a finger on the pulse without sitting at the screen.

Because ntfy is just a topic, you can subscribe **more than one device** — your phone and a tablet, say — to the same topic, and all of them get the alert. You can also leave the ntfy app running on a second phone as a dedicated 'DX pager'. There's no limit imposed by IcomRigControl; it simply sends to the topic, and whatever is subscribed receives it.


## Testing It

1. With the ntfy app subscribed and Settings configured, connect to the DX cluster.
2. Wait for a new-one spot to appear (or temporarily operating so that a country you haven't logged gets spotted) — when one does, your phone should get the notification.
3. If nothing arrives, re-check that the topic matches exactly on both ends and that your phone has internet and notifications enabled for the ntfy app.

> **A quick way to confirm the phone side.** — The ntfy app (and the ntfy website) let you send a test message to a topic yourself. Send one to your topic to confirm your phone receives it — that proves the app/topic/notification chain works, so anything missing after that is on the IcomRigControl side (topic spelling or the toggle).


## Troubleshooting

- **"No alerts ever arrive."** The usual cause is a **topic mismatch** — the name in Settings must exactly match the one you subscribed to in the ntfy app (spelling and case). Fix that first.
- **"The topic matches but still nothing."** Confirm the **Push 'new one!' alerts** toggle is on and you clicked Save; that your phone has internet and that notifications are allowed for the ntfy app; and that you're actually connected to the DX cluster (alerts come from spots).
- **"I get too many / repeat alerts."** You shouldn't — it's one per new entity per session. If you restart the program, the 'already alerted this session' memory resets, so you may hear about the same country again in a new session; that's expected.
- **"Can other people see my alerts?"** Anyone who knows your topic name can. Use a long, private topic name and don't post it publicly (see 'Choosing a safe topic name').
- **"I want alerts for things other than new ones."** Today the push alert is the 'new one!' notification; the underlying service is general-purpose, so other alert types may be added in future versions.
- **"The phone test message worked but IcomRigControl's don't."** That isolates it to the IcomRigControl side — re-check the topic spelling in Settings and that the toggle is on and saved.
- **"Alerts arrive slowly or only when I open the app."** That's the phone's battery optimization holding back background notifications, not IcomRigControl. In your phone's settings, allow the ntfy app to run in the background and send notifications without restriction.
- **"Do I need to keep IcomRigControl running to get alerts?"** Yes — alerts come from the running program watching the DX cluster. Leave it connected (a headless Pi is ideal for this); the phone only needs the ntfy app and internet.

That completes Part V. The next part covers recording and remote operation — the Band DVR, remote audio, the phone/tablet web remote, operating over the network, and the scheduler.


# 24. The HF APRS Station

*Decoding HF APRS packets off the air, seeing who's beaconing, and exchanging short text messages — all from the radio's receive audio.*

> **In a nutshell** — Put the radio on an HF APRS frequency in **USB** (for example **10.1476 MHz** on 30 meters or **14.1000 MHz** on 20 meters), open the **HF APRS** window, and click **Start Receive**. IcomRigControl listens to the radio's receive audio, decodes the 300-baud packets, and lists each station it hears — callsign, position, and comment. Click a station's **aprs.fi** button to see it on a map in your browser, and use the **Messages** panel to send and receive short text messages. It's a receive-and-message monitor; it has no radio controls of its own (the main dashboard still drives the radio).


## What HF APRS Is

APRS stands for **Automatic Packet Reporting System** — a ham-radio mode where stations send short digital bursts carrying their position, a symbol (car, home, weather station, and so on), and a brief comment, so everyone listening can see who's out there and where. On VHF it's the familiar '2-meter APRS' with its maps and trackers. On HF it works the same way but slower — **300 baud** instead of 1200 — so the weak, fluttery signals that HF delivers can still be decoded. HF APRS lets position reports travel hundreds or thousands of miles, far beyond VHF's local range, which is why it's valued for long-haul tracking and emergency communications.

IcomRigControl includes a complete, self-contained HF APRS **receiver** and simple **messaging** terminal. It needs no external TNC (terminal node controller) or separate modem program — it decodes the packets itself from the radio's receive audio, using the same software modem that sends the APRS beacon (covered in the next chapter).


## What This Window Does (and Doesn't)

It helps to be clear up front about this window's role:

- **It does** decode HF APRS packets off the air and list the stations it hears, show each station's position and comment, link each one to a map, and let you send and receive short APRS text messages.
- **It doesn't** have any radio controls of its own — no tuning, no mode buttons, no meters. Those live on the main dashboard, which stays open beside this window and drives the same radio.
- **It doesn't** include an in-app map, digipeating, an internet gateway (igate), or telemetry. On HF those aren't needed; the per-station **aprs.fi** link is the map, and the heavy APRS-network machinery belongs on VHF.

> **It's a monitor you keep open alongside the dashboard.** — The window opens non-modal — the main dashboard (big frequency readout, meters, PTT, the red transmit-inhibit banner) stays fully visible and usable next to it. Tune and set the mode on the dashboard; watch and message here.


## Setting the Radio Up First

Because this window decodes the radio's **receive audio**, the radio has to be tuned to an HF APRS frequency and set to the right mode before anything will decode. Do this on the main dashboard:

1. Tune to an HF APRS calling frequency. The window's own reminder lists the common ones: **30 m — 10.1476 MHz** and **20 m — 14.1000 MHz**. (30 meters is the busiest HF APRS band in much of the world.)
2. Set the mode to **USB** (upper sideband). HF APRS uses USB, like most HF digital modes.
3. Make sure the radio's receive audio is reaching the computer over the USB sound-card connection (the same connection the CW and RTTY decoders use).

> **Right frequency, right mode, or nothing decodes.** — If the radio is on the wrong frequency, in the wrong mode (LSB, AM, CW instead of USB), or tuned even a little off, the packets won't decode and the station list stays empty — exactly as a human couldn't read a signal that isn't tuned in. Confirm **USB** and the exact APRS frequency on the dashboard first. HF APRS is also a quiet mode: you may wait a while between packets even when everything is set correctly.


## Opening the Window

On the dashboard, click **HF APRS**. A window titled **HF APRS** opens. Across the top are the **Start Receive** and **Stop** buttons with a frequency reminder; the large middle area is the live **station list**; below that is the **Messages** panel; and a status line runs along the bottom.

> _[Figure: The HF APRS window: the Start Receive / Stop buttons with the frequency reminder, the station list (Heard / Station / Position / Info-Comment columns with an aprs.fi button per row), the Messages panel with the To/Message boxes, Send, and Auto-ACK, and the green status line at the bottom]_


## Starting and Stopping Receive

1. With the radio tuned and in USB, click **Start Receive**. The status line changes to **'Receiving HF APRS. Decoded stations appear below.'** and the button grays out (you're now receiving).
2. Leave it running. As packets come in and decode, stations appear in the list and messages in the Messages panel.
3. Click **Stop** when you're done; the status line reads **'Stopped.'** and Start Receive becomes available again.

> **Before you start, the status line tells you what to do.** — Until you click Start Receive, the status reads: 'Not receiving. Put the radio on an HF APRS frequency (e.g. 10.1476 or 14.1000 MHz USB) and Start.' — a built-in reminder of the two things that have to be right (frequency and mode) for decoding to work.


## The Station List

The large table in the middle is the heart of the window: **one row per station**, updated in place each time that station is heard again (so the list doesn't fill with duplicates). Newly heard stations appear at the top. The columns are:

| Column | Shows |
| --- | --- |
| Heard | The local time the station was last decoded (HH:MM:SS) — so you can tell who's active now versus heard a while ago. |
| Station | The station's callsign, including its SSID if it has one (for example KE4CON-9). Shown in green. |
| Position | The decoded latitude and longitude, if the packet carried a position (for example 35.1234, -84.5678). Blank for a station that sent only a message or status. |
| Info / Comment | The station's comment text (for a position report) or the raw information field (for other packet types) — often a name, a note, or equipment info. |
| aprs.fi | A button that opens that station on the aprs.fi map website in your browser (see below). |

As a station beacons repeatedly, its row's **Heard** time ticks forward and its position and comment update, so the list always reflects the latest you've decoded from each one.


## The aprs.fi Button — Your Map

IcomRigControl deliberately has no built-in map. Instead, each station row has an **aprs.fi** button. Click it and your web browser opens **aprs.fi** — the popular public APRS map website — zoomed to that exact callsign, so you can see where the station is, its track, and its history on a real map.

> **Why aprs.fi works for HF too.** — You might expect a website to only know about VHF APRS, but HF APRS stations are gatewayed onto the internet by the same igate stations that handle VHF — so aprs.fi genuinely shows HF stations. That's why the per-station link is a real, useful map substitute, not a compromise: it gives you a full world map, with zero map code to maintain in the app and nothing to load when you're offline in the field.

1. Find the station you want in the list.
2. Click its **aprs.fi** button.
3. Your default browser opens aprs.fi focused on that callsign. (This needs an internet connection; the decoding itself does not.)


## The Messages Panel

Below the station list is the **Messages** panel — a simple two-way APRS text terminal. Incoming text messages appear in the list at the top of the panel, each showing the time, the sender's callsign, and the message text. Below the list are the controls for sending a message of your own.

> **Which messages you see.** — If you've set your callsign in Settings, the panel shows messages **addressed to you**. If you haven't set a callsign yet, it shows all messages it decodes, so you can still watch the traffic. Setting your callsign (in the APRS Beacon section of Settings) is what lets the program know which messages are yours — and is required before you can send.


## Sending a Message

1. In the **To (call)** box, type the recipient's callsign (for example `W1AW`).
2. In the **Message text** box, type your short message.
3. Click **Send**. The message is built into a proper APRS message packet, modulated to audio, and transmitted (keying the radio's PTT automatically). The status line confirms **'Sent message to …'** and clears the text box.
4. If the radio is momentarily busy transmitting something else, the status reads 'Busy transmitting — try again in a moment'; just send again.

> **You must set your own callsign first — and transmit must be allowed.** — Sending requires a valid callsign set in Settings (APRS Beacon section); if it's missing, the status line says so and nothing is sent. And because sending transmits, it respects the **Receive-Only / TX-Inhibit** guard: if transmit is inhibited (the red banner is showing), the message won't go out. Turn the inhibit off when you actually want to transmit. Keep HF APRS messages short — it's a slow (300-baud) mode, so a long message takes a noticeably long time to send.


## Auto-ACK

APRS text messages can carry a line number, and the polite thing to do when you receive a numbered message is to send back an **acknowledgement** (an 'ACK') so the sender knows it arrived. The **Auto-ACK** toggle, next to the Send button, does this for you automatically: when someone sends you a numbered message addressed to you, IcomRigControl transmits an ACK back without you lifting a finger.

| Auto-ACK | Behavior |
| --- | --- |
| On (default) | Automatically replies with an ACK to a numbered message addressed to you. Your setting is remembered between sessions. |
| Off | No automatic ACKs — you'd acknowledge manually if you wanted to. |

> **It won't create an ACK storm.** — The auto-ACK only fires for a numbered message actually addressed to you, and never in reply to an ACK itself (ACKs carry no line number), so there's no risk of two stations endlessly acknowledging each other. It also respects the transmit-inhibit guard — if transmit is blocked, no ACK goes out.


## Phone Alerts for Messages

If you've set up **phone push alerts** (the ntfy setup covered in the Phone Push Alerts chapter), an incoming APRS message addressed to you also sends a notification to your phone — 'APRS message from <call>' with the text. So you can leave the HF APRS window running and still know the moment someone messages you, even from another room. This uses the same free ntfy topic you configured for DX alerts.


## The Status Line

The green line along the bottom is your running feedback. It tells you whether you're receiving, confirms messages sent, reports auto-ACKs ('Auto-ACK sent to … (msg …)'), and surfaces any error (for example if receive couldn't start because the audio device is busy). Glance at it whenever you're unsure what the window just did.


## Why HF APRS Is Different from VHF

If you've used VHF APRS, a few differences are worth understanding so your expectations match reality:

- **It's slow.** 300 baud is a quarter of VHF's 1200, so packets take longer to send and the band carries far fewer of them. Patience is normal — minutes can pass between decodes.
- **It's long-range.** The payoff for the slow speed is distance: a 30-meter HF APRS packet can be heard across a continent, something VHF can't do without a chain of digipeaters.
- **There's no local repeater network.** On HF everyone shares one calling frequency and hears each other directly (propagation permitting), so there's no digipeating to configure — which is exactly why this window has none.
- **Tuning matters more.** HF signals drift and fade; being precisely on frequency and in USB is essential, where VHF FM is more forgiving.
- **One frequency at a time.** Because all the action is on the single calling frequency you're monitoring, there's no per-station 'tune to it' — everyone's already on your frequency. (That's also why this window, unlike the DX Cluster, has no Tune buttons.)


## VHF/UHF APRS and the IC-705 (Use APRS-Command)

IcomRigControl's APRS is deliberately **HF-only** — the 300-baud position beacon and receive monitor for the HF bands described in this chapter and the next. The IC-7300 and IC-7300MK2 are HF and 6-meter radios, so HF APRS is all they could do anyway. The **IC-705 is different**: it also transmits and receives on the **2-meter (144 MHz)** and **70-centimeter (430/440 MHz)** VHF/UHF bands — and VHF/UHF is where the familiar, fast **1200-baud APRS** lives: the local trackers, the digipeater network, and the dense APRS map coverage most hams picture when they hear the word 'APRS.'

> **IcomRigControl does not do VHF/UHF APRS — for that, use APRS-Command.** — By deliberate design, IcomRigControl handles HF APRS only. It does not beacon, receive, digipeat, or igate on 2 meters or 70 centimeters. If you want to run VHF or UHF APRS with your IC-705, use a program built for it. The companion application **APRS-Command** is made for exactly that — it is the VHF/UHF half of the picture, where IcomRigControl is the HF half.

**APRS-Command** is a free, open-source, cross-platform APRS client written by the same author as IcomRigControl (KE4CON). Like IcomRigControl it runs on Windows, macOS, Linux, and the Raspberry Pi from one code base. Where IcomRigControl is a radio-control program that happens to include HF APRS, APRS-Command is a full VHF/UHF APRS **situational-awareness** client in the tradition of the classic UI-View32 — a live map and the complete APRS network picture. The two are companions, not competitors: each does the APRS job the other deliberately leaves alone.

Here is what APRS-Command gives you on 2 meters and 70 centimeters that IcomRigControl's HF APRS window does not:

| APRS-Command feature | What it does for you |
| --- | --- |
| Live map | OpenStreetMap, topographic, and satellite-imagery tile layers, cached for offline field use, with every heard station plotted and a click-to-center station list. |
| APRS-IS | Connects to the worldwide internet APRS backbone so you can see and send traffic globally, with configurable server, port, and filter. |
| iGate | Gateways packets heard on the radio up to the internet (APRS-IS), so your local VHF/UHF stations appear on the global network. |
| Digipeater | Fill-in or full digipeating — relays other stations' packets to extend coverage. |
| Messages & objects | A full APRS messaging inbox and composer with toast and sound alerts, plus create-and-transmit APRS objects with a visual symbol picker. |
| Alert rules | Sound and visual alerts triggered by a specific callsign being heard, a weather threshold, an APRS-IS disconnect, and more. |
| Exercise mode | Hard-blocks all transmit for drills, with a red TX badge — the same emergency-communications discipline as IcomRigControl's own transmit-inhibit guard. |

> **Why the HF-here, VHF/UHF-there split?** — This is a deliberate division of labor, not a missing feature. VHF/UHF APRS needs a map, digipeating, igating, and an APRS-IS connection — a large, specialized program in its own right. Building a second one inside IcomRigControl would just duplicate APRS-Command for no benefit. So IcomRigControl owns **HF** APRS, which APRS-Command does not do, and APRS-Command owns **VHF/UHF** APRS, which IcomRigControl does not do. Between the two, your IC-705 is covered on every band it can reach.


### How to Get APRS-Command

1. APRS-Command lives on the author's GitHub page at **github.com/KE4CON/APRS-Command** (type that address into your web browser, substituting nothing — that is the real, complete address).
2. It is released under the **GNU General Public License v3** — free and open source, so you may download it, run it, and even modify it.
3. Build it from source using the free **.NET 10 SDK** — the repository's README gives the exact `git clone` and `dotnet build` commands — or download a packaged release from that GitHub page when one is posted there.
4. Install and start it the same way you start IcomRigControl. Connect it to your IC-705, set the radio to 2 meters or 70 centimeters, and you have full VHF/UHF APRS.

> **Running both programs on one IC-705.** — IcomRigControl and APRS-Command can share the same radio. Use IcomRigControl's **Receive-Only / Transmit-Inhibit** guard (the red-banner master switch covered in the Settings and coexistence sections) to hand transmit control to whichever program should own the air at a given moment, and share the radio's CAT control port with an external CI-V splitter (or, on the MK2, its second COM port). IcomRigControl's HF APRS and APRS-Command's VHF/UHF APRS then run side by side without fighting over the radio.


## Troubleshooting

- **"No stations ever appear."** First confirm the radio is on an HF APRS frequency (10.1476 or 14.1000 MHz) in **USB**, and that receive audio is reaching the computer. Then remember HF APRS is sparse — even when everything is right, you may wait a while for a packet. Leave it running.
- **"It won't start — 'Could not start receive'."** The audio capture device may be in use by another feature (CW/RTTY decode, the Band DVR, or the web remote can each open capture). On a Raspberry Pi especially, the sound device may report busy; stop the other audio feature and try again.
- **"Stations show but no position."** That station sent a message or status packet, not a position report — the Position column is blank for those. It's normal.
- **"The aprs.fi button did nothing."** That link needs an internet connection and a default browser. Check you're online; the decoding itself works offline, only the map link needs the internet.
- **"My message won't send."** Confirm your callsign is set in Settings (APRS Beacon section) and that transmit isn't inhibited (no red banner). Check the status line — it names the reason (missing callsign, busy, or inhibited).
- **"I'm not getting ACKs back when I message someone."** The other station has to be running software that auto-ACKs (or ACK manually); not everyone does. Your own Auto-ACK only governs replies *you* send.
- **"Decoding seems to stop after a while."** Propagation on the band may have faded, or the radio drifted off frequency. Re-check the dashboard frequency and mode; HF conditions change through the day (see the Propagation and Grey-Line chapters).
- **"Can I transmit a position from here?"** This window sends text messages; your position beacon is sent from the dashboard's APRS beacon controls — the next chapter covers it.
- **"Can I do 2-meter or 70-centimeter APRS on my IC-705 from this window?"** No — this window and IcomRigControl's beacon are HF-only by design. For VHF/UHF APRS on the IC-705, use the companion program APRS-Command (see 'VHF/UHF APRS and the IC-705' above).

The next chapter covers the APRS beacon — sending your own position out over HF, manually or automatically.


# 25. The APRS Beacon

*Sending your own position out over HF — once by hand, or automatically on a timer.*

> **In a nutshell** — IcomRigControl can transmit your station's position as an HF APRS beacon. First fill in the **APRS Beacon** section of **Settings** — your callsign, SSID, map symbol, comment, and your latitude/longitude. Then, with the radio on an HF APRS frequency in USB, use the dashboard's **Send Beacon** button to transmit once, or the **Auto Beacon** toggle to send automatically every few minutes (the interval is set in Settings). The beacon keys the radio for you and always releases it afterward, and it respects the transmit-inhibit guard.


## What a Beacon Is

A beacon is a short APRS transmission that announces where you are. It carries your callsign, your latitude and longitude, a symbol (so you show up on maps as a car, a home station, a portable operation, and so on), and an optional comment. Other stations and internet gateways pick it up, and you appear on the APRS map — including aprs.fi, the same site the HF APRS window links to. On HF, a beacon can reach across a continent, which makes it genuinely useful for showing you're on the air from a field site, tracking a portable or mobile operation, or simply putting your station on the map.

IcomRigControl builds and sends the beacon entirely in software — it generates the packet, turns it into audio, keys the radio, and sends it. No external TNC or modem is needed; it's the transmit counterpart to the HF APRS receiver in the previous chapter.


## What You'll Set Up First

Before you can beacon, two things have to be in place: your **beacon details** (filled in once, in Settings) and the **radio** (tuned to an HF APRS frequency in USB, exactly as for receiving). Get the Settings right once and from then on beaconing is a single click.

> **Use your real callsign — this transmits over the air.** — A beacon is a real transmission under your license. You must enter your own valid amateur callsign in Settings; IcomRigControl checks it and refuses to transmit if it's missing or implausible. Never beacon with someone else's call or a made-up one. And identify according to your country's rules — on HF APRS your callsign is in every packet, which satisfies identification while you're beaconing.


## The APRS Beacon Settings

Open **Settings** and find the **APRS Beacon** section. These fields define what your beacon says:

| Setting | What to enter |
| --- | --- |
| Callsign | Your amateur callsign (for example KE4CON). Required. |
| SSID | A number 0-15 that distinguishes your stations. 9 is the conventional choice for a mobile/HF APRS station. Shown as, e.g., KE4CON-9. |
| Symbol Table | Which symbol set to use — usually '/' (the primary table). One character. |
| Symbol Code | The symbol itself — for example '>' for a car/mobile. One character. (See 'Choosing your symbol' below.) |
| Comment | Optional free text that rides along with your position — a name, a note, 'portable at the lake,' and so on. |
| Latitude | Your latitude in decimal degrees. Negative for the Southern Hemisphere (for example 35.1234, or -33.8688 for Sydney). |
| Longitude | Your longitude in decimal degrees. Negative for the Western Hemisphere (for example -84.5678 for most of the USA). |
| Auto-Beacon Interval | How often to beacon automatically, in minutes. 0 means manual only (the Auto Beacon toggle won't run until you set a number). |

Click **Save Settings** when you're done. These values are remembered, and the grey-line window (an earlier chapter) uses the same latitude and longitude, so setting them here benefits both features at once.


## Choosing Your Symbol

The symbol is how you appear on the map. It's set by two one-character fields together — a **symbol table** and a **symbol code**. For most operators the primary table ('/') plus a code is all you need:

- **'/' + '>'** — a car (the usual choice for a mobile or general portable station).
- **'/' + '-'** — a house (a home/fixed station).
- **'/' + '<'** — a motorcycle; **'/' + 'k'** — a truck; and many more.
- The '>' for a car is the field's own suggested example, and a fine default if you're unsure.

> **You don't have to memorize symbols.** — There are published APRS symbol charts listing every table/code pair and the icon it produces. Pick one that fits your operation; if you just want to show up cleanly, the car ('/' + '>') or house ('/' + '-') is perfectly good. The two fields always travel together — the table selects the chart, the code picks the icon on it.


## Setting Your Position

Your latitude and longitude place you on the map, so they need to be right. Enter them in **decimal degrees** — a single number each, not degrees-and-minutes. The signs matter:

1. Find your latitude and longitude (your phone's map app, a GPS, or a site like a maidenhead/lat-lon lookup will give them in decimal degrees).
2. Enter **Latitude** — positive for the Northern Hemisphere, negative for the Southern.
3. Enter **Longitude** — positive for the Eastern Hemisphere, negative for the Western (most of the Americas are negative).
4. Save Settings. A quick way to check: send one beacon, then open your own callsign on aprs.fi and confirm the pin is where you actually are.

> **A wrong sign puts you in the wrong hemisphere.** — Forgetting the minus sign is the classic mistake — leave the '-' off a US longitude and you'll appear in central Asia instead of North America. If your beacon shows up in the wrong part of the world, check the signs on both numbers first.


## The Dashboard Beacon Controls

The beacon controls live on the main dashboard, in their own row, so they're always at hand while you operate. There are three things to see:

| Control | What it does |
| --- | --- |
| Beacon status text | A live line reading the current state — 'APRS: ready (KE4CON-9)', 'APRS: sending beacon...', 'APRS: beacon sent at 14:32:05', or an error. It's your confirmation that a beacon went out. |
| Send Beacon | Transmits one beacon right now, using your saved settings. Grays out briefly while sending. |
| Auto Beacon: ON / OFF | A toggle that starts or stops automatic beaconing on the interval you set in Settings. The label shows the current state. |

> _[Figure: The dashboard APRS beacon row: the blue status text, the Send Beacon button, and the Auto Beacon: ON/OFF toggle]_


## Sending One Beacon by Hand

1. Make sure the radio is **connected** and tuned to an HF APRS frequency in **USB** (10.1476 or 14.1000 MHz).
2. Confirm your callsign and position are set in Settings.
3. Click **Send Beacon**. The status reads 'APRS: sending beacon...', the radio keys automatically, the packet plays out as audio, and the radio unkeys.
4. The status updates to 'APRS: beacon sent at <time>'. You're on the map.

> **It tells you if something's not ready.** — If you click Send Beacon without a radio connected, the status says 'APRS: not connected to a radio — connect first.' If your callsign is missing or invalid, it says so and won't transmit. The status line is where to look whenever a beacon doesn't seem to go out.


## Auto-Beaconing on a Timer

For an unattended or long operation, let IcomRigControl beacon for you at a set interval:

1. In Settings, set **Auto-Beacon Interval** to the number of minutes you want between beacons (for example 30), and Save.
2. On the dashboard, click the **Auto Beacon: OFF** toggle so it reads **Auto Beacon: ON**. The status shows 'APRS: auto-beaconing every 30 min'.
3. Leave it running — a beacon goes out on that schedule automatically.
4. Click the toggle again to turn auto-beaconing off; the status returns to 'APRS: ready (…)'.

> **Set an interval first, and don't beacon too often.** — If the interval is 0 (manual only), turning the toggle on just reports 'APRS: auto-beacon interval is 0 (set one in Settings)' and does nothing — set a real number first. And choose a sensible interval: HF APRS is a shared, slow channel, so beaconing every minute is poor manners and clutters the frequency. For a fixed station, every 20-30 minutes (or longer) is plenty; a moving station beacons a bit more often. When in doubt, beacon less.


## The Frequency/Mode Note It Adds

There's a thoughtful touch worth knowing about: when you beacon, IcomRigControl automatically **appends your current frequency and mode** to whatever comment you set. So a listener sees both your own note and what you're actually doing right now — for example your comment 'portable at the lake' followed by the live frequency and mode. Your configured comment isn't replaced; the activity note is added to it. You don't have to do anything to get this — it happens on every beacon.


## Transmit Safety and the Inhibit Guard

Beaconing transmits, so it goes through the same safety machinery as every other transmit path in the program:

- **PTT is always released.** The beacon keys the radio, plays the audio, and unkeys — guaranteed, even if something goes wrong mid-send. A stuck transmitter is a real hazard, and the program is built specifically to never leave the radio keyed.
- **It respects Receive-Only / TX-Inhibit.** If you've turned on the transmit-inhibit guard (the red dashboard banner — used, for example, when another program owns transmit), no beacon will go out. Turn the inhibit off when you genuinely want to transmit.
- **It won't cross-key.** If a beacon is already in flight, a second one (from a fast double-click, or the auto timer overlapping a manual send) is skipped rather than keying the radio on top of itself.

> **See also the Transmitting Safely chapter.** — The transmit-inhibit guard, the SWR protection cut-out, and the general discipline around keying the radio are covered in full in the 'Transmitting Safely' chapter. Everything there applies to the beacon too — the beacon is just one of the transmit paths those protections cover.


## Where Your Beacon Shows Up

Once a beacon goes out and is heard by an internet gateway, you appear on the public APRS map. The quickest way to confirm it worked end-to-end is to open your own callsign on **aprs.fi** (you can click any station's aprs.fi button in the HF APRS window, or just visit the site and search your call). If you see your pin in the right place, with your symbol and comment, your beacon is reaching the network. If nothing shows after a while, it may simply be that no gateway heard this particular packet — HF is propagation-dependent — so try again later or when the band is better.


## A Sensible First Setup

If you just want to get on HF APRS cleanly the first time, here's a safe starting point:

1. Settings → APRS Beacon: enter your callsign, SSID 9, symbol table '/', symbol code '>', a short comment, and your real latitude/longitude (watch the signs). Set the interval to 0 for now. Save.
2. On the dashboard, tune to 10.1476 MHz, mode USB, with the radio connected.
3. Make sure transmit is not inhibited (no red banner).
4. Click Send Beacon once. Check the status line says 'beacon sent'.
5. Open your call on aprs.fi to confirm your position is right.
6. Once you're happy, set an interval (say 30 minutes) in Settings and flip Auto Beacon on for hands-off operation.


## Troubleshooting

- **"Send Beacon does nothing / 'not connected'."** The radio isn't connected. Connect it on the dashboard first, then beacon.
- **"'callsign missing or invalid'."** Enter your real amateur callsign in Settings (APRS Beacon section) and Save. The program won't transmit without a plausible call.
- **"The beacon 'sent' but I don't appear on aprs.fi."** Being transmitted and being heard by a gateway are two things. HF is propagation-dependent — no igate may have copied that packet. Try again later, when the band is open, and double-check your position signs so that when you do appear, you're in the right place.
- **"I appear in the wrong part of the world."** A latitude or longitude sign is wrong. Western longitudes and Southern latitudes must be negative. Fix and re-send.
- **"Auto Beacon won't start."** The interval is probably 0. Set Auto-Beacon Interval to a number of minutes in Settings, Save, then toggle Auto Beacon on.
- **"Nothing transmits at all, from any control."** Check the red **transmit-inhibit** banner — if it's showing, all transmit (including the beacon) is blocked by design. Turn the inhibit off to transmit.
- **"Is my audio level right?"** As with any AFSK transmission, the audio feeding the radio shouldn't overdrive it. If beacons aren't decoding at the far end, check your transmit audio level and that you're not overdeviating — the live-hardware tuning this needs is the same as for any sound-card digital mode.
- **"How often should I beacon?"** Rarely rather than often on HF. A fixed station every 20-30 minutes; a moving station somewhat more. Over-beaconing clogs the shared frequency.

That completes Part VI. The next part covers recording and remote operation — the Band DVR, remote audio, the phone/tablet web remote, operating over the network, and the scheduler.


# 26. The Band DVR — Record & Rewind the Radio

*"Who was that? — rewind." Instant replay, continuous recording, automatic per-QSO clips, and a waterfall rewind.*

> **In a nutshell** — The **Band DVR** records the radio's receive audio so you can rewind it — the answer to 'who was that?'. Click **Start Monitor** and it keeps the last 60 seconds ready; click **Replay last 30s** or **Replay last 60s** to hear it again. Turn on **Record to file** to save continuously, replay the **waterfall**, and let it save a short audio clip automatically for each QSO you log. A built-in recordings manager lets you play, delete, and open the saved files. Everything is stored as compact WAV files in your Documents folder.


## What the Band DVR Is

A DVR for your radio works just like a TV DVR. It continuously listens to the receive audio and keeps a rolling buffer of the recent past, so when someone says something you missed — a callsign, a signal report, a net check-in — you can rewind and hear it again instead of asking them to repeat. On top of that instant-replay buffer it can record continuously to a file, replay the spectrum waterfall, and automatically clip a few seconds of audio around each contact you log, so your log entries have the actual audio attached.

It's a genuinely useful operating aid: in a pileup, a contest, or a busy net, information goes by faster than you can write it down, and the ability to rewind a few seconds turns 'sorry, say again?' into a quiet glance back.


## Opening the Window

On the dashboard, click **Band DVR**. A window titled **Band DVR** opens, headed with the reminder **'Record and rewind the radio. Monitor keeps the last 60 seconds ready to replay.'** It has monitor controls, replay buttons, an embedded waterfall for replay, a record-to-file toggle, a recordings manager, and a status line.

> _[Figure: The Band DVR window: Start Monitor / Stop, the Replay last 30s / 60s / waterfall buttons, the embedded replay waterfall strip, the Record to file toggle, and the recordings manager list with per-file Play/Del buttons]_


## Start and Stop Monitoring

Monitoring is the on-switch for everything the DVR does — it's what feeds the rolling buffer and makes replay and per-QSO clips possible.

1. Click **Start Monitor**. The DVR begins capturing the radio's receive audio into its rolling buffer. The replay and record controls become available.
2. Leave it running while you operate. Nothing is saved to disk yet (the buffer lives in memory) unless you turn on Record to file.
3. Click **Stop** when you're done monitoring.

> **Monitoring is separate from recording.** — Just monitoring keeps the last 60 seconds in memory for instant replay — it writes nothing to disk. Recording to a file is a separate toggle you turn on when you want to keep audio permanently. You can monitor (and replay) all session long without ever filling up a disk.


## Instant Replay — Rewind 30 or 60 Seconds

This is the headline feature. While monitoring, two buttons replay what just happened:

| Button | What it plays |
| --- | --- |
| ⏪ Replay last 30s | Plays back the most recent 30 seconds of receive audio. |
| ⏪ Replay last 60s | Plays back the most recent 60 seconds. |

Hear a callsign you didn't quite catch? Click **Replay last 30s** and it plays again through your computer's speakers. The buffer is always rolling, so the replay is whatever was on the air up to the moment you clicked. These buttons work only while monitoring (the buffer has to be filling for there to be anything to replay).

> **Use it like a 'say again' you don't have to ask for.** — In a net or a contest exchange, a quick Replay last 30s recovers the detail you missed without keying up and interrupting. It's faster and more polite than asking for a repeat, and it doesn't put you back in the queue.


## Replay the Waterfall

The DVR doesn't only remember audio — it also remembers the **spectrum waterfall**. The **📈 Replay waterfall** button redraws roughly the last 90 seconds of the waterfall in the embedded strip, so you can see signals that came and went. It's the visual counterpart to audio rewind: a signal that flashed across the band a minute ago is still there to look at.

> **The waterfall rewind is free.** — The waterfall replay costs nothing extra — it simply remembers the scope frames the radio is already producing, holding them in a small, fixed amount of memory that discards itself as it fills. It opens no audio device and writes nothing to disk, so it's always available while the scope is running, with nothing to manage or clean up.


## Recording to a File

When you want to keep audio permanently — a rare contact, an unusual signal, a whole net — turn on the **⏺ Record to file** toggle (available while monitoring). From that moment, the receive audio is written to a timestamped WAV file until you turn the toggle off. This is continuous recording, separate from the automatic per-QSO clips described below.

1. Start Monitor (recording requires monitoring).
2. Click the **⏺ Record to file** toggle so it's on (it turns red).
3. Operate — everything received is being saved.
4. Click the toggle off to stop recording. The file is finalized and appears in the recordings manager.


## Where Recordings Go and How Big They Are

All recordings are plain **WAV** files — a universal format any media player can open — stored under **Documents → IcomRigControl**. To keep them small, the DVR records at a reduced 11 kHz sample rate, which is plenty for communications audio and keeps files to about **1.3 MB per minute** (roughly 80 MB per hour). That's a deliberate trade: voice and CW don't need hi-fi, so the files stay manageable even for long sessions.

| What | Where |
| --- | --- |
| Continuous recordings | Documents → IcomRigControl → Recordings |
| Per-QSO clips | Documents → IcomRigControl → QsoAudio |
| File format | 16-bit mono WAV at 11 kHz (~1.3 MB/min) |

> **Your Documents folder may be cloud-synced.** — On Windows the Documents folder is often redirected into OneDrive; on a Mac it may be iCloud Drive. That's fine — the files still save and play — but it means your recordings may upload to the cloud. If you'd rather they didn't, use the Open folder button to see exactly where they're landing, and adjust your cloud-sync settings if needed.


## Automatic Per-QSO Clips

Here's a quietly powerful feature: while the DVR is monitoring, **logging a contact automatically saves a short audio clip** of the moments before you logged it. The clip is attached to that log entry, so your QSO record carries the actual audio of the contact — handy for confirming a fuzzy callsign later, for keeping a memento of a special contact, or for resolving a logging dispute.

- The clip saves automatically — you don't do anything beyond having the DVR monitoring when you log.
- In the QSO Logger, a logged contact that has a clip shows a **♪** Play button on its row (see the QSO Logger chapter).
- Clips are saved even if continuous recording is off — monitoring is all that's required.

> **Audio never blocks your log.** — True to this program's backup-of-record discipline, attaching a clip can never prevent a contact from being logged. If saving the audio fails for any reason, the QSO is still written to your log — the audio is a bonus, never a dependency. Your log is always the priority.


## The Recordings Manager

The lower part of the window is a built-in file manager for everything the DVR has saved, so you never have to go digging in folders. It lists both the continuous recordings and the per-QSO clips, each with its name and size, and a running **total size** so you can see how much disk you're using at a glance.

| Control | What it does |
| --- | --- |
| Refresh | Re-scans the folders and updates the list and total size. |
| Open folder | Opens the recordings folder in your system's file browser. |
| Delete all | Deletes every listed recording (asks nothing extra — be sure). |
| Play (per row) | Plays that recording through your computer. |
| Del (per row) | Deletes just that one recording. |


## Playing and Deleting Recordings

1. Click **Refresh** to make sure the list is current.
2. Click **Play** on any row to listen to that file through your computer's speakers.
3. Click **Del** on a row to delete just that file, or **Delete all** to clear everything.
4. Use **Open folder** if you'd rather work with the files directly — copy them elsewhere, email one, or open them in another player.

> **Delete all is permanent.** — Delete all and the per-row Del remove the files from disk. There's no trash step inside the app, so a deleted recording is gone. If a recording matters, copy it somewhere safe (Open folder makes that easy) before clearing the list.


## A Note on the Audio Device

The DVR captures the radio's receive audio through the same USB sound-card connection the CW decoder, RTTY decoder, HF APRS receiver, and web remote use. On Windows (and macOS) several of these can share the one audio device at once. On a Raspberry Pi, the Linux audio system (ALSA) is stricter and may report the device busy if two features try to capture at the same time — if that happens, stop one feature before starting another.


## Troubleshooting

- **"Replay buttons are grayed out."** You're not monitoring. Click Start Monitor first — the buffer only fills while monitoring.
- **"I clicked Replay but heard nothing."** There may have been near-silence on the band in that window, or your computer's output volume is down. Check the band is active and your speaker volume is up.
- **"Record to file won't turn on."** Recording requires monitoring. Start Monitor first, then the Record toggle becomes available.
- **"My QSOs don't have audio clips."** The DVR must be monitoring at the time you log for a clip to save. Start Monitor before operating, and keep it running while you log.
- **"The DVR won't start / audio device busy."** Another audio feature may hold the capture device, especially on a Pi (ALSA). Stop CW/RTTY decode, HF APRS, or the web-remote audio, then start the DVR.
- **"The recordings folder is filling up."** Continuous recording adds ~80 MB/hour. Use the recordings manager to delete what you don't need, or turn off Record to file and rely on instant replay (which uses no disk).
- **"Where exactly are my files?"** Click Open folder — it takes you straight to them, wherever your Documents folder actually lives (including a cloud-synced location).

The next chapter covers remote audio — streaming the radio's live audio to and from another computer over the network.


# 27. Remote Audio

*Hearing the radio and talking through it over the network — full-duplex live audio between the radio's computer and yours.*

> **In a nutshell** — Remote audio streams the radio's live receive audio to your computer over the network, and streams your microphone back to the radio's transmit audio — so you can both hear and talk through a radio that's somewhere else. The computer at the radio runs the **headless server** with an audio port; your computer opens the **Remote Audio** window, enters the server's address and audio port, picks a microphone, and clicks **Connect**. Receive audio plays automatically; hold the **Transmit** button to talk. It's the same core capability as Icom's own RS-BA1 remote software.


## What Remote Audio Is

Controlling a radio over the network (next chapter) lets you change frequency, mode, and so on — but control alone is silent. Remote audio adds the sound: it carries the radio's **receive audio** to wherever you are, and carries your **voice** back to the radio's transmitter, in real time and in both directions at once (full-duplex). With it, a radio at a remote site — a better antenna location, a quieter noise environment, a cabin, or simply the other end of the house — becomes a radio you can fully operate from your desk or an away location.

The audio travels over the network using efficient compression, so it works over a modest home connection and even over the internet when the network allows. This is the same category of capability that Icom's commercial RS-BA1 software provides, built into IcomRigControl at no cost.


## How It Fits with Remote Control

Remote audio is a companion to remote **control**. You'll typically use both together: the remote CI-V connection (next chapter) lets you tune and change modes from afar, while remote audio lets you hear and speak. They're separate features with separate connections — control over one link, audio over another — but together they add up to operating the distant radio as if you were sitting at it.

> **Audio and control are independent.** — You can run remote audio with or without the remote CI-V control link, and vice-versa. For full remote operation you'll want both; for just listening to a remote radio, audio alone is enough. The Transmit button in this window keys the radio's PTT over the control link, so transmitting does rely on that link being in place.


## The Two Halves — Server and Client

Remote audio is a two-ended system:

| End | Role |
| --- | --- |
| Server (at the radio) | The computer connected to the radio — often a Raspberry Pi running headless. It captures the radio's receive audio and plays your transmitted audio into the radio. |
| Client (where you are) | The computer running the Remote Audio window. It plays the received audio to your speakers and captures your microphone to send back. |

The server learns your client's network address when you connect, which keeps it friendly to home routers (you don't have to configure the server to know about you in advance).


## Setting Up the Server (at the Radio)

On the computer connected to the radio, start the headless server with an audio port. The headless server is the same program run with the `--headless-server` switch (covered in the next chapter and the Installation Guide); adding an audio port turns on audio streaming:

1. On the radio's computer, run IcomRigControl in headless mode with `--audioport <port>` added — for example a port like 7301.
2. On a Raspberry Pi or other Linux machine, you can also name the sound devices explicitly with `--audiocapture <device>` (the radio's receive audio in) and `--audioout <device>` (the transmit audio out).
3. Note the server computer's network address (its LAN IP address, or its 44Net/hostname) and the audio port — you'll enter both on the client.

> **The Pi at the radio is the whole point.** — The intended setup is a small, silent Raspberry Pi sitting next to the radio, capturing its audio and handling transmit — no monitor, keyboard, or mouse needed there. You operate entirely from your own computer. The server runs happily on the Pi because the audio engine is written in portable code with no platform-specific audio library required.


## Opening the Client Window

On your computer, click **Remote Audio** on the dashboard. A window titled **Remote Audio** opens, with a short explanation at the top, the connection fields, a large **Transmit** button, and a status line. The opening note reminds you: receive audio always plays, and the microphone streams only while Transmit is held.

> _[Figure: The Remote Audio window: the Server host box, Audio UDP port, the Microphone dropdown, Connect / Disconnect buttons, the large Transmit (push to talk) button, and the green status line]_


## The Connection Fields

| Field | What to enter |
| --- | --- |
| Server host | The address of the computer at the radio — its LAN IP address (for example 192.168.1.50), a hostname, or a 44Net/AMPRNet address. |
| Audio UDP port | The audio port you started the server with (for example 7301). It must match the server's --audioport. |
| Microphone (for transmit) | The sound input on your computer to use for transmitting — pick your headset or desk mic from the dropdown. |


## Connecting

1. Enter the **Server host** and **Audio UDP port** that match your running server.
2. Choose your **Microphone** from the dropdown.
3. Click **Connect**. The status line reports the connection, and received audio should begin playing shortly.
4. Click **Disconnect** when you're finished; this also makes sure the radio isn't left keyed.


## Listening — RX Audio

As soon as you connect, the radio's **receive audio plays automatically** through your computer's speakers or headphones — no button to press. This is the always-on half of remote audio: you hear the remote radio exactly as if its speaker were on your desk. Keepalive messages flow quietly in the background so the audio keeps streaming even when you're not transmitting.


## Transmitting — Push to Talk

The large **Transmit (push to talk)** button is how you talk through the remote radio. It works like a microphone's PTT bar — active while held, off when released:

1. Press and hold the **Transmit** button. Its label changes to **'TRANSMITTING — release to receive'** and it turns red.
2. The radio's PTT keys, and your microphone audio streams to the radio's transmit input — you're on the air.
3. Speak.
4. Release the button. The microphone stops and the radio unkeys; you're back to receiving.

> **Key-first, mic-second — in the right order.** — When you press Transmit, the program keys the radio first and then opens the microphone; when you release, it closes the microphone first and then unkeys. This ordering avoids clipping the start of your transmission or leaving a trailing moment keyed, so your audio goes out cleanly.


## Transmit Safety

Transmitting a radio you can't see demands care, and the program is built for it:

- **PTT is always released** — on release of the button, on disconnect, and if the window closes. The radio is never left keyed, which would otherwise be a serious hazard on a radio you're not standing next to.
- **It respects the transmit-inhibit guard.** If Receive-Only / TX-Inhibit is on, the Transmit button won't key the radio — the same master safety toggle that governs every other transmit path.
- **One transmitter at a time.** The system won't let two remote clients key the same radio simultaneously.

> **You're responsible for the remote transmitter.** — Remote operation doesn't change your licensing responsibilities: you must still identify, stay in your privileges, and make sure the remote station is operating legally and safely. Because you can't see the radio, be especially sure of the frequency, mode, and that the antenna and SWR are fine before transmitting — the SWR protection (see the Transmitting Safely chapter) is an extra safeguard, not a substitute for knowing your remote station's state.


## About Latency and Tuning

Network audio always has some delay (latency) — the time for sound to be captured, compressed, sent, and played. Over a local network it's small; over the internet it's larger and depends on your connection. A little delay is normal and doesn't stop you operating; you'll adapt to it as you would on any remote link. Fine-tuning the buffer depths for the lowest workable latency on your particular network and hardware is part of setting up a remote station, and is best done with the real link in place.

> **The network matters most.** — Smooth remote audio depends more on a stable network than on fast computers. A congested or lossy connection causes dropouts and lag; a steady one (wired, or a solid Wi-Fi/VPN) gives clean audio. If audio is choppy, look at the network path first.


## Troubleshooting

- **"Connect does nothing / no audio."** Check the Server host and Audio UDP port exactly match the running server, that the server is actually running with --audioport, and that the network path between the two computers is open (firewalls can block the audio port).
- **"I hear nothing but the status says connected."** Confirm your computer's output volume is up and the right output is selected, and that the remote radio is actually receiving something. Remember RX audio plays automatically — there's no Listen button here.
- **"Transmit won't key the radio."** Check the transmit-inhibit guard isn't on (no red banner), that the remote control link is working (PTT goes over it), and that your microphone is selected and permitted by your operating system.
- **"My transmitted audio is clipped or distorted."** Check your microphone level isn't too high, and that the server's transmit audio into the radio isn't overdriving it. These levels are part of the live tuning a remote station needs.
- **"Audio is choppy or laggy."** The network is the usual cause — congestion or packet loss. Try a wired connection or a more stable path; latency tuning helps but can't fix a poor network.
- **"It works on the LAN but not over the internet."** Internet use needs the audio port reachable through the server's router (port forwarding) or a VPN between the two ends, plus a connection good enough for real-time audio. A VPN is the simplest and most secure approach.
- **"On the Pi, audio won't capture."** Name the ALSA devices explicitly with --audiocapture and --audioout, and make sure no other feature is holding the sound device.

The next chapter covers the phone/tablet web remote — operating the radio from any browser, with nothing to install on the phone.


# 28. The Phone / Tablet Web Remote

*Operate the radio from any phone or tablet browser — nothing to install, just open a web page.*

> **In a nutshell** — The web remote turns IcomRigControl into a little web server, so any phone or tablet on the same network can control the radio from its browser with **nothing to install**. Open the **Phone / Tablet** window, pick a **port**, optionally set an **access token**, and click **Start**. The window shows you a web address like http://192.168.1.50:8080 — open it on your phone and you get live frequency, mode, meters, a waterfall you can tap to tune, live receive audio, and (over HTTPS) push-to-talk. It's beyond what RS-BA1 offers, which needs its own app on the client.


## What the Web Remote Is

The web remote is a self-contained web page that IcomRigControl serves directly. Any device with a browser — a phone, a tablet, a laptop, even a smart TV — can open that page over your network and operate the radio: see and set the frequency and mode, watch the meters and the spectrum waterfall, tap the waterfall to tune, listen to the receive audio, and (with HTTPS) talk back through the radio. There is nothing to download or install on the device; the browser it already has is all it needs.

This makes it the 'operate from anywhere in the house, from whatever's in your hand' feature. Pick up your phone on the couch and you're controlling the rig.


## Why It's Special

Most remote-control solutions, including Icom's own RS-BA1, require installing dedicated software on the controlling device. The web remote needs none — it works through the plain browser every phone and tablet already has, on any platform. And the page is entirely self-contained: it loads no outside content, so it works on an isolated field network with no internet at all.

> **It serves the page itself — no cloud, no account.** — There's no third-party service, no sign-up, and nothing leaves your network. Your radio's computer is the web server, and your phone talks straight to it over your LAN. That's private by design and works off-grid.


## Opening the Window

On the dashboard, click **Phone / Tablet**. A window titled **Phone / Tablet Remote** opens, headed **'Control this radio from a phone or tablet browser on the same network.'** It has the port/token/HTTPS settings, Start and Stop buttons, the list of web addresses to open, and a status line.

> _[Figure: The Phone / Tablet Remote window: the Port box, the Access token box, the Use HTTPS toggle, Start / Stop, the list of URLs shown in green, and the security note]_


## The Settings — Port, Token, HTTPS

| Setting | What it does |
| --- | --- |
| Port | The network port the web page is served on (the default is 8080). Your phone's URL will end in this number. Change it only if 8080 is in use. |
| Access token (optional) | A password-like code that must be present in the URL to connect. Leave blank for none; set one to keep others on your network from controlling the radio. |
| Use HTTPS | Serves the page encrypted, with a self-signed certificate. Required for the phone's microphone (push-to-talk). Browsers show a one-time security warning you accept. |

The port, token, and HTTPS choice can only be changed while the server is stopped — set them first, then Start.


## Starting the Server

1. Set the **Port** (8080 is fine for most people), and a **token** if you want access control.
2. Decide on **Use HTTPS** — leave it off for listen-and-control only; turn it on if you want to talk from the phone (see below).
3. Click **Start**. The status line confirms the server is running, and the list of URLs fills in.
4. Leave this window open — closing it stops the server.

> **The window must stay open to serve.** — The web remote runs from this window, so keep it open the whole time you're operating from the phone. Closing it stops the server and your phone loses the connection. (For always-on operation, run the web remote from the headless Pi instead — see below.)


## The URLs to Open

After you click Start, the window lists one or more web addresses in green, under **'Open one of these on your phone/tablet:'** — for example `http://192.168.1.50:8080`. These are your computer's addresses on the network with the port attached. On your phone's browser, type one in exactly as shown (including the http:// or https:// and the port number), and the control page loads.

> **If a token is set, it's already in the address.** — When you set an access token, the token is included in the URLs the window shows, so you can just open the listed address and you're in. If you type the address by hand on the phone, you'll need to include the token exactly as the window shows it, or the page will ask for it.


## On the Phone — What You Can Do

The page that loads on your phone is a full little control panel:

- **See live frequency and mode**, updated continuously as the radio (or someone at it) changes them.
- **Change frequency and mode** with on-screen controls.
- **Watch the meters** — signal strength, power, SWR — live.
- **See the spectrum waterfall** scrolling on the phone's screen.
- **Tap the waterfall to tune** — touch a signal and the radio jumps to it, the mobile version of click-to-tune.
- **Listen** to the receive audio (one tap to start — see below).
- **Talk** through the radio with a hold-to-talk button, when served over HTTPS.


## Listening and Talking from the Phone

The page has a **Listen** button that starts the live receive audio (phones require a tap before they'll play sound, so this first tap is expected). Once tapped, the radio's audio plays on the phone, scheduled smoothly so it doesn't break up. For talking back, a **Hold to Talk** button captures the phone's microphone while held and sends it to the radio's transmit audio, keying PTT — exactly like the desktop remote-audio push-to-talk, but from your phone. A separate plain **PTT** button keys the radio without audio, useful for CW or tuning.


## HTTPS and the Microphone

> **Talking from a phone needs HTTPS.** — Phone browsers only allow a web page to use the microphone over a secure (HTTPS) connection. So 'Hold to Talk' works only when you started the server with **Use HTTPS** on. Over a plain http:// address, listening, control, and the waterfall all work fine, but the phone's browser blocks the microphone and the page says so. Turn on Use HTTPS to unlock talking.

With HTTPS on, the server makes its own security certificate (a 'self-signed' one). The first time you open the HTTPS address, the phone's browser shows a one-time warning that the certificate isn't from a recognized authority — this is expected for a device on your own network. Accept it (the exact wording varies by browser, usually an 'Advanced' then 'proceed' choice) and the page loads; you won't be asked again on that device.


## Security

The web remote gives real control of your transmitter, so treat access to it seriously:

- **Set an access token.** Without one, anyone who can reach the address on your network can operate the radio. The token is a simple shared secret in the URL — use a non-obvious one.
- **Plain HTTP is unencrypted.** The window's own note warns of this: use HTTP only on a network you trust, or over a VPN. HTTPS encrypts the link (though with a self-signed certificate, so the browser flags the issuer).
- **Don't expose it to the open internet** without a VPN or other protection. For remote-from-afar use, a VPN into your home network is the safe way — then open the LAN address as if you were home.

> **Same security posture as the network control link.** — This matches how the remote CI-V control feature (next chapter) is secured: a token for access, and either a trusted network/VPN or self-signed encryption for the link. Neither is meant to be hung directly on the public internet unprotected.


## Running It on the Headless Pi

For an always-available web remote, run it from the headless server on the Raspberry Pi at the radio, instead of from the desktop window. Start the headless server with a web port (`--webport <port>`), optionally a web token (`--webtoken <token>`), and `--webhttps` for HTTPS. The Pi then serves the same phone page continuously, with no desktop app running and nothing to keep open.

> **On the Pi, web mode owns the radio's serial port.** — When the Pi serves the web remote, that mode polls and therefore owns the radio's CI-V serial port — so on one Pi you run either the web remote (--webport) or the raw remote-control relay (--tcpport), not both on the same radio at once. Pick the one you need. (Running both would require a future CI-V multiplexer.)


## Troubleshooting

- **"The page won't load on my phone."** Make sure the phone is on the **same network** as the radio's computer, that you typed the address exactly (including http:// or https:// and the port), and that the server is Started (the window shows the URLs). A firewall on the computer can block the port.
- **"It asks for a token / says unauthorized."** The address needs the access token you set. Use the URL exactly as the window lists it (the token is included there), or re-enter the token.
- **"There's no Listen or Talk button."** Listen appears when the server has audio capture available. Talk (Hold to Talk) appears only over HTTPS — turn on Use HTTPS and reload the page on the phone.
- **"The browser warns the connection isn't secure (HTTPS)."** That's the expected self-signed-certificate warning on your own network. Accept it (Advanced → proceed); you won't be asked again on that device.
- **"Hold to Talk is blocked."** The phone's browser won't give the microphone to a plain http:// page. Restart the server with Use HTTPS on and open the https:// address.
- **"The waterfall or audio is laggy on the phone."** Wi-Fi quality is usually the cause. Move closer to the access point or use a better connection; the control still works even when audio is stressed.
- **"The server stopped by itself."** The desktop window was probably closed — it must stay open to serve. For always-on, run the web remote from the headless Pi instead.
- **"I want to use it away from home."** Don't expose the port directly to the internet. Set up a VPN into your home network, connect your phone to the VPN, then open the LAN address as if you were home.

The next chapter covers operating over the network with the remote CI-V control link — the foundation the audio and web features build on.


# 29. Operating Over the Network

*Running a full IcomRigControl against a radio that lives on another computer — the remote CI-V control link.*

> **In a nutshell** — IcomRigControl can control a radio that's attached to a different computer. The computer at the radio runs the **headless server** (`--headless-server`), which shares the radio over the network; your computer sets **Connection Mode** to **Remote** in Settings, enters the server's **host**, **port**, and **auth token**, and then operates as if the radio were local. This is the control (CI-V) link; pair it with remote audio (an earlier chapter) to also hear and talk. It's ideal for a Raspberry Pi sitting silently at the radio.


## What This Is

Normally IcomRigControl talks to a radio plugged into the same computer over USB. Network mode lets the radio and the controlling computer be different machines: a small computer at the radio shares it over the network, and your computer — anywhere on that network — runs the full IcomRigControl UI against it. Everything you'd do locally (tune, change mode, read meters, watch the waterfall, log contacts) works over the link.

The classic use is a station you don't want to sit beside: a radio in a shack, attic, or remote site with a good antenna, controlled from your comfortable operating position or from away. The computer at the radio can be a tiny, fanless Raspberry Pi with no screen attached.


## The Three Connection Modes

In Settings, under **Radio Connection**, the **Connection Mode** dropdown chooses how IcomRigControl reaches a radio:

| Mode | Meaning |
| --- | --- |
| Demo | No hardware at all — a simulated radio for trying the app, learning the UI, or developing. Nothing is transmitted. |
| Serial | A radio plugged into this computer over USB (the normal local setup). |
| Remote | Connect over the network (TCP) to a computer sharing a radio — the subject of this chapter. |

The Settings note states it plainly: 'Demo: no hardware needed. Serial: local USB radio. Remote: connect to a server over TCP (e.g. a Pi running --headless-server, possibly over 44Net/AMPRNet).'


## Server and Client

As with remote audio, there are two ends:

| End | Role |
| --- | --- |
| Server (at the radio) | The computer with the radio plugged in, running IcomRigControl in headless server mode. It owns the USB/serial connection and relays CI-V over the network. |
| Client (where you are) | A normal IcomRigControl set to Remote mode, pointed at the server. It shows the full UI and sends your commands over the link. |


## Setting Up the Server at the Radio

On the computer connected to the radio, you run IcomRigControl with the `--headless-server` switch instead of opening the normal window. Headless means no graphical interface — perfect for a Pi with no monitor. It takes over the radio's serial port and serves it to clients.

1. Connect the radio to the server computer over USB, exactly as for a local setup.
2. Determine the radio's serial port name on that computer (for example `/dev/ttyUSB0` on a Pi, or a COM port on Windows).
3. Pick a network port for the control link (for example 7300) and choose a secret **auth token**.
4. Start the headless server with those values (next section).


## The Headless Server Command

The raw control relay is started like this (all one line), naming the serial port, the network port, and the token:

```
IcomRigControl.UI --headless-server --port <comport> --tcpport <port> --token <authtoken> [--model IC7300|IC7300MK2|IC705]
```

A concrete example on a Raspberry Pi:

```
IcomRigControl.UI --headless-server --port /dev/ttyUSB0 --tcpport 7300 --token mysecret123 --model IC7300
```

| Switch | Meaning |
| --- | --- |
| --headless-server | Run as a server with no graphical window. |
| --port <comport> | The radio's serial/USB port on the server computer. |
| --tcpport <port> | The network port to serve the control link on (clients connect here). |
| --token <authtoken> | The shared secret clients must present. Required — never run with a blank token. |
| --model … | Which radio (IC7300, IC7300MK2, or IC705), so the correct CI-V address is used. |

> **Audio is a separate option.** — This command shares control only. To also stream audio, add the audio option (--audioport, covered in the Remote Audio chapter). Control and audio are independent links, so you can run either or both. Note the phone/tablet web remote (--webport) is a different, mutually exclusive mode on the same radio — see that chapter.


## Connecting as a Client

1. On your computer, open **Settings** and set **Connection Mode** to **Remote**.
2. Enter the **Remote Host** — the server computer's address (LAN IP, hostname, or 44Net address).
3. Enter the **Remote Port** — the --tcpport you started the server with (for example 7300).
4. Enter the **Remote Auth Token** — exactly the --token the server uses.
5. Save Settings and connect as you normally would. The UI now drives the remote radio.


## The Remote Connection Settings

| Setting | What to enter |
| --- | --- |
| Connection Mode | Remote. |
| Remote Host | The server's address — e.g. 192.168.1.50, a hostname, or a 44.x.x.x (44Net/AMPRNet) address. |
| Remote Port | The server's --tcpport (e.g. 7300). Must match exactly. |
| Remote Auth Token | The server's --token. Shown masked as you type. Must match exactly. |


## The Access Token

> **The token is mandatory, and must match.** — The control link requires a non-empty auth token on both ends, and they must be identical. This is deliberate: it keeps a stranger who finds the open port from taking over your transmitter. Choose a non-obvious token, keep it private, and never run the server with a blank token. If the client's token doesn't match the server's, the connection is refused.

> **Tokens aren't stored in shared files.** — Your remote auth token (like your callsign-lookup passwords and other secrets) is kept out of any file that would be shared in source control. It lives only in your local settings on each machine.


## What Works Remotely

Over the control link you get essentially the full radio: frequency and mode, VFO and tuning, the meters, the spectrum scope and waterfall with click-to-tune, PTT, memory operations, and so on — the same UI you use locally. Logging, callsign lookup, awards, and the other Services run on your client computer as usual (they don't depend on the radio's location). Add remote audio and you can also hear and talk; that's what turns 'control' into 'operate'.

> **Everything local still logs locally.** — Because the logger and integrations run on your client, your QSOs are logged on your computer exactly as in local operation — the backup-of-record discipline is unchanged by operating remotely. The radio's location doesn't affect where your log lives.


## Security and the Network

The remote link is a token-protected relay of CI-V commands over TCP. Its security posture is the same as the web remote's: fine on a network you trust or over a VPN, but not something to hang directly on the open internet unprotected.

- **On a home/trusted LAN:** just use the server's LAN address and your token.
- **Over the internet:** use a VPN into your home network (then connect to the LAN address as if you were home), or at minimum restrict the forwarded port tightly. A VPN is the recommended, simplest-to-secure approach.
- **Over 44Net/AMPRNet:** the amateur IP network is a natural fit and is explicitly supported as a host address form.
- **Always set a strong token** — it's the gate on your transmitter.


## The Headless Pi as a Station Appliance

The intended deployment is a Raspberry Pi (a Pi 4 or 5, 2 GB minimum) sitting at the radio, running the headless server on boot — a silent, screenless appliance that simply shares the radio. You never touch it directly; you operate from your own computer. The same Pi can serve the control link, the audio stream, or the phone web remote (control + audio together, or the web remote alone, per the earlier note about the serial port). It sips power and makes no noise, which is why it's the recommended server.

> **The Installation Guide has the full Pi setup.** — Setting the Pi up as an always-on server — installing the program, finding the serial port, and starting the headless server automatically at boot — is covered step by step in the Installation Guide. This chapter focuses on what the feature does and how to connect to it; the Guide covers getting the Pi itself ready.


## Troubleshooting

- **"The client won't connect."** Check Remote Host, Remote Port, and Auth Token all exactly match the running server, that the server is actually running, and that the network path (and any firewall/router) allows the control port through.
- **"Connection refused or unauthorized."** Almost always a token mismatch. Re-enter the token on both ends so they're identical, and make sure the server wasn't started with a blank token (which it won't allow anyway).
- **"It connects but the radio doesn't respond."** On the server, confirm the --port names the right serial device and the --model matches your actual radio, and that the radio is powered and its CI-V is enabled (see the Installation Guide's CI-V setup).
- **"It works on the LAN but not remotely."** Don't expose the port to the bare internet. Use a VPN into your network, then connect to the LAN address. Over 44Net, use the 44.x.x.x address directly.
- **"Can I run the web remote and this at the same time on one Pi?"** Not on the same radio — web mode and the raw control relay each want to own the serial port. Choose one per radio. Control + audio together is fine (audio is a separate link).
- **"The headless server prints nothing on Windows."** It attaches to the launching terminal's console; run it from a command prompt so you can see its messages. On a Pi/Linux this is automatic.
- **"Which port should I use?"** Any free port both ends agree on; 7300 is a sensible default for the control link. Just make the client's Remote Port match the server's --tcpport.

The next chapter covers the station scheduler — having the radio carry out timed actions automatically, which pairs naturally with an unattended remote station.


# 30. The Station Scheduler

*Having the radio carry out timed actions automatically — for nets, skeds, and unattended operation.*

> **In a nutshell** — The **Scheduler** makes the radio do things at set times without you — tune to a frequency, change mode, send an APRS beacon, start or stop recording, or power the radio on or off. Open the **Scheduler** window, enter a time in **HH:MM (UTC)**, pick an **action**, add a **parameter** if the action needs one (like a frequency or mode), and click **Add**. Each task fires once per day at its time. It's built for nets, scheduled contacts, and unattended or remote stations.


## What the Scheduler Is

The scheduler runs station actions on a daily timer. Instead of remembering to be at the radio at the right minute, you set up a task — 'at 01:00 UTC, tune to the net frequency' or 'at 13:30 UTC, start recording' — and IcomRigControl carries it out. Tasks repeat every day at their appointed time, so a weekly net or a daily listening window can be set once and left.

It's especially valuable for an unattended or remote station: a Raspberry Pi at the radio can power the rig on, tune it, record a window, beacon your position, and power down again, all on schedule, with nobody present.


## Opening the Window

On the dashboard, click **Scheduler**. A window titled **Scheduler** opens, headed **'Scheduled station actions (UTC, once per day)'**. Along the top is the row for adding a task (time, action, parameter, Add); the middle is the list of current tasks; and a status line runs along the bottom.

> _[Figure: The Scheduler window: the HH:mm time box, the action dropdown, the parameter box, and the Add button across the top; the task list below showing Time (UTC) / Action / Parameter with a Del button per row; the status line at the bottom]_


## How a Scheduled Task Works

Each task has three parts: a **time** (when), an **action** (what), and sometimes a **parameter** (the detail the action needs). When the clock reaches a task's time, that action runs once. The next day at the same time, it runs again — tasks are daily and repeating. Tasks are saved, so they survive closing and reopening the program, and they're pushed to the live scheduler as soon as you add or remove them.

> **Once per day, at the minute you set.** — A task fires once when its minute arrives, and won't fire again until the same time the next day. That's the right behavior for nets and skeds (which recur daily or weekly at a fixed UTC time). There's no 'every N minutes' option here — for repeated APRS beaconing on an interval, use the Auto-Beacon interval in the APRS Beacon settings instead.


## The Actions You Can Schedule

The action dropdown offers:

| Action | What it does | Parameter |
| --- | --- | --- |
| Frequency | Tunes the radio to a frequency. | Frequency in Hz (e.g. 14074000). |
| Mode | Sets the operating mode. | A mode (e.g. USB, LSB, CW, FM, AM). |
| Beacon | Sends one APRS position beacon. | None. |
| RecordStart | Starts the Band DVR recording to a file. | None. |
| RecordStop | Stops the Band DVR recording. | None. |
| PowerOn | Powers the radio on (remote power-on). | None. |
| PowerOff | Powers the radio off. | None. |

> **Actions use the features you already know.** — Each action simply triggers something covered elsewhere in this manual — tuning and mode from the dashboard, Beacon from the APRS Beacon chapter, RecordStart/RecordStop from the Band DVR chapter, and PowerOn/PowerOff from the remote-power feature (with its standby-mode caveats). The scheduler just fires them on a timer.


## Adding a Task

1. In the time box, type the time as **HH:MM** in 24-hour **UTC** (for example 01:30).
2. Choose an **action** from the dropdown.
3. If the action needs a value, type it in the parameter box (the box hints 'e.g. 14074000 or USB').
4. Click **Add**. The task appears in the list and is active immediately.


## The Parameter Field

Some actions need a detail, and that goes in the parameter box:

- **Frequency** — enter the frequency in **hertz**, not megahertz: 14074000 for 14.074 MHz, 7074000 for 7.074 MHz. (This matches the dashboard's frequency entry.)
- **Mode** — enter the mode name as shown on the dashboard: USB, LSB, CW, FM, or AM.
- **Beacon, RecordStart, RecordStop, PowerOn, PowerOff** — need no parameter; leave the box blank.

> **Frequency is in Hz — don't drop the zeros.** — A common slip is entering 14074 (thinking kHz) or 14.074 (MHz). The scheduler expects the full frequency in hertz — 14074000. If a scheduled tune lands you somewhere unexpected, check you gave the full Hz value.


## The Task List

The middle of the window lists every task you've added, one per row:

| Column | Shows |
| --- | --- |
| Time (UTC) | When the task fires, in 24-hour UTC. |
| Action | Which action it runs (Frequency, Mode, Beacon, etc.). |
| Parameter | The value it uses, if any. |
| Del | A button to remove that task. |

The list is your at-a-glance schedule for the station. Add several tasks to build a sequence — for example PowerOn, then Frequency, then RecordStart, then later RecordStop and PowerOff — to run a whole unattended session.


## Removing a Task

1. Find the task in the list.
2. Click its **Del** button.
3. The task is removed and will no longer fire. The change is saved and takes effect immediately.


## Times Are in UTC

> **Everything here is UTC, not local time.** — Scheduled times are in Coordinated Universal Time (UTC), the standard ham-radio timekeeping that nets and skeds are organized around. If a net is announced in UTC, enter that time directly. If you only know the local time, convert it to UTC first — the dashboard clock shows both local and UTC side by side, which makes the conversion easy. Getting this wrong by your time-zone offset is the usual reason a task fires 'at the wrong time.'


## Using It for Nets and Skeds

The everyday use is simply never missing a scheduled on-air event:

- **A daily or weekly net:** schedule a Frequency task (and a Mode task) a few minutes before the net, so the radio is sitting on the right frequency when you walk up.
- **A scheduled contact (sked):** tune to the agreed frequency and mode at the agreed UTC time automatically.
- **A listening window:** RecordStart at the start and RecordStop at the end, to capture a band opening or a beacon window you want to review later with the Band DVR.
- **A position beacon at set times:** a Beacon task at chosen UTC times (distinct from continuous auto-beaconing).


## Unattended and Remote Operation

The scheduler shines on a station you're not sitting at. Combined with remote power control and the headless Pi server, it lets the station run a whole session by itself: power the radio on, tune and set mode, record a window, beacon, then power the radio off — all at set UTC times, with you connecting in (via the network or web remote) only when you want to. For a remote site on limited power, scheduling PowerOn/PowerOff around your actual operating windows also saves energy.

> **Mind the transmit and power caveats.** — Scheduled actions that transmit (Beacon) still respect the transmit-inhibit guard — a beacon won't go out if transmit is inhibited. And remote PowerOn only works if the radio is in a standby state with its CI-V listener alive and its menu set to allow remote wake (see the remote-power feature's limitations). A scheduled PowerOn can't revive a radio that's fully off or unplugged.


## Troubleshooting

- **"My task fired at the wrong time."** Almost always a UTC-vs-local mix-up. Enter times in UTC; use the dashboard clock's UTC reading to convert. Check the time is in 24-hour HH:MM form.
- **"A scheduled tune went to the wrong frequency."** The Frequency parameter must be in **hertz** (14074000), not kHz or MHz. Re-check the value.
- **"The beacon didn't go out."** Transmit may be inhibited (the red banner), or your callsign/position isn't set. Scheduled beacons obey the same rules as manual ones — see the APRS Beacon chapter.
- **"PowerOn didn't wake the radio."** Remote power-on only works from a standby state with the radio's menu set to allow it; it can't power on a radio that's fully off or disconnected. See the remote-power feature's documented limitations.
- **"RecordStart did nothing."** The Band DVR has to be able to capture audio; make sure the audio device isn't tied up and that the DVR feature is available on that machine.
- **"A task didn't repeat the next day."** Tasks are saved and repeat daily; if one didn't fire, confirm the program (or the headless server) was actually running at that time — the scheduler only fires while IcomRigControl is running.
- **"Can I schedule something every few minutes?"** Not here — tasks are once-per-day. For interval beaconing, use the Auto-Beacon interval in the APRS Beacon settings.

That completes Part VII. The final part is the reference section — the full Settings reference, troubleshooting and FAQ, a glossary, keyboard reference, files and backups, and licenses.


# 31. Settings Reference

*Every setting in the Settings window, what it does, and what to enter — in one place.*

> **In a nutshell** — The **Settings** window (the **Settings** button on the dashboard) holds the station's configuration in labeled sections: **Radio Connection**, **Appearance**, **APRS Beacon**, **Callsign Lookup**, **Logbook of the World**, **Ham Radio Deluxe**, and **N1MM / WSJT-X Integration**, plus **SWR protection** and **Phone push alerts**. Change what you need and click **Save Settings** — one button at the bottom saves everything. This chapter lists every field. Some features (CW pitch, RTTY reverse, web-remote port, and so on) keep their settings in their own windows, listed near the end.


## Opening Settings and Saving

Click **Settings** on the dashboard. The window is one long scrolling list of sections. Scroll to find what you want, make your changes, then click the single **Save Settings** button at the bottom. A status line there confirms the save. Some settings (the radio model, for one) take effect only after you restart the program; those say so in their note.

> **Save preserves your other windows' settings too.** — Saving here keeps the settings owned by other windows (CW pitch, RTTY reverse, web-remote port, and the rest) intact — it loads the full configuration, changes only the fields on this page, and writes it all back. You won't lose a setting made elsewhere by opening and saving this window.


## My Station

The **My Station** section holds your own location. The QSO Logger uses it to pre-fill the exchange you send in contests, so you don't retype your own state, section, or grid for every contact. Set these once; they are not guessed from your callsign (a callsign issued in one region can belong to an operator who lives in another).

| Setting | What it does / what to enter |
| --- | --- |
| State | Your two-letter US state (e.g. IL). Used as your sent exchange in state/province contests (10-Meter, International DX, RTTY Roundup). |
| ARRL/RAC Section | Your ARRL or RAC section abbreviation (often the same as the state, e.g. IL). Used in Field Day and Winter Field Day, where you add your class in front (e.g. 3A). |
| Grid square | Your Maidenhead locator (e.g. EN52). Used as your sent exchange in the ARRL VHF contests. |

> **Pre-fill only, never a lock.** — These values only pre-fill an empty **Exch Sent** box in the QSO Logger's Contest Mode. Anything you've already typed there is left untouched, so you can override the pre-fill for any individual contact. Leaving a field blank simply means that part of the exchange isn't pre-filled.


## Radio Connection

| Setting | What it does / what to enter |
| --- | --- |
| Radio Model | IC-7300, IC-7300MK2, or IC-705 — picks the correct CI-V address (0x94, 0xB6, 0xA4). Takes effect after an app restart. |
| Connection Mode | Demo (no hardware), Serial (local USB radio), or Remote (connect over the network to a headless server). |
| Serial Port | For Serial mode: the radio's port. Pick from the list or type it (COM3 on Windows, /dev/tty.usbserial-… on macOS/Linux). Refresh re-scans. |
| Remote Host | For Remote mode: the server's address — an IP (e.g. 192.168.1.50), a hostname, or a 44.x.x.x (44Net) address. |
| Remote Port | For Remote mode: the server's control port (e.g. 7300). Must match the server. |
| Remote Auth Token | For Remote mode: the shared secret, shown masked. Must match the server's token exactly. |

The Serial Port field is an autocomplete box backed by **Refresh** — click Refresh after plugging in the radio and the box lists the available ports so you can pick the right one instead of guessing. Connection modes and the remote fields are covered in depth in the Getting Connected and Operating Over the Network chapters.


## Appearance

The **Appearance** section, near the top of the Settings window, controls how the whole program looks. It is purely cosmetic — nothing here affects the radio, your log, or any on-air behavior — so you can change it as often as you like with no risk. Every choice is remembered between sessions, and clicking **Save Settings** re-skins every open window at once.

| Setting | What it does / what to enter |
| --- | --- |
| Theme Style | Picks the overall look from **eleven** styles: Modern, SDR console, Hardware, Retro terminal, Minimal flat, High-contrast, Soft raised, Blueprint, Field / tactical, Nord, and Night (red). A fresh install uses **Soft raised**. |
| Mode | **Light** or **Dark** — a light scheme (lighter page, dark text) or a dark one. A fresh install uses **Light**. |
| Accent Color | The highlight color used for buttons, active controls, and emphasis — one of ten: Cyan, Blue, Teal, Green, Lime, Amber, Orange, Red, Pink, Purple. A fresh install uses **Amber**. |
| Use my own background color (Light mode) | A toggle. When on, the page background uses a color you pick from the color wheel below it, instead of the style's own light background. Light mode only. |
| Background color wheel | The color picker for the custom Light-mode background. Drag around the wheel to choose any shade; it takes effect only while the toggle above is on. |

The custom background color deliberately changes **only the page background** — panels, text, buttons, and the accent color keep the chosen style's values, so your pick can never make text unreadable against its own panel. If you leave the color blank or pick something unusable, the program simply falls back to the style's own light background. In Dark mode the custom color is ignored.

> **Two looks that are intentional, not faults.** — The **Retro terminal** style deliberately draws faint CRT scan-lines across the whole screen — including the frequency readout, buttons, and meters — for an old-radio feel. The **Night (red)** style locks the whole program to dim red on black to protect your night vision, and because of that it **ignores the Light/Dark mode, the accent color, and the custom background** entirely. Neither is a display bug; both are on purpose.


## SWR Protection

| Setting | What it does / what to enter |
| --- | --- |
| Auto-inhibit TX above | A toggle: when on, the program automatically blocks transmit if the SWR goes above the threshold while you're transmitting — protecting the radio's finals. |
| Threshold (:1 SWR) | The SWR value that trips the guard (default 3.0). Set between 1.5 and 10 in half-steps. |

When the guard trips, it unkeys the radio and turns on the transmit-inhibit; you clear the inhibit once the antenna problem is fixed. Full details are in the Transmitting Safely chapter.


## Phone Push Alerts

| Setting | What it does / what to enter |
| --- | --- |
| Push 'new one!' alerts | A toggle: when on, sends a phone notification (via ntfy.sh) when a needed DXCC country is spotted, and when an APRS message addressed to you arrives. |
| Topic | A secret topic name — type the same name you subscribe to in the free ntfy phone app. |

Setup is covered fully in the Phone Push Alerts chapter. The topic is like a password; choose a long, private one.


## APRS Beacon

| Setting | What it does / what to enter |
| --- | --- |
| Callsign | Your amateur callsign (required to beacon or send APRS messages). |
| SSID | 0-15, a suffix distinguishing your stations; 9 is conventional for mobile/HF APRS. |
| Symbol Table | Usually '/' (one character) — selects the map-symbol set. |
| Symbol Code | The symbol itself (one character); '>' is a car/mobile. |
| Comment | Optional free text sent with your position. |
| Latitude | Decimal degrees; negative for the Southern Hemisphere. |
| Longitude | Decimal degrees; negative for the Western Hemisphere. |
| Audio Output Device | The sound device wired to the radio (its USB audio, or a soundcard on the mic/data port) — used for all AFSK transmit (beacon, APRS messages, RTTY). |
| Auto-Beacon Interval | Minutes between automatic beacons; 0 means manual only. |

The latitude/longitude here also feed the Grey-Line window. The APRS Beacon and HF APRS Station chapters cover the beacon and messaging in full.


## Callsign Lookup

| Setting | What it does / what to enter |
| --- | --- |
| Lookup Source | Which service to look callsigns up from (for example QRZ.com, HamQTH, or a free source). |
| QRZ.com Username / Password | Your QRZ.com login (QRZ's detailed data requires a paid subscription). Password shown masked. |
| HamQTH.com Username / Password | Your HamQTH login (free, but requires registration). Password shown masked. |

> **Credentials stay local.** — Your QRZ/HamQTH passwords (and the remote auth token) are stored only in your local settings file, which is deliberately kept out of any shared/source-controlled location. They never leave your computer except to log in to the service you chose. The Callsign Lookup chapter explains the sources.


## Logbook of the World

| Setting | What it does / what to enter |
| --- | --- |
| TQSL executable path | The full path to ARRL's TQSL program, which you install separately (e.g. C:\Program Files (x86)\TrustedQSL\tqsl.exe). IcomRigControl uses TQSL to sign uploads — it never handles your certificate itself. |

The LoTW chapter covers signing and uploading. IcomRigControl deliberately delegates all certificate handling to ARRL's own TQSL tool.


## Ham Radio Deluxe

| Setting | What it does / what to enter |
| --- | --- |
| HRD Bridge: ON / OFF | A toggle enabling the read/write bridge to HRD's logbook database — feeds your HRD history into awards and 'new one' detection, and can write QSOs to HRD. |
| HRD Logbook database path | The full path to your HRD Logbook database file. |

> **The bridge adapts to HRD versions.** — The HRD bridge discovers the right contacts table at runtime, so it keeps working across HRD version changes (such as the v6.9/6.10 rewrite that renamed the table and the file extension). The HRD / N1MM / WSJT-X chapter and the Installation Guide cover finding your database path.


## N1MM / WSJT-X Integration

| Setting | What it does / what to enter |
| --- | --- |
| N1MM Send: ON / OFF | A toggle: when on, IcomRigControl sends your logged contacts out as N1MM-style UDP broadcasts. |
| Destination (IP:Port) | Where to send them (default 127.0.0.1:12060 — the local machine). Only send to 127.0.0.1 or a LAN address you set on purpose. |
| N1MM Receive: ON / OFF | A toggle: when on, IcomRigControl listens for logged-contact broadcasts from N1MM / WSJT-X and records them in its own log. |
| Listen Port | The UDP port to listen on (default 12070). |

> **This is logging only, not control.** — These UDP links share logged contacts — they do not let N1MM or WSJT-X change IcomRigControl's frequency or mode, and IcomRigControl's own log always records contacts regardless of whether these links are on. See the HRD / N1MM / WSJT-X chapter.


## Settings Owned by Other Windows

Not every setting lives in the Settings window. Several features keep their own preferences in their own windows (and those are remembered between sessions just the same). The main ones:

| Setting | Where you set it |
| --- | --- |
| CW pitch, Zero-Beat reverse, CW Auto filter | CW Decode window |
| RTTY reverse, RTTY profile (Auto) | RTTY Decode window |
| APRS Auto-ACK | HF APRS window |
| Web remote port, token, HTTPS | Phone / Tablet Remote window |
| Remote audio port, capture device | Remote Audio window |
| ID timer on/off and minutes | Dashboard (clock area) |
| Auto-beacon running state | Dashboard (beacon row) |
| DX cluster host, port, login call | DX Cluster window (also pre-settable) |
| Scheduled tasks | Scheduler window |

> **They all persist together safely.** — All of these are saved to the same configuration and survive restarts. Because the Settings window loads-then-modifies (rather than rebuilding from scratch), opening and saving Settings never wipes a value you set in one of these other windows.


## Where Settings Are Stored

All settings are kept in a single file, **settings.json**, in **Documents → IcomRigControl**. You normally never touch it — the app reads and writes it — but knowing where it is helps for backups (see the Files, Folders & Backups chapter). If the file is missing or damaged, the program simply falls back to sensible defaults rather than failing, so a lost settings file costs you your preferences, not the ability to run.


## Troubleshooting

- **"I changed the radio model but nothing happened."** The radio model takes effect after restarting the program — its note says so. Restart IcomRigControl.
- **"My settings reset to defaults."** The settings file may have been deleted or corrupted (the app falls back to defaults in that case). Re-enter them and Save; keep a backup copy of settings.json if you've invested a lot of configuration.
- **"I can't see the Serial Port in the list."** Plug the radio in, then click Refresh. If it still doesn't appear, the USB driver may not be installed (see the Installation Guide).
- **"The Save button didn't seem to do anything."** Watch the status line under the button — it confirms the save. All sections save at once from that one button.
- **"A password shows as asterisks — did it save?"** Yes; password fields are masked on screen but stored. Re-type it if you're unsure and Save again.
- **"Changing a setting in another window and then saving Settings lost it."** This shouldn't happen — Settings preserves other windows' values. If you ever see it, report it; the program is specifically built to load-then-modify to prevent exactly that.
- **"Where do I set the CW pitch / web port / RTTY reverse?"** In those features' own windows, not here — see the table above.

The next chapter is a consolidated Troubleshooting & FAQ covering the whole program.


# 32. Troubleshooting & FAQ

*The whole program's common problems and questions, gathered in one place.*

> **In a nutshell** — This chapter collects the most common problems and questions across the whole program, grouped by area. Each feature chapter has its own detailed Troubleshooting section too; this is the quick, one-stop place to scan. Start with the area that matches your symptom. The single most common fixes are: confirm the radio is connected and on the right frequency/mode, confirm transmit isn't inhibited, and for internet features confirm you're online.


## How to Use This Chapter

Find the area your problem falls under and scan its entries — each is a symptom followed by what to do. If you don't find it here, the individual feature chapter covers its own quirks in more depth. Two habits solve a surprising share of issues: read the **status line** in whatever window you're using (it usually names the reason), and check the main dashboard for the red **transmit-inhibit** banner whenever anything refuses to transmit.


## Connecting to the Radio

- **"The app won't connect to my radio."** Confirm Connection Mode is **Serial** and the right **Serial Port** is selected (click Refresh, then pick it). Make sure the radio is on and its USB cable is seated. On Windows, the USB driver must be installed — see the Installation Guide.
- **"I don't know which COM port / device it is."** Unplug the radio, click Refresh and note the ports; plug it back in, Refresh again — the new one is your radio. On macOS/Linux it looks like /dev/tty.usbserial-… or /dev/ttyUSB0.
- **"It connected but the radio doesn't respond."** Check the **Radio Model** matches your actual radio (so the CI-V address is right), and that the radio's CI-V is enabled and set to the expected address and baud (115200). The Installation Guide's CI-V menu chapter walks through this.
- **"I just want to try the app without a radio."** Set Connection Mode to **Demo** — a simulated radio, no hardware needed, nothing transmitted.


## Frequency, Mode, and Tuning

- **"Typing a frequency did nothing."** Enter it in **hertz** (14074000 for 14.074 MHz) and click Set Freq. Make sure you're connected to a real (or Demo) radio.
- **"The displayed frequency doesn't match the radio's dial."** They should track each other. If they drift apart, the connection may have dropped — reconnect. On the headless web/remote paths a brief refresh delay is normal.
- **"Click-to-tune on the waterfall isn't working."** You must be connected to a radio (not viewing a static display), and the target must be within range. Tap directly on the signal trace.


## Meters and the Waterfall

- **"The meters aren't moving."** Confirm the radio is connected and the meter polling is running. In Demo mode the meters show simulated values.
- **"The waterfall is blank."** The spectrum scope must be started/running and the radio on a band with signals. Give it a moment to begin streaming frames.
- **"A control is invisible until I interact with it."** This is a known Avalonia display quirk the program works around; if you ever hit a lingering case, resizing or revisiting the window refreshes it.


## Transmitting

- **"Nothing will transmit — beacon, PTT, CW, anything."** Check the dashboard for the red **transmit-inhibit** banner. When Receive-Only / TX-Inhibit is on, every transmit path is blocked by design. Turn it off to transmit.
- **"Transmit stopped by itself and inhibit turned on."** The **SWR protection** likely tripped — your SWR went above the threshold while transmitting. Fix the antenna/feedline, then clear the inhibit. See Transmitting Safely.
- **"The APRS beacon won't send."** You need a valid callsign set in Settings and transmit not inhibited. The beacon status line names the reason.
- **"The radio stayed keyed / I'm worried it will."** It won't — every transmit path releases PTT via a guaranteed finally step, including on disconnect and window close. Leaving the radio keyed is specifically prevented.


## Audio — Decode, Record, Remote

- **"CW/RTTY won't decode."** Tune precisely onto the signal in the right mode, set the correct pitch (CW) or try Reverse (RTTY), and make sure the radio's receive audio is reaching the computer. Software readers copy clean signals best.
- **"A feature says the audio device is busy."** Several features capture the radio's audio. On Windows they can share; on a Raspberry Pi (ALSA) only one at a time may capture — stop one (CW/RTTY decode, HF APRS, Band DVR, web/remote audio) before starting another.
- **"My transmit audio (RTTY/APRS/remote) is distorted."** Check levels aren't overdriving the radio; set the correct **Audio Output Device** in Settings. Live-hardware level tuning is normal for any sound-card mode.
- **"Band DVR replay is silent / grayed out."** You must be monitoring for the buffer to fill; start the monitor first.


## Logging and Awards

- **"Will a crash or a down integration lose my contacts?"** No. Every QSO is written to IcomRigControl's own local log first; integrations are one-way extras that can never block or lose a log entry.
- **"My awards totals look low."** Enable the **HRD bridge** so your full HRD history counts, and Refresh the Awards window. Totals come from your own log plus HRD.
- **"'New one' stars mark countries I've already worked."** Same cause — turn on the HRD bridge so your real history is known. See Smart DX Spot Alerts.
- **"Where are my log files?"** In Documents → IcomRigControl → Logs (ADIF session files). See Files, Folders & Backups.


## Integrations (HRD, N1MM, WSJT-X, LoTW)

- **"HRD stopped working after an HRD update."** The bridge adapts to HRD version changes automatically. Confirm the **HRD Logbook database path** is correct and the bridge is on; the v6.9/6.10 rewrite (new table name and .hrdsql extension) is handled.
- **"N1MM/WSJT-X contacts aren't appearing."** Turn on **N1MM Receive** and set the **Listen Port** to match what the other program sends to. Only 127.0.0.1 or a LAN address you set is used.
- **"Can N1MM or WSJT-X change my frequency here?"** No — those links are logging only, not control. For CAT sharing see the Operating Over the Network and HRD/N1MM/WSJT-X chapters.
- **"LoTW upload failed."** Set the correct **TQSL executable path** in Settings, and make sure TQSL is installed and your certificate loaded in TQSL (IcomRigControl delegates signing to TQSL). See the LoTW chapter.


## Remote and Web Operation

- **"The remote client won't connect."** Host, port, and token must all match the running headless server, and the network/firewall must allow the port. A refusal is almost always a token mismatch.
- **"The phone page won't load."** Same network as the radio's computer, exact address (with http/https and port), server Started, firewall open. The window lists the exact URLs.
- **"'Hold to Talk' is blocked on my phone."** Phones require HTTPS for the microphone — start the web remote with **Use HTTPS** on and accept the one-time certificate warning.
- **"Can I run the web remote and the raw remote-control relay on one Pi?"** Not on the same radio — each wants the serial port. Choose one. Control + audio together is fine.


## Internet-Based Features

- **"Propagation / solar data is blank."** It's fetched online — click Refresh and check your connection. Everything else works offline.
- **"No phone push alerts."** The topic in Settings must exactly match the one you subscribed to in the ntfy app; the toggle must be on; the phone needs internet and notifications allowed.
- **"The aprs.fi button did nothing."** It opens your browser to the internet; check you're online and have a default browser. Decoding itself works offline.
- **"Callsign lookups return nothing."** Check your lookup source and (for QRZ/HamQTH) your credentials, and that you're online. The logger still works without lookups.


## General FAQ

- **"Which radios are supported?"** The IC-7300, IC-7300MK2, and IC-705 — only radios that can be properly tested against real hardware. Other Icom models are deliberately out of scope.
- **"Does it run on a Mac / Linux / Raspberry Pi?"** Yes — Windows, macOS, Linux desktop, and Raspberry Pi are all supported. The headless server is designed for the Pi.
- **"Is it free?"** Yes, and open-source and self-extensible.
- **"Do I need the internet to use it?"** No for core operation (control, scope, decode, logging, APRS). Only the internet-based extras (callsign lookup, LoTW, DX cluster, propagation, push alerts, the aprs.fi map link) need a connection.
- **"Does it replace my logger (HRD)?"** It keeps its own complete local log as the backup of record, and bridges to HRD. You can keep using HRD as your primary logger; IcomRigControl never depends on it.
- **"Can several programs share one radio?"** Yes, with care — see the coexistence guidance in the Installation Guide and the transmit-inhibit guard for letting another program own transmit.


## If All Else Fails

- **Restart the program.** The session checklist even recommends confirming a clean start; many transient issues clear with a restart.
- **Check the status line** in the window you're using — it usually states the exact reason for a refusal or failure.
- **Confirm the basics:** radio on and connected, right frequency/mode, transmit not inhibited, and (for online features) internet present.
- **Try Demo mode** to isolate whether a problem is the radio/connection or the app itself.
- **Consult the specific feature chapter** — each ends with a Troubleshooting section tailored to that feature.
- **Keep a backup** of your Documents → IcomRigControl folder so your log, recordings, and settings are safe regardless (see Files, Folders & Backups).

The next chapter is a glossary of the ham-radio and program terms used throughout this manual.


# 33. Glossary

*Plain-language definitions of the ham-radio and program terms used in this manual.*

> **In a nutshell** — This is a quick reference for the terms and abbreviations used throughout the manual, written in plain language. Terms are grouped by topic. If you meet an unfamiliar word in another chapter, look it up here.


## How to Use the Glossary

The entries are grouped by subject so related terms sit together. Each definition is written for a newcomer — no prior jargon assumed. Where a term has its own chapter, the definition points you there for the full story.


## Radio and Operating Terms

| Term | Meaning |
| --- | --- |
| HF (High Frequency) | The shortwave bands, roughly 3-30 MHz, where signals bounce off the ionosphere for long-distance contacts. |
| VHF/UHF | Very/Ultra High Frequency — higher bands (above 30 MHz) that are mostly line-of-sight and local. |
| Band | A range of frequencies set aside for a purpose (e.g. the 20-meter band around 14 MHz). |
| Mode | How the signal carries information: USB/LSB (voice sidebands), CW (Morse), FM, AM, and data modes. |
| USB / LSB | Upper / Lower Sideband — the two single-sideband voice modes. HF digital modes use USB. |
| CW (Continuous Wave) | Morse code sent by switching a carrier on and off. |
| VFO (Variable Frequency Oscillator) | The radio's main tuning — the frequency you're listening to or transmitting on. |
| PTT (Push To Talk) | The control that keys the transmitter. In this app, PTT is sent to the radio over CI-V. |
| SWR (Standing Wave Ratio) | A measure of how well the antenna matches the radio; high SWR can damage the transmitter. |
| S-meter | The meter showing received signal strength, in S-units and often dBm. |
| QSY | Ham shorthand for 'change frequency.' |
| Split | Transmitting on a different frequency than you receive on — common for working rare DX pileups. |
| Grey line | The twilight band circling the Earth at sunrise/sunset, where low-band propagation is briefly enhanced. See the Grey-Line chapter. |


## Digital-Mode and Decoding Terms

| Term | Meaning |
| --- | --- |
| AFSK (Audio Frequency-Shift Keying) | Sending data as audio tones through the radio's microphone/data input — how this app does APRS and RTTY. |
| RTTY (Radioteletype) | A classic text mode using two shifting tones (mark and space). See the RTTY chapters. |
| Baudot / ITA2 | The 5-bit code RTTY uses for letters and figures. |
| Baud | Symbols per second — RTTY is typically 45.45 baud; HF APRS is 300 baud. |
| Mark / Space | The two RTTY tones. 'Reverse' swaps which is which when a signal is tuned on the wrong sideband. |
| Shift | The frequency gap between mark and space (170 Hz is standard RTTY). |
| Zero beat | Tuning so your transmit frequency exactly matches another station's — important in CW. See CW Decode. |
| Pitch | The audio tone (in Hz) at which you hear a CW signal; the decoder listens at this pitch. |
| WPM (Words Per Minute) | CW sending speed. The decoder tracks it automatically. |
| FT8 | A popular weak-signal digital mode handled by WSJT-X, not decoded in-app (see the Digital-modes note). |
| Waterfall | A scrolling display of the spectrum over time, showing signals as colored streaks. See the Scope & Waterfall chapter. |


## APRS Terms

| Term | Meaning |
| --- | --- |
| APRS (Automatic Packet Reporting System) | A mode for sending position, status, and short messages as data packets. |
| Beacon | A short transmission announcing your position/status. See the APRS Beacon chapter. |
| SSID | A number 0-15 after a callsign distinguishing a station's roles (e.g. KE4CON-9). |
| Symbol | The icon you appear as on APRS maps, set by a symbol table + code (e.g. a car). |
| AX.25 | The packet protocol frame that carries APRS data. |
| igate | An internet gateway that relays received APRS packets onto the internet (so they reach aprs.fi). |
| aprs.fi | A public website that maps APRS stations; the app links to it per station instead of a built-in map. |
| ACK (acknowledgement) | A reply confirming a numbered APRS message was received. See Auto-ACK in the HF APRS chapter. |


## Logging and Awards Terms

| Term | Meaning |
| --- | --- |
| QSO | A two-way contact between stations — the thing you log. |
| RST | A signal report: Readability, Strength, Tone (e.g. 599). |
| ADIF (Amateur Data Interchange Format) | The standard file format for exchanging logs between programs. |
| Grid square | A Maidenhead locator (e.g. EM85) giving a station's approximate location. |
| DXCC (DX Century Club) | The award for contacting 100+ 'entities' (countries/territories). See the Awards chapter. |
| Entity | A DXCC country/territory. 'A new one' means an entity you haven't worked. |
| WAS (Worked All States) | The award for contacting all 50 US states. |
| LoTW (Logbook of The World) | ARRL's online system for confirming contacts toward awards. See the LoTW chapter. |
| TQSL | ARRL's program that digitally signs log uploads for LoTW; the app delegates signing to it. |
| DX cluster | A live network of 'spots' reporting stations heard on the air. See the DX Cluster chapter. |
| Spot | A posted report that a station is active on a frequency. |
| Contest exchange | The required information swapped in a contest QSO (varies by contest). |


## Network and Remote Terms

| Term | Meaning |
| --- | --- |
| CI-V | Icom's Communication Interface-V — the serial command protocol this app uses to control the radio. |
| Serial / COM port | The connection a USB radio appears as on the computer (COM3 on Windows, /dev/tty… on macOS/Linux). |
| Headless server | The app run with --headless-server (no window), sharing the radio over the network — ideal on a Raspberry Pi. |
| Client | The computer running the full UI against a remote radio. |
| Auth token | The shared secret that protects the remote-control link; required and must match on both ends. |
| TCP / UDP | Network protocols — control uses TCP; audio uses UDP. |
| Latency | The delay between something happening and you hearing/seeing it over a network link. |
| Jitter buffer | A small buffer that smooths out network timing so remote audio plays without breaking up. |
| Opus | The audio-compression codec used for remote audio. |
| 44Net / AMPRNet | The amateur-radio IP network (44.x.x.x addresses), a natural fit for remote links. |
| HTTPS / self-signed certificate | Encrypted web access; the app makes its own certificate, so browsers show a one-time warning. Needed for phone-microphone transmit. |
| VPN (Virtual Private Network) | A secure tunnel into your home network — the recommended way to operate remotely over the internet. |
| ntfy | A free, no-signup push-notification service used for phone alerts. See Phone Push Alerts. |


## Program-Specific Terms

| Term | Meaning |
| --- | --- |
| Backup of record | The program's principle that its own local log always captures every QSO, independent of any external program. |
| Transmit-inhibit / Receive-Only (TX-Inhibit) | A master safety toggle that blocks every transmit path; shown as a red dashboard banner. See Transmitting Safely. |
| SWR protection (rig-saver) | The feature that auto-inhibits transmit if SWR exceeds a threshold while transmitting. |
| Demo mode | A simulated radio for trying the app with no hardware. |
| Memory channel | A saved frequency/mode/name entry in the Memory bulk editor — the program's 'memory.' |
| Band DVR | The record-and-rewind feature for the radio's receive audio and waterfall. |
| Per-QSO clip | A short audio recording automatically attached to a logged contact when the Band DVR is monitoring. |
| Web remote | The phone/tablet browser control page the app serves. See the Web Remote chapter. |
| ID timer | The FCC §97.119 identification reminder on the dashboard clock. |

The next chapter covers keyboard and navigation — how to get around the program by keyboard and mouse.


# 34. Keyboard & Navigation Reference

*How to get around the program — honestly, what the keyboard does and doesn't do.*

> **In a nutshell** — IcomRigControl is driven mainly by **mouse or touch** — you click buttons and toggles rather than pressing hotkeys. There are **no custom app-wide keyboard shortcuts** at this time. The standard operating-system keys you'd expect in any program still work: Tab to move between controls, Space or Enter to activate the focused one, and the usual text-editing keys (copy, paste, select-all) inside text boxes. This chapter is deliberately honest about that, so you don't go hunting for shortcuts that aren't there.


## The Short Version

If you're looking for a table of hotkeys like F5 to send a beacon or Ctrl+L to log — there isn't one. The program is operated by clicking its on-screen controls. What the keyboard gives you is the standard behavior your operating system provides to every application: focus movement with Tab, activation of a focused button, and normal typing and editing inside text fields. This chapter lists exactly those, so you know what you can rely on.


## A Mouse- and Touch-First Design

Every action in IcomRigControl is a visible, labeled control — a button, a toggle, a dropdown, a text box, or the clickable waterfall. The design goal is that nothing is hidden behind a key combination you'd have to memorize: you can see everything you can do. That makes the program easy to learn and equally usable with a mouse on a desktop or a finger on a touchscreen, including the phone/tablet web remote.

> **Why no hotkeys?** — Keyboard shortcuts are convenient once memorized but add a hidden layer to learn, and they interact awkwardly with the many text fields here (a callsign box, a frequency box, message boxes) where almost every key is legitimate input. A click-driven interface keeps the program approachable, which fits its plain, learn-as-you-go spirit. Custom shortcuts may be added later (see 'What there isn't yet').


## Standard Keys That Work Everywhere

These come from your operating system and the UI framework, and behave as they do in other programs:

| Key | What it does |
| --- | --- |
| Tab | Move focus to the next control. |
| Shift+Tab | Move focus to the previous control. |
| Space | Activate the focused button, or toggle the focused toggle/checkbox-style control. |
| Enter | Activate the focused (default) button. |
| Arrow keys | Move within a control — e.g. through a dropdown's items or a number spinner. |
| Esc | Dismiss a dropdown or, in many windows, cancel the current pop-up. |


## Editing Text in a Field

Inside any text box (callsign, frequency, message, host/port, and so on) the standard text-editing keys work, using your platform's usual modifier (Ctrl on Windows/Linux, Command on macOS):

| Action | Keys |
| --- | --- |
| Select all | Ctrl+A (Command+A on macOS) |
| Copy / Cut / Paste | Ctrl+C / Ctrl+X / Ctrl+V (Command on macOS) |
| Undo in the field | Ctrl+Z (Command+Z on macOS) |
| Move / select by word | Ctrl+Arrow, add Shift to select |
| Home / End | Jump to the start or end of the text |
| Backspace / Delete | Delete left / right of the cursor |

> **Paste a frequency or callsign.** — Because normal paste works, you can copy a frequency from a spot, a web page, or another program and paste it straight into the frequency box — handy for jumping to a posted DX frequency. The same goes for pasting a callsign into the logger or a lookup.


## Moving Between Controls

If you prefer to keep your hands on the keyboard for a sequence of fields — say filling in the APRS beacon settings, or a logger entry — use **Tab** to step from one field to the next and **Shift+Tab** to step back. When focus lands on a button, **Space** or **Enter** activates it. This lets you work through a form without reaching for the mouse on every field, even though there are no app-specific shortcuts.


## Entering a Frequency Quickly

1. Click (or Tab to) the frequency box on the dashboard.
2. Type the frequency in hertz (for example 14074000), or paste it.
3. Click **Set Freq** — or, if the button has focus, press Enter/Space.
4. The big readout updates to the new frequency.

> **There's no global 'tune' hotkey.** — Setting a frequency is a type-then-click action; there isn't a single keystroke that tunes from anywhere. The fastest routes to a frequency are the frequency box, clicking a DX cluster spot's Tune button, or tapping the waterfall.


## Navigating Between the Program's Windows

Most of what you do beyond basic tuning happens in a feature window — the QSO Logger, DX Cluster, CW Decode, Band DVR, and so on — and the way you get around the program is worth understanding, since it's the real 'navigation':

- **The dashboard is the hub.** Every feature window is opened from a labeled button on the main dashboard (Settings, QSO Logger, DX Cluster, HF APRS, Band DVR, Remote Audio, Phone / Tablet, Scheduler, Awards, Propagation, Grey Line, and the rest). There's no menu bar to hunt through — the buttons are the map.
- **Windows are non-modal and stay open.** Opening a feature window doesn't lock the dashboard. The main window — with its frequency readout, meters, PTT, and the red transmit-inhibit banner — stays visible and usable alongside whatever you've opened, so you keep sight of the radio's state at all times.
- **You can have several open at once.** Watch the DX Cluster while the QSO Logger and the Band DVR are also open, for instance. Arrange them with your operating system's normal window controls (move, resize, minimize); the program doesn't tile them for you.
- **Closing a feature window just closes that feature** — with two exceptions worth knowing: closing the Phone / Tablet web-remote window stops its server, and the Band DVR keeps monitoring in the background even after you close its window (so per-QSO clips keep saving).

> **Keep the dashboard where you can see it.** — Because the safety indicators you most need — the transmit-inhibit banner, the SWR reading, the TX light, the ID-timer reminder — all live on the dashboard, position your feature windows so the dashboard stays at least partly visible. That way a problem is never hidden behind another window while you transmit.


## On a Phone or Tablet

The web remote (phone/tablet) is touch-first by nature: you tap buttons, tap the waterfall to tune, tap Listen, and hold the Talk button. Your phone's on-screen keyboard appears when you tap into a text field. There are no special gestures to learn beyond tap and hold — the same see-everything philosophy as the desktop.


## What There Isn't (Yet)

> **Custom shortcuts are a possible future addition.** — As of this version there are no program-defined hotkeys (no 'press B to beacon,' no function-key bank). If dedicated shortcuts for common actions would help your operating — for example a key to send a beacon, log a QSO, or toggle transmit-inhibit — that's a reasonable future enhancement. For now, this chapter reflects the program exactly as it is: click-and-touch driven, with standard system keys for navigation and text editing.


## Accessibility Note

Because the program uses standard UI controls, it inherits your operating system's accessibility support: focus moves with Tab so the interface is navigable without a mouse, and controls are standard types that assistive technologies can recognize. If you rely on larger text or a screen reader, use your operating system's accessibility settings; the program's windows scroll and resize to accommodate larger system text.

The next chapter covers where the program keeps its files, and how to back them up.


# 35. Files, Folders & Backups

*Where the program keeps everything, and how to keep it safe.*

> **In a nutshell** — Everything IcomRigControl saves lives in one place: **Documents → IcomRigControl**. Inside are your settings file, your logs, your recordings, and your decoded text, in clearly named subfolders. To back the program up completely, copy that one folder somewhere safe. Your contacts (the log) are the most important thing in it — this program treats its own log as the backup of record, so guarding that folder guards your logging.


## The One Folder That Holds It All

IcomRigControl keeps all of its data under a single folder in your Documents: **Documents → IcomRigControl**. There's nothing scattered across the system — no registry entries to worry about, no hidden application-data caches you need to know about. If you can find that one folder, you can see, copy, and back up everything the program has saved.

> **How to open it quickly.** — Several windows have an Open folder button that jumps straight to the relevant location — the Band DVR's recordings manager is one. You can also open your Documents folder in your file browser and look for the IcomRigControl folder inside it.


## What's in Each Folder

| Item | What it is |
| --- | --- |
| settings.json | Your entire configuration — every setting from the Settings window and the other windows. |
| Logs\ | Your QSO logs (ADIF files) and the CSV activity log. |
| Recordings\ | Continuous Band DVR recordings (WAV). |
| QsoAudio\ | Short per-QSO audio clips attached to logged contacts (WAV). |
| Decoded\ | Saved CW and RTTY decoded-text files (TXT). |

Folders are created as needed — if you've never used the Band DVR, for example, you may not have a Recordings folder yet. That's normal.


## settings.json — Your Configuration

This single file holds everything you've configured: radio model and connection, APRS beacon details, callsign-lookup credentials, LoTW and HRD paths, N1MM/WSJT-X settings, and the preferences owned by other windows (CW pitch, web-remote port, scheduled tasks, and so on). The program reads it at startup and writes it when you save.

> **It contains secrets — handle it accordingly.** — settings.json includes your QRZ/HamQTH passwords and your remote auth token in order to use them. It's stored only on your computer and is deliberately kept out of any shared location, but if you copy it for a backup, treat that copy as sensitive — don't post it publicly or email it around. If it's ever lost or corrupted, the program simply starts with defaults; you lose your settings, not the ability to run.


## The Logs Folder — Your Contacts

This is the most valuable folder. Each session creates a timestamped **ADIF** log file (named like qsolog_YYYYMMDD_HHMMSS.adi) containing the contacts from that session, written through as you log so nothing is held only in memory. ADIF is the universal log format, so these files import into any other logging program, LoTW, or an online logbook. The CSV activity log here is a plain, spreadsheet-friendly record as well.

> **This is the backup of record.** — The whole program is built around the idea that this local log always captures every QSO, no matter what any external program (HRD, N1MM, LoTW) is doing. That means these files are your authoritative record. Of everything in the IcomRigControl folder, the Logs folder is the one to be most sure you're backing up.


## Recordings and QSO Audio

The **Recordings** folder holds the continuous Band DVR recordings you made with Record to file, and the **QsoAudio** folder holds the short clips automatically saved for logged contacts (when the DVR was monitoring). Both are standard WAV files any media player opens. They're stored at a reduced sample rate to keep them compact (about 1.3 MB per minute), but recordings still add up over time — the Band DVR's recordings manager lets you review, play, and delete them, and shows the total size.

These are the one part of the folder that can grow large. If disk space is a concern, prune old recordings periodically (or leave continuous recording off and rely on instant replay, which uses no disk).


## Decoded Text

When you click Save in the CW Decode or RTTY Decode window, the decoded text is written here as a timestamped TXT file (for example CW_… or RTTY_…). These are plain text you can open, print, or paste elsewhere — the cross-platform way to keep a copy of what you copied off the air.


## Cloud-Sync Folders (OneDrive / iCloud)

> **Your Documents folder may already be in the cloud.** — On Windows, Documents is often redirected into OneDrive; on a Mac it may be in iCloud Drive. That means your IcomRigControl folder — logs, recordings, settings — may be syncing to the cloud automatically. This can be a convenient free backup, but be aware of two things: (1) your recordings (which can be large) will upload, and (2) your settings.json, which holds passwords, will too. If you'd rather keep recordings or secrets off the cloud, check where the folder actually lives (the Open folder buttons show you) and adjust your cloud-sync settings.

There's a related, purely practical point: because the real location can be a cloud-redirected path, if you're ever hunting for a file by hand, use the in-app Open folder buttons rather than assuming a fixed path — they take you to exactly where the files are on your system.


## Backing Up

A complete backup is simple: copy the whole **Documents → IcomRigControl** folder to another drive, a USB stick, or a cloud location you control. That single copy preserves your logs, recordings, decoded text, and settings together.

1. Close IcomRigControl (so files aren't being written during the copy).
2. Open your Documents folder and find the **IcomRigControl** folder.
3. Copy it to your backup location (external drive, USB stick, or a cloud folder).
4. For logs specifically, you can also back up just the **Logs** folder more often — it's small and it's the thing that matters most.
5. Do this on a schedule that matches how active you are — after a big contest or a busy week, at least.

> **Export to LoTW/other logs is a backup too.** — Uploading your contacts to LoTW, or importing the ADIF files into another logger, effectively creates additional off-machine copies of your log. That doesn't replace a folder backup, but it means your contacts exist in more than one place — exactly the resilience this program is built to encourage.


## Restoring and Moving to a New Computer

1. Install IcomRigControl on the new computer (see the Installation Guide).
2. Run it once and close it, so it creates the Documents → IcomRigControl folder.
3. Copy your backed-up folder's contents into that folder, replacing what's there (especially Logs and settings.json).
4. Start the program — your settings, logs, and recordings are now present.
5. Re-check the Serial Port setting (port names differ between computers) and any absolute paths like the TQSL or HRD paths, which may be different on the new machine.

> **Paths may need a quick re-check.** — Most settings carry over verbatim, but a few point to locations on the specific machine — the radio's serial port, the TQSL executable path, and the HRD database path. After restoring, open Settings and confirm those three match the new computer.


## Troubleshooting

- **"I can't find the IcomRigControl folder."** Use an in-app Open folder button (e.g. in the Band DVR), or search your computer for 'IcomRigControl'. On Windows it may be under OneDrive\Documents; on a Mac under iCloud Drive.
- **"My settings disappeared."** settings.json was likely deleted or corrupted; the app falls back to defaults. Restore it from a backup, or re-enter and Save.
- **"My log files aren't where I expected."** They're in the Logs subfolder of the IcomRigControl folder — which may be a cloud-redirected Documents path. Let an Open folder button take you there.
- **"Recordings are filling my disk (and my cloud)."** Prune them in the Band DVR recordings manager, and consider turning off continuous recording. Remember a cloud-synced Documents folder uploads them automatically.
- **"I restored a backup but the radio won't connect / TQSL won't run."** Re-check the machine-specific paths (Serial Port, TQSL path, HRD database path) in Settings on the new computer.
- **"Is it safe to copy settings.json to another machine?"** Yes, but it contains your passwords and auth token — treat the copy as sensitive and don't share it.

The final chapter lists the open-source components the program is built on, and the credits.


# 36. Licenses & Credits

*The open-source components the program is built on, the services it uses, and the acknowledgments.*

> **In a nutshell** — IcomRigControl is free and open-source. It's built on a small set of well-regarded open-source libraries — Avalonia (the cross-platform user interface), the CommunityToolkit MVVM helpers, NAudio (Windows audio), Microsoft.Data.Sqlite with SQLitePCLRaw (for the Ham Radio Deluxe bridge), and Concentus (a pure-C# Opus audio codec for remote audio). It also uses a few free online services (solar data, aprs.fi, ntfy) and works alongside ARRL's TQSL. The authoritative license text for each component ships with it; this chapter credits them.


## About the Program Itself

IcomRigControl is free to use and open-source, written by Jim, KE4CON. Being open-source means the source code is available to read, learn from, and extend — in the author's words, if you want it to do something more, you (or anyone) can add it. The program costs nothing and carries no subscription.


## Open-Source Components

The program stands on the shoulders of these open-source libraries. Each is the property of its respective authors and is used under its own license:

| Component | What it provides | License |
| --- | --- | --- |
| Avalonia | The cross-platform user interface framework — the same app runs on Windows, macOS, Linux, and Raspberry Pi. | MIT |
| CommunityToolkit.Mvvm | Helpers for the app's Model-View-ViewModel structure. | MIT |
| NAudio | Windows audio capture and playback. | MIT |
| Microsoft.Data.Sqlite | Reading and writing SQLite databases (used for the Ham Radio Deluxe logbook bridge). | MIT |
| SQLitePCLRaw | The native SQLite engine that Microsoft.Data.Sqlite builds on. | Apache-2.0 |
| Concentus | A fully-managed (pure C#) implementation of the Opus audio codec, used for remote audio — chosen because it needs no native library, so it runs on every platform including the Raspberry Pi. | Opus/BSD-style |


## A Note on the Licenses

The licenses listed above are the standard terms these widely-used components are distributed under. The MIT and Apache-2.0 licenses are permissive open-source licenses that allow the software to be used freely, including in a program given away for free like this one. Concentus is a C# port of the Opus codec and carries Opus's permissive, BSD-style license (with copyright held by the Xiph.Org Foundation, Skype Limited, and the Opus contributors).

> **The shipped license file is authoritative.** — License terms can change between versions, and the definitive text for each component is the license file distributed with that component (and in its source repository). If you need the exact, current terms — for example to redistribute the program yourself — read the license files that accompany these libraries rather than relying on the summary here.


## Online Services the Program Uses

Several optional features reach out to free online services. None is required for core operation (control, scope, decode, logging work offline), and each is used only when you enable or invoke the feature:

| Service | Used for |
| --- | --- |
| A public ham solar-data feed | The Propagation window's solar numbers and band outlook. |
| aprs.fi | The per-station map link in the HF APRS window (opened in your browser). |
| ntfy.sh | Free, no-signup phone push notifications (new-one alerts, APRS messages). |
| QRZ.com / HamQTH / callsign sources | Callsign lookups (with your own account where the source requires one). |
| DX cluster servers | The live DX spot feed (you choose which cluster). |

> **Your data stays yours.** — These services receive only what each feature needs — a callsign to look up, a topic to notify, a cluster login. The program doesn't send your personal details anywhere beyond what the feature you chose requires. Credentials you enter (QRZ, HamQTH) are stored locally and used only to log in to the service you picked.


## External Tools It Works With

IcomRigControl cooperates with other programs rather than reimplementing them. It credits and relies on:

- **TQSL (Trusted QSL)** — ARRL's own program for digitally signing Logbook of the World uploads. IcomRigControl delegates all certificate handling to TQSL and never touches your LoTW certificate itself. TQSL is provided by the ARRL.
- **Ham Radio Deluxe** — the popular logging suite. IcomRigControl reads from (and can write to) its logbook database as a one-way, best-effort bonus, never a dependency. HRD is a separate commercial product.
- **N1MM Logger+ and WSJT-X** — IcomRigControl exchanges logged-contact information with these over their standard UDP messages.
- **Direwolf / APRS-Command** — related projects in the author's ecosystem (APRS-Command handles VHF APRS; IcomRigControl handles self-contained HF APRS).


## Standards and Specifications

The program implements several open amateur-radio standards, with thanks to the organizations that publish them:

- **Icom CI-V** — the radio-control protocol, per Icom's published CI-V reference guides for the IC-7300, IC-7300MK2, and IC-705.
- **ADIF (Amateur Data Interchange Format)** — the log file format, per the ADIF specification.
- **APRS** — the Automatic Packet Reporting System specification, and the AX.25 packet protocol beneath it.
- **Baudot/ITA2** — the RTTY character code.
- **ARRL contest and award rules** — ARRL Field Day and RTTY Roundup contest support follows the official ARRL rules; DXCC and WAS follow ARRL award definitions.
- **RFC 6455 (WebSocket)** — used by the phone/tablet web remote.


## Thanks

Thanks to the authors and maintainers of every open-source component above, to the amateur-radio organizations that publish the open standards the program relies on, and to the operators whose feedback shapes it. Above all, IcomRigControl exists in the spirit of amateur radio's long tradition of building, sharing, and helping — a free tool, openly built, for the community that inspired it. 73.

> **This completes the manual.** — You've reached the end of the IcomRigControl User Manual. From here, the best teacher is operating: connect the radio, watch the waterfall, make a contact, and let the features reveal their value in use. Keep this manual handy for the details, and refer to the Installation Guide for setup and the Programming Guide if you want to understand (or extend) how it all works. 73 and good DX.
