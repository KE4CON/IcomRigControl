# IcomRigControl User Manual

*The complete guide to operating IcomRigControl — every window, every control, step by step.*

*Generated December 02, 2026 · Markdown is the living source of truth.*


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

Dashed boxes marked **SCREENSHOT** show where a picture of the screen will appear in the finished manual; each describes exactly what it shows, so you can follow along even before the images are added. With the introductions done, the next chapter gives you a guided tour of the dashboard — naming every part of the main screen you'll use.


# 2. The Main Dashboard — A Guided Tour

*Every region and control on the main screen, named top to bottom, so the rest of the manual always makes sense.*

> **In a nutshell** — The dashboard is one tall, scrolling window. From the top: warning banners, a clock with the 10-minute ID timer, a frequency entry box, the big frequency/mode display with the mode buttons and FT8 Setup, the spectrum scope, the transmit row (PTT, Power On/Off, Receive-Only), the meters panel, a logging row, an APRS beacon row, and finally a row of buttons that open every other feature. This chapter names each one.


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
| Local time (green) | Your computer's local time, updating every second. |
| UTC time (blue) | The same moment in Coordinated Universal Time (UTC) — the worldwide standard time hams log in. |
| The ⟳ button | Checks your computer's clock against internet time and reports how far off it is (e.g. 'PC clock is 0.4s behind'). |
| Sync status (gray) | The result of that last check. |
| ID countdown (gray) | The time left until the next identification reminder (shown only while the ID timer is on). |
| ID timer (toggle) | Turns the 10-minute identification reminder on or off. |

The clock and the ID timer have their own chapter later; here you only need to know where they live.


## The Status Line

A single gray line of text sits beneath the clock. It's the dashboard's quiet narrator — it shows the latest message about what just happened, such as a connection result, a saved setting, or a warning. Glance here when you want to know what the program just did.


## Entering a Frequency

Next is a box you can type a frequency into, with a **Set Freq** button beside it.

1. Click the box (it shows a faint example like `14074000`) and type the frequency you want **in hertz** — so 14.074 MHz is typed as `14074000`.
2. Click **Set Freq**. The radio jumps to that frequency and the big display updates.

> **Why hertz?** — The box takes the frequency in **hertz** (cycles per second) — the plain number with no dots. 14.074 MHz is 14,074,000 hertz, typed `14074000`. This is exact and avoids any confusion about decimal points. You can also just click on the waterfall to tune, which is often easier (see the scope chapter).


## The Frequency, Mode, and FT8 Area

The centerpiece is a black panel with your frequency in large green digits and the current **mode** below it in blue. Under those are the controls to change mode:

- **The mode buttons** — a row of buttons, one per available mode (such as USB, LSB, CW, FM, AM, and the data modes). Click one to switch the radio to that mode.
- **FT8 Setup** — a one-touch button that puts the radio into the right setup for FT8 (a popular weak-signal digital mode): it selects the USB-Data mode and a wide filter in one press. The actual FT8 decoding is still done by the separate WSJT-X program; this just gets the radio ready.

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

Next is a small panel with an indicator lamp, a status label, and a button whose text reads **Start Logging** or **Stop Logging**. This controls the background activity log (a running record of what you do), separate from the detailed contact log in the QSO Logger window. The lamp is lit while logging is on.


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
- **"The frequency box didn't change the radio."** Enter the frequency in hertz (e.g. `14074000`, not `14.074`) and click **Set Freq**; confirm you're connected to a real radio, not in Demo mode.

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


## Exploring in Demo Mode

Out of the box, IcomRigControl is in **Demo** mode. It invents a frequency, meters, and a moving waterfall so you can click through every window and learn the layout with no radio attached. Nothing in Demo mode touches real hardware or transmits. It is the ideal companion while you read this manual.

If you just installed the program and haven't connected a radio yet, you're almost certainly in Demo mode right now — open a few feature windows and get comfortable. When you're ready for the real radio, the Installation Guide walks through the cable and settings, and the next section tells you how to confirm it's working.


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

With the radio talking, the next chapter covers the most basic operating skill: tuning — setting your frequency and mode.


# 4. Tuning — Frequency, Modes, and FT8 Setup

*The three ways to set your frequency, how to change mode, and the one-touch FT8 preset.*

> **In a nutshell** — Tune three ways: click on the waterfall, type a frequency in hertz and click **Set Freq**, or turn the radio's own dial. Change mode with the row of mode buttons (**LSB, USB, AM, CW, FM**). For FT8, press **FT8 Setup** once to put the radio in the right mode and filter — then run WSJT-X to actually decode.


## Three Ways to Tune

IcomRigControl gives you three ways to change frequency, and you can mix them freely:

- **Click the waterfall** — the quickest way. Click a signal on the spectrum scope and the radio jumps there. Covered fully in the next chapter.
- **Type a frequency** — exact to the hertz, using the entry box and **Set Freq**. Best when you know the precise frequency you want.
- **Turn the radio's dial** — the old-fashioned way still works, and the on-screen display follows along.


## Typing a Frequency (in Hertz)

The dashboard has a frequency entry box near the top, with a **Set Freq** button beside it.

1. Click the box. It shows a faint example, `14074000`, to remind you of the format.
2. Type the frequency you want **in hertz** — the plain number of cycles per second, with no dots or commas.
3. Click **Set Freq**. The radio tunes there instantly and the big display updates.

Hertz means you write a megahertz (MHz) frequency as its full number. Some common examples:

| You want | Type this (hertz) |
| --- | --- |
| 14.074 MHz (the 20-meter FT8 frequency) | `14074000` |
| 7.200 MHz (40-meter phone) | `7200000` |
| 3.573 MHz (80-meter FT8) | `3573000` |
| 28.400 MHz (10-meter phone) | `28400000` |
| 146.520 MHz (2-meter calling — IC-705) | `146520000` |

> **Why hertz, not megahertz?** — Typing the exact number of hertz removes any doubt about where the decimal point goes. 14.074 MHz is 14,074,000 Hz, so you type `14074000`. If precise typing feels fussy, remember you can just click the waterfall instead — it's usually faster.


## The Big Frequency and Mode Display

The black centerpiece panel shows your current frequency in large green digits, with the current **mode** beneath it in blue. This is the authoritative 'where am I' readout — it always reflects what the radio is actually set to, whether you tuned by clicking, typing, or turning the dial.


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

- **"Set Freq didn't move the radio."** Make sure you typed the frequency in hertz (e.g. `14074000`, not `14.074`), clicked **Set Freq**, and are connected to a real radio rather than in Demo mode.
- **"The radio won't go to a frequency I typed."** The radio only tunes within the bands it's built for; a frequency outside its range, or outside a band it can transmit on, may be refused or show as receive-only on the radio itself.
- **"A mode button didn't seem to change anything."** Watch the blue mode line under the frequency — it should change. On some bands the radio may constrain which modes are sensible.
- **"FT8 Setup didn't decode anything."** FT8 Setup only prepares the radio; you still need WSJT-X running to decode. Confirm the mode line now reads a USB-Data mode and that WSJT-X is set to the same radio.
- **"The display won't follow my dial."** Turn on 'CI-V Transceive' at the radio (Installation Guide). Setting frequency from the program still works regardless.

The next chapter covers the most powerful way to tune and to see the whole band at once: the spectrum scope and waterfall.
