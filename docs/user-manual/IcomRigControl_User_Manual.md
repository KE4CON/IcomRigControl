# IcomRigControl User Manual

*The complete guide to operating IcomRigControl — every window, every control, step by step.*

*Markdown is the living source of truth; the published PDF and Word carry the build date.*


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
| Icom IC-7300MK2 | Nearly identical to the IC-7300 for control purposes; it also offers two USB serial ports, handy when sharing with another program. Not yet tested on a real IC-7300MK2: the author's radio has not arrived, so this model is untested until it does. |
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

![The main dashboard at first launch (Demo mode): the transceiver-style front panel with the radio-model badge and big frequency readout at the top, the rotary tuning dial, the large spectrum waterfall, the meter strip, and the grouped tool buttons (LOGGING, DECODE & KEYER, DX & PROPAGATION, REMOTE, TOOLS & SETUP) across the top](images/1010-welcome_01.png)


## What You Need

To use IcomRigControl with a real radio you need one of the three supported radios, one USB cable, and a computer running Windows, macOS, Linux, or a Raspberry Pi. Connecting the radio — the cable, the radio's own menu settings, and picking the radio in the program — is covered start to finish in the separate **Installation Guide**. This manual assumes the radio is already connected (or that you are exploring in Demo mode, which needs no radio at all).

> **You can learn the whole program with no radio.** — IcomRigControl starts in **Demo mode**, which invents a frequency, meters, and a moving waterfall so you can click through every window safely. Nothing in Demo mode touches a real radio or goes on the air. It is the perfect way to follow along with this manual before your radio is connected.


## The Words This Manual Uses

To keep things clear, this manual uses one consistent name for each part of the program:

- The main screen you land on is the **dashboard**.
- A feature that opens in its own movable window (the logger, the keyer, the DX cluster, and so on) is a **window**, opened from a labeled **item** in the menu bar across the top of the dashboard (the items are sorted into menus: **LOGGING**, **NET LOGGING**, **DECODE & KEYER**, **DX & PROPAGATION**, **REMOTE**, and **TOOLS & SETUP**).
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

*Every region and control on the transceiver-style front panel, named top to bottom, so the rest of the manual always makes sense.*

> **In a nutshell** — The dashboard is laid out like the front panel of a real radio. Across the **top** is a **menu bar** — six menus, one per group — that opens every other feature in its own window, with the clock and a couple of toggles on the right. Below that is the **VFO head**: a colored badge naming your radio, the big frequency readout, the mode, a round **tuning dial**, a frequency-entry box, and the transmit/power buttons. The large **spectrum waterfall** is the centerpiece and takes up most of the window. Under it is a strip of six meters. At the very bottom is a collapsible **Radio Controls** drawer holding modes, bands, levels, and function switches; collapse it and the waterfall grows to fill nearly the whole window. This chapter names every one of these.


## The Dashboard at a Glance

> **There is a second layout.** — This chapter describes the **Classic front panel**, the layout a fresh install uses. If you prefer a station-console look, with a big frequency display, bar meters, a large main dial, band and mode buttons and a strip of level knobs, set **Settings → Appearance → Main window layout** to **Console**. The next chapter, The Console Layout, walks through it. The **View** box to the right of the **📈 SWR** button, under the menu bar, always names the layout on the screen: **View: Classic**, **View: Light Console** or **View: Dark Console**.

When IcomRigControl opens, you land on the **dashboard** — the main screen, styled like a transceiver's front panel. Unlike an ordinary scrolling form, it is arranged in fixed rows so the parts you watch while operating — the frequency, the waterfall, and the meters — are always on screen. The **waterfall is the hero**: it is given every spare pixel, and the radio's knobs and switches live in a drawer at the bottom that you can collapse to let the waterfall grow even larger.

The reading order from top to bottom is: warning banners, the menu bar (with the clock on its right), the **VFO head** (model badge, frequency, mode, tuning dial, frequency entry, and the transmit/power buttons), the spectrum scope, the meter strip, and the collapsible **Radio Controls** drawer.

![The full front-panel dashboard with each region labeled from top to bottom: the warning-banner area, the menu bar with the clock chip at its right, the VFO head (radio-model badge, big frequency readout, mode, the round tuning dial, the frequency-entry box, and the PTT/Power/Receive-Only buttons), the large spectrum waterfall, the six-meter strip, and the Radio Controls drawer toggle. The numbered callouts match the key beneath the figure; the dashboard is shown here with the Receive-Only banner active so the warning-banner area (1) is visible.](images/1020-dashboard-tour_01.png)

> **The colors mean something.** — Across the dashboard, bright **accent-colored** numbers are live readings from the radio, blue text is secondary information, and gray text is a label or a quiet status message. **Red** always means transmit is blocked; **orange** means 'do something now' (identify). The exact accent and background colors depend on the theme you choose in Settings, but the meaning of each color stays the same.


## The Two Warning Banners

At the very top, two banners appear only when they are relevant — most of the time you see neither.

- **The red Receive-Only banner** reads **TRANSMIT INHIBITED — RECEIVE ONLY** (with a ⛔ symbol on each side). It appears whenever the master Receive-Only switch (in the transmit row) is on, and it means nothing can key the radio. It is deliberately impossible to miss.
- **The orange identify banner** reads **📢 IDENTIFY YOUR STATION — 10-minute FCC ID is due** and carries an **Identified** button. It appears when the station-identification timer counts down to zero. Click **Identified** once you have given your callsign, and it resets. (**FCC** is the United States Federal Communications Commission; its rule §97.119 requires you to identify at least every ten minutes.)


## The Menu Bar

Across the top of the window is the **menu bar** — the doorways to every feature that opens in its own window. The features are sorted into six labeled menus so you can find things by what they do, followed by a seventh, **HELP**, at the right end. Click a menu to drop it down, then click an item to open that feature in a **non-modal** window, meaning the dashboard stays visible and working beside it, so your meters, the waterfall, and the Receive-Only banner are always in view while you use another feature.

Here is every item, by menu, and the chapter that covers it. Two of them — **D-STAR** and **GPS / D-PRS** — appear in the **DECODE & KEYER** menu only when the selected radio is an IC-705, because they use that radio's hardware.

| Menu | Item | What it opens |
| --- | --- | --- |
| LOGGING | QSO Logger | Your contact logbook |
| LOGGING | Memory Editor | The bulk editor for the radio's memory channels |
| LOGGING | Awards | DXCC, grid, and Worked All States progress |
| LOGGING | Analytics | Statistics and charts from your log |
| NET LOGGING | Net Control (run a net) · Start another net (new window) · Station address book | Run a directed net: check-ins, statuses and roles, calling order, past nets, ADIF and ICS 309 export; several nets can be open at once |
| DECODE & KEYER | CW Trainer | The learn-Morse-by-sound copy trainer |
| DECODE & KEYER | CW Send Trainer | The practice-sending trainer, graded strictly |
| DECODE & KEYER | CW Decode | Live Morse decoding and Zero Beat |
| DECODE & KEYER | RTTY Decode | Live teleprinter decode and keyboard transmit |
| DECODE & KEYER | PSK31 Decode | PSK31/63/125/QPSK decode and transmit |
| DECODE & KEYER | MT63 Transmit / Receive | The MT63 text mode, each direction |
| DECODE & KEYER | Feld-Hell Transmit / Receive | The Feld-Hell picture-text mode, each direction |
| DECODE & KEYER | SSTV Transmit / Receive | Slow-scan television (pictures), each direction |
| DECODE & KEYER | WSPR Transmit | The WSPR beacon |
| DECODE & KEYER | Keyer | The CW keyer and voice-memory sender |
| DECODE & KEYER | D-STAR (IC-705) | D-STAR digital-voice setup and monitoring |
| DECODE & KEYER | GPS / D-PRS (IC-705) | GPS position and D-PRS stations |
| DX & PROPAGATION | DX Cluster | DX spots (newest first) and posting |
| DX & PROPAGATION | Band Map | DX spots laid out by frequency, click to tune |
| DX & PROPAGATION | FT8 Traffic | Live FT8 decodes from WSJT-X |
| DX & PROPAGATION | Propagation | Solar and band-condition data |
| DX & PROPAGATION | Grey Line | Sunrise/sunset DX timing |
| DX & PROPAGATION | Beacons | The NCDXF beacon monitor and map |
| DX & PROPAGATION | Satellites | Satellite tracking and Doppler auto-tune |
| REMOTE | Phone / Tablet | The phone/tablet web remote |
| REMOTE | Remote Audio | Live audio to and from the radio over the network |
| REMOTE | Rig Server | Serve this radio to WSJT-X, N1MM+, and others |
| REMOTE | Companion Programs | Launch and point other programs at the radio |
| TOOLS & SETUP | Band DVR | Record and rewind the band |
| TOOLS & SETUP | Profiles | One-click frequency/mode setups |
| TOOLS & SETUP | Alerts | Operator-defined meter-watch rules |
| TOOLS & SETUP | Scheduler | Timed and unattended actions |
| TOOLS & SETUP | HF APRS | The HF APRS receive/message station |
| TOOLS & SETUP | Backup & Restore | Save and restore your settings and logs |
| TOOLS & SETUP | Settings | All program settings (including the theme) |
| HELP | User Manual (online) | Every IcomRigControl guide in your web browser — always the newest version, searchable, with a PDF button beside each guide for printing |
| HELP | What's new | The Change Log in your web browser: what changed, newest first |
| HELP | About IcomRigControl | A small window with the version, copyright and license, and buttons for the manual, the license and the source code |

> **The manual is on the web.** — **HELP → User Manual (online)** opens **ke4con.github.io/IcomRigControl** in your web browser. It needs an internet connection; nothing else in IcomRigControl does. Once opened, your browser can usually show it again offline, and on a phone or tablet you can add it to the home screen.

> **You can open several at once.** — Because each feature opens in its own window and the dashboard keeps running, you can have, say, the DX Cluster, the QSO Logger, and the Band DVR all open together and arrange them around your screen however suits you. If a feature window slips behind the dashboard, bring it back with your system's window switcher, or close and reopen it from its menu item.


## The Clock, ID Timer, and Voice Row

At the right of the menu bar sits the **clock chip** (local time over UTC); directly beneath it is a small row of time and voice controls. The clock chip is sized so the menu bar on its left matches its height, keeping the top of the window a tidy pair of equal bars.

| Control | What it shows / does |
| --- | --- |
| Local time (accent color) | Your computer's local time, updating every second, on a small readable panel whose colors come from the theme — so it stays legible even over a custom background. |
| UTC time | The same moment in Coordinated Universal Time (UTC) — the worldwide standard time hams log in — shown just below the local time. |
| The ⟳ button | Checks your computer's clock against internet time and reports how far off it is (for example 'PC clock is 0.4s behind'). |
| ID countdown | The time left until the next identification reminder (shown only while the ID timer is on). |
| ID timer (toggle) | Turns the 10-minute identification reminder on or off. |
| 🔊 Announce (button) | Speaks the current frequency, mode, and signal aloud (enabled only when Voice is on). |
| Voice (toggle) | Turns spoken announcements on or off; choose what is spoken in Settings. |

The clock, the ID timer, and the voice announcer each have their own section or chapter later; here you only need to know where they live.


## The VFO Head: Model Badge, Frequency, and Mode

Below the menu bar is the **VFO head** — the panel that shows where the radio is tuned. (**VFO** stands for Variable Frequency Oscillator, radio shorthand for the current operating frequency.) Reading down the left side:

- **The radio-model badge** — a small accent-colored tag naming the radio the program is set up for, such as **IC-705** or **IC-7300**. It is there so you can see at a glance that you are running the program for the correct radio. You choose the model in Settings; changing it takes effect on restart.
- **The frequency readout** — your frequency in large digits, in the theme's accent color. This is the headline number.
- **The mode** — the current mode (such as USB, LSB, CW, or FM) shown just below the frequency, with a **Split** toggle and the latest status message beside it in gray.


## Working Split: Transmit on One Frequency, Receive on Another

> **Quick version** — Tune your **receive** frequency the normal way (the big number). Click **Split**. Type your **transmit** frequency in the small **TX (MHz)** box that appears, and click **Set TX**. That's it — you now listen on the big number and transmit on the red **TX** number. Click **Split** again to turn it off.

**What split is, and when you need it.** Normally you transmit and receive on the same frequency. Working **split** means transmitting on a *different* frequency than you receive on. The classic case is a rare **DX** (long-distance) station that is swamped with callers: to spread the pile-up out, that station transmits on one frequency but *listens* a few kilohertz away, and asks everyone to call there — you will hear them say something like "up 5" or "listening 5 to 10 up." To work them you need to *hear* them on their transmit frequency but *call* them on their listening frequency. That is split operation, and this is how you set it up.

**The two-frequency display.** When split is off, only the one big frequency is shown — that is where you both receive and transmit. When you turn split on, a second, smaller frequency appears directly under the big one with a red **TX** tag: the big number stays your **receive** frequency, and the red **TX** number is your **transmit** frequency. This mirrors the way a commercial transceiver shows both at once, so you can always see where you are listening and where you will transmit.


### Setting up split, step by step

Here is the whole procedure. As an example, suppose the DX station is transmitting on 14.074 MHz and listening 5 kHz up, on 14.079 MHz:

| Step | What to do | What you will see |
| --- | --- | --- |
| 1 | Tune your **receive** frequency to the station you want to hear: type it in the frequency box (for example `14.074`) and click **Set Freq**, or use the dial. This is the big number. | The big frequency reads 14.074.000, and you hear the station. |
| 2 | Click the **Split** button, just to the right of the mode. | The **Split** button lights up, and under the big number a red **TX** frequency appears next to a small **TX (MHz)** box and a **Set TX** button. |
| 3 | Type your **transmit** frequency — where the station is listening (for example `14.079`) — into the **TX (MHz)** box, and click **Set TX**. | The red **TX** number changes to 14.079.000. You now receive on 14.074 and transmit on 14.079. |
| 4 | Call the station the normal way. When you key up, the radio transmits on the red **TX** frequency while you keep hearing the station on the big one. | The radio transmits on the TX frequency; the display keeps showing both. |
| 5 | When you are finished, click **Split** again to turn it off. | The red TX line disappears and you are back to one frequency for both receive and transmit. |

> **You no longer have to switch VFOs.** — On the radio itself, setting a split frequency means juggling its two **VFO**s (**Variable Frequency Oscillators** — the radio's two separate tuning memories, A and B): you put the receive frequency on one, the transmit frequency on the other, and switch between them. In IcomRigControl you do not have to do any of that — just type the transmit frequency in the **TX (MHz)** box and click **Set TX**, and the program sets the radio's other VFO for you behind the scenes. (The **A**, **B**, **A=B**, and **A⇄B** buttons are still there if you prefer to do it the radio's own way.)

> **Reading "up" and "down".** — When a station says "up 5," it transmits where you first hear it and listens 5 kHz **higher**, so your transmit frequency is the receive frequency **plus** 5 kHz (here 14.074 + 0.005 = 14.079 MHz). "Down 5" means 5 kHz **lower**. Always go by what the station actually asks for, and watch the waterfall below — you can often *see* where the callers are piling up and set your TX frequency right on top of them.

**Turning split off, and the other switch.** Click **Split** again at any time to leave split and go back to single-frequency operation. The same split on/off switch also lives in the Radio Controls drawer's **function toggles**, so you can reach it from there as well; both show the same state.

> **If the transmit frequency doesn't look right.** — If the red **TX** number does not match what you typed, make sure you clicked **Set TX** after typing — just typing in the box does not send it. Enter the frequency in megahertz with a decimal point (for example `14.079`), the same way as the main frequency box. If you turn split off and back on, the radio keeps whatever transmit frequency it last had, so you can flip split in and out without re-entering it.


## RIT and ΔTX: Nudging Your Frequency Without Moving the Dial

Just below the mode line in the VFO head is a small bar with two buttons marked **RIT** and **ΔTX**, a minus button, a number, a plus button, and a **Clear** button. These are a pair of fine-tuning controls that every supported radio (the IC-7300, IC-7300MK2, and IC-705) has built in, now mirrored on the computer.

**RIT** stands for **Receiver Incremental Tuning**. Turning it on shifts only what you *hear* up or down by a small amount, while the dial and your transmit frequency stay exactly where they are. It is the classic fix for a station who is tuned slightly off from you: nudge the receive frequency a few tens of hertz until their voice or tone sounds right, without walking away from your own spot. **ΔTX** (said "delta-T-X") does the same thing to your *transmit* frequency instead, leaving your receive frequency alone.

Both share **one** offset number, shown in the middle of the bar in hertz (for example `+120 Hz` or `-50 Hz`). Click the **+** or **−** button to move the offset ten hertz at a time; click **Clear** to set it straight back to zero. Then turn on **RIT** to apply that offset to receive, or **ΔTX** to apply it to transmit. A button is filled in the accent color when it is on.

> **Which one do I want?** — Nine times out of ten the answer is **RIT** — the other operator is slightly off, and you want to re-tune your ears to them without changing where you transmit. Reach for **ΔTX** only when *you* need to move your transmit frequency a little while still listening where you are (for example, to nudge off someone sitting right on your transmit frequency). You can have either on by itself; the one offset number serves whichever is switched on.

> **The offset range is small on purpose.** — RIT and ΔTX are for *fine* corrections — the offset tops out a little under ten kilohertz either way. For anything bigger, tune the dial or type a new frequency. The offset you set stays put when you switch RIT or ΔTX off and on again, so you can flip the correction in and out to compare.


## The Tuning Dial and Frequency Entry

On the right of the VFO head is a round **tuning dial** labeled **TUNE**, and beneath the frequency is a box for typing a frequency directly. Use whichever is handier.

| Control | What it does |
| --- | --- |
| The TUNE dial | Drag your pointer around the knob to tune — clockwise moves **up** in frequency, counter-clockwise moves **down**. |
| ◄ and ► buttons | Nudge the frequency down (◄) or up (►) by one step. |
| 10 Hz / 100 Hz / 1 kHz | The step size the dial and the ◄ ► buttons move by. Pick one; the choice is highlighted. |
| Frequency box | Type a frequency here. It shows a faint example, `14.074 (MHz)`. |
| Set Freq (button) | Sends the typed frequency to the radio; the big display updates. |

> **You can type a frequency several ways.** — A number **with a decimal point** is read as megahertz, so `14.074`, `14.0740`, and `14.074000` all mean the same thing — trailing zeros no longer matter. A plain whole number also works (it is tried as hertz, then kilohertz, then megahertz), so `14074000` and `14074` both land on 14.074 MHz. If what you type can't fall inside the selected radio's range, the program says so instead of tuning somewhere wrong. You can also just click the waterfall to tune, which is often easiest (see the scope chapter).


## Switching VFOs: A, B, A=B, and A⇄B

Under the frequency-entry box is a small row labeled **VFO** with four buttons: **A**, **B**, **A=B**, and **A⇄B**. Every supported radio keeps two separate tuning memories, called **VFO A** and **VFO B** (**VFO** stands for Variable Frequency Oscillator — radio shorthand for a tuning knob). Having two lets you park one frequency on A and another on B and jump between them. These buttons do exactly what the matching keys on the radio do.

| Button | What it does |
| --- | --- |
| A | Switch to VFO A (and into VFO mode if you were on a memory channel). |
| B | Switch to VFO B. |
| A=B | Equalize: copy the VFO you are on right now onto the other one, so both hold the same frequency and mode. Handy just before you start working split. |
| A⇄B | Exchange: swap A and B, so whatever was on A is now on B and the reverse. |

> **The buttons act on the radio, not a copy.** — Each button sends the command straight to the radio the instant you click it, exactly as if you pressed the key on the front panel. There is no separate on-screen indicator of which VFO is currently active — the radio's own display shows that — so use the big frequency readout above to confirm where you landed after switching.


## The Antenna Tuner (ATU)

Your radio has a built-in **Antenna Tuning Unit (ATU)** — the automatic antenna tuner that trims a slightly-mismatched antenna so the radio sees a comfortable load. IcomRigControl mirrors the two ATU controls the radio's own front panel has, and puts them where they are easiest to reach. **ATU** stands for Antenna Tuning Unit — the radio's internal automatic tuner.

There are two places to reach the tuner, because tuning is something you do often:

| Where | Control | What it does |
| --- | --- | --- |
| VFO head, **ATU** row | **Tuner** (on/off) | Switches the internal tuner into or out of the signal path. Leaving it on keeps your last match in line; turning it off puts the antenna straight through. This does not transmit. |
| VFO head, **ATU** row | **Tune** | Starts a tuning cycle right where the full ATU controls live. |
| Top controls line (next to **☰ Radio Menu**) | **📡 Tune** | The same tuning cycle, as a big, always-visible button on the main display — because it is used so often you should never have to hunt for it. |

Pressing **Tune** (either one) starts a tuning cycle: the radio emits a brief, low burst of radio frequency (RF) energy and adjusts its internal matching network to find the best match, then stops on its own. The tuner switches itself on as part of this. You will usually hear a short series of relay clicks from the radio while it works.

> **Tuning transmits — and Receive-Only blocks it.** — Because a tuning cycle emits RF, it is treated like any other transmit action: if **Receive-Only (TX inhibit)** is on, pressing **Tune** does nothing and the status line tells you so ("Tuning blocked — Receive-Only (TX inhibit) is on"). Turn Receive-Only off first if you genuinely want to tune. Always tune into your real antenna or a dummy load, never into an open or shorted connector.

> **The buttons act on the radio itself.** — Like the VFO buttons, each tuner control sends its command straight to the radio the instant you click it, exactly as if you pressed the key on the front panel. The **Tuner** toggle lights up when the tuner is switched in. If you tune and the match is poor, your antenna may simply be too far off for the internal tuner's range — check the SWR reading in the meter strip.


## Scanning the Band and Your Memories

The **SCAN** row in the VFO head has two buttons, **Scan** and **Stop**, that mirror the radio's own scan keys. Scanning tells the radio to step through frequencies (or through your saved memory channels) on its own, looking for activity, so you don't have to turn the dial by hand hunting for a signal.

**Scan** starts the scan chosen in the **scan type** box on the line under it. The first choice, **Programmed / memory**, starts the right kind of scan for how the radio is set right now:

| If the radio is in… | Scan does this |
| --- | --- |
| VFO mode (tuning a frequency) | A **programmed scan** — it sweeps across a frequency range and pauses when it hears a signal. |
| Memory mode (on a saved channel) | A **memory scan** — it steps through your stored memory channels one after another. |

**Stop** halts the scan wherever it is. You can also just start turning the dial or pick a different mode on the radio to break out of a scan.

Next to Stop is a **∂F scan** (said "delta-F scan") control: a span box and a **∂F Scan** button. A ∂F scan is different from a programmed scan — instead of sweeping a fixed band range, it sweeps a window **centered on wherever you are tuned right now**, a set distance either side. Pick how wide that window is from the span box — **±5 kHz, ±10 kHz, ±20 kHz, ±50 kHz, ±100 kHz, ±500 kHz, or ±1 MHz** — then click **∂F Scan**. It is the quick way to sweep just the slice of band around your current frequency (for example ±10 kHz to see who else is near a net) without setting up scan edges on the radio. **Stop** halts it like any other scan.

> **Scanning never transmits.** — Scanning only listens, so it is always allowed — it works even when Receive-Only (TX inhibit) is on, and it never keys the radio. If a scan does not start, make sure you are connected to the radio; and remember a programmed scan needs scan edges set on the radio, while a memory scan needs at least a couple of saved memory channels.

The scan type box offers every scan the radio's CI-V (Computer Interface V, Icom's remote-control language) reference lists for your model:

| Scan type | What it does |
| --- | --- |
| Programmed / memory | The everyday scan described above: a programmed scan in VFO mode, a memory scan in Memory mode. |
| Programmed | Sweeps between the scan edges you set on the radio, pausing on signals. |
| Fine programmed | The same, but it slows down to a fine step when it finds a signal, so it stops closer to it. |
| ∂F / Fine ∂F | Sweeps the span in the ∂F box around your frequency; the fine type slows down on signals. |
| Memory | Steps through every stored memory channel. |
| Select memory | Steps only through memory channels you marked as select channels (see below). |
| Mode select (IC-705 only) | Steps through memory channels that are in the same mode as the one you are on. |

Two more buttons sit on the same line. **Resume** (ON / OFF) decides what the scan does when it finds a signal: with ON it pauses and then carries on, with OFF it stops there. **SEL scan** (ALL, SEL1, SEL2, SEL3) decides which select channels a **Select memory** scan covers. The radio cannot report either setting back, so after you connect they show what you last sent.


### Working with memory channels

The **MEMORY** line under the scan line works the radio's memory channels directly, the same as its own memory keys:

| Control | What it does |
| --- | --- |
| Channel box and **Go** | Type a channel number (00-99 on the IC-705, 1-99 on the IC-7300 and IC-7300MK2) and click **Go**. The radio switches to Memory mode on that channel. |
| **P1** / **P2** (IC-7300 and IC-7300MK2) | Go to the scan edge channels P1 and P2 that set where a programmed scan starts and stops. |
| Group box and **Group** (IC-705 only) | Go to one of the IC-705's memory groups, 0-99. Type 100 for the call channels. |
| **M→VFO** | Copies the selected memory channel into the VFO, so you can tune away from it. |
| **Write** | Stores what the radio shows now (frequency, mode and so on) into the selected memory channel. |
| **Clear** | Empties the selected memory channel. P1 and P2 cannot be cleared. |
| **not SEL / SEL1 / SEL2 / SEL3** | Marks the selected memory channel as a select channel (or not), for the Select memory scan. |

> **Write and Clear ask twice.** — Write replaces whatever was stored in the channel, and Clear erases it; neither can be undone. So the first click only changes the button to **Sure? Click again**; click it again within four seconds to go ahead. If you are about to change channels you care about, save a copy first with **TOOLS & SETUP → Memory Editor**.

> **Waiting on real radios.** — These scan and memory commands are taken byte for byte from Icom's CI-V references for each radio, but they have not yet been tried on a real radio. If one does not do what this section says, please report it.


## Duplex: Working FM Repeaters (Simplex / DUP− / DUP+) — IC-705

On the **IC-705**, the **DUP** row in the VFO head sets the **duplex** direction — which way your transmit frequency is offset from your receive frequency. This is what you use to work an **FM repeater**, a station (usually on a hilltop) that listens on one frequency and re-transmits on another a fixed distance away, so a repeater contact means you *receive* on one frequency and *transmit* on another. **Duplex** just means transmit and receive are on different frequencies; **simplex** means they are the same.

| Button | What it does |
| --- | --- |
| Simplex | Transmit and receive on the same frequency — normal direct operating, no offset. Use this for ordinary contacts and to turn repeater offset back off. |
| DUP− | Duplex minus — transmit **below** your receive frequency (a negative offset). The common choice on the 2-meter band. |
| DUP+ | Duplex plus — transmit **above** your receive frequency (a positive offset). The common choice on the 70-centimeter band. |

Click the direction you need and the radio switches to it immediately. The **amount** of the offset (for example 600 kHz on 2 meters, 5 MHz on 70 centimeters) shows to the right of the buttons, under **Offset**, as the radio reports it. To change it, type the new offset in megahertz (MHz) in the box, for example **0.600** or **5**, and click **Set**. The IC-705 accepts 0 to 9.9999 MHz. Neither the buttons nor **Set** transmit.

> **IC-7300 and IC-7300MK2: no DUP row.** — The IC-7300 and IC-7300MK2 have no duplex setting: their radio-control commands only know split on and off. So on those two radios the DUP row is hidden. To work a 10-meter or 6-meter FM repeater with them, use **Split** and the radio's **FM SPLIT Offset** setting. On the IC-7300MK2 that setting is in **TOOLS & SETUP → Radio Menu**, under **Function**. (Before December 2026 the DUP buttons were shown on these radios too, but the radio ignored them.)

> **Choosing a direction does not transmit.** — Setting Simplex, DUP−, or DUP+ only tells the radio how to offset when you *do* transmit — pressing these never keys the radio, so they work even when Receive-Only is on. To hear and work a repeater you will usually also set a transmit sub-audible tone (CTCSS); the tone controls live in the Radio Controls drawer's FM-tones panel.


## The Transmit and Power Row

At the bottom of the VFO head is a row with a round indicator lamp and four controls that handle transmitting and power:

| Control | What it does |
| --- | --- |
| Indicator lamp | A colored dot showing whether the transmitter is keyed (push-to-talk active) right now. |
| Toggle PTT | Keys or unkeys the transmitter (push-to-talk). Obeys Receive-Only; the button turns red while you hover, as a reminder it goes on the air. |
| Power On | Wakes the radio from CI-V standby. Works only if the radio is in standby, not fully off (see the Transmitting Safely chapter). |
| Power Off | Powers the radio off over the control link. |
| Receive-Only (toggle) | The master switch. When on, it blocks ALL transmit and shows the red banner. Its label changes to show the state. |

> **Toggle PTT puts you on the air.** — The **Toggle PTT** button keys a real transmitter. It — and every other transmit path in the program — obeys the **Receive-Only** switch, so if Receive-Only is on, PTT does nothing until you turn it off.


## The Spectrum Scope (the Hero)

The centerpiece, filling most of the window, is the **spectrum scope**, labeled **Spectrum Scope (click to tune)**. A thin strip of accent-colored frequency labels runs across the top, and beneath it a tall **waterfall** scrolls downward, painting signals as colored streaks so you can see activity across the band at a glance. Click anywhere on it to tune the radio there. The scope and waterfall have their own chapter. Because it is the hero, collapsing the Radio Controls drawer (below) lets it grow to nearly the whole window.


## The Meter Strip

Just under the waterfall is a compact strip of six live meters, always visible because they matter most while transmitting. Each has its own section later; here is what each reads:

| Meter | What it reads |
| --- | --- |
| S-METER | Received signal strength — how strong the station you're hearing is. |
| POWER | Transmit power output, as a percentage of full. |
| SWR | Standing Wave Ratio while transmitting — how well power is reaching the antenna (lower is better; 1.0:1 is ideal). |
| ALC | Automatic Level Control — a measure of transmit drive; a rough guide to not over-driving. |
| SUPPLY | The radio's DC supply voltage. |
| CURRENT | The current the radio is drawing, in amperes. |

Under the S-meter reading, small words light up while the radio shows them: **BUSY** while the squelch is open (a signal is coming through), **TONE** in FM while tone or DTCS squelch is open, and **OVF** (in red) while the receiver is overloaded by a very strong signal. If OVF stays lit, switch on the attenuator or turn the RF gain down. They are checked about once a second.

> **The SWR meter warns you — amber, then flashing red.** — The SWR tile changes color on its own so a high reading catches your eye even if you aren't staring at it. At about 2:1 it turns solid amber (a caution — check your antenna). At about 3:1 or higher it turns red and pulses (flashes) — stop transmitting: that much reflected power can damage the radio's output transistors (the "finals"). At a healthy SWR the tile is its normal color. This visual warning is separate from, and in addition to, the SWR guard described next.

The flashing SWR tile is a warning, not a brake — it does not stop you transmitting. For automatic protection, turn on the **SWR guard** in Settings (see the Settings chapter): when enabled, the moment SWR crosses its threshold while you are transmitting, the radio is un-keyed automatically and **Receive-Only** switches on, throwing the big red TX-inhibit banner across the top of the window. You then fix the antenna and switch Receive-Only back off. The amber/red tile is the early eye-catch; the guard is the hard stop.


## The Radio Controls Drawer

At the very bottom is a wide toggle bar that spells out what it does. While the drawer is closed it reads **▸  Show Radio Controls  ·  modes · bands · levels · functions   —   click to expand**; once open it reads **▾  Hide Radio Controls  ·  modes · bands · levels · functions**. Click it to open or close the **Radio Controls drawer** — the panel that holds the radio's knobs and switches. It has an accent-colored outline so it's clear it is a control you click, not just a label. It starts collapsed so the waterfall fills the window; open it when you want to change a setting, then collapse it again. If the drawer is taller than its space, it scrolls on its own, so it never swallows the whole window.

Inside the drawer, from top to bottom:

- **MODE** — a row of mode buttons (USB, LSB, CW, FM, and so on); click one to switch the radio's mode.
- **FT8 Setup** — a one-touch button that puts the radio into the right setup for FT8 (a popular weak-signal digital mode): the USB-Data mode and a wide filter in one press. The actual FT8 decoding is still done by the separate WSJT-X program; this just gets the radio ready.
- **Bands** — a row of one-click band buttons under a heading that names the radio (for example **Bands — IC-705**). The list is radio-aware: the IC-7300 and IC-7300MK2 show HF through 6 meters, while the IC-705 also shows 2 meters and 70 centimeters, because it has that hardware.
- **Band stacking (recall last-used)** — under the band buttons is a small **band-stacking** recall row: a band box, a register number (1, 2, or 3), and a **Recall** button. Every time you leave a band, the radio quietly remembers the frequency and mode you were on in that band, keeping the last three in numbered slots called 'band-stacking registers' (slot 1 is the most recent, slot 3 the oldest). Pick a band and a slot, click **Recall**, and IcomRigControl asks the radio for what's stored there and tunes straight to it — so you can jump back to '20 meters where I was working that station' in one click, without remembering the frequency. The band list matches your radio (the IC-705 adds 2 meters and 70 centimeters).
- **Stepped controls** — buttons that step through a few fixed choices on each click: the preamp, the AGC (Automatic Gain Control) speed, the **IF filter** (FIL1 / FIL2 / FIL3), CW **break-in** (OFF / Semi / Full), the **Filter shape** (SHARP / SOFT — SHARP gives the sharpest skirts for digging weak signals out from close interference, SOFT is gentler and easier on the ear), the **Notch width** (WIDE / MID / NAR — how wide a slice the manual notch removes when you're nulling an interfering tone), the **TX width** (WIDE / MID / NAR — which of the radio's three SSB transmit bandwidths it uses), the **AGC time** (the exact time behind the current AGC speed, from OFF and 0.1 second up to 6 seconds; AM has its own longer times, and the label follows the mode), and the **Radio TS** (the radio's own tuning step, what its main dial moves by: 100 Hz to 100 kHz on the IC-705, 100 Hz to 25 kHz on the IC-7300 and IC-7300MK2). The IC-7300MK2 also has **APF** (OFF / WIDE / MID / NAR), the audio peak filter that lifts one CW tone out of the noise. The IC-705 has seven more, for D-STAR (DV) and its FM tones: **DSQL** (OFF / DSQL / CSQL — the D-STAR squelch, which lets through only a call to your call sign (DSQL) or only signals with your code (CSQL); DV mode only), **Tone type** (the radio's TONE choices, including the split ones: OFF, TONE, TSQL, DTCS, DTCS(T), TONE(T)/DTCS(R), DTCS(T)/TSQL(R) and TONE(T)/TSQL(R), where T is transmit and R is receive), **Share pictures** (OFF / ON / ON (Repeat)), **DV data TX** (PTT / Auto — whether D-STAR data goes out only when you key the radio, or by itself), **Fast data** (OFF / ON), **GPS data speed** (Slow / Fast) and **DV TX delay** (OFF, or 1 to 10 seconds). These are the radio's own SET > DV Set settings. None of them makes the radio transmit.
- **FILTER WIDTH** — the width of the filter you have selected (FIL1, FIL2 or FIL3), the same setting as the radio's own filter width. Pick a width from the list, or click **−** for one step narrower and **+** for one step wider. In SSB and CW the widths run from 50 Hz to 3.6 kHz, in RTTY to 2.7 kHz, and in AM from 200 Hz to 10 kHz. FM has no width setting, so the control is grayed out there. Each of FIL1, FIL2 and FIL3 keeps its own width, and the list shows the new filter's width when you switch.
- **FUNCTIONS** — a block of on/off switches for the radio's processing functions: the noise blanker, noise reduction, auto-notch (ANF), manual notch, speech compressor, monitor, VOX, the RTTY twin-peak filter (TPF), dial lock, the repeater (TX) **Tone**, the **TSQL** tone squelch, **DTCS** (digital tone squelch), **Split**, the **attenuator**, and **XFC** (listen on your transmit frequency while split is on, to check it is clear). The IC-7300MK2 has three more: **IP+** (better handling of strong signals), **Radio TX inhibit** (the radio's own switch that stops it transmitting), and **RX ANT** (the separate receive-antenna jack). Each lights up when it's on. On the IC-7300MK2 there is also **CI-V out (ANT)**: when it is lit, the radio sends its frequency out of the CI-V line in its [ANT] jack, so an outside antenna tuner or amplifier can follow your band.
- **RECEIVE** and **TRANSMIT** level sliders — two panels of sliders, each showing its current value. Receive includes audio (volume), RF gain, squelch, NR and NB levels, the twin passband-tuning controls (PBT 1 / PBT 2), the manual-notch position, and on the IC-7300MK2 the **APF peak** (where the audio peak filter sits, from 550 Hz below to 550 Hz above your CW pitch). At the **top of the RECEIVE panel** sits a small **passband graphic** (described just below) that pictures the shape of your receive filter. Transmit includes RF power, mic gain, compressor, monitor, CW speed and pitch, the CW break-in delay, VOX gain, anti-VOX, and the display backlight.
- **RADIO VOICE ANNOUNCE** — three buttons that make the radio speak out of its own speaker, with its own built-in voice: **Say all** (the signal strength, the frequency and the mode), **Say frequency** (the frequency and the signal strength) and **Say mode**. This is the same as pressing the radio's own SPEECH key. Handy if you can't see the radio's screen. Nothing is transmitted.
- **FM TONES (CTCSS)** — two pickers, **Repeater tone** and **TSQL tone**, for the sub-audible CTCSS tone frequencies used on FM repeaters. Pick a tone here and turn on the matching **Tone** or **TSQL** function switch above to use it.
- **DTCS** — for repeaters that use digital tone squelch (DTCS, also written DCS) instead of a CTCSS tone. Pick your repeater's three-digit **DTCS code** from the list, set the **TX Rev** and **RX Rev** polarity buttons if your repeater is unusual (most are left off, meaning Normal polarity), and press **Set** to send it to the radio. Then turn on the **DTCS** function switch above to use it. If you do not know whether to reverse the polarity, leave both off — that is the normal case. On the IC-705 a **CSQL** line follows: pick the two-digit D-STAR **CSQL code** (00 to 99) and press **Set**, then set **DSQL** to **CSQL** to use it (DV mode only).
- **Calibrate Drive (ALC)…** — a button in the TRANSMIT panel that auto-sets the transmit audio drive for the in-app digital modes so the radio's ALC reads clean. It keys the radio with a test tone, so use a dummy load (see the Transmitting Safely chapter).
- **Activity log, APRS beacon, and integrations** — at the bottom of the drawer: a **Start Activity Log / Stop Activity Log** button (a running CSV record of the radio's activity, saved to `Documents\IcomRigControl\Logs` — this is **not** your contact log and **not** an audio recording); a **Send Beacon** button and an auto-beacon toggle for the APRS position beacon (both obey Receive-Only); and a line showing the status of the external-program integrations.

> **FT8 Setup doesn't decode FT8.** — The **FT8 Setup** button only configures the radio (mode and filter). You still run WSJT-X to decode and transmit FT8, and you should set the noise blanker, noise reduction, and automatic gain control off on the radio yourself, as the button's own tooltip reminds you.


### The passband graphic

At the top of the **RECEIVE** panel is a small dark picture of your receive filter — the same thing the radio's own **FILTER** screen draws. It shows the band of frequencies you are actually listening to as a green shape, with a dashed vertical line marking the center. As you move the two **PBT** (passband-tuning) sliders, the left and right edges of the shape move with them, so you can *see* the passband narrow, widen, or slide — handy when you're squeezing an interfering signal out of the edge of the filter. When you turn the **manual notch** on, a thin red notch appears in the shape at the notch position, and it gets wider or narrower as you change the notch width (WIDE / MID / NAR). A small label in the corner reads **SHARP** or **SOFT** to show which DSP filter-skirt shape is selected, and the slopes of the shape are drawn steep for SHARP and gentle for SOFT. The picture updates the instant you change any of these, whether you change it here or on the radio itself.

> **It's a shape, not a frequency scale.** — The passband graphic shows the **shape** of your filter — how wide it is, which way the PBT has shifted it, and where the notch sits — not an exact measurement in kilohertz. Think of it as the same at-a-glance picture the radio's FILTER screen gives you, drawn on the big screen. For the real width in hertz, read your radio's filter setting.

> **The drawer mirrors the radio's own controls.** — The goal of this drawer is simple: anything you can set on the radio's own front panel or control knobs, you can set here from the computer. Volume, RF gain, squelch, noise reduction and blanker, notch, passband tuning, preamp, attenuator, AGC, filter, VOX, compressor, CW speed/pitch/break-in, split, FM tones — they're all here. The **spectrum scope's reference level and span** aren't in this drawer, but you can still set them from the program — they live in the scope's own control strip just above the waterfall (see the Spectrum Scope chapter), and they stay in step if you change them on the radio instead. The control changes are sent exactly as the radio's reference defines them; a few of the less-common ones are still being confirmed against live hardware, so if one doesn't behave as expected on your radio, set it on the radio directly and let us know.


## The Look of the Program (Themes)

The colors you see — the background, the accent used for live numbers, light or dark — all come from the **theme**, which you pick in **Settings → Appearance**. There are eleven styles, a Light/Dark choice, and ten accent colors, plus an optional custom Light-mode background. A couple of themes are deliberately special: **Night (red)** uses red to protect your night vision, and **Retro terminal** draws old-style screen scanlines on purpose. Whatever you choose, the meaning of each color in this manual stays the same. The theme is covered in the Settings Reference chapter.


## Troubleshooting

- **"The numbers are all zero or not moving."** You're either in Demo mode without a radio, or not connected. Check the status message by the mode, and see the Getting Connected chapter.
- **"A transmit control seems dead."** If the red **TRANSMIT INHIBITED** banner is showing, Receive-Only is on and all transmit is blocked — turn it off in the transmit row.
- **"The waterfall is tiny / I can't see a control."** The Radio Controls drawer may be open and crowding the window; collapse it with the **Hide Radio Controls** toggle bar to give the waterfall room, or click **Show Radio Controls** to reach a control that's hidden.
- **"The tuning dial doesn't do anything."** Drag around the knob rather than clicking once, confirm you're connected to a real radio (not Demo mode), and check the step size (10 Hz moves very slowly).
- **"The frequency box didn't change the radio."** Type the frequency (megahertz with a decimal is easiest, e.g. `14.074`) and click **Set Freq**; confirm you're connected to a real radio and that the frequency is one the selected radio can reach.
- **"The badge shows the wrong radio."** Open **Settings**, pick the correct model, and restart the program — the badge and the band list follow the model you choose.
- **"A feature is missing from a menu."** The **D-STAR** and **GPS / D-PRS** items (in the **DECODE & KEYER** menu) appear only when the selected radio is an IC-705; choose the IC-705 in Settings to see them.

Now that every part of the dashboard has a name, the next chapter makes sure you're connected to your radio — or comfortable in Demo mode — before we start operating.


# 3. The Console Layout

*A second way to arrange the main window: a big frequency display, bar meters and a main tuning dial across the top, band and mode buttons, and a strip of level knobs. Same radio, same controls, a different look.*

> **In a nutshell** — Open **TOOLS & SETUP → Settings**, find **Appearance**, set **Main window layout** to **Console**, and click **Save Settings**. The main window changes at once. Across the top you get a big frequency display, a bar **S-meter** (signal-strength meter) with a second bar for power, **SWR** (Standing Wave Ratio), **ALC** (Automatic Level Control), supply voltage or current, and a large main tuning dial. Below them are the scope and waterfall, with a column of transmit buttons beside it, then one row of band buttons and one row of mode buttons. At the bottom is a strip of round level knobs and on/off switches. **More controls** opens everything else. To go back, set **Main window layout** to **Classic front panel**.


## Choosing the Console or the Classic Layout

IcomRigControl has two layouts for its main window. They control the same radio with the same commands; only the arrangement on the screen differs. Pick whichever you like, and switch as often as you want.

| Layout | What it looks like |
| --- | --- |
| Classic front panel | The layout described in the previous chapter: the frequency and tuning dial at the top left, rows of buttons beside them, the scope and waterfall, a row of six meter readings, and a **Radio Controls** drawer that opens with a click. It gives the waterfall the most room. A fresh install uses this layout. |
| Console | This chapter. Everything you use most is on the screen at once, arranged like a station console: big display, bar meters, main dial, band and mode buttons, and level knobs. |

| Step | What to do | What you will see |
| --- | --- | --- |
| 1 | Click **TOOLS & SETUP** in the menu bar, then **Settings**. | The Settings window opens. |
| 2 | In the **Appearance** section near the top, click the **Main window layout** box. | A list with **Classic front panel** and **Console (big display, meters, dial and knobs)**. |
| 3 | Click **Console (big display, meters, dial and knobs)**. | The box shows your choice. |
| 4 | Click **Save Settings** at the bottom of the Settings window, then close it. | The main window changes to the console right away. No restart is needed. The box to the right of the **SWR** button, under the menu bar, now says **View: Light Console** or **View: Dark Console**. |

> **The View box always tells you which layout you have.** — Under the menu bar, to the right of the **SWR** button, a box names the view on the screen: **View: Classic**, **View: Light Console** (Console with **Mode** set to **Light**) or **View: Dark Console** (Console with **Mode** set to **Dark**, or the **Night (red)** style). With a light theme the two layouts share the same colors, so this box is the quickest way to check. Click the box to open the Settings window, where you can change the layout.

> **Nothing about the radio changes.** — Switching layouts only changes what you see. Your frequency, mode, log, settings and the connection to the radio are not touched, and the menu bar, the clock and the warning banners at the top of the window are the same in both layouts.


## The Console at a Glance

![The Console layout with an IC-7300 in demo mode. Top row, left to right: the frequency display, the bar meters, and the main tuning dial. Middle: the scope and waterfall, with the transmit column on the right. Below: the band buttons, the mode buttons (with the Knobs & switches and More controls keys at the right end), and the strip of receive and transmit knobs with the switches beside them.](images/1025-console-layout_01.png)

From top to bottom, the console has five parts:

- **The top row**: the frequency display on the left, the bar meters in the middle, and the main tuning dial on the right.
- **The scope and waterfall**: the same spectrum scope as the Classic layout, with a column of transmit buttons on its right.
- **The band row**: one button per band your radio covers. The band you are on is lit.
- **The mode row**: one button per mode. The mode you are in is lit.
- **The knobs and switches**: round level knobs for receive and transmit, and the on/off switches. **More controls** swaps this strip for everything else.


## The Frequency Display

The large panel at the top left shows where the radio is tuned.

| Part | What it shows or does |
| --- | --- |
| Model badge | The radio the program is set up for, such as **IC-7300** or **IC-705**. Change it in Settings; that takes effect when you restart the program. |
| TX tag | A red **TX** appears beside the badge while the radio is transmitting. |
| Status | **Connected**, or a message about the connection. |
| Type MHz box and Set | Type a frequency and press **Enter** (or click **Set**). `14.074` means 14.074 MHz; `14074` (kHz) and `14074000` (Hz) work too. |
| The big number | The operating frequency, updated live from the radio. |
| Mode chip | The current mode, such as **USB** (Upper Sideband). A **SPLIT** chip appears beside it while split is on. |
| TX line | Only while split is on: your transmit frequency, with a box and **Set TX** button to type a new one. The previous chapter explains split step by step. |
| RIT and ΔTX | **RIT** (Receiver Incremental Tuning) shifts what you hear; **ΔTX** (delta TX) shifts where you transmit. **−** and **+** move the shared offset 10 Hz at a time; **Clear** sets it back to zero. |


## The Bar Meters

The middle panel has two bar meters made of small blocks, like the bar meter on the radio's own screen.

- **SIGNAL** is the S-meter. The reading, such as **S7** or **S9+10dB**, is at the top right. S1 to S9 fill the first part of the bar; blocks past S9 light in red, up to S9 plus 60 dB at the right end.
- Under it are five buttons, **PO**, **SWR**, **ALC**, **Vd** and **Id**. Click one to choose what the second bar shows: **PO** is output power, **SWR** is the antenna match, **ALC** is the transmitter's automatic level control, **Vd** is the supply voltage, and **Id** is the current the radio draws.
- The numbers under the second bar show its scale, and the line below them gives the exact reading, such as **50 W (50 %)** or **1.3:1**.
- Under the bars, small words light up while the radio shows them: **BUSY** (squelch open), **TONE** (tone or DTCS squelch open, in FM) and **OVF** (receiver overload, in red).

> **The scales follow your radio.** — On the IC-705 the power bar runs to **10 W** and the current bar to **4 A**. On the IC-7300 and IC-7300MK2 they run to **100 W** and **25 A**. The voltage bar runs to **16 V** on all three. These are the radios' own meter scales; the exact readings are still waiting to be checked against each real radio (see the hardware test checklist).

> **SWR is also in the transmit column.** — The transmit column beside the scope always shows the SWR number, whatever the second bar is set to. It turns amber at 2:1 and red at 3:1, the same warning colors as the Classic layout.


## The Main Tuning Dial

The panel at the top right holds a large tuning knob.

| Control | What it does |
| --- | --- |
| The big dial | Press on it and drag around it: clockwise tunes **up**, counter-clockwise tunes **down**, one step for about every 15 degrees. The ring of marks and the small ring on the face turn as you drag. The mouse wheel tunes one step per click. You can also click the dial once and use the arrow keys. |
| ◄ and ► | Tune down or up by one step. |
| 10 Hz, 100 Hz, 1 kHz | The step size. The lit button is the one in use. |
| A, B, A=B, A⇄B | Switch to VFO A or VFO B, copy the active VFO onto the other (A=B), or swap them (A⇄B). **VFO** stands for Variable Frequency Oscillator, the radio's tuning memory. |
| SPLIT | Turn split on or off. It is lit while split is on. |


## The Scope and the Transmit Column

The scope and waterfall work exactly as in the Classic layout: click a signal to tune to it, and see the Spectrum Scope chapter for the details. The buttons above the scope are the same too: **Center** or **Fixed** mode, the span box, the **REF** (reference level) slider, **Peak hold** and its **Reset**, **Persist**, **Markers** and **Clear**. After the word **RADIO** come the radio's own scope settings (**Radio hold**, **Speed**, **Center type**, **VBW**, and **Scope in TX** and **Marker** where your radio has them), and on the IC-7300MK2 a **Scroll** button sits beside the mode button. The trace background color and the Fixed-mode edge frequencies are under **More controls**.

The column on the right of the scope gathers the transmit controls:

| Control | What it does |
| --- | --- |
| PTT | **Push To Talk**: key or unkey the transmitter. It lights red while you are transmitting. |
| SWR | The current SWR reading, amber at 2:1 and red at 3:1. |
| ATU | Switch the radio's internal **Antenna Tuning Unit** in or out. This does not transmit. |
| TUNE | Start a tuning cycle on the internal tuner. This sends a short burst of RF (radio frequency energy). |
| SWR window | Open the Antenna Tuning (SWR) window. |
| FT8 setup | One click for USB-D (Upper Sideband data) and a wide filter, ready for FT8. WSJT-X still does the decoding. |
| Power on, Power off | Wake the radio from standby, or turn it off. |
| TX Inhibit | The master **Receive-only** switch. While it is on, nothing in the program can transmit, and the red banner shows at the top of the window. |
| Calibrate drive (ALC)… | Opens the drive calibration for the in-app digital modes. It transmits a test tone, so use a dummy load. |

If the window is short, the transmit column scrolls; move the mouse over it and use the wheel to reach the lower buttons.


## The Band and Mode Buttons

The **BAND** row has one button for each band your radio covers: 160 m to 6 m on the IC-7300 and IC-7300MK2, plus **2m** and **70cm** on the IC-705. Click one to tune to the middle of that band. The band you are tuned inside is lit, so it moves with you as you tune.

The **MODE** row has LSB, USB, CW, CW-R, RTTY, RTTY-R, AM and FM, plus **DV** (D-STAR digital voice) on the IC-705. Click one to change mode; the current mode is lit. (**LSB** and **USB** are Lower and Upper Sideband; **CW-R** and **RTTY-R** are the reverse-sideband versions of CW and RTTY.)

At the right end of the mode row are two keys: **Knobs & switches** shows or hides the strip of knobs, and **More controls** opens everything else. Only one of the two is open at a time, so the waterfall always keeps some room.


## The Knobs and Switches

The strip at the bottom holds a round knob for every level the Classic layout's drawer has a slider for. The top row, **RX**, is receive: AF (audio volume), RF gain, squelch, NR level (noise reduction), NB level (noise blanker), PBT 1 and PBT 2 (passband tuning) and notch position. The bottom row, **TX**, is transmit: RF power, mic gain, compressor, monitor, CW speed, CW pitch, break-in delay, VOX gain, anti-VOX and backlight. Each knob shows its name above and its value below.

| To do this | Do this |
| --- | --- |
| Turn a knob up | Press on it and drag **up** (or to the right). The colored arc grows. |
| Turn a knob down | Press on it and drag **down** (or to the left). |
| Make a small change | Point at the knob and roll the mouse wheel, or click the knob and press the arrow keys. Each step is one fiftieth of the knob's range. |

Over a knob the mouse pointer stays the ordinary small arrow, so it does not cover the knob while you drag or roll the wheel, and you can watch the colored arc and the value under the knob as they change.

The knobs send to the radio as you turn them, and they also follow the radio: if you turn a knob on the radio itself, the one on the screen moves to match.

Above the switches is **FILTER WIDTH**: the width of the filter you have selected (FIL1, FIL2 or FIL3), the same setting as the radio's own filter width. Pick a width from the list, or click **−** for one step narrower and **+** for one step wider. SSB and CW go from 50 Hz to 3.6 kHz, RTTY to 2.7 kHz and AM from 200 Hz to 10 kHz. FM has no width setting, so the control is grayed out there. Each filter keeps its own width: click **Filter** to switch filters, and the list shows the new filter's width. To narrow or slide the filter by smaller amounts, use the **PBT 1** and **PBT 2** knobs (passband tuning); the **RECEIVE FILTER** picture under **More controls** shows the result.

On the right of the strip are the **switches**. The top buttons step through a setting each time you click them: **Preamp**, **AGC** (Automatic Gain Control), **Filter**, **BK-IN** (break-in), **Filter shape**, **Notch width**, **TX width** (the SSB transmit bandwidth), **AGC time** and **Radio TS** (the radio's own tuning step), plus **APF** on the IC-7300MK2, and **DSQL**, **Tone type**, **Share pictures**, **DV data TX**, **Fast data**, **GPS data speed** and **DV TX delay** on the IC-705. Below them are the on/off switches: NB, NR, ANF (automatic notch), Notch, COMP, MONI (monitor), VOX, TPF, Dial lock, Tone, TSQL, DTCS, ATT 20dB, Split and XFC (listen on your transmit frequency), plus IP+, Radio TX inhibit, RX ANT and CI-V out (ANT) on the IC-7300MK2. A switch is lit while it is on. The chapter The Main Dashboard explains each one. On the IC-7300MK2 the knobs include **APF peak**.


## More Controls

Click **More controls** at the right end of the mode row to open the rest of the radio's controls in place of the knob strip. Click it again (or click **Knobs & switches**) to close it.

![The Console layout with More controls open: scan and repeater offset, band stacking, FM tones, the receive-filter picture, the scope's trace color and Fixed-mode edges, and the activity log and APRS beacon.](images/1025-console-layout_02.png)

| Panel | What is in it |
| --- | --- |
| SCAN, MEMORY and REPEATER OFFSET | **Scan**, **Stop** and the **∂F scan** (a sweep around your frequency) with its span box; the scan type box, **Resume** and **SEL scan**; the **MEMORY** line (channel box, **Go**, P1/P2 or the IC-705 group, **M→VFO**, **Write**, **Clear** and the select-channel button), the same as the Classic drawer's (see the Classic chapter for each one); **Simplex**, **DUP−** and **DUP+** for repeaters, with the repeater offset and a box to change it. These are on the IC-705 only: the IC-7300 and IC-7300MK2 have no duplex. |
| RADIO VOICE ANNOUNCE | **Say all**, **Say frequency** and **Say mode**: the radio speaks with its own voice, out of its own speaker, the same as the Classic drawer's buttons. Nothing is transmitted. |
| BAND STACKING | Recall the frequency and mode you last used on a band, from the radio's three band-stacking registers. |
| FM TONES | The repeater tone and tone-squelch tone, and the DTCS (Digital Tone Coded Squelch) code and polarity, plus the D-STAR **CSQL** code on the IC-705. |
| RECEIVE FILTER | The picture of your receive filter, as in the Classic drawer. |
| SCOPE | The color behind the scope trace, and, in Fixed mode, the edge frequencies. |
| ACTIVITY LOG · APRS BEACON | Start or stop the activity log (a record of the radio's frequency and mode over time, not your contact log), send an APRS beacon, and turn the automatic beacon on or off. |

If the panels do not all fit, the area scrolls; use the mouse wheel over it.


## Getting the Dark Console Look

The console uses your theme's colors, like every other window. For a dark station-console look with amber highlights, open **Settings → Appearance**, set **Mode** to **Dark** and **Accent Color** to **Amber**, and click **Save Settings**. Any of the eleven theme styles and ten accent colors work with the console.


## Troubleshooting

- **"I changed the layout but nothing happened."** The change applies when you click **Save Settings**. Make sure you saved, then close the Settings window. Look at the **View** box to the right of the **SWR** button: it names the layout on the screen. With a light theme the console keeps the same light colors as Classic, so the arrangement changes but the colors do not; set **Mode** to **Dark** if you want the console to look different at a glance.
- **"The waterfall is very short."** Close the knob strip with **Knobs & switches**, make the window taller, or switch back to the Classic layout, which gives the waterfall the most room.
- **"I can't find a button that was in the Classic drawer."** Look under **More controls**. Everything in the Classic panel is in the console too; the station items (the activity log and APRS beacon) are at the end of More controls.
- **"The filter width list is gray."** The radio is in FM (or WFM or DV), which has no filter width setting. Switch to SSB, CW, RTTY or AM. If it shows a dash, the program has not heard the width from the radio yet; pick a width from the list.
- **"A knob won't move."** Press on the knob itself and drag up or down; dragging around it like the main dial does not work for the small knobs. You can also roll the mouse wheel over it.
- **"The meters and knobs show zero."** The program is not connected to a radio, or it is in Demo mode. Check the status next to the model badge, and see the Getting Connected chapter.
- **"The band buttons don't show 2m and 70cm."** Those are IC-705 bands. Check that **Radio Model** in Settings is set to **IC-705**, then restart the program.


# 4. Getting Connected

*Making sure IcomRigControl is really talking to your radio — or exploring safely in Demo mode.*

> **In a nutshell** — IcomRigControl connects one of four ways, chosen in Settings: **Demo** (no radio, a safe simulator), **Serial** (a radio on this computer's USB), **Network** (straight to the radio's own network port — the IC-7300MK2's Ethernet jack or the IC-705's Wi-Fi), or **Remote** (a radio on another computer over the network). You'll know it's working when the big frequency readout shows your radio's real frequency and follows the dial. First-time cabling and setup are in the Installation Guide; this chapter is about confirming the connection and finding your way around it.


## The Four Connection Modes

How IcomRigControl reaches the radio is set once, in **Settings → Radio Connection**, by the **Connection Mode** dropdown. There are four choices:

| Mode | What it means | When to use it |
| --- | --- | --- |
| Demo | A built-in simulator — no radio, no cable. | Learning the program; following this manual before your radio is set up. |
| Serial | A radio connected to this computer by USB cable. | The normal case: your radio is plugged into this computer. |
| Network | The radio's own network port, reached directly — no computer at the radio. The IC-7300MK2 uses its Ethernet (RJ45) jack; the IC-705 uses its Wi-Fi. | An IC-7300MK2 or IC-705 on your home network, the way Icom's RS-BA1 program connects. (The original IC-7300 has no network port.) |
| Remote | A radio on another computer, reached over the network. | Operating a radio that lives elsewhere (e.g. a Raspberry Pi at the antenna). |

> **This manual works the same in any mode.** — Every feature behaves identically whether the radio is local (Serial) or remote (Remote) — the program hides the difference. Demo mode behaves the same too, except the readings are invented and nothing goes on the air.


### Serial mode — a radio on this computer

**Serial** is the everyday case: your radio is plugged into this computer with a USB cable. In this mode you also tell IcomRigControl which **Serial Port** the radio appears on (a name like `COM3` on Windows or `/dev/tty.usbserial-XXXX` on a Mac) and which **Radio Model** you have (IC-7300, IC-7300MK2, or IC-705). The program then opens that port at startup and controls the radio directly. This is the mode to use whenever the radio and the computer are in the same place.


### Network mode — straight to the radio's own network port

**Network** talks to the radio over its *own* network connection, with no computer at the radio at all. The IC-7300MK2 has an Ethernet jack (an RJ45 socket, the same kind of plug as a home router uses) on its back panel, and the IC-705 has built-in Wi-Fi. In this mode you give IcomRigControl the radio's **network address** (its IP address, such as 192.168.1.50) and the **network user name and password you set on the radio itself**. This is the same kind of connection Icom's own RS-BA1 remote program makes. The chapter *Operating Over the Network* walks through it step by step.

> **Network mode carries control and audio both ways.** — Network mode carries everything you control and see — frequency, mode, meters, the scope, logging — and the radio's audio in both directions: the decoders, the Band DVR and the RX Audio window listen over the network, and the digital-mode transmitters, the APRS beacon and the voice keyer send over it. For transmit audio the radio's MOD Input must be set to LAN (IC-7300MK2) or WLAN (IC-705); see *Operating Over the Network*. Network mode has not yet been tried on a real radio, so treat it as a first trial.


### Remote mode — a radio somewhere else

**Remote** is for operating a radio that lives on a *different* computer — classically a small Raspberry Pi sitting at the antenna, which you reach over your home network or a Virtual Private Network (VPN). In this mode you give IcomRigControl the server's **Remote Host** (its address), **Remote Port**, and a shared **Remote Auth Token** (a password), instead of a serial port. Everything you do then travels over the network to the radio. Setting up the server end is covered in the Installation Guide; once it's running, Remote mode operates exactly like a local radio, just with a little network delay.

> **Demo needs nothing; Serial needs a port; Network and Remote need an address.** — The four modes differ only in *what* IcomRigControl opens at startup: Demo opens nothing (it simulates), Serial opens a COM/tty port, Network logs in to the radio's own network port, and Remote opens a network connection to another computer. Everything above that — the dashboard, logging, the scope, the decoders — is identical.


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
- **"Network mode says the radio did not answer."** Check the radio's address, that the radio's network control setting is on (on the IC-705 it only takes effect after the radio is turned off and on), and that no other program — RS-BA1 or wfview — is already connected to it. See *Operating Over the Network*.
- **"Everything reads zero on a remote radio."** Confirm the remote server is running and the host, port, and token match — see the Installation Guide's network chapter.
- **"The frequency connects but the mode is wrong or won't change."** Confirm you picked the correct **Radio Model** — a mismatched model can misread the radio. Restart after changing it.
- **"On Linux/macOS it says permission denied opening the port."** Your user isn't allowed to open serial ports yet. Add yourself to the `dialout` group (Linux) and log out and back in — the Installation Guide's USB chapter has the exact command.
- **"I'm connected but there's a lag between the dial and the screen (Remote mode)."** A small delay is normal over a network; it isn't a fault. If it's severe, check your network/VPN — see the Installation Guide's Remote Audio and network chapters.

With the radio talking, the next chapter covers the most basic operating skill: tuning — setting your frequency and mode.


# 5. Tuning — Frequency, Modes, and FT8 Setup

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


# 6. The Spectrum Scope & Waterfall

*See the whole band at a glance, and tune by clicking the signal you want.*

> **In a nutshell** — The black panel labeled **Spectrum Scope (click to tune)** shows a live picture of activity across a slice of the band. Signals appear as bright vertical streaks; the brighter the streak, the stronger the signal. The blue numbers across the top are the frequencies. Click anywhere on it and the radio tunes straight to that spot — the fastest way to work a signal you can see.


## What the Scope Shows

The **spectrum scope** is the headline feature of these radios, and IcomRigControl shows it full-size. It is a real-time view of a slice of the band around your frequency: instead of hunting blindly with the dial, you can *see* where the signals are and go straight to them. The display has two parts stacked together — a thin strip of frequency labels along the top, and a tall **waterfall** beneath it.

The label just above it reads **Spectrum Scope (click to tune)**, which is also the one thing to remember about it: whatever you see, you can click to reach.

![The spectrum scope panel: the blue frequency-label strip across the top and the waterfall below it, with several signals showing as bright vertical streaks against the dark background](images/2010-scope-waterfall_01.png)


## The Frequency Axis

Across the top of the scope is a row of blue numbers, evenly spaced. These are the frequencies the scope is currently showing, from the low end on the left to the high end on the right, with your center frequency in the middle. They tell you, at a glance, what part of the band you're looking at — so when you see a streak sitting under a particular number, you know roughly where it is before you even click.

> **You can set the span from the program or the radio.** — How wide a slice the scope shows — the 'span' — can be set two ways: from the **Span** box in the scope's control strip (covered later in this chapter), or on the radio's own scope menu. Either way the two stay in step. A narrow span zooms in on a few kilohertz; a wide span shows a big stretch of the band. The frequency labels and click-to-tune always follow the current span: change it in either place and the numbers above the waterfall re-scale within about a second to match, so a click always lands where the labels say it will.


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


## The Scope Controls: Span, Reference Level, and Center vs. Fixed

Running along the top of the scope, just above the row of frequency numbers, is a small strip of three controls: a **Mode** button, a **Span** box, and a **Ref** slider. These let you change what slice of the band the scope shows and how the picture is scaled — and the first two talk straight to the radio, so the radio's own screen changes to match.


### Span — how wide a slice you see

The **Span** box sets how wide a chunk of the band the scope shows at once, from a narrow 5 kHz up to a wide 1 MHz. Click the box and pick a width. A **narrow** span (say 10 kHz) spreads a small part of the band across the whole screen, so you see fine detail and can separate two signals that sit close together — good for working a pileup. A **wide** span (say 500 kHz) shows a big stretch of the band at once, so you can spot activity far from where you're tuned — good for hunting. The radio offers eight fixed widths; if you pick a value the radio doesn't have, it uses the nearest one at or below your choice. The Span box sets the width for **Center** mode; in **Fixed** mode the width is decided by the band edges you set on the radio, so the box is grayed out and the current fixed width is shown beside it instead.

> **Narrow span = zoom in.** — Think of span like the zoom on a camera. Narrow it to zoom in on one signal and tune precisely; widen it to step back and see the whole neighborhood. The frequency numbers along the top re-label themselves every time you change the span, so a click-to-tune is always accurate.


### Reference level — sliding the picture up or down

The **Ref** slider sets the scope's **reference level**, from −20.0 to +20.0 decibels (dB) in half-dB steps. It slides the whole picture up or down so the signals sit where you can see them. If the waterfall looks washed-out and bright everywhere (too much background showing), lower the reference level to push the noise down so real signals stand out. If the band looks nearly black and you suspect you're missing weak ones, raise it to lift everything into view. It changes only how the scope is drawn — it does not change what you hear or affect your receive sensitivity.


### Center mode vs. Fixed mode

The **Mode** button switches the scope between its two ways of deciding which frequencies to show. The button's label tells you which one you're in — it reads **Center** or **Fixed** — and clicking it flips to the other. Here is the difference in plain terms:

| Mode | What it does |
| --- | --- |
| **Center** | The scope is always centered on your operating frequency, and shows the span's width split evenly to either side of it. As you tune the radio, the whole picture slides with you so you are always in the middle. This is the everyday mode: tune around and the scope follows. |
| **Fixed** | The scope shows a **fixed** stretch of band between a low edge and a high edge that don't move, no matter where you tune inside them. Your operating frequency can sit anywhere in the window (or scroll off the edge). This is handy for watching one whole band segment — say the FT8 watering hole or a net's calling area — without the picture jumping every time you tune. |

When you switch modes the frequency numbers along the top re-label themselves to match, so click-to-tune stays accurate either way. In Center mode they run low-to-high around your operating frequency; in Fixed mode they run from the fixed low edge to the fixed high edge, and they stay put as you tune inside the window — only the signals (and your position within the band) move, not the numbers. The Span box is grayed out in Fixed mode and shows the fixed band's total width (for example **100 kHz**) so you always know how wide a slice you're looking at.


### Setting the Fixed-mode edges from the program

In Fixed mode an extra little group of controls appears in the scope strip, labeled **Edges**. It lets you tell the radio exactly which low and high frequencies the fixed window should span — the same thing the radio's own 'Fixed Edges' menu does, but from your keyboard. The radio keeps **four** edge 'slots' per band so you can store four favorite windows (for example one on the FT8 frequency, one on a net's calling area) and switch between them. The Edges group has three parts:

You don't pick a 'band' — IcomRigControl works out which band segment your low edge falls in and sends the right code automatically. If you type a frequency the scope can't show on your radio (for example above 74.8 MHz on an IC-7300 or IC-7300MK2, which are HF/6 m only — the IC-705 also covers the 2 m and 70 cm segments), the program tells you it's out of range and sends nothing, rather than guessing.

> **Fixed-edge frequencies are byte-correct, pending a real-radio check.** — The edge-setting command is built straight from Icom's published command list and verified against the reference, but — like the other less-common controls — it hasn't yet been confirmed against a real radio over the air. If a set edge doesn't take, set the edges once on the radio's own Fixed Edges menu as a fallback.


### The radio's own scope settings

At the right end of the strip, after the word **Radio**, are buttons for settings that live in the radio itself, the same ones as in the radio's own scope menu. Each button shows its current setting; click it to step to the next choice. The radio changes at once, and if you change one of these on the radio, the button follows it.

| Button | What it does on the radio |
| --- | --- |
| **Radio hold** | **ON** freezes the radio's scope picture; **OFF** lets it run again. This is the radio's own HOLD key, so while it is on the program's scope and waterfall stop moving too. |
| **Speed** | How fast the radio sweeps the scope: **FAST**, **MID** or **SLOW**. Slower sweeps give a steadier picture. |
| **Center type** | Where the middle of the scope sits in Center mode: on the receive filter's center (**Filter**), on the carrier point (**Carrier**), or on the carrier point with the absolute frequency (**Carrier (abs)**). |
| **VBW** | The video bandwidth: **NAR** (narrow) smooths the trace, **WIDE** shows more of its fine detail. |
| **Scope in TX** | Whether the radio keeps showing the scope while you transmit (**ON**) or not (**OFF**). IC-705 and IC-7300MK2. |
| **Marker** | Where the radio puts its marker in Fixed and scroll modes: on the filter center (**Filter**) or the carrier point (**Carrier**). IC-7300MK2 only. |

On the IC-7300MK2 a **Scroll** button sits beside the Mode button. Turn it on for the radio's scroll modes: in Center mode that is **SCROLL-C**, and in Fixed mode it is **SCROLL-F**. Turn it off to go back to plain Center or Fixed.

> **Which radio has which button.** — Only the buttons your radio has are shown. **Scope in TX** is listed in Icom's command references for the IC-705 and IC-7300MK2 but has not been confirmed for the original IC-7300, so it is left off there for now. None of these buttons has been tried on a real radio yet; if one doesn't seem to change anything, set it on the radio's own scope menu instead.

> **The controls stay in step with the radio.** — If you change the span, reference level, or Center/Fixed mode on the radio's own front panel instead of in the program, IcomRigControl notices within about a second and updates the Span box, the Ref slider, and the Mode button to match — so the program and the radio never disagree. (These controls are built straight from Icom's published command list; the less-common ones are confirmed correct on paper and awaiting a final check against a real radio, the same honesty note that applies to the other radio controls.)


## The Spectrum Trace: Peak Hold, Persistence, and Markers

Just above the waterfall is a second, thinner picture of the same band: the **spectrum trace**. Where the waterfall shows history scrolling downward over time, the trace shows the band *right now* as a single wavy line — tall green peaks where signals are, low flat green where the band is quiet. Think of the waterfall as the chart recorder and the trace as the live needle. It uses the same data and lines up left-to-right with the same frequencies, so a bump on the trace sits directly above its streak on the waterfall.

A small row of buttons runs along the top of the trace. Each one turns on an extra tool that makes the live picture more useful. You can use any of them together, and none of them touches the radio — they only change how IcomRigControl draws the trace on your screen.

| Button | What it does |
| --- | --- |
| **Peak Hold** | Turns on a second, yellow line that remembers the highest point each frequency has reached and then sinks back down very slowly. A signal that blips on for only a split second — too briefly to catch on the moving trace — leaves a yellow mark that lingers for a few seconds so you can see it was there and go tune it. |
| **Reset** | Clears the yellow Peak-Hold line and starts it fresh from the live trace. Use it after you've changed bands or when old peaks are cluttering the picture. |
| **Persist** (Persistence) | Draws faint green 'ghosts' of the last several moments of the trace behind the live line, fading from dim to bright. This is like a slow camera exposure: a steady signal builds a solid glow, while a brief pop shows as one faint ghost. It makes it easy to tell a constant signal from a fleeting one. |
| **Markers** | Turns on marker mode. While it's on, click anywhere on the trace to drop a labeled pink vertical line at that spot; the label shows the frequency you clicked. Use markers to flag a net frequency, a DX station's spot, or where you expect something to appear, so you can keep an eye on it. While Markers is on, clicking the trace places a marker instead of tuning — turn it off to go back to normal. |
| **Clear** | Removes all the pink markers you've placed. |
| **BG** (color swatch) | The small colored swatch marked **BG** opens a color picker for the scope's **background** — the band behind the spectrum trace, just above the waterfall. Click it, choose any color you like, and the trace redraws on that background right away. Your choice is remembered the next time you open the program. This is purely a look-and-feel choice: it doesn't change the radio, the signals, or the waterfall — only the backdrop color behind the green trace. |
| **⟲** (reset background) | Sets the scope background back to the default near-black. Use it if you want to undo a color you picked. |

> **Peak Hold catches the ones that got away.** — On a busy band, signals flash on and off faster than your eye can follow. Turn on **Peak Hold** and let it run for a few seconds — the yellow line fills in a 'skyline' of every frequency that had activity, even the quick ones, so you can see at a glance where the action is and click straight to it on the waterfall below.

> **These are view tools, not radio settings.** — Peak Hold, Persistence, and Markers all live inside IcomRigControl and only change what you see on screen. They don't change anything on the radio, they don't affect the waterfall or the audio, and they never transmit. Turn them on and off freely — the worst that happens is the picture looks different.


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
- **"Clicking the spectrum trace isn't tuning the radio."** The **Markers** button is probably on, which turns clicks on the trace into marker drops instead of tuning. Turn Markers off, then click again — or click on the waterfall below, which always tunes.
- **"The yellow Peak-Hold line is covered in old peaks."** Press **Reset** to clear it and start fresh; it then rebuilds from whatever is on the band now.
- **"I placed markers by mistake / there are too many."** Press **Clear** to remove all of them at once, then turn Markers off if you don't want to place more.

The next chapter reads the other half of the dashboard's live data — the meters — and covers the SWR safety cut-out that protects your radio while transmitting.


# 7. The Meters and SWR Protection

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

![The meters panel showing the six readings in a 2-by-3 grid of large green numbers: S-Meter, Power, SWR, ALC, Supply Voltage, and Current Draw](images/2020-meters-swr_01.png)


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

![The Settings window SWR protection row: the 'Auto-inhibit TX above' toggle on, a number box set to 3.0, and the ':1 SWR' label beside it](images/2020-meters-swr_02.png)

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

The next chapter is about tuning an antenna: fast SWR readings, graphs and a tone for a screwdriver antenna or a magnetic loop, in the Antenna Tuning (SWR) window.


# 8. Tuning an Antenna with the SWR Window

*Fast SWR readings, graphs and a tone for tuning a screwdriver antenna or a magnetic loop.*

> **In a nutshell** — Open **TOOLS & SETUP → Antenna Tuning (SWR)** (or the **📈 SWR** button). While the window is open, the program reads **SWR (Standing Wave Ratio)** about ten times a second. It shows a big colored bar, the best SWR so far, a graph of SWR over the last 30 seconds, and a graph of SWR against frequency like an antenna analyzer draws. **Tone** beeps higher as SWR falls, so you can tune by ear. **Key tune carrier** sends a low-power carrier that switches itself off. **Run SWR sweep** steps across a range of frequencies and draws the antenna's dip. Afterward, your frequency, mode and power go back to how they were.


## What the Antenna Tuning Window Is For

**SWR (Standing Wave Ratio)** tells you how well your transmitter's power gets into the antenna. 1.0:1 is a perfect match. Some antennas are tuned by moving something while you watch SWR. A **screwdriver antenna** has a motor that slides a coil up and down. A **magnetic loop**, such as the Chameleon F-Loop, has a tuning capacitor with a very narrow, sharp dip. The main window's SWR meter updates only about twice a second, which is too slow for this, because you can turn straight past the dip before the number changes. The Antenna Tuning window is built for the job.

- **Fast readings.** While the window is open, the program asks the radio only for power and SWR, about ten times a second. Each reading appears the moment the radio answers.
- **A best-SWR marker.** The program remembers the lowest SWR it saw, and where and when it saw it. A gold line marks it on the bar and the graphs, so you can see the dip even if you went past it.
- **Two graphs.** One shows SWR over the last 30 seconds, so you can see the curve as the motor or capacitor moves. The other shows SWR against frequency, like the screen of a handheld antenna analyzer.
- **A tone.** A beep through your computer's speakers whose pitch rises as SWR falls. You can keep your eyes on the antenna.
- **A tune carrier and an SWR sweep.** These transmit at low power, with limits, and put everything back afterward. Both are explained below.

> **The radio only measures SWR while it transmits.** — On receive there's nothing to measure, so the window shows **receiving (no RF)** and the graphs wait. You need a carrier going out: use **Key tune carrier**, or key the radio yourself at low power. The window takes readings whichever way you key, as long as the radio's power meter shows RF.


## Opening the Window

1. Connect to the radio as usual.
2. Click **TOOLS & SETUP** in the menu bar, then **Antenna Tuning (SWR)**. Or click the **📈 SWR** button on the line under the menu bar, next to **📡 Tune**.
3. The window opens, and the main window's meters switch to fast power and SWR readings. When you close the Antenna Tuning window, the normal meter readings come back by themselves.

![The Antenna Tuning (SWR) window after a sweep. At the top are the big SWR reading and the colored bar with the gold best-SWR line. Below them are the SWR-over-time graph and the SWR-against-frequency graph, which shows a sharp dip at 14.074 MHz. At the bottom are the tune carrier and sweep controls.](images/2022-antenna-tuning_01.png)


## Reading the Window

| Part | What it shows |
| --- | --- |
| Big SWR number | The latest reading, to two decimal places, for example `1.12:1`. Above 6:1 it shows `6.0+:1`, because that's the top of the radio's meter. |
| Power | The radio's power output as a percentage of its full power. **receiving (no RF)** means there's nothing to measure. |
| Colored bar | SWR right now: green below 1.5:1, yellow-green up to 2:1, amber up to 3:1, red above. The gold line marks the best SWR so far. |
| Best | The lowest SWR seen, with its frequency and the time. **Reset** clears it. |
| SWR over time | The last 30 seconds of readings, newest on the right, with the best point marked. |
| SWR against frequency | One point per frequency you've measured. A sweep fills it all at once. The lowest point is labeled with its SWR and frequency. |
| Tune to lowest SWR | Moves the radio's dial to the lowest point on the frequency graph. This only tunes the radio; it doesn't transmit. |

> **The graph scale.** — Both graphs and the bar use a stretched scale, so 1.0 to 2.0 takes up most of the height. That's the part you care about while tuning. The shaded green band at the bottom is below 1.5:1.


## Tuning a Screwdriver Antenna

1. Set the radio to the frequency you want to use. Listen first to make sure nobody is using it.
2. Open **Antenna Tuning (SWR)**, then click **Tone** so it reads **🔊 Tone: on** (optional, but handy in a vehicle).
3. Set **Power** to 10% or less, then click **Key tune carrier**. The window shows the carrier is on and counts toward its time limit.
4. Run the antenna's motor. Watch the bar, or listen: the beep gets higher as SWR comes down. When it's as high and as green as it goes, stop the motor.
5. If you overshoot, look at the **SWR over time** graph. The gold marker shows where the dip was. Run the motor back a little.
6. Click **■ Stop (Esc)**, or press **Esc**, when you're done. The carrier also switches itself off at the time limit.


## Tuning a Magnetic Loop (Such as the Chameleon F-Loop)

A magnetic loop's dip is very narrow, often only a few kilohertz wide, so it's easy to turn past. Get close on receive first, then use the window to finish.

1. Tune the radio to your frequency. With the radio receiving, turn the loop's capacitor until the background noise peaks. That puts you near the dip without transmitting.
2. Open **Antenna Tuning (SWR)**, set **Power** low (5–10%), and click **Key tune carrier**.
3. Turn the capacitor slowly and watch the bar and the gold best-SWR line. If you pass the dip, the line stays where it was, so turn back toward it.
4. When you're done, press **Esc**. To see how wide the loop's dip is, run an **SWR sweep** a short distance either side of your frequency (for example ±20 kHz in 21 steps).


## The Tune Carrier

**Key tune carrier** sends a steady carrier so the radio has something to measure. When you click it, the program does these things in order:

1. Reads and remembers your radio's current mode (including data mode, such as **USB-D** for FT8), filter and power setting. If the radio doesn't answer, it doesn't transmit.
2. Lowers the power to the **Power** setting (1–25% of full power; 10% is 10 watts on an IC-7300 and 1 watt on an IC-705), then switches to the **Carrier mode** (RTTY by default, or AM or FM).
3. Keys the radio, then checks the power meter. If no power comes out in that mode, it unkeys and tells you to try another mode.
4. Unkeys at the **Unkey after** time (30 seconds at most), when you click **■ Stop (Esc)**, or when you press **Esc**, whichever comes first.
5. Puts your power, mode and filter back.

> **Not yet tested on a real radio.** — Which modes give a steady carrier when the program keys the radio still has to be checked on a real IC-7300, IC-7300MK2 and IC-705. RTTY is the default because nothing can modulate it. If the window says no power came out, choose **AM** or **FM** and try again.


## The SWR Sweep (Like an Antenna Analyzer)

A handheld antenna analyzer, such as a RigExpert, draws SWR across a range of frequencies so you can see where the antenna is resonant. **Run SWR sweep** does the same with your radio. It steps across the range you set. At each step it keys for about a quarter of a second, reads SWR, and unkeys before moving on. Then it returns to your original frequency.

1. Click **Around the dial** to fill in 50 kHz either side of your frequency, or type the **from** and **to** frequencies in kilohertz.
2. Choose the number of **steps** (3 to 41). More steps give a finer curve but more time on the air: about a third of a second per step.
3. Check that the range is clear, then click **Run SWR sweep**. The frequency graph fills in point by point.
4. When it finishes, the lowest point is labeled, and the line under the graphs gives its SWR and frequency. Click **Tune to lowest SWR** to move the dial there.

> **Reading the curve.** — If the dip is off to one side, your antenna is resonant somewhere else. On a screwdriver antenna, move the coil and sweep again. If the curve is flat and high everywhere, look for a bad connection or the wrong band. A loop's dip is narrow, so use a short range (±20 kHz) to see it clearly.


## Safety Limits

- **Receive-Only is respected.** With Receive-Only (TX inhibit) on, nothing in this window transmits.
- **Power cap.** The power is lowered to at most 25% before keying. If the power reading rises well above your setting (for example, if someone turns the power knob up), the carrier unkeys.
- **Time limits.** The tune carrier unkeys after at most 30 seconds. A sweep is at most 41 short key-ups.
- **Band limits.** It only transmits inside a ham band the radio covers (US allocations), at least 5 kHz from the band edges, and never on 60 meters, which is channelized. It doesn't know your license class or the band's mode sub-bands, so choose a frequency and mode you're allowed to use, just as you would with the radio's own **TUNE** button.
- **The SWR guard.** While this window's capped tune carrier or sweep is keyed, the SWR guard (Settings) doesn't unkey on high SWR. An antenna that's being tuned is expected to be far off, and the power is held low. The guard works as usual for everything else.
- **Everything put back.** Power, mode, filter and data mode, plus the frequency after a sweep, go back afterward, even if you stop early. If that fails (for example, the cable was pulled), the window says so. Then check the radio's power and mode by hand.

> **USB or network.** — The fast readings work the same over the USB cable and over the radio's own network connection. On Wi-Fi (the IC-705) the readings can arrive a little less evenly than on a cable.


## Troubleshooting

- **"The window says 'receiving (no RF)' and the graphs are empty."** The radio isn't transmitting. Click **Key tune carrier**, or key the radio yourself at low power.
- **"It says the radio keyed but showed no power."** That carrier mode doesn't put out a steady carrier on your radio. Choose **AM** or **FM** in **Carrier mode** and try again.
- **"It says 'Not keyed — that frequency is outside the ham bands…'."** You're outside a ham band, within 5 kHz of a band edge, or on 60 meters. Tune inside the band and try again.
- **"It says the radio didn't answer."** The program couldn't read the radio's power or mode, so it didn't transmit, because it couldn't have put them back. Check the connection and try again.
- **"I can't hear the tone."** The tone only plays while the radio is putting out RF, and it plays through your computer's default speakers. Check the computer's volume and output device.
- **"The SWR guard tripped while I was tuning with the radio's own PTT."** The guard is only relaxed for this window's tune carrier and sweep. Use **Key tune carrier**, or turn the guard off in Settings while you tune.
- **"The main window's meters look different while this window is open."** They're on fast power and SWR readings only. Close the Antenna Tuning window and the normal meters come back.

The next chapter stays on the receive side: shaping the audio you hear with a software equalizer and silencing a tuning whistle with a notch, all without touching the radio.


# 9. RX Audio — Equalizer and Notch

*Shape the receive audio to your ears and silence a tuning whistle, all in software.*

> **In a nutshell** — Open **RX Audio EQ / Notch** from the **DECODE & KEYER** menu, pick your radio's USB audio as the input, and click **Start**. Three sliders — **Low**, **Mid**, **High** — let you shape the tone of what you hear, and the **Notch** removes a single annoying whistle. Turn on **Auto** and the notch finds the whistle for you. None of this touches the radio or goes on the air — it only changes the sound coming out of your computer.


## What This Window Is For

Sometimes a signal is perfectly readable but just unpleasant to listen to: too bassy, too tinny, or spoiled by a steady high-pitched tone (a 'heterodyne', the whistle you get when another carrier is near the one you're listening to). This window lets you fix that in software, using your computer, without reaching for the radio's own menus.

It does two jobs. First, a three-band **equalizer (EQ)** — a tone control that boosts or cuts the low, middle, and high parts of the sound, exactly like the bass and treble knobs on a stereo. Second, a **notch** — a very narrow filter that removes one single pitch, so a whistle vanishes while voices and code carry on untouched. The term **equalizer (EQ)** just means 'tone shaper'; you'll see 'EQ' used for it from here on.

> **This is separate from the radio's own filters.** — Your IC-7300, IC-7300MK2, or IC-705 already has its own noise reduction, noise blanker, and notch built in (reachable from the Radio Controls drawer on the main window). The RX Audio window does NOT replace or change those — it works on the audio *after* it reaches the computer. You can use one, the other, or both together, whatever sounds best.


## Receive-Only — It Never Transmits

Everything in this window happens on the receive side. It listens to the audio coming from the radio and plays a reshaped version out of your computer's speakers or headphones. It has no push-to-talk, it cannot key the radio, and it cannot change anything inside the radio. You can experiment with every control freely, even with the master **Receive-Only** switch turned on — the worst that can happen is the sound changes.


## Opening the Window

1. On the main window, click the **DECODE & KEYER** menu along the top.
2. Choose **RX Audio EQ / Notch**.
3. A window titled **RX Audio — EQ & Notch** opens. It stays open alongside the main dashboard, so your meters, waterfall, and controls remain visible.

![The RX Audio window: the Start/Stop/Flatten buttons and input picker across the top, the three tone sliders (Low, Mid, High) in the middle, and the Notch section with its on/Auto toggles and frequency box below](images/2025-rx-audio_01.png)


## Choosing the Radio's Audio as the Input

Before you start, tell the window where the radio's received audio is coming in. This is the same USB sound device the digital-mode decoders use — when the radio is connected by its single Universal Serial Bus (USB) cable, that cable carries the audio as well as the control signals.

1. Find the **Radio audio input** dropdown near the top.
2. If you have more than one input device, pick the one that is your radio's audio (its name usually includes the radio's name or 'USB Audio CODEC').
3. If you only have one input, you can leave it on **System default input** and it will work.
4. If the radio is connected in **Network** mode (the IC-7300MK2's Ethernet jack or the IC-705's Wi-Fi), there is no USB sound device: leave the input on the default, or pick **Radio over the network (Network mode)**. The radio's receive audio then comes over the network connection.

Then click **Start**. The status line at the bottom changes to say it is listening, and you should hear the radio's receive audio from your computer, now shaped by whatever the sliders and notch are set to. Click **Stop** to end the monitor.

> **You can only choose the input before Start.** — The input dropdown is locked while the monitor is running, so you can't accidentally yank the audio out from under it. Click **Stop**, change the input, then **Start** again if you need to switch devices.


## The Three Tone Sliders (Equalizer)

Three sliders shape the tone. Each one boosts (slide right, a positive number) or cuts (slide left, a negative number) one part of the sound, measured in **decibels (dB)** — the standard unit for 'how much louder or quieter'. The number to the right of each slider shows its current setting; 0 dB means that band is left flat (unchanged).

| Slider | What it affects | Turn it up to… | Turn it down to… |
| --- | --- | --- | --- |
| **Low** | The low end (around 300 Hz) — warmth and rumble. | add body to a thin, tinny voice. | cut rumble, hum, and low-frequency noise. |
| **Mid** | The midrange (around 1 kHz) — where speech and CW sit. | bring a weak voice or code tone forward. | push back a harsh or boxy midrange. |
| **High** | The high end (around 2.4 kHz) — crispness and hiss. | sharpen a muffled signal so words are clearer. | tame hiss and sharp static crashes. |

The sliders work live — you hear the change as you move them, with no clicks or dropouts. There's no right answer; adjust until the signal is comfortable to listen to. If you've wandered too far and want to start over, click **Flatten EQ** to set all three back to 0 dB.

> **A good starting point for tired ears.** — For a long listening session on voice, a small **Low** cut and a gentle **Mid** boost often makes speech clearer and less fatiguing. For CW (Morse), a narrow signal lives in the midrange — a **Mid** boost with the **High** pulled down can make the code tone stand out from hiss.


## The Notch: Killing a Whistle

A **notch** is a very narrow filter that removes a single pitch and leaves everything else alone. Its main use is a **heterodyne** — the steady whistle you hear when another signal's carrier lands close to the one you're listening to. The notch reaches in and silences just that one tone.

1. Turn on the **Notch on** button (it highlights when active).
2. If you want to set the pitch yourself, make sure **Auto** is off, then type or spin the **Frequency (Hz)** box to match the whistle's pitch until it disappears.
3. A yellow readout shows where the notch currently sits, e.g. 'Notch at 1000 Hz'.

Because the notch is narrow, it removes the whistle without obviously dulling a voice or losing readable code. If you can still hear a bit of the tone, nudge the frequency up or down a little until it drops away.


## Manual Notch Versus Auto

Finding a whistle's exact pitch by hand can be fiddly. The **Auto** button does it for you: while it's on, the window keeps measuring the loudest steady tone in the audio and parks the notch right on it. When a whistle appears, it is caught and removed automatically; the yellow readout updates to show where Auto put the notch (e.g. 'Auto-notch parked at 1480 Hz').

| Mode | When to use it | How to set it |
| --- | --- | --- |
| **Manual** | You know the whistle's pitch, or want the notch to stay exactly where you put it. | Turn **Auto** off and set the **Frequency (Hz)** box by hand. |
| **Auto** | A whistle comes and goes, or its pitch drifts, and you'd rather not chase it. | Turn **Notch on**, then turn **Auto** on — it finds and follows the loudest tone. |

> **Auto chases the loudest steady tone.** — Auto parks on whatever single tone is strongest. On a busy voice signal with no whistle, it may wander, so turn Auto off (or the notch off) when there's nothing to remove. It's at its best when there's one clear, annoying whistle to kill.


## Where the Sound Comes Out

The shaped audio plays out of your computer's normal default speakers or headphones — the same ones your computer uses for everything else. There's nothing to set for this; just make sure your computer's own volume is up and the right output is selected in your operating system. The radio's own speaker is independent: if you don't want to hear the radio twice, turn the radio's volume down and listen through the computer.


## How It Works Under the Hood

For the curious: the tone shaping and the notch are done with **digital signal processing (DSP)** — math applied to the audio samples as they stream through. Each tone band and the notch are 'biquad' filters built from the standard, widely-used audio-filter formulas, so they behave exactly like the tone and notch controls in professional audio gear. The whole chain runs on your computer, works the same on Windows, macOS, Linux, and the Raspberry Pi, and adds no measurable delay you'd notice in conversation.


## Tips

- **Start flat.** Click **Flatten EQ** and listen before you touch anything, so you know what you're changing from.
- **Small moves.** A few decibels is usually plenty — big boosts can bring up noise along with the signal.
- **Let Auto handle a drifting whistle.** If a heterodyne wanders in pitch, Auto follows it so you don't have to.
- **Use it with the radio's DSP, not instead of it.** The radio's noise reduction can quiet the background; this EQ then makes what's left pleasant to hear.
- **Headphones help.** Tone shaping and a notch are easiest to judge on headphones, where you hear detail the speaker blurs.


## Troubleshooting

- **"I clicked Start but hear nothing."** Check that the **Radio audio input** is set to the radio's USB audio, that your computer's output volume is up, and that the radio is actually receiving something. The status line reports if it couldn't open the audio device.
- **"Could not start' appears."** Another program may already be using the radio's audio input, or the device name changed. Close the other program (or pick the device again) and click Start.
- **"The notch isn't removing the whistle."** With **Auto** off, the **Frequency (Hz)** box must match the whistle's pitch — nudge it up and down until the tone drops. Or just turn **Auto** on and let it find the tone.
- **"Auto keeps jumping around."** There's no single strong whistle for it to lock onto, so it chases whatever is loudest. Turn **Auto** off (set the notch by hand) or turn the **Notch** off when there's nothing to remove.
- **"The audio sounds thin or boomy."** That's the EQ doing its job from a previous session — click **Flatten EQ** to reset all three sliders to 0 dB and start fresh.
- **"There's a slight echo."** You're hearing both the radio's own speaker and the computer. Turn the radio's volume down and listen through the computer only.
- **"It works but the input list is empty."** Your computer sees no audio input devices — check that the radio's USB cable is connected and its audio device is installed, then reopen the window.

The next chapter covers transmitting itself — push-to-talk, powering the radio on and off remotely, and the master Receive-Only switch that all of this safety depends on.


# 10. Transmitting Safely — PTT, Power, and Receive-Only

*Keying the transmitter, powering the radio on and off, and the master switch that blocks all transmit.*

> **In a nutshell** — The transmit row on the dashboard has a PTT indicator, a **Toggle PTT** button, **Power On** / **Power Off**, and the master **Receive-Only** switch. Receive-Only is your safety switch: turn it on and nothing in the program can key the radio, and a red **TRANSMIT INHIBITED — RECEIVE ONLY** banner appears. Leave it on whenever you just want to listen, or when another program is doing the transmitting.


## The Transmit Row

One panel on the dashboard gathers everything that can put you on the air, plus powering the radio. From left to right it has: a round **indicator lamp** with a **PTT:** label, the **Toggle PTT** button, **Power On**, **Power Off**, and the **Receive-Only** toggle. This chapter covers each, and the safety discipline that ties them together.

![The dashboard transmit row: the PTT indicator lamp and 'PTT:' label, then the Toggle PTT, Power On, Power Off buttons, and the Receive-Only toggle](images/2030-transmitting-safely_01.png)


## The PTT Indicator and Toggle PTT

**PTT** stands for **push-to-talk** — keying the transmitter so it goes on the air. The round lamp and the **PTT:** label show your current state at a glance: dark/again when receiving, lit when the transmitter is keyed.

The **Toggle PTT** button keys and unkeys the transmitter. Click it once to key (go to transmit); click again to unkey (return to receive). It is a toggle, not a hold-down button — so you are responsible for unkeying when you're done.

> **Toggle PTT puts a real signal on the air.** — This keys your actual transmitter. Make sure you are on a frequency and mode you intend, your antenna is connected, and you are ready to transmit before you click it. And remember it toggles — click it again to stop transmitting.

> **How IcomRigControl keys the radio.** — Keying is sent over the control link (the CI-V command the radio uses for transmit), so you do not need any extra wiring or a separate push-to-talk cable for the program to key the rig. Every transmit path in the program — PTT, the keyer, a beacon, the remote — keys this same way and obeys the Receive-Only switch below.


## The Master Receive-Only Switch

The **Receive-Only** toggle (also called TX-Inhibit) is the single most important safety control in the program. When it is **on**, the whole program is locked to receive — nothing can key the radio. You'll know it's on three ways: the button reads **RX ONLY (transmit blocked)**, a big red **TRANSMIT INHIBITED — RECEIVE ONLY** banner sits across the top of the dashboard, and the status bar shows transmit disabled. When it is off, the button reads **TX Inhibit: OFF** and normal transmitting is allowed.

1. To lock out all transmit: click the toggle so it reads **RX ONLY (transmit blocked)** and the red banner appears.
2. To allow transmitting again: click it so it reads **TX Inhibit: OFF** and the red banner disappears.

![The red 'TRANSMIT INHIBITED — RECEIVE ONLY' banner across the top of the dashboard, with the Receive-Only toggle reading 'RX ONLY (transmit blocked)'](images/2030-transmitting-safely_02.png)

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

![The Power On and Power Off buttons in the transmit row, with the tooltip explaining Power On wakes the radio from CI-V standby](images/2030-transmitting-safely_03.png)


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

The next chapter covers Memory Channels — reading, editing, and writing your radio's stored memory channels in bulk.


# 11. Memory Channels — The Bulk Editor

*Read your radio's stored channels onto the computer, edit them all at once, and write them back.*

> **In a nutshell** — Open the **Memory Channel Editor**, click **Read All Channels** to pull your radio's stored channels onto the computer, edit each channel's **RX (MHz)**, **Mode** and **Name** right in the table — plus **TX (MHz)** and tones for repeater/split channels — (and **Add Channel** for new ones), then click **Write All Channels** to send them back to the radio. Reading first is also a handy way to back up what's in your radio before you change anything. For emergency communications, you can also **Import an ICS-205** radio communications plan (CSV or fillable PDF) straight into the channel list — see 'Importing an ICS-205 plan' below.


## What Memory Channels Are

Your radio can store a list of **memory channels** — preset frequencies, each with a mode and a short name — so you can recall a favorite repeater, net frequency, or calling frequency without dialing it in. On the radio's own front panel, editing these one at a time is slow and fiddly. The Memory Channel Editor lets you work with the whole list at once, on a big screen, with a proper keyboard.

Each channel holds a **receive frequency**, a **mode**, and a **name** (a label like 'W1AW' or '2m Call'), plus — for repeater or split channels — a separate **transmit frequency** and **CTCSS tones**. The editor shows them in a table, one row per channel, and every cell is editable.


## Why Edit Them on the Computer

- **Speed** — type a dozen channels in the time it takes to thumb in one on the radio.
- **Clarity** — see all your channels together, spot duplicates, and keep them tidy.
- **Backup** — reading the channels onto the computer gives you a copy of what's in the radio before you change anything.
- **Bulk changes** — add a batch of net or contest frequencies at once, then write them all back together.


## Opening the Editor

On the dashboard, click **Open Memory Editor**. A window titled **Memory Channel Editor** opens. It has a row of buttons across the top, a progress line, the channel table in the middle, and a channel count at the bottom. It stays open alongside the dashboard.

![The Memory Channel Editor window: the Read All Channels / Write All Channels / Add Channel / Cancel buttons across the top, the progress line, and the channel table with Ch, Frequency (Hz), Mode, and Name columns](images/2040-memory-channels_01.png)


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
| Ch | The channel number (memory slot 1–99). | Type the slot number. It is filled in for you when you Read All Channels or Add Channel. |
| RX (MHz) | The channel's receive frequency. | Type it in megahertz — e.g. `146.520` — the same forgiving way as the dashboard frequency box. |
| TX (MHz) | The transmit frequency for a split or repeater channel. Blank means simplex (you transmit on the receive frequency). | Type it in megahertz, or leave it blank. An ICS-205 import fills it in for repeater channels. |
| Mode | The mode stored for that channel. | Pick it from the drop-down: LSB, USB, AM, CW, CW-R, RTTY, RTTY-R, FM, or DV. |
| RX Tone | CTCSS tone squelch on receive (FM repeaters). Usually None. | Pick a tone from the drop-down, or leave it on None. |
| TX Tone | The CTCSS (PL) tone sent on transmit to open an FM repeater. None for simplex or HF. | Pick a tone from the drop-down, or leave it on None. |
| Name | A short label for the channel. | Type a name — '2m Call', 'W1AW', 'TAC 2'. (The name is a label on the computer; it is not sent to the radio.) |
| ✕ | Removes the row. | Click the ✕ to drop a row from the list. This only changes the on-screen list — it does not erase anything on the radio. |

> **Frequencies are in megahertz here.** — Type frequencies the easy way — in megahertz, like `146.520` or `14.074` — exactly as in the dashboard frequency box. (A full hertz number like `146520000` also works, but megahertz is simpler.) Leave the **TX (MHz)** box blank for a simplex channel; the transmit frequency then equals the receive frequency.

The count at the very bottom shows how many channels are loaded — for example '**40 channels loaded**' — so you can see the list filled in after a read.


## Reading Your Radio's Channels

1. Click **Read All Channels**.
2. Watch the progress line as the channels transfer from the radio into the table. A radio with many memories takes a few moments.
3. When it finishes, the table is filled and the count shows how many channels loaded.

> **Read first — it's your backup.** — Always Read before you edit. It both fills the table with your real channels (so you edit the truth, not a blank slate) and gives you a copy of what the radio currently holds, in case you want to put it back.


## Editing a Channel

Once the table is filled, edit any channel right in place:

1. Edit the cell in place: type into the **RX (MHz)**, **TX (MHz)** or **Name** box, or pick from the **Mode**, **RX Tone** or **TX Tone** drop-down.
2. Frequencies are in megahertz, for example `146.520`. Leave **TX (MHz)** blank for a simplex channel.
3. Move to the next cell or channel and repeat. Your edits stay in the table until you write them back — the radio isn't changed yet.

> **Editing the table doesn't change the radio — yet.** — Changes you make in the table live only on the computer until you click **Write All Channels**. That means you can edit freely, review the whole list, and only commit when you're happy. It also means closing the window without writing discards your edits (but not the radio's actual memories, which are untouched until a write).


## Adding a Channel

1. Click **Add Channel**. A new blank row appears with the next channel number.
2. Fill in its **RX (MHz)** and **Mode** at least (add a **Name**, and **TX (MHz)** plus tones for a repeater). Frequencies are in megahertz.
3. Add as many as you like, then click **Write All Channels** to send them together. Blank rows are skipped, and if a frequency can't be read the editor tells you which row to fix instead of writing a half-set.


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

![The Memory Channel Editor after an ICS-205 import: the table filled with channels showing RX Freq, TX Freq (amber), Mode, and Tone (amber) columns, and the import-report panel beneath listing the count and any notes](images/2040-memory-channels_02.png)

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

The next chapter covers the station clock and the 10-minute FCC identification timer that keeps your operating legal.


# 12. The Station Clock & FCC 10-Minute ID Timer

*Local and UTC time, a one-click internet time check, and a reminder to identify your station.*

> **In a nutshell** — The top of the dashboard shows your **local day, date, and time** (green) and the **UTC** time (blue) on a small readable panel, with a **⟳** button to check your computer's clock against internet time. The **ID timer** toggle starts a 10-minute countdown; when it reaches zero, an orange banner reminds you to identify your station, and you click **Identified** to reset it. It helps you meet the FCC's requirement to identify at least every ten minutes.


## The Clock Row

Across the top of the dashboard, just below any warning banners, is the clock row. On the left it shows the time (local and UTC) with a time-check button; on the right it shows the identification timer and its on/off toggle. Both are always visible while you operate.

![The dashboard clock row: the green local day/date/time and blue UTC time together on their readable panel, the ⟳ time-check button and its status, and on the right the ID countdown and the 'ID timer' toggle](images/2050-clock-id-timer_01.png)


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

![The orange 'IDENTIFY YOUR STATION — 10-minute FCC ID is due' banner with the Identified button](images/2050-clock-id-timer_02.png)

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


# 13. The QSO Logger

*Recording every contact you make — the fields, automatic look-ups, contest mode, per-contact audio and transcripts, and exporting.*

> **In a nutshell** — Open the **QSO Logger**, type the other station's **Callsign** (click **Lookup** to auto-fill their name and grid), add the signal reports, and click **Log QSO**. The frequency, band, mode, and time are filled in from the radio automatically. Every contact is saved permanently on your computer; you can **Export ADIF**, **Import ADIF** (pull in a log from another program), or **Upload Log** to Logbook of the World anytime. A **Contest Mode** adds exchange fields and live scoring for nine built-in contests — Field Day, RTTY Roundup, 10-Meter, VHF, Winter Field Day, International DX, the Illinois QSO Party, CQ WW DX, and CQ WPX — with a **View official rules** link beside each. Your own state and section are set once in **Settings → My Station** and pre-filled for you.


## What the Logger Is

A **QSO** (the old telegraph code for 'I am in contact with…') is a two-way contact with another station. The **QSO Logger** is IcomRigControl's logbook: it records each contact with the callsign, time, frequency, band, mode, signal reports, and any extra details you add, and keeps a running, permanent list. From here you can also send your contacts on to Logbook of the World and export them to a standard file other programs can read.

The logger is tied to the live radio, so the things that change contact-to-contact — your frequency, band, mode, and the time — are captured for you; you only type what the computer can't know, like the other operator's callsign and the reports you exchanged.


## Your Log Is the Backup of Record

> **Every contact is saved locally, no matter what.** — IcomRigControl's own log is the reliable record of every QSO, kept on your computer independently of Ham Radio Deluxe, Logbook of the World, N1MM, or any other program. If one of those is closed, missing, or unreachable, your contact is still logged here — nothing is ever lost because an external program wasn't available. Uploading to LoTW and writing to HRD are one-way bonuses layered on top of this local log; they are never something the log depends on.


## Opening the Logger

On the dashboard, click the **QSO Logger** button. A window titled **QSO Logger** opens. It stays open alongside the dashboard, so you can watch your meters and the waterfall while you log. It has three parts, top to bottom: the **entry form** (where you enter a contact), the **logged-contacts table** (everything you've logged this session), and a **count** of how many you've logged.

![The QSO Logger window: the entry form at the top (Callsign, Lookup, RST fields, Name, Grid, State, Notes, Log QSO), the Logbook of the World buttons, and the logged-contacts table below](images/3010-qso-logger_01.png)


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


## Your Running Rate (the Contest Rate Meter)

When **Contest Mode** is on, a gold line appears just above the Export Cabrillo panel showing how fast you are working stations — your at-a-glance scoreboard during a contest. Watch it climb when the band is hot, and notice when it sags so you know to change bands or call CQ harder. It stays hidden until you log your first contact, and it only shows in Contest Mode.

The line reads something like `Rate: 120/hr (last 10 min) · 14 last hour · 95/hr avg · best hour 52 · 318 total`. Here is what each part means:

| Part of the line | What it means |
| --- | --- |
| **120/hr (last 10 min)** | Your rate right now: the contacts you made in the last ten minutes, multiplied by six to give an 'if you keep this up' contacts-per-hour figure. This is the number that reacts fastest when a run gets going. |
| **14 last hour** | How many contacts you actually logged in the last sixty minutes. |
| **95/hr avg** | Your average rate for the whole session so far — total contacts divided by how long you've been going. A steadier number than the 10-minute rate. |
| **best hour 52** | The most contacts you managed in any single sixty-minute stretch this session — a personal best to beat. |
| **318 total** | Every contact in the log this session. |

The line refreshes every time you log a contact, import an ADIF file, or switch Contest Mode on. There is nothing to set up — it is always there while you're in Contest Mode.


## Exporting a Cabrillo File (Contest Submission)

**Cabrillo** is the plain-text log format almost every contest sponsor asks you to send in: one file with your station details at the top and then one line per contact. When the contest is over, IcomRigControl writes this file for you from the contacts already in your log — you then upload or email it to the sponsor.

To make one, turn on **Contest Mode**, choose the contest from the dropdown, and open the **Export Cabrillo (contest submission)** section (click its title to expand it). Fill in the three boxes below, then click **Export Cabrillo**.

| Field / button | What it is | What to do |
| --- | --- | --- |
| **Contest id** | The identifier the sponsor expects on the file's `CONTEST:` line — for example `ARRL-10` or `CQ-WW-CW`. | It's filled in for you. If a small orange **⚠ confirm this id** appears beside it, the program isn't certain the id is right — check the contest's official rules and correct the box before you submit. |
| **Operator** | Whether you operated alone or with a team. | Pick **SINGLE-OP**, **MULTI-OP**, or **CHECKLOG**. |
| **Power** | Your transmit power category. | Pick **HIGH**, **LOW**, or **QRP** (QRP means five watts or less). |
| **Export Cabrillo** | Writes the file. | Click it. A blue status line tells you how many contacts were written and the file name. |

> **Where the file goes, and what's in it.** — The file is a standard **Cabrillo version 3** `.log`, saved to **Documents\IcomRigControl\Logs\** and named `cabrillo_<id>_<date>_<time>.log`. Your **callsign**, **grid**, and **section** come from **Settings → My Station**, so set your callsign there first (if it's blank, Export Cabrillo will remind you). A **CLAIMED-SCORE** line is added only when this contest's score is honestly points × multipliers and both can be worked out — for other contests the line is left off rather than guessed. **Contest ids are set by each sponsor, not by the Cabrillo standard**, which is why the program asks you to confirm the id rather than inventing one.

The file is finished and ready — IcomRigControl doesn't send it for you. Submit it the way the sponsor asks: usually a web upload page or an email address listed in the contest rules.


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
| Name | The other operator's name, plus a ♪ play button when the contact has saved audio, and a 📝 button when that audio has been transcribed to text (see below). |


## Per-Contact Audio (the ♪ Button)

If you were monitoring with the Band DVR when you logged a contact, IcomRigControl automatically saves a short recording of that QSO's audio and attaches it to the log row. Those rows show a **♪** button in the Name column; click it to play the contact back — useful for confirming a call you weren't sure of, or just reliving a nice QSO.

> **Audio comes from the Band DVR.** — Per-contact audio is captured only while the Band DVR is monitoring (see the Band DVR chapter). If you weren't monitoring, the contact simply logs with no ♪ button — the log entry itself is never affected. Saving the audio can never block or delay logging the contact.


## Per-Contact Transcripts (the 📝 Button)

A few seconds after a contact with saved audio is logged, IcomRigControl **transcribes that clip to text** in the background, entirely on your own computer (offline — nothing is uploaded). When the transcript is ready, a **📝** button appears on the row, right after the ♪ button. Click it to open the transcript in your text editor, or hover over it to read the text in a tooltip. The transcript is also saved as a plain `.txt` file next to the audio clip, and both show up in the Band DVR's recordings manager where you can open or delete them.

> **Transcripts are a quick reminder, not a precise record.** — The offline speech-to-text engine is good but not perfect — it can mis-hear callsigns, numbers, and words on weak or noisy audio, and it is tuned for English. Use the 📝 transcript as a fast written reminder of what was said, and play the ♪ audio clip itself when the exact words matter. The first transcript downloads a one-time ~140 MB language model (an internet connection is needed just that once); after that it runs offline. Like the audio, a transcript can never block or delay logging the contact.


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
- **"No 📝 button on my contacts."** The transcript comes from the saved audio, so there has to be a ♪ clip first (the Band DVR must be monitoring). The button appears a few seconds after logging, once transcription finishes; the very first time, the engine downloads its ~140 MB language model, which needs an internet connection once. A clip with no clear speech may produce no transcript.
- **"The LoTW column shows no check marks."** You must set up LoTW/TQSL, Upload your log, then Check Confirmations — and the other station must also have uploaded. See the LoTW chapter.
- **"Will closing the program lose my log?"** No. Every contact is written to your permanent local log as you log it; the 'this session' count just resets to zero next time you open the window.
- **"The rate line isn't showing."** It only appears when **Contest Mode** is on and you've logged at least one contact. Log a contact and it will appear.
- **"Export Cabrillo says to set my callsign."** A Cabrillo file must carry your callsign. Open **Settings → My Station**, type your callsign, and try again.
- **"There's an orange ⚠ confirm this id next to the Contest id."** The program didn't have a verified id for this contest. Look up the contest's official rules, find the exact `CONTEST:` id they want, and type it into the **Contest id** box before submitting.
- **"My Cabrillo file has no CLAIMED-SCORE line."** That's normal. The line is added only when the contest's score is a clean points × multipliers; for other contests it's deliberately left out so nothing is guessed.

The next chapter covers setting up callsign look-ups — Callook, HamQTH, and QRZ — so the Lookup button can fill in names and grids for you.


# 14. Callsign Lookup

*Filling in a station's name, grid, and location automatically from an online directory.*

> **In a nutshell** — Callsign lookup fills in the other operator's **name** and **grid square** for you when you log a contact, by querying an online directory. In **Settings → Callsign Lookup**, pick a **Lookup Source** — **Callook** (free, US, no account), **HamQTH** (free worldwide, free account), or **QRZ.com** (worldwide, needs a paid subscription) — and enter the username/password for the one you chose. Then the **Lookup** button in the QSO Logger does the rest. It's purely a convenience; if it's off or a call isn't found, you just type the details yourself.


## What Callsign Lookup Does

When you work a station, their name, location, and grid square aren't something the radio can tell you — traditionally you'd ask on the air or look them up by hand. Callsign lookup automates that: IcomRigControl asks an online **callsign directory** for the details behind a callsign and drops them straight into your log entry. It saves typing, reduces mistakes, and means your log carries the grid square that awards like VUCC and the grid maps rely on.

You choose which directory it uses. Three are built in, differing in cost, coverage, and whether they need an account — the rest of this chapter walks through each and how to set it up.


## Where You Use It

Lookup lives in the **QSO Logger** (its own chapter covers the full logging workflow). Next to the **Callsign** box there is a **Lookup** button and a small status line. You type a callsign, click **Lookup**, and the result fills the logger's **Name** and **Grid** fields; the status line beside the button reports what happened ('found', 'not found', and so on).

![The QSO Logger's Callsign box with the Lookup button beside it and the lookup status line, with Name and Grid filled in after a successful lookup](images/3020-callsign-lookup_01.png)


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

The next chapter covers the Awards window — tracking your DXCC entities, grid squares, and Worked All States progress.


# 15. Awards Tracking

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

![The Awards window: three tiles (DXCC entities, US states, grid squares) across the top, the DXCC and WAS goal lines below, a Refresh button, and the worked-entities list](images/3030-awards_01.png)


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

The next chapter covers the Grid Map — a world map of every grid square you've worked, and your progress toward VUCC.


# 16. Grid Map (VUCC)

*A world map of every Maidenhead grid square you've worked — your grid coverage, and progress toward VUCC, at a glance.*

> **In a nutshell** — Open **Logging → Grid Map (VUCC)** to see every Maidenhead grid square you've worked drawn as a green box on a world map, with your own station marked as a red diamond. The boxes come straight from your log (this app's, plus Ham Radio Deluxe if the bridge is on). A line at the top counts your unique grids and compares it to the **100-grid VUCC milestone**. Click **Refresh** after logging to redraw. It only reads your log — it never touches the radio.


## What the Grid Map Is

The Grid Map is a picture of where you've been on the air. Amateur radio divides the whole world into a tidy lattice of boxes called grid squares, and this window fills in — in green — every box you've made a contact in. Over time the green spreads outward from your home location, and the map becomes a satisfying, at-a-glance record of your station's reach: which parts of the world you've worked, and the empty regions you haven't reached yet.

It is the visual companion to the **grid squares** tile in the Awards window. Awards gives you the number; the Grid Map shows you the shape of it on a globe. Like Awards, it is purely a read-out of your log — it does not tune, transmit, or change anything on the radio.


## Grid Squares and VUCC, in Plain Words

A **grid square** comes from the **Maidenhead Locator System**, the standard way hams describe where they are with a short code like `FN31` or `EM79`. The world is split into boxes that are **2 degrees of longitude wide and 1 degree of latitude tall** — roughly 100 by 70 miles at mid-latitudes. The four-character code names one box. (You'll also see six-character codes like `FN31pr` that pinpoint a smaller spot inside the box; the map uses the four-character box.)

**VUCC** stands for the **VHF/UHF Century Club**, an award from the American Radio Relay League (ARRL) earned by confirming contacts in a set number of different grid squares on a single band. On the 6-meter and 2-meter bands the target is **100 grids**; on 70 centimeters and higher bands it's 50. It is the VHF and UHF world's answer to DXCC — instead of chasing countries, you chase grid squares. This map is built around that pursuit, which is why the 100-grid mark is the headline milestone.

> **A working view, not an official tally.** — VUCC is counted per band and needs confirmed contacts (through Logbook of the World or paper QSLs). This map counts the unique grids in your log across all bands, worked (not necessarily confirmed). So treat the number as an excellent running guide to your progress — the official award still comes from the ARRL once your contacts are confirmed.


## Opening the Grid Map

In the menu bar at the top of the main window, click **Logging**, then **Grid Map (VUCC)**. A window titled **Worked Grid Squares (VUCC)** opens. At the top is the title, a gold VUCC progress line, a small legend, and a **Refresh** button. Below that, filling most of the window, is the world map. A status line sits under the map, and a **"What this map shows"** panel at the very bottom explains it in plain language right where you're looking.

![The Grid Map window: the VUCC progress line and legend across the top, the world map filling the middle with green worked-grid boxes and a red diamond at the operator's location, and the status line below](images/3035-grid-map_01.png)


## What's on the Map

The map is a flat (equirectangular) map of the world — the same base map used by the satellite tracker and the beacon map elsewhere in the program, with a dark ocean, faint latitude/longitude lines, and the coastlines of the continents. On top of that backdrop you'll see:

| On the map | What it means |
| --- | --- |
| A green box | A grid square you've worked. Each box is exactly 2° of longitude by 1° of latitude, drawn where that grid square actually sits on the globe. |
| A cluster of green boxes | A region you've worked heavily — often your own continent, or a direction your antenna favors. |
| A red diamond | Your own station, placed from the latitude and longitude in Settings (the same position the APRS and map features use). |
| Faint grey lines | A 30° reference graticule (lines of latitude and longitude) to help you judge where things are. |


## The Count and the VUCC Line

The gold line near the top is your progress in words. While you're working toward the milestone it reads like **'63 / 100 grid squares toward VUCC (37 to go)'**, and once you pass a hundred it becomes **'128 grid squares — past the 100-grid VUCC milestone! 🎉'**. The '(N to go)' is your shopping list: exactly how many more unique grids you need to reach the headline mark.

The status line beneath the map tells you how many squares were actually plotted and which logs they came from — for example **'128 grid squares plotted (this app + 1,100 from HRD).'** If the HRD bridge is off, it says so and reminds you that you can enable it to fold in your HRD history.


## Where the Squares Come From

The map reads grid squares straight from your logged contacts. Two sources feed it, exactly as the Awards window does:

- **IcomRigControl's own log** — every contact you've logged in this program that has a grid square recorded.
- **Ham Radio Deluxe (HRD)** — your HRD logbook history too, **if** you've turned on the HRD bridge in Settings.

> **Your own log always counts; HRD is a bonus.** — IcomRigControl's own log is always read. Turning on HRD simply folds in your HRD history on top. If HRD is off, unavailable, or its database can't be read, the map still draws — it just shows the squares from this app's log only.


## How a Contact Puts a Square on the Map

A contact draws a box **only if it has a grid square logged**. The program works out the box from whatever grid is in the contact's **Grid** field — a four- or six-character Maidenhead locator. If a contact has no grid recorded, it simply doesn't appear on this map (though it still counts for DXCC, which comes from the callsign).

> **Log the grid to see the box.** — Let callsign lookup fill in the Grid field when you log, or type it in yourself. Grid squares are part of the exchange in most digital modes (FT8 sends them automatically) and many VHF/UHF contacts, so if you operate those, your map will fill in on its own as you log.


## Including Your HRD History

If most of your contacts live in Ham Radio Deluxe, turn on the **HRD bridge** so the map draws those grids too. In **Settings → Ham Radio Deluxe**, switch the HRD Bridge toggle on and point it at your HRD logbook file (the Installation Guide's HRD chapter walks through it step by step). Then click **Refresh** here, and your whole operating history appears on the map, not just the contacts you've made in this program.


## Refreshing

The **Refresh** button re-reads your log(s) and redraws every box. Click it after logging new contacts, or after turning on the HRD bridge, to bring the map and the VUCC line up to date. The window also loads your history automatically when it opens, so most of the time it's already current.


## Reading the Map

Watch for the shape, not just the count. A tight cluster of green around your home shows your reliable local and regional coverage. Green reaching across an ocean shows a band opening you caught or a path your antenna favors. Big empty regions are your to-do list — a direction to point an antenna, a band to try, or a part of the world to listen for during the next opening. Because the map grows as you log, it turns the abstract 'grids worked' number into a goal you can actually see filling in.

> **Pair it with the band tools.** — Before a VHF contest or a 6-meter opening, glance at the map to see which nearby grids you're still missing, then use the DX cluster and the waterfall to hunt them. On HF, the same map doubles as a fun picture of your worldwide reach.


## This Map Versus a Live Decode Map

If you also run FT8 with WSJT-X, you may use a companion program like **GridTracker** that paints a live map of stations being decoded right now. The two maps answer different questions and work well side by side: GridTracker shows **what's on the air this minute**, drawn from WSJT-X's live decodes; this Grid Map shows **what you've already worked**, drawn from your own log. One helps you spot a new grid calling; the other shows you whether you still need it.


## Troubleshooting

- **"The map is empty / almost empty."** You may not have grid squares logged yet. Grids only draw if a contact has a grid recorded — log the **Grid** field (callsign lookup fills it in), and for your older history turn on the **HRD bridge** and click **Refresh**.
- **"My old contacts aren't shown."** They're probably in HRD, not this app's log. Enable the **HRD bridge** (Settings → Ham Radio Deluxe) and **Refresh**; the status line will then show the HRD count.
- **"There's no red diamond for my station."** Your location isn't set. Enter your latitude and longitude in **Settings** (the same position APRS uses); then reopen the map.
- **"I just logged a contact with a grid but it's not on the map."** Click **Refresh** to redraw from the current log.
- **"A box looks like it's in the wrong place."** Grid boxes are drawn from the Maidenhead code in the log. If a contact has a mistyped grid, its box will land where that code points — correct the grid in the log and Refresh.
- **"My worked grids here are more than my confirmed VUCC total."** That's normal: this map counts what you've **worked** from your log, while VUCC needs **confirmed** contacts on a single band. Use this map to see what you've worked; use LoTW and the ARRL for the official count.

The next chapter covers Logbook Analytics — statistics and charts drawn from your own contact log.


# 17. Logbook Analytics

*A dashboard of totals and simple charts drawn from your own station log.*

> **In a nutshell** — Click **Analytics** in the **LOGGING** menu to see your logbook as numbers and simple charts — a row of stat tiles (total contacts, countries, states, grids, unique calls), an **Operating records** panel, then bar charts for **QSOs by year**, **Active hours (UTC)**, **QSOs by day of week**, **QSOs by month**, **Bands**, **Modes**, **DXCC entities over time (cumulative)**, and **Top entities**. Everything is figured from this app's own log (including any ADIF you have imported), so no radio needs to be connected. Click **Refresh** after logging new contacts to update every number.


## What Logbook Analytics Is

A **QSO** (a logged two-way contact) is the basic unit of your station log. Over months and years you build up hundreds or thousands of them. Logbook Analytics reads that pile of contacts and turns it into an at-a-glance picture: how many contacts you have made, how many countries and states and grid squares, when during the day you are busiest, which bands and modes you favor, and how your country count has climbed over the years.

It is a read-only dashboard — it only looks at your log and draws pictures. It never changes a contact, never touches the radio, and needs no radio connected. You can open it any time, on any computer that has your log, just to enjoy the view or to decide where to point your antenna next.


## Where The Numbers Come From (An Honest Word On Scope)

Everything on this screen is computed from **IcomRigControl's own QSO log** — the local, plain-text log this program keeps as your backup of record. That log carries the date, time, band, and mode of every contact, which is exactly what the time-of-day, day-of-week, per-month, and per-year charts need, so those charts are accurate and complete for contacts logged here.

> **Use another logging program? Import its ADIF and it counts here too.** — Analytics counts the contacts in **this app's log** — and that log includes anything you have **imported from an ADIF file**. **ADIF** stands for **Amateur Data Interchange Format (the standard file every logging program can export)**. So if your history lives in another logger — **Ham Radio Deluxe (HRD)**, Log4OM, DXKeeper, N1MM, or any other — export it to an ADIF file and import it here (see the QSO Logger chapter), and every one of those contacts is folded into these totals and charts, complete with its date, time, band, and mode. There is no need for separate per-program support: ADIF is the one universal bridge, and it carries the timestamps the time charts need. One narrower note: the **Awards** window can *also* read your HRD history directly, but that direct read gives only callsign, band, and entity — not times — so for the day-of-week, month, and hour charts, importing the ADIF is the way to include a contact.

> **There is no world map here.** — In keeping with the rest of the program, Analytics shows **no map** of where you have worked. The **Top entities** chart — a plain list of the countries you have worked the most, with a count — stands in for a world heatmap. It tells you the same thing a colored map would, without the extra weight.


## Opening The Window

On the main dashboard, find the menu bar across the top. In the **LOGGING** menu, click **Analytics**. A window titled **Logbook Analytics** opens. You do not need to be connected to a radio.

![The Logbook Analytics window: the Logbook Analytics header with a one-line summary and date range, a Refresh button, a row of stat tiles (QSOs, entities, states, grids, calls), the yellow busiest-hour line, the Operating records panel, and the stacked bar charts for QSOs by year, Active hours (UTC), QSOs by day of week (UTC), QSOs by month (UTC), Bands, Modes, DXCC entities over time (cumulative), and Top entities.](images/3040-analytics_01.png)


## The Header And Date Range

At the very top the window repeats its name, **Logbook Analytics**, and shows a one-line **summary** just below it. When you have contacts, the summary reads like "1,234 QSOs from this app's log." When the log is empty it instead says "No QSOs in this app's log yet. Log a contact (or import an ADIF) and come back."

Under the summary is the **date range** of your log — the date of your first logged contact and your most recent one, shown as "2021-03-05 → 2026-12-06" (year-month-day, oldest on the left). If you have no contacts yet, this line reads "no contacts yet" instead.


## The Stat Tiles

Across the top of the scrolling area is a row of five **stat tiles** — a big green number with a small gray label underneath each. They are your headline totals, read left to right.

| Tile label | What it counts |
| --- | --- |
| QSOs | The total number of contacts in this app's log — every logged two-way contact, counted once each. |
| entities | The number of distinct DXCC entities (see below) you have worked — roughly, how many different countries. |
| states | The number of distinct U.S. states you have worked, for the Worked All States (WAS) award. |
| grids | The number of distinct Maidenhead grid squares you have worked (a grid square is a lettered-and-numbered patch of the map, like EM79). |
| calls | The number of unique callsigns in your log — distinct stations worked, no matter how many times each. |

**DXCC** stands for **DX Century Club (the ARRL award for working 100 different countries, or "entities")**. In ham radio an "entity" is close to but not exactly a country — some islands and territories count on their own. The **entities** tile tells you how many you have worked so far; the **Awards** window tracks your progress toward the 100 you need for the basic DXCC certificate.

> **Totals count distinct things, not repeats.** — Each tile counts **distinct** values. Working the same friend's station five times adds five to **QSOs** but only one to **calls**. Working ten different stations in Japan adds ten to **QSOs** but only one to **entities**. That is what makes the smaller tiles meaningful — they measure variety, not just volume.


## The Busiest-Hour Line

Just below the tiles is a single yellow line naming your **busiest hour** — the hour of the day in which you have logged the most contacts. It is shown in two clocks at once, for example "Busiest hour: 01:00 UTC (20:00 local) — 312 QSOs." **UTC** stands for **Coordinated Universal Time (the single world clock hams use so everyone logs the same time no matter their time zone)**; the program also converts it to your computer's own local time, in parentheses, so you do not have to do the math. If your log is empty, this line does not appear.


## Operating Records

Below the busiest-hour line is a small dark **Operating records** panel — a single plain-language line that sums up your operating rhythm. It appears only when you have at least one contact. It reads like this: "Active on 486 days · 3.2 QSOs per active day · best day 2024-06-29 with 57 · longest streak 14 days in a row." Each phrase is described in the table below.

| Phrase | What it means |
| --- | --- |
| Active on N days | The number of distinct calendar dates (in UTC) on which you logged at least one contact. A day you worked thirty stations and a day you worked one each count as one active day. |
| N QSOs per active day | Your average contacts on the days you actually operated — total contacts divided by active days. It ignores the days you were off the air, so it answers "when I do get on, how much do I work?" rather than a misleadingly small all-days average. |
| best day YYYY-MM-DD with N | The single UTC calendar date on which you logged the most contacts, and how many. Ties go to the earliest such date. This is usually a contest day or a special activation. |
| longest streak N days in a row | The longest run of consecutive calendar days (UTC) on which you logged at least one contact. A single day with no contact breaks the streak and starts the count over. |

> **Records are in UTC, like the rest of Analytics.** — "Day," "best day," and "streak" are all counted by the **UTC** calendar date, not your local date. If you often operate late in the evening local time, a single session can straddle two UTC dates — that is normal and matches how each contact is stored and logged.


## QSOs By Year

The first bar chart, titled **QSOs by year**, has one horizontal bar per calendar year. Each row shows the year on the left, a green bar in the middle whose length is proportional to that year's contact count, and the exact count on the right. The busiest year has the longest bar; the others are scaled against it.

> **Quiet years still show up.** — If you made no contacts in a year that falls between two active years, that year still appears as an empty (or near-empty) bar rather than being skipped. That keeps the timeline honest — you see the gap instead of the chart quietly closing it up.


## Active Hours (UTC)

The chart titled **Active hours (UTC)** is different from the others: it is **24 small vertical bars**, one for each hour of the day from 00 to 23, drawn left to right inside a dark panel. The taller a bar, the more contacts you have logged in that hour of the day. It paints a quick picture of when you tend to be on the air — a tall clump in the evening, say, or a scattering around a contest weekend.

The hours are in **UTC**, not your local time, because that is how contacts are logged. Hover your mouse over any bar to see the exact count for that hour as a small tooltip. The little number under each bar is the hour label (00 through 23).


## When You Operate (Day Of Week And Month)

Two more small vertical-bar charts, drawn the same way as Active hours, show the rhythm of your operating across the week and across the year. Like the hour chart, the taller the bar, the more contacts, and hovering a bar shows its exact count.

| Chart | What it shows |
| --- | --- |
| QSOs by day of week (UTC) | Seven bars, Sunday through Saturday, labeled Sun…Sat. It shows which days of the week you are most active — a tall Saturday and Sunday is the classic weekend-operator pattern. |
| QSOs by month (UTC) | Twelve bars, January through December, labeled Jan…Dec. It shows your seasonal pattern — for example a summer dip, or spikes in the months that hold the big contests you enter. |

Both charts are grouped by the **UTC** day and month of each contact, the same clock the rest of Analytics uses. They are a quick way to see habits you might not notice contact by contact — that you rarely get on midweek, say, or that one month of the year carries most of your activity.


## Bands And Modes

Two more horizontal bar charts break your contacts down by **band** and by **mode**, each sorted with the most-used at the top. They have the same shape as QSOs-by-year: a label on the left, a proportional green bar, and the exact count on the right.

| Chart | What it shows |
| --- | --- |
| Bands | How many contacts you made on each amateur band — for example 20M, 40M, 15M — most-used band first. Good for seeing which band is carrying your activity. |
| Modes | How many contacts in each operating mode — for example SSB, CW, FT8 — most-used mode first. Good for seeing whether you are mostly a voice, Morse, or digital operator. |


## DXCC Entities Over Time

The chart titled **DXCC entities over time (cumulative)** shows your country count climbing year by year. Unlike QSOs-by-year, which resets each year, this is a **running total**: each year's bar is how many distinct entities you had worked by the end of that year, so the bars only ever grow or hold steady. These bars are drawn in yellow to set them apart from the plain per-year counts.

This is the chart to watch if you are chasing DXCC. A steep climb means you are picking up new countries quickly; a flattening line means you are mostly working places you have already logged — a nudge to go hunting for something new.


## Top Entities

The last chart, **Top entities**, lists the countries (DXCC entities) you have worked the most, longest bar first, drawn in pink. The entity name is on the left (trimmed with an ellipsis if it is very long), a proportional bar in the middle, and the contact count on the right. It usually starts with your own country near the top, followed by whichever DX you work most often. This plain ranked list is the program's stand-in for a world map — it answers "where do most of my contacts come from?" at a glance.


## The Refresh Button

Near the top of the window, under the date range, is a single **Refresh** button. The dashboard is figured once when the window opens. If you log new contacts (or import an ADIF file) while the window is still open, those new contacts are not reflected until you ask for a fresh pass.

1. Log one or more new contacts in the QSO Logger (or import an ADIF file).
2. Switch back to the Logbook Analytics window.
3. Click **Refresh**. Every tile, the busiest-hour line, and all the charts recompute from the current log and redraw.

> **Nothing here changes your log.** — Refresh only re-reads and re-draws. It never writes to, edits, or deletes anything in your log. You can click it as often as you like with no risk.


## How To Read It All Together

The tiles tell you the size and variety of your station's history; the Operating-records panel, the busiest-hour line, and the hour/day-of-week/month charts tell you *when* you operate; Bands and Modes tell you *how*; and the two DXCC charts tell you *how far you have reached* and *where your contacts come from*. Taken together they turn a long list of contacts into a short, honest story about your operating — useful for award planning, for spotting a band you have been neglecting, or just for the satisfaction of watching the numbers grow.

> **Keep logging here to keep this honest.** — Because Analytics counts only this app's log, the more faithfully you log (or import) contacts into IcomRigControl, the truer this picture becomes. If most of your operating is logged only elsewhere, these charts will under-count you — see the QSO Logger chapter for logging and ADIF import, and the Awards chapter for award tracking that also reads your HRD history.


## Troubleshooting

- **"Every tile reads zero and the charts are empty."** Your log has no contacts yet (or none in this app's log). Log a contact in the QSO Logger, or import an ADIF file, then click **Refresh**. The summary line will also tell you the log is empty.
- **"I just logged a contact but the numbers didn't change."** The window figures once when it opens. Click **Refresh** to recompute from the current log.
- **"My DXCC count looks low compared to Ham Radio Deluxe (or another logger)."** Analytics counts this app's own log, which includes anything you have imported from an ADIF file. Export your history from the other program to ADIF and import it here (QSO Logger chapter), then click **Refresh**, and it will all be counted — with full dates and times.
- **"The Operating records panel is missing."** It only appears once you have at least one contact. If your log is empty, log or import a contact and click **Refresh**.
- **"My longest streak looks shorter than I expected."** The streak counts **consecutive** UTC calendar days with at least one contact; a single blank day resets it. Also remember the day is UTC, so a late-evening local session may fall on the next UTC date.
- **"The busiest-hour line shows an hour I wasn't on the air."** It is in UTC, not local time. The parentheses give the same moment in your computer's local time — check that instead.
- **"A year I didn't operate still has a bar in QSOs by year."** That is on purpose — empty in-between years are shown as (near-)empty bars so the timeline doesn't hide gaps.
- **"The band or mode labels look wrong or lumped together."** Analytics reports exactly what is stored in each contact's band and mode fields; fix a mislabeled contact in the QSO Logger, then **Refresh**.
- **"There's no map of where I've worked."** By design — the **Top entities** chart is the stand-in for a world map, the same no-in-app-map approach used elsewhere in the program.

See the QSO Logger chapter for how contacts get into the log, and the Awards chapter for DXCC, Worked All States, and grid-square award tracking that also draws on your Ham Radio Deluxe history.


# 18. Logbook of the World (LoTW)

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

![The QSO Logger's Logbook of the World section: the Upload Log and Check Confirmations buttons with the LoTW status line, and the LoTW column in the contacts table](images/3050-lotw_01.png)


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

LoTW confirmations are what the awarding body counts toward DXCC, WAS, and the rest. The Awards window (an earlier chapter in this part) shows your *worked* totals from your log; LoTW is how those worked contacts become *confirmed* and therefore credited. The two work together: the Awards window tells you what you've worked and still need; LoTW turns the worked ones into confirmed credit.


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


# 19. Ham Radio Deluxe, N1MM & WSJT-X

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

That covers Ham Radio Deluxe, N1MM+, and WSJT-X. The next chapter is for anyone who does not run Ham Radio Deluxe — it shows the other logging programs that work with IcomRigControl, on every operating system, through two open standards.


# 20. Using Other Logging Programs

*You don't have to use Ham Radio Deluxe — IcomRigControl works with almost any logger, on any operating system, through two open standards.*

> **In a nutshell** — IcomRigControl is not tied to any one logbook program. Every logger can read its contacts through a standard file format called **ADIF**, and almost every logger can use IcomRigControl **as its radio** over the **Rig Server** (the Hamlib network standard). So whether someone runs **Log4OM** on Windows, **CQRLOG** on a Raspberry Pi, **MacLoggerDX** on a Mac, or a web logger like **Cloudlog**, it works — no Ham Radio Deluxe required. And IcomRigControl always keeps its own complete log no matter what.


## The Short Version

Some operators don't use Ham Radio Deluxe and want to know whether IcomRigControl fits their logbook. It does. This chapter explains, in plain language, how IcomRigControl works with other logging programs, which popular ones are worth looking at, and how to connect them. The good news up front: you don't need any special bridge for most of them — two open standards already do the job, and they work on Windows, macOS, Linux, and the Raspberry Pi.


## Ham Radio Deluxe Is Still Fully Supported

Nothing here replaces Ham Radio Deluxe. If you use **HRD** as your logger, keep using it — the built-in HRD bridge still reads your HRD logbook for Awards and the Grid Map exactly as before, and that is unchanged. This chapter is simply for people who **don't** run HRD (it is a Windows-only commercial product) and want to know what else works. Think of it as adding choices, not taking anything away.

> **HRD stays the author's own logger.** — IcomRigControl's author uses Ham Radio Deluxe day to day, so the HRD bridge is a first-class, maintained feature. The options below sit alongside it for everyone else.


## You Always Have IcomRigControl's Own Log

Before anything else, remember this: IcomRigControl keeps its **own** complete log of every contact, in a plain, standard file, no matter which other program you do or don't use. This is the program's backup-of-record design — your contacts are safe here even if an outside logger is closed, crashed, or was never set up. So "using another logger" never means trusting your only copy to that other program; it means getting your contacts **into** it, on top of the copy you already have.


## The Two Ways Any Logger Connects

There are two separate things a logger might do with IcomRigControl, and it helps to keep them apart:

- **Hold your contacts** — the logbook of record, where your QSOs live. This is handled by **ADIF** (a file format every logger reads).
- **Control the radio** — read the frequency, set the mode, key the transmitter. This is handled by the **Rig Server** (the Hamlib network standard), so the logger drives the same radio IcomRigControl is connected to.

A program might do one, the other, or both. Understanding which one you need makes setup obvious.


## Way 1: ADIF — Move Your Contacts Anywhere

**ADIF** (the **Amateur Data Interchange Format**) is the universal file format for ham-radio contacts — a plain text file, usually ending in `.adi`, that every logging program on the market can import and export. IcomRigControl writes your log in ADIF automatically, so getting your contacts into another logger is as simple as exporting an ADIF file here and importing it there.

Because ADIF is universal, this path works with **every** logger ever made — the ones listed later in this chapter and any others. It is the single most portable thing about your log: your contacts are never locked into one program.

> **Where your ADIF log lives.** — IcomRigControl saves your log as ADIF files in your Documents folder, under IcomRigControl\Logs. You can import those straight into any other logger, or set that logger to import new ones periodically. Nothing is hidden in a private database — it's an open, standard file.


## Way 2: the Rig Server — Share the Radio

The second connection is **radio control**. IcomRigControl includes a **Rig Server** that speaks the **Hamlib network standard** (often shown in other programs as "Hamlib NET rigctl" or "rigctld"). Turn it on (REMOTE → Rig Server → Start), and any logger that understands Hamlib can use IcomRigControl **as its radio** — it reads your frequency and mode and can key the transmitter, all while IcomRigControl stays connected to the rig. This is the same mechanism WSJT-X and N1MM+ use; the Rig Server and Companion Programs chapters cover it in full.

This matters because it means you don't have to fight over the one control cable. IcomRigControl owns the radio; the logger talks to IcomRigControl. Any Hamlib-aware logger — which is nearly all of them — can do this.

> **Transmit safety still applies.** — Because an outside logger controls the radio through the Rig Server, IcomRigControl's safety features still apply: Receive-Only (TX-Inhibit) and the SWR guard sit in the path, so the logger cannot key the radio when you've locked out transmit. You keep one set of safety rules no matter which program is driving.


## The Popular Loggers, by Operating System

Here are well-regarded logging programs that work with IcomRigControl, grouped by what computer they run on. IcomRigControl itself runs on Windows, macOS, Linux, and the Raspberry Pi — and since Ham Radio Deluxe is Windows-only, the cross-platform choices matter most for Mac, Linux, and Pi users:

| Logger | Runs on | How it connects to IcomRigControl |
| --- | --- | --- |
| **Log4OM** (v2) | Windows | The most popular free Ham Radio Deluxe alternative. Imports/exports ADIF; uses the Rig Server for radio control (Hamlib). A strong all-round logbook. |
| **CQRLOG** | Linux (incl. Raspberry Pi) | A free, Linux-native logger — the natural stand-in for HRD on a Pi or a Linux laptop. ADIF import/export; uses the Rig Server (Hamlib) for control. |
| **QLog** | Windows, macOS, Linux | A modern, free, cross-platform logbook. ADIF; Hamlib radio control via the Rig Server. A good single choice if you mix operating systems. |
| **Cloudlog / Wavelog** | Web (any OS) | A logbook you run as a small website and reach from any browser or phone. ADIF import; also has a web interface (API) that newer automatic hooks can push contacts to. Great for a club or a multi-computer station. |
| **DXKeeper (DXLab Suite)** | Windows | A long-established free suite. ADIF; radio control through DXLab's Commander plus Hamlib/the Rig Server. |
| **N3FJP ACLog** | Windows | A simple, popular logger. ADIF import/export; Hamlib radio control via the Rig Server. |
| **MacLoggerDX** | macOS | A polished Mac logger. ADIF; Hamlib/rigctl radio control via the Rig Server. |

> **This is a starting list, not a limit.** — Because the two connection methods are open standards, these are just well-known examples. Any logger that imports ADIF (all of them) and/or speaks Hamlib (nearly all of them) will work the same way, even if it isn't named here.


## Which One Should Your Friends Pick?

- **On Windows, and want the closest thing to HRD's logbook:** **Log4OM** is the usual recommendation — free, full-featured, actively maintained.
- **On a Raspberry Pi or Linux:** **CQRLOG** is the natural choice (HRD doesn't run there at all), with **QLog** as a lighter cross-platform option.
- **On a Mac:** **MacLoggerDX** or **QLog**.
- **For a club, or to reach your log from several computers and your phone:** **Cloudlog** or **Wavelog** (a browser-based logbook).
- **Mixing operating systems and want one program everywhere:** **QLog**.


## Setting One Up, Step by Step

The exact menus differ between programs, but the pattern is always the same. To move your existing contacts in:

1. In IcomRigControl, export your log to an ADIF file (it already keeps one in Documents\IcomRigControl\Logs).
2. In the other logger, choose its **Import** command (often File → Import → ADIF) and pick that `.adi` file.
3. Confirm the contact count matches, and you're done — your history is now in both programs.

To let the other logger control the radio through IcomRigControl:

1. In IcomRigControl, connect to your radio, then open **REMOTE → Rig Server** and click **Start**. Note the address it shows (by default 127.0.0.1 and port 4532 on the same computer).
2. In the other logger, open its radio/CAT setup and choose the **Hamlib NET rigctl** (or **rigctld**/**Hamlib network**) option.
3. Enter the address from step 1 (for example 127.0.0.1:4532 on the same computer, or this computer's network address and port from another machine).
4. Test it: the logger should read your current frequency and mode. Transmit control obeys IcomRigControl's Receive-Only and SWR safety settings.

> **Never type a placeholder literally.** — Where a logger asks for the address, use your real value — 127.0.0.1:4532 for the same computer, or something like 192.168.1.50:4532 from another computer on your network — not the words shown as an example here.


## Automatic Versus Manual Logging

ADIF import is a **manual** step — you export and import a file when you want to sync. The **Rig Server** is **live** — the logger always sees the real radio. Many operators are perfectly happy logging in IcomRigControl (the backup of record) and exporting ADIF now and then, or logging in their other program while it reads the radio from the Rig Server.

For tighter, **automatic** contact sharing — where a contact you log here appears in the other program by itself, with no file to export — IcomRigControl can **broadcast each QSO live over your network** the moment you log it, in the standard N1MM format that other loggers already understand.


### Turn On Live QSO Broadcast

This sends a small network message (an **N1MM-style "contactinfo" packet**) to a logger of your choice every time you log a contact in IcomRigControl. Loggers like Log4OM, N1MM+, and DXKeeper can listen for these and add the contact automatically — the same way they accept contacts from N1MM itself. It is in addition to IcomRigControl's own log, never instead of it.

1. Open **TOOLS & SETUP → Settings** and find the **N1MM / WSJT-X Integration** box.
2. In the **Destination (IP:Port)** field, enter the address of the computer running the other logger and the port it listens on. On the same computer that is 127.0.0.1 and usually port 12060 — for example 127.0.0.1:12060. From another computer, use that computer's network address, for example 192.168.1.50:12060.
3. Turn on **Broadcast QSOs** (the button reads "Broadcast QSOs: ON").
4. Click **Save**. In the other logger, turn on its "accept contacts from N1MM" (or "N1MM broadcast") option and set it to the same port.
5. Log a test contact in IcomRigControl — it should appear in the other logger within a second.

> **What gets sent, and what doesn't.** — Only contacts you log **live in IcomRigControl** are broadcast. Contacts that came *into* IcomRigControl from another program are never sent back out, so two programs pointed at each other can't echo a contact round and round. The broadcast carries the callsign, time, frequency, mode, signal reports, grid, name, and your notes — enough for the other logger to record the QSO.


### Upload to a Cloudlog or Wavelog Web Logbook

**Cloudlog** and **Wavelog** are web-based logbooks — you run one as a small website (or use a hosted one) and reach it from any browser or phone. IcomRigControl can send each QSO you log straight to one, so your web logbook fills in by itself. Again, it is **in addition to** IcomRigControl's own log, never instead of it: if the website is down or unreachable, your contact is still safely in the local log.

You need three things from your Cloudlog/Wavelog site first: its **web address**, an **API key** (in Cloudlog, make one under Account → API Keys — a read-write key), and your **Station Profile ID** (a number — open your station profile and read it from the page's web address).

1. Open **TOOLS & SETUP → Settings** and find the **Cloudlog / Wavelog (web logbook)** box.
2. In **Site URL**, enter your logbook's address — for example https://log.example.com (just the main address; IcomRigControl adds the rest of the path for you).
3. In **API Key**, paste the read-write API key you made on the site.
4. In **Station Profile ID**, enter the number for the station you're logging under (usually 1 if you have only one).
5. Turn on **Upload to Cloudlog/Wavelog** and click **Save**.
6. Log a test contact — it should appear in your web logbook within a second or two.

> **Your API key is kept private.** — The API key is a password for your logbook, so IcomRigControl stores it only in your own local settings file (never in anything shared or checked into the program's source). As with the live broadcast above, only contacts logged live here are uploaded — contacts mirrored in from another program are not.


### Upload to Club Log for DXCC Tracking

**Club Log** is a free, popular online service for tracking **DXCC** (the **DX Century Club** award — contacting 100 different countries) and for checking your contacts against the big DXpeditions. IcomRigControl can send each QSO you log straight to your Club Log account the instant you make it, so Club Log keeps up with your operating in real time. As with everything in this chapter, it is **in addition to** IcomRigControl's own log, never instead of it — if Club Log is unreachable, your contact is still safely in the local log.

You need four things from Club Log first, all found after you sign in at clublog.org: the **e-mail address** you log in with (this is your Club Log login — not your callsign), your **password**, your **callsign** (the one your log is filed under), and an **API key**. The API key is a short code Club Log issues to programs; open your Club Log settings to find or request one.

1. Open **TOOLS & SETUP → Settings** and find the **Club Log (DXCC / award tracking)** box.
2. In **Club Log e-mail**, enter the e-mail address you use to sign in to Club Log — for example you@example.com (not your callsign).
3. In **Club Log password**, type your Club Log password.
4. In **Callsign**, enter the callsign your Club Log log is under. If you leave it blank, IcomRigControl uses your station callsign from the My Station settings.
5. In **API Key**, paste the API key from your Club Log settings.
6. Turn on **Upload to Club Log** and click **Save**.
7. Log a test contact — it should appear in your Club Log within a few seconds.

> **One contact at a time — don't bulk-upload here.** — This live upload sends contacts one at a time, as you make them — exactly what Club Log's real-time feature is for. It is not a way to upload an old log in bulk. If you have a big backlog of past contacts to load into Club Log for the first time, export an ADIF file from IcomRigControl (Documents\IcomRigControl\Logs) and use Club Log's own ADIF upload page on its website for that one-time catch-up, then leave this turned on for new contacts going forward.

> **Your Club Log password and key are kept private.** — Your Club Log password and API key are stored only in your own local settings file (never in anything shared or checked into the program's source), the same as your QRZ and Cloudlog credentials. Only contacts logged live here are uploaded — contacts mirrored in from another program are not.


### Upload to Your QRZ.com Logbook

If you keep your log on **QRZ.com**, IcomRigControl can send each QSO straight into your QRZ logbook the moment you log it. As with the other online logs above, it is **in addition to** IcomRigControl's own log, never instead of it — if QRZ is unreachable, your contact is still safely in the local log.

> **This is the QRZ logbook key — not your QRZ login.** — QRZ uses two different things. Your QRZ **username and password** (set elsewhere in Settings) are for *looking up* callsigns. Uploading to your logbook needs a separate **logbook API key** — a long code tied to one specific logbook. They are not the same, and the API key is the one you need here.

To find your QRZ logbook API key: sign in at qrz.com, open your **Logbook**, go to its **Settings**, and look for the **API** section — it shows an access key (a long code with dashes). Copy that. Note that **uploading QSOs to QRZ requires a QRZ subscription** (looking at your own log on the website is free, but the upload interface is a paid feature on QRZ's side).

1. Open **TOOLS & SETUP → Settings** and find the **QRZ.com Logbook (upload)** box.
2. In **Logbook API Key**, paste the access key from your QRZ logbook's Settings → API page.
3. Turn on **Upload to QRZ logbook** and click **Save**.
4. Log a test contact — it should appear in your QRZ logbook within a second or two.

> **Duplicates are left alone, and your key is kept private.** — If a contact is already in your QRZ logbook, IcomRigControl does not overwrite it — QRZ reports it as a duplicate and the existing entry (including any confirmation) is left untouched. Your logbook API key is stored only in your own local settings file, never in anything shared. As with the others, only contacts logged live here are uploaded — contacts mirrored in from another program are not.


### Upload to eQSL.cc

**eQSL.cc** is a free electronic-QSL service — instead of mailing paper cards, you and the other operator exchange confirmations online, and eQSL offers its own awards. IcomRigControl can send each QSO you log straight to your eQSL.cc account the moment you make it, so your eQSL OutBox keeps up automatically. As always, it is **in addition to** IcomRigControl's own log — if eQSL is unreachable, your contact is still safely in the local log.

You need two things: your eQSL.cc **username** (this is simply your callsign — the name of your eQSL account) and your eQSL.cc **password** (the one you log in to eQSL.cc with — there is no separate API key for eQSL).

1. Open **TOOLS & SETUP → Settings** and find the **eQSL.cc (upload)** box.
2. In **eQSL username**, enter your callsign exactly as your eQSL account is registered (including any /P or /M if that's how the account is set up).
3. In **eQSL password**, type your eQSL.cc password.
4. Turn on **Upload to eQSL.cc** and click **Save**.
5. Log a test contact — it should land in your eQSL.cc OutBox within a second or two.

> **Duplicates are reported, not duplicated; your password stays private.** — If a contact is already in your eQSL account, eQSL reports it as a duplicate and nothing is added twice. Your eQSL password is sent only over a secure (HTTPS) connection and stored only in your own local settings file, never in anything shared. Only contacts logged live here are uploaded — contacts mirrored in from another program are not.

> **More than one eQSL account under the same callsign?** — Some operators have several eQSL accounts for the same callsign (for example a home station and a holiday/portable QTH). eQSL sorts a contact into the right one by its date, so make sure your accounts are "attached" to each other in your eQSL.cc profile and that each one's start/end dates are correct — otherwise a contact can land in the wrong account or be refused.


## Troubleshooting

- **"My contacts didn't appear in the other logger."** ADIF import is a manual step — export from IcomRigControl (Documents\IcomRigControl\Logs) and use the other program's Import → ADIF command. Re-import after new contacts, or set that logger to watch the file.
- **"The other logger won't control the radio."** Make sure the **Rig Server** is started (REMOTE → Rig Server → Start), and that the logger is set to **Hamlib NET rigctl** at the exact address and port the Rig Server shows.
- **"The logger connects but can't transmit."** Check that **Receive-Only (TX-Inhibit)** is off in IcomRigControl — it deliberately blocks keying from every program, this one included.
- **"I'm on a Mac / Raspberry Pi and HRD won't install."** That's expected — HRD is Windows-only. Use a cross-platform logger instead (CQRLOG on Linux/Pi, MacLoggerDX or QLog on Mac, or a web logger like Cloudlog).
- **"Which address do I use from another computer?"** Use this computer's network (IP) address and the Rig Server port, and make sure the Rig Server is set to allow other computers on your network (see the Rig Server chapter).
- **"Do I still need the ADIF file if the logger reads the radio?"** Yes — radio control and the logbook are separate. The Rig Server shares the radio; ADIF (or the HRD bridge) shares the contacts.
- **"Live QSO broadcast is on, but the other logger isn't getting my contacts."** Check three things: the **Destination (IP:Port)** matches the other logger's listening port (usually 12060); the other logger's "accept N1MM contacts" option is turned on; and nothing is blocking the port — if the two programs are on different computers, allow the port through Windows Firewall on the receiving computer.
- **"Cloudlog/Wavelog upload isn't working."** Three usual causes: the **API key** must be a *read-write* key (a read-only one is rejected); the **Station Profile ID** must be the right number for your station (and its callsign must match the contact); and the **Site URL** should be just the main address (https://log.example.com) — IcomRigControl adds the rest. If it still fails, confirm you can reach the site in a browser from this computer.
- **"Club Log upload isn't working."** Check that the **e-mail** is your Club Log login address (not your callsign), the **password** and **API key** are both correct, and the **callsign** matches the log you're filing under. Club Log blocks programs that keep sending bad logins, so if sign-in details are wrong, fix them before trying again. Remember this uploads one contact at a time — for a big first-time catch-up, use Club Log's own ADIF upload page on its website instead.
- **"QRZ logbook upload isn't working."** Three usual causes: you pasted your QRZ *login password* instead of the **logbook API key** (they're different — the key is on your logbook's Settings → API page); the QSO's date is **outside your logbook's date range** (each QRZ logbook covers the dates its callsign was licensed, and QRZ rejects contacts outside that); or your QRZ account doesn't have the **subscription** QRZ requires for uploading. If QRZ reports a duplicate, that's normal — the contact is already there and was left as-is.
- **"eQSL.cc upload isn't working."** Check that the **username** is your callsign exactly as your eQSL account is registered and the **password** is correct — eQSL rejects a sign-in that doesn't match. If you have more than one eQSL account for the same callsign, attach them in your eQSL profile and set each one's dates (see the tip above). A "Duplicate" result is normal — the contact is already in your eQSL account. If eQSL says it's down for maintenance, that's on eQSL's side; try again in a few minutes.

That completes the logging and external-program chapters. The next chapter opens the digital-modes section, starting with the CW Keyer — sending Morse and voice memories from the program.


# 21. The CW Keyer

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

![The Keyer Memories window: the CW Keyer section with memory slots M1-M8 (each a text box and a Send button), Save Messages and Stop CW, then the Radio's Memory Keyer section (the radio's own M1-M8 with Write buttons and Read from radio), and below it the Voice TX Memory section with T1-T8 buttons and Stop Voice](images/4010-cw-keyer_01.png)


## A Tour of the Window

The window is split into the two kinds of memory:

| Section | What it sends | How |
| --- | --- | --- |
| CW Keyer | Morse-code text messages you type (M1-M8). | The radio keys the Morse (CI-V command 17). |
| Radio's Memory Keyer | The eight messages stored inside the radio itself (its own M1-M8, up to 70 characters). | Read from and written to the radio (CI-V command 1A 02); you send them from the radio's KEYER screen. |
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


## The Radio's Own Memory Keyer

Your radio has its own memory keyer: eight messages, also called **M1** to **M8**, stored inside the radio and sent from its **KEYER** screen, even with no computer connected. They are separate from the CW messages above, which live in IcomRigControl. The **Radio's Memory Keyer M1-M8** section lets you see and edit the radio's eight from your keyboard instead of the radio's small touch screen. CI-V (Computer Interface V, Icom's remote-control language) command 1A 02 does this on all three radios.

1. Connect to the radio.
2. Click **Read from radio**. The eight boxes fill with what the radio holds; an empty box means that channel is empty.
3. Change the text in a box. Each holds up to **70** characters.
4. Click **Write** next to it. The radio stores the text, and the program reads it back so the box shows what the radio really kept.

| Character | What it does |
| --- | --- |
| A-Z, 0-9, space | Letters, numbers and the gap between words. Lower case is turned into capitals. |
| / ? , . @ | The symbols the radio can send. |
| ^ | Runs the next two letters together as one sign, for example **^BT** or **^AR**. |
| * | Inserts the radio's contest serial number. Only one channel may have it; the radio refuses a second. |

> **Write replaces what is in the radio.** — There is no undo, so **Write** stays grayed out until you have read that channel from the radio: you always see what you are about to replace. To empty a channel, clear its box and click **Write**. Characters the radio cannot store are left out, and the status line says so.

> **Storing never transmits.** — Reading and writing these memories does not key the radio. You send them from the radio itself. Not yet tried on a real radio: if a channel does not read or store as described, please report it.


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


# 22. CW Decode & Zero Beat

*Reading Morse code on the screen, and letting the program tune you exactly onto a signal.*

> **In a nutshell** — Open the **CW Decode** window, tune in a Morse signal, and click **Start** — the decoded letters scroll across the screen. Set **Pitch (Hz)** to the tone you like to listen to (600 is typical); the **WPM** readout shows the sending speed. **Zero Beat** nudges the radio so the signal lands exactly on your pitch; **CW Auto** does that *and* narrows the filter. Use **Save…** to keep the text. Decoding is from the received audio, so it copies clean CW well and struggles with poor sending or heavy noise.


## What CW Decode Is

CW (Continuous Wave) is Morse code. CW Decode listens to the Morse you're receiving and prints the letters on the screen in real time, so you can read a contact even if your own Morse copying is rusty. It also measures the sending speed and helps you tune precisely onto the signal.

The decoding is done from the **received audio** — IcomRigControl listens to the tone the radio produces, the same tone you hear, and turns the dits and dahs into text. (The radio doesn't send its own decoded text over the control link, so decoding from audio is the only way — and it's how every software CW reader works.)


## An Honest Word on Software CW Readers

> **A good ear still beats the software.** — Software CW readers copy **clean, machine-sent CW** (like a keyer or a computer) very well. They **degrade on poor sending** — an uneven 'fist', bad spacing — and on **QSB** (fading) and **QRM** (interference). Expect excellent copy on strong, well-sent signals and imperfect copy on weak or sloppy ones. Treat the decoded text as a helpful aid, not gospel; your ears, with practice, still outperform it on difficult signals. This is inherent to the problem, not a limitation unique to IcomRigControl.


## Opening the Window

On the dashboard, click **CW Decode**. A window titled **CW Decode** opens. Across the top are its controls — **Start**, **Stop**, **Clear**, **Save…**, a **Pitch (Hz)** box, the **WPM** readout, **Zero Beat**, **CW Auto** (with a **Filter** box), a **Reverse** toggle, and a tuning hint. Below is the scrolling decoded-text area, with a status line at the bottom.

![The CW Decode window: Start/Stop/Clear/Save controls, the Pitch (Hz) box and WPM readout, the Zero Beat and CW Auto buttons with the Filter box, the Reverse toggle, and the scrolling decoded text](images/4020-cw-decode_01.png)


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

The next chapter covers the CW Trainer — learning to copy Morse code by sound.


# 23. CW Trainer (Learn Morse by Sound)

*A sound-first Morse code copy trainer that plays characters, lets you type what you hear, and scores your copy — the Long Island CW Club way.*

> **In a nutshell** — Open the **CW Trainer** window, pick a **Lesson**, and click **Play**. You hear a few Morse characters — the dots and dashes are **never** shown — and you type what you hear into the **Type what you hear** box. Click **Reveal & check** to see what was sent and your score. Characters are introduced a few at a time in the Long Island CW Club order, played fast per character with slow spacing so you learn each letter's rhythm. It uses your computer speakers only — it never touches the radio and never transmits.


## What The CW Trainer Is

The **CW Trainer** teaches you to copy Morse code by ear. **Continuous Wave (CW)** is the on-off keyed tone that carries Morse code. The trainer plays characters through your computer's speakers, you type what you hear, and it checks your answer and gives you a percentage score. It is built on the teaching method of the **Long Island CW Club (LICW)**, a worldwide club that teaches Morse by sound.

The one rule that makes it work: the trainer **never shows you the dots and dashes**. You learn each letter as a single sound-rhythm, not as a pattern on paper. It introduces only a few characters at a time, in the LICW order, and you stay on each lesson until you can copy it well before moving on.

> **No radio involved.** — This is a learning aid, not a radio feature. It plays practice audio on your PC speakers only. It does not connect to the radio, does not listen to the air, and never transmits — you can use it with no radio plugged in at all.


## Why You Learn By Sound

Learning Morse by **sound** is the whole idea. If you memorize a chart of dots and dashes and then try to picture each letter's pattern in your head, you hit a speed wall almost at once — your brain cannot translate fast enough. If instead you learn what each letter *sounds like* as one rhythm, you can copy far faster, because you are recognizing a sound, not decoding a picture. That is why this trainer hides the patterns from you on purpose.

To make this possible at slow overall speeds, the trainer uses **Farnsworth timing** — a method that sends each individual character at a fast speed (so it has its real, mature rhythm) but leaves extra silence between characters so your overall copy speed stays slow enough to keep up. You hear grown-up letters with beginner-sized gaps, which is exactly what trains the ear without slowing the characters down into countable beeps.


## Opening The Window

On the dashboard menu bar, find the **DECODE & KEYER** menu and click **CW Trainer**. A window titled **CW Trainer (LICW method)** opens. It is non-modal, so you can leave it open or close it freely while you do other things. At the top are the **Lesson** and **Mode** drop-downs and the **Characters so far** line; below them a row of speed and shape controls; then the large **Type what you hear** box; and at the bottom the **Play**, **Play again**, **Reveal & check**, and **Practice my misses** buttons with a status line and a short tip.

![The CW Trainer (LICW method) window: the Lesson and Mode drop-downs with the Characters so far line, the Character WPM / Effective WPM / Pitch (Hz) / Groups / Group length controls, the Type what you hear box, and the Play, Play again, Reveal & check, and Practice my misses buttons.](images/4030-cw-trainer_01.png)


## Choosing A Lesson

At the top, the **Lesson** drop-down lists the Long Island CW Club learning order. Pick the lesson you are working on; the characters from that lesson and all earlier ones are what the trainer will play.

| Lesson group | What it covers |
| --- | --- |
| Beginners Carousel 1 (BC1), Lessons 1-6 | The first 18 letters, three new letters per lesson, in the LICW order (Lesson 1 is R, E, A). |
| Beginners Carousel 2 (BC2), Lessons 1-9 | The remaining letters, all ten numbers, common punctuation (comma, period, question mark, slash), and the four beginner signals (prosigns) AR, SK, BT, BK. By the end you have met the whole character set. |
| BC3 - Review | No new characters. A review of everything, used for word and on-air style practice. |

Just under the drop-downs, a line that begins **Characters so far:** lists the letters, numbers, and signals unlocked up to the lesson you picked — for example the letters R E A so far. Notice it lists only the characters themselves, **never** their dot/dash patterns, because you are learning the sounds. A **prosign** is two letters run together into one sound, such as **AR** for "end of message"; the trainer writes prosigns in angle brackets, like `<AR>`, on the Characters-so-far line.

> **Stay until you own it.** — The LICW method is to stay on one lesson until you can copy it at about **90%** or better, then move to the next. After each group the trainer shows your percentage and adds a ** ready to advance** note once you reach 90%. It is far better to truly own a few characters than to half-know many.


## Choosing A Practice Mode

The **Mode** drop-down picks what kind of material the trainer sends from your unlocked characters.

| Mode | What it sends | When to use it |
| --- | --- | --- |
| Echo (one at a time) | Single characters, one per group, drawn from the unlocked set. | When a lesson's characters are brand new and you want to name each sound on its own. |
| Groups | Random groups of characters, like KMRKE MRKKM. | The main practice. Random groups stop your ear from guessing what comes next. |
| Words & signals | Common on-air words, abbreviations, and prosigns (CQ, DE, 73, RST, 599, and signals like <AR> and <SK>). | Once you know the characters, to start hearing whole words as single sounds (head-copy). |

The trainer opens in **Groups** mode, which is the one you will use most. Switch to **Echo (one at a time)** when a lesson is new and overwhelming, and to **Words & signals** when you want to practice real on-air language.


## Setting The Speed And Shape

A row of small number boxes controls how the audio is sent. You can type a number or use the up/down arrows on each box.

| Control | What it means |
| --- | --- |
| Character WPM | How fast each individual letter is sent, in words per minute (WPM). Keep this fast (18-25) even as a beginner — a fast character speed is what trains the sound. Range 10-40. |
| Effective WPM | Your overall copy speed. The trainer adds extra silence between characters to hit this slower number, giving you thinking time. Start low (3-9) and raise it as you improve. Range 3-40. |
| Pitch (Hz) | The tone pitch you hear, in hertz. Set it to whatever is comfortable — many operators like 600. Range 300-1000. |
| Groups | How many groups (or words, or single characters) to send in one Play. Range 1-20. |
| Group length | How many characters are in each group. Used in Groups mode. Range 1-10. |

> **Keep characters fast, copy slow.** — The secret of Farnsworth timing is to leave **Character WPM** high and lower **Effective WPM** when you need more time. Never slow the character speed down to catch up — that tempts you to count beeps, which is the habit you are trying to avoid. If the audio feels too fast to catch, drop **Effective WPM** to 5-7 and leave **Character WPM** alone.

All of these settings — the lesson, mode, speeds, pitch, and group sizes — are saved automatically when you press Play, so the trainer reopens right where you left off.


## A Practice Round, Step By Step

1. Pick a **Lesson** and a **Mode**, and set **Character WPM**, **Effective WPM**, and **Pitch (Hz)** to taste.
2. Click **Play**. You will hear the characters, and the status line reads "Playing… listen and type what you hear." Do not read anything — just listen and type the letters into the **Type what you hear** box as you recognize them.
3. If you missed some, click **Play again** to hear the exact same group once more (it does not make a new group).
4. When you are done typing, click **Reveal & check**. The trainer shows the **Sent** line (what was actually played), a **Your copy, checked** line with your answer marked, and a score line.
5. Click **Practice my misses** to immediately drill only the characters you got wrong, or click **Play** for a fresh group.

> **What the buttons do.** — **Play** builds and sends a new group. **Play again** replays the same group so you can have another go at copying it. **Reveal & check** stops the guessing and grades you. **Practice my misses** is only available after you have revealed, and it builds a new drill out of just the characters you missed.


## Reading Your Score

After you click **Reveal & check**, three things appear below the typing box.

- **Sent** — the exact characters that were played, shown in green.
- **Your copy, checked** — your answer with any mistakes marked position by position, so you can see exactly where you went wrong.
- A **score line**, such as "18 / 20 correct  ·  90%  ✓ ready to advance" — the count correct, your accuracy percentage, and whether you have reached the 90% advance mark.

The status line underneath also lists the characters you missed and invites you to press **Practice my misses** to drill just those, or to press **Play** for a new group. If you copied everything, it says "Clean copy!" instead.

> **Scoring is position by position.** — The checker lines up your typing against what was sent one character at a time. That means a single missed or extra letter early in a group can push everything after it out of line and look like several mistakes. Do not be discouraged — use **Play again**, copy carefully, and read the per-character marks to see exactly where your copy diverged from the sent group.


## Tips For Learning By Sound

- **Never look up the dots and dashes.** If you catch yourself picturing a pattern, you are not copying by sound. Trust your ear — it learns fast with repetition.
- **Keep the character speed up.** A slow character speed tempts you to count beeps. A fast character speed forces you to hear the whole letter at once, which is the skill you actually want.
- **Aim for 90% before advancing.** Own a lesson before you add the next one.
- **Practice a little and often.** Short daily sessions beat one long weekly grind for building the sound into memory.
- **When you start sending,** the LICW suggests learning on a straight key first to build clean timing, then moving to a paddle. This trainer is for copying; its companion, the **CW Send Trainer**, grades your sending by sound.


## Honest Limitations

The CW Trainer is a focused learning aid, and it is worth being clear about what it does and does not do.

- It is a **copy** trainer — you listen and type. It does not listen to *you* send; that is the job of the companion **CW Send Trainer**.
- It plays audio on your **computer speakers only**. It has no connection to the radio and cannot help you copy a real signal off the air — that is what the separate **CW Decode** window is for.
- The lessons cover the LICW Beginners Carousels (the full beginner character set). Later LICW work is mostly about speed and head-copy on the same characters; the **Words & signals** mode and higher **Effective WPM** serve that, but the trainer does not reproduce every intermediate or advanced lesson.
- The LICW per-lesson character order is taken from the club's published curriculum. One lesson's public list had an obvious typo (a repeated letter with another missing); the trainer uses the only ordering consistent with the club's own statement that all letters are covered by the end. If a future LICW guide differs, the guide wins.
- Prosigns like `<AR>` and `<SK>` are practiced by sound in **Words & signals** mode; they are not part of the random-group typing drills.


## Troubleshooting

- **"I hear nothing when I press Play."** Check your system volume and the computer's default playback device; other app sounds use the same output. The status line will say "Playing…" even when the volume is down, so the fault is usually in the system audio, not the trainer.
- **"It says 'Nothing to send yet'."** The chosen mode needs characters the lesson has not unlocked. Pick a lesson (BC1 Lesson 1 or later); for **Words & signals**, any lesson works.
- **"The audio sounds too fast to catch."** Lower **Effective WPM** (try 5-7) and leave **Character WPM** where it is. That gives you more thinking time without slowing the letters into countable beeps.
- **"My score seems harsh on one wrong letter."** Scoring compares position by position, so one missed letter can shift the rest of the group. Use **Play again** and copy carefully; the per-character marks show exactly where it diverged.
- **"Could not play audio."** The status line will show the reason. Make sure no other program has seized the sound device, then try **Play** again.
- **"Play again sent a different group."** It should not — **Play again** replays the same group. If you want a new one, that is **Play**. If nothing has been played yet, **Play again** will start a fresh group for you.

The next chapter covers the CW Send Trainer, which turns things around: it gives you a target, plays its rhythm, and then grades *your* keying by reading it back with the same CW reader the app uses on real signals.


# 24. CW Send Trainer (Practice Sending, Graded Strictly)

*Key a Morse target back by hand and have the program's own code reader tell you honestly what it heard.*

> **In a nutshell** — Open the **CW Send Trainer**, pick a **Lesson**, and click **New target**. You see a character (or short group) and hear its rhythm. You then **key it back** — hold the on-screen **KEY** pad or the space bar, or use a real straight key or paddle into your sound card. The program reads your keying with the very same Morse reader it uses on real signals, so the grade is honest: sloppy keying decodes to the wrong letters and is shown that way. It never keys the radio.


## What The CW Send Trainer Is

The **CW Send Trainer** is the sending companion to the CW copy trainer. **Continuous Wave (CW)** is Morse code. Where the copy trainer plays Morse for you to read, this one checks the Morse you send. It hands you a target, plays it so you hear exactly how it should sound, and then you key the same thing back by hand. Your keying is turned into letters and compared against the target.

It is built on the **Long Island CW Club (LICW)** method, a popular, friendly way to learn Morse. The LICW teaches that you should learn to **send** on a straight key first — keying every dot and dash by hand builds the timing into your muscle memory — and move to a paddle later. So the trainer's default input is a straight key, and it measures your timing against the real Morse standard.

> **Nothing is transmitted.** — This trainer uses your computer's speakers, and optionally its microphone or line input, only. It does **not** transmit and never keys the radio. You can practice any time, on any band condition, with the radio off.


## Why The Grading Is Strict

The trainer does **not** use a gentle, forgiving checker that rounds your sending up to the nearest letter. It feeds your keying through the identical reader the program uses to copy live CW off the air. That means your sending is judged exactly the way a real contact would hear it.

- If a dash is too short, the reader hears a **dot**, and the letter changes — just as a human operator at the other end would mishear it. The letter **R** (dot-dash-dot) sent with a short middle element becomes a different letter, and the trainer tells you so.
- Only when your sending decodes to the **exact** target does the trainer then measure your timing and give you a **Fist quality** score (explained later).
- The result is never nudged to let bad code pass. A clean copy is earned, not given.

> **Strict on purpose.** — Being told the truth about your sending is the whole point. A trainer that pretends your sloppy code is fine teaches you nothing. When the reader shows a wrong letter, that is real, useful feedback — fix the element that was the wrong length and send it again.


## Opening The Window

On the main dashboard's menu bar, find the **DECODE & KEYER** menu and click **CW Send Trainer**. A window titled **CW Send Trainer (LICW method)** opens. It is non-modal, so you can leave it open beside other windows. At the top is a short reminder of what the trainer does; below that are the **Lesson** and **Input** pickers, the speed controls, the **Send this** target box, the keying area, the result display, and a row of buttons.

![The CW Send Trainer window: the Lesson and Input drop-downs with the 'Characters so far' line, the Character WPM / Pitch (Hz) / Characters per target boxes, the gold 'Send this' target, the blue KEY pad, the result area, and the New target / Hear it again / Check my sending / Start over buttons](images/4040-cw-send-trainer_01.png)


## Choosing A Lesson And An Input

The first panel holds two drop-downs and a reminder line.

| Control | What it does |
| --- | --- |
| **Lesson** | The same Long Island CW Club (LICW) learning order the copy trainer uses (its Beginner course lessons, then a review set). Targets are drawn only from the characters unlocked up to the lesson you pick, so you practice sending exactly what you are learning to hear. |
| **Input** | How you key. **Keyboard (straight key)** — hold the on-screen **KEY** pad or the space bar. **Sound card (real key / paddle)** — key a real straight key or paddle into a code-practice oscillator or the radio's CW sidetone, with that audio reaching your selected input device. |

Under the two drop-downs, a **Characters so far** line lists the letters, numbers, and signals unlocked up to the lesson you chose — in plain letters, never as dot-dash patterns, because this is a sending trainer and you are meant to recall the pattern yourself.


## Setting The Speed And Target

The second panel sets how fast and how much you send.

| Control | Range | What it does |
| --- | --- | --- |
| **Character WPM** | 8 to 40 | The speed, in words per minute, the target is **played** at, and the speed the reader expects you to send near. Start where you are comfortable — **18** is a good default. |
| **Pitch (Hz)** | 300 to 1000 | The tone pitch of the played target. In **Sound card** mode, set this to the tone of your oscillator or the radio's CW sidetone so the reader can hear your keying. **600** is typical. |
| **Characters per target** | 1 to 7 | How many characters are in each target you are asked to send. Start at **1** (one character at a time) and raise it as you get comfortable. |

> **Your settings are remembered.** — The lesson, input, speed, pitch, and target length are all saved, so the trainer reopens right where you left off.


## A Practice Round On The Keyboard Key

This is the simplest way to start — no extra hardware, just your mouse or the space bar.

1. Pick a **Lesson**, leave **Input** on **Keyboard (straight key)**, and set **Character WPM** to a speed you can keep up with.
2. Click **New target**. A character (or short group) appears in the gold **Send this** line, and you hear it played at your chosen speed and pitch. Click **Hear it again** to replay it as many times as you like.
3. Key it back: press and hold the blue **KEY** pad with the mouse or a touchscreen, or hold the **space bar**. Holding makes a dot or a dash; releasing ends it. Send the same rhythm you heard — a dash is three times as long as a dot, with a short gap inside a letter and a longer gap between letters.
4. When you stop keying, the trainer checks your sending automatically after a short pause (about 1.3 seconds of silence). You can also click **Check my sending** to grade it right away.
5. Read the result (see below). Click **Start over** to resend the same target, or **New target** for a fresh one.

> **Click the window first if the space bar misbehaves.** — If a button still has keyboard focus, the space bar may click it instead of keying. Click an empty part of the window once, then use the space bar — the trainer intercepts it for keying.


## Using A Real Key Or Paddle (Sound Card)

For the most realistic practice, send on a real straight key or paddle and let the trainer listen through your sound card.

1. Set **Input** to **Sound card (real key / paddle)**. The KEY pad is replaced by a short instruction and a **Start listening** / **Stop** pair of buttons.
2. Key your straight key or paddle into a **code-practice oscillator** (a small tone box), or into the radio so you hear its **CW sidetone**, and make sure that audio reaches the computer on the input device the app uses (the same input CW Decode uses).
3. Set **Pitch (Hz)** to match the oscillator or sidetone tone you hear.
4. Click **New target**, then **Start listening**. A green **Listening…** indicator appears.
5. Send the target on your key, then **pause**. After the pause the trainer grades the attempt the same way the keyboard path does and shows what the reader heard. Get a **New target** or **Start over** to send again. Click **Stop** when you are done.

> **The sound card path needs a clean tone.** — The reader listens at the **Pitch** you set, so that number must match the tone of your oscillator or sidetone, and background noise on the input makes copy harder. The keyboard path times your presses directly and so is the most precise; the sound card path is the realistic one.


## Reading The Result

After a grade, the result area fills in from top to bottom:

| Line | What it shows |
| --- | --- |
| **The reader heard:** | Exactly what your keying decoded to, in plain letters. This is the heart of the honesty — if it is not the target, your sending was off. |
| The difference line | A marked line (in amber) pointing out where your sending differed from the target, character by character. |
| The summary | A **green** line if your sending matched the target exactly, or a **red** line naming what the reader heard instead. Green means you nailed it; red means try again. |
| **Fist quality:** | A score out of 100 with a short plain-language timing note — shown only when your sending matched the target (see below). |

The status line at the bottom of the window echoes the outcome and tells you what to do next — get a new target to move on, or **Start over** to send the same one again, cleanly this time.


## Fist Quality Explained

Your **fist** is your personal sending style — the exact lengths and spacing of your dots and dashes, as individual as handwriting. A good fist is even and correctly proportioned so anyone can read it; a poor fist is uneven and hard to copy.

When (and only when) your sending decodes to the exact target, the trainer measures your timing against the Morse standard — a dash should be **3** times the length of a dot, the gap inside a letter **1** dot long, the gap between letters **3** dots long — and turns how close you came into a **Fist quality** score out of 100, plus a specific note such as a reminder that your dashes ran a touch short. Aim for a steady 3-to-1 dash-to-dot ratio and even spacing, and the score climbs.

> **The score only appears on a match.** — Fist quality is about **how** you sent the right letters, so it is calculated only after your sending matches the target. If the letters are wrong, there is nothing to score yet — fix the sending first, then chase a high fist-quality number.


## Honest Limitations

This is a focused practice tool, and a few things are worth knowing up front so nothing surprises you.

- There is **no live sidetone** for the on-screen keyboard key yet — you do not hear your own KEY-pad or space-bar keying as you send. If you want to hear yourself, use the sound card path with a real key and an oscillator. Hearing-your-own-keying is a planned refinement.
- As with any CW reader, a single **very short** character can occasionally misread until the reader locks onto your speed. If a one-character target reads wrong no matter how carefully you send, raise **Characters per target** and send a slightly longer group so the reader has more to lock onto.
- The grading is **deliberately strict** and will not pass code it cannot cleanly copy — that is the design, not a fault.
- The **Fist quality** ratios (3-to-1 dash-to-dot, even spacing) come straight from the Morse timing standard, but how harshly a small deviation is marked is a chosen teaching tuning, not a physical law.


## Troubleshooting

- **"The KEY pad does nothing."** There is no target yet, or the last attempt was already graded. Click **New target** first; after a grade, click **Start over** to key again.
- **"It graded before I finished."** You paused mid-send long enough to look like the end — the auto-check waits about 1.3 seconds of silence. Send more steadily, or click **Start over** and key the whole target without a long gap. You can also turn off the auto-check habit by keying first and clicking **Check my sending** when you are done.
- **"The space bar clicks a button instead of keying."** A button has keyboard focus. Click an empty part of the window once, then use the space bar.
- **"Sound card mode hears nothing."** The oscillator or sidetone tone is not reaching the input device, or **Pitch (Hz)** does not match the tone. Set **Pitch** to the exact tone you hear and confirm the key's audio reaches the same input device CW Decode uses, then click **Start listening** again.
- **"Everything reads as the wrong letter."** Your dots and dashes are the wrong length, or your speed is far from **Character WPM**. Match the played rhythm closely, set **Character WPM** near the speed you can actually send, and watch the Fist quality notes for which element to fix.
- **"I never see a Fist quality score."** It only appears when your sending matches the target exactly. Keep sending the same target with **Start over** until **The reader heard** shows the right letters; the score appears then.

The next chapter covers RTTY — decoding radioteletype and transmitting it from the keyboard.


# 25. RTTY Decode & Transmit

*Reading radioteletype, auto-measuring a signal's shift and speed, and typing RTTY on the air.*

> **In a nutshell** — Open the **RTTY Decode** window and click **Start** to read radioteletype on the screen. If a signal won't resolve, click **Reverse** (mark/space swapped) or **Auto** (measures the signal's shift and speed and sets the profile for you). To transmit, type in the box and click **Send**, or turn on **Live TX** to key the radio and type live like a teleprinter. RTTY is a rigid machine standard, so it copies more reliably than CW — the usual gotchas are tuning and mark/space reversal.


## What RTTY Is

RTTY (radioteletype) is one of the oldest keyboard-to-keyboard digital modes — teleprinters sending text as two alternating tones (a 'mark' and a 'space'). It uses the Baudot/ITA2 code at a standard 45.45 bauds with a 170 Hz shift between the tones. IcomRigControl decodes it from the received audio and can also transmit it, turning the RTTY window into a full send-and-receive terminal.

Because RTTY follows a rigid machine standard (fixed speed and tone spacing), it generally copies **more reliably than CW** — there's no 'fist' to vary. The two things that trip people up are **tuning** (getting the two tones landed right) and **mark/space reversal** (hearing the tones swapped), both of which the window has a control for.


## Opening the Window

On the dashboard, click **RTTY Decode**. A window titled **RTTY Decode** opens. Across the top: **Start**, **Stop**, **Clear**, **Save…**, a **Reverse** toggle, and an **Auto** button, with a **profile line** showing the current speed and shift. The middle is the scrolling decoded text. Near the bottom is a **send box** with a **Send** button and a **Live TX** toggle, and a status line.

![The RTTY Decode window: Start/Stop/Clear/Save, the Reverse toggle and Auto button, the profile line, the scrolling decoded text, and the send box with Send and the Live TX toggle](images/4050-rtty-decode_01.png)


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

The next chapter covers PSK31 — a narrow, keyboard-to-keyboard digital mode you can decode and transmit right in the program.


# 26. PSK31 Digital Mode (Decode and Transmit)

*Reading and sending the popular keyboard-to-keyboard PSK31 chat mode straight off the radio's sound card, with no extra software.*

> **In a nutshell** — Open the **PSK31 Decode** window from the **DECODE & KEYER** menu on the main dashboard, set the radio to **USB** (Upper Sideband), tune a PSK31 signal, and click **Start** — the decoded text scrolls across the screen. Set the **Center** tone (Hz) near where the signal sits and watch the green **tuning hint** line it up. To transmit, type in the box at the bottom and click **Send**. There is nothing extra to install: the program decodes the radio's receive audio itself and makes the transmit audio itself.


## What PSK31 Is

PSK31 is a keyboard-to-keyboard text 'chat' mode — you type, the far operator reads it, and they type back. On the air it sounds like a soft, warbly two-tone whistle. It is hugely popular on the **High Frequency (HF)** bands because it is extremely narrow — about 31 Hz wide — so it gets through when a voice signal can't. That narrowness makes it a favorite for **low-power (QRP)** operating and for marginal band conditions.

PSK31 stands for **Phase-Shift Keying, 31 baud (PSK31)** — it sends about 31 characters' worth of data a second by shifting the *phase* of a single steady audio tone. IcomRigControl reads it by listening to the radio's received audio (the same sound you hear) and turns the phase shifts back into letters. It sends it the same way, by generating the audio itself and feeding it to the radio. No external modem and no separate program are needed.


## The Four Modes

The window has a **Mode** picker with four choices: **PSK31**, **PSK63**, **PSK125**, and **QPSK31**. Both you and the station you are working must be on the same one — a PSK31 station and a PSK63 station cannot read each other. When in doubt, leave it on **PSK31**; that is what most stations use.

**PSK63** and **PSK125** are plain PSK31 run faster — PSK63 is twice the speed (and about twice as wide), PSK125 is four times. Faster is nice when the band is quiet and signals are strong, but each step up needs a cleaner, stronger signal and takes up more room on the band.

**QPSK31** (Quadrature Phase-Shift Keying, 31 baud) runs at the same 31 baud and the same narrow width as PSK31, but adds **error correction** — extra information woven into the signal that lets the decoder repair mistakes the noise would otherwise cause, so it often copies better when the band is rough. It has one catch, explained in the callout below.

> **QPSK31 is sideband-sensitive.** — Plain PSK31 reads the same whether it is right-side-up or upside-down, but **QPSK31 only decodes on the correct sideband** — it cannot be read upside-down. You must be on **USB** (which you should be anyway for PSK). Both stations must be on QPSK31 for it to work; you cannot read a QPSK31 station with plain PSK31, or the other way around.

| Mode | Speed | What it means |
| --- | --- | --- |
| PSK31 | About 31 baud | The standard mode. Narrowest, most common, works upside-down or right-side-up. Use this when unsure. |
| PSK63 | 2x PSK31 | Twice as fast, about twice as wide. Needs a cleaner, stronger signal than PSK31. |
| PSK125 | 4x PSK31 | Four times as fast, four times as wide. For quiet bands and strong signals only. |
| QPSK31 | About 31 baud | Same speed and width as PSK31 but error-corrected, so it copies better in noise. Must be on the correct sideband (USB), and both stations must use QPSK31. |


## Opening the Window

On the main dashboard, in the **DECODE & KEYER** menu across the top, click **PSK31 Decode**. A window titled **PSK31 Decode** opens. It is non-modal, so the main dashboard — the meters, the transmit indicator, the PTT controls, and the red TX-Inhibit banner if it is on — stays visible beside it. You can leave the PSK31 window open while you operate normally.

![The PSK31 Decode window: the top row with Start, Stop, Clear and Save buttons, the Mode picker and Center (Hz) box with the green tuning hint; the large black scrolling decoded-text area; and the bottom row with the type-to-transmit box, the Send button, and the Calibrate Drive button.](images/4060-psk31_01.png)

The window has three parts. Across the top is the receive row — the **Start**, **Stop**, **Clear**, and **Save…** buttons, the **Mode** picker, the **Center** box with its **Hz** label, and the green **tuning hint**. In the middle is a large black area where the decoded text scrolls. Along the bottom is the transmit row — a text box for what you want to send, a **Send** button, and a **Calibrate Drive…** button. A status line runs along the very bottom.


## Receiving (Reading PSK31)

1. Put the radio in **USB** (Upper Sideband). PSK31 is almost always operated on USB on every band, even the bands where voice would normally use Lower Sideband.
2. Tune to a PSK31 activity frequency. Common calling frequencies are 14.070 MHz (20 meters), 7.040 MHz (40 meters), 3.580 MHz (80 meters), and 21.070 MHz (15 meters).
3. Pick the **Mode** to match the station you want to read. Most stations are on PSK31; leave it there if you are not sure. Set the Mode before you click **Start** — it is locked while receiving.
4. Set the **Center** box to roughly where the signal you want sits in the receiver's audio. The default is 1000 Hz, a typical PSK31 pitch.
5. Click **Start**. Decoded text scrolls into the black area, and the status line reads, for example, 'Decoding PSK31.'
6. Watch the green **tuning hint** next to the Center box. Nudge the radio's tuning (or the Center value) until it reads 'On frequency' and the text cleans up.

> **Decode uses the radio's audio.** — For decode to work, the program needs the radio's received audio over its USB sound device — the same device the waterfall and the other decoders use. On Windows this shares fine with other audio features. On a Raspberry Pi the audio device may be exclusive, so run one audio feature at a time there.


## The Controls, One By One

The receive row across the top of the window holds these controls. The last column says in plain words what each one does.

| Control | What it does |
| --- | --- |
| **Start** | Begins listening on the radio's receive audio and decoding. Disabled (grayed out) while already receiving. |
| **Stop** | Stops decoding and releases the audio input. The tuning hint clears and the status reads 'Stopped.' |
| **Clear** | Empties the decoded-text area so you can start fresh, for a new contact, say. |
| **Save…** | Writes everything in the decoded-text area to a timestamped text file you can open and print (see Saving and Printing below). |
| **Mode** | PSK31, PSK63, PSK125, or QPSK31. Must match the other station. Set it before you click Start — it is locked while receiving. Your choice is remembered as the default. |
| **Center** | The audio tone, in Hz, the decoder listens on. Set it before you click Start — it is locked while receiving. Remembered as the default. |
| **Tuning hint** | A live green read-out of how far the received signal sits above or below the Center tone, so you know which way to nudge. |


## Setting the Center Tone and the Tuning Hint

The **Center** box is the audio tone, in **Hertz (Hz)**, that the decoder listens on. Think of it as the pitch of the warble you are trying to read. The default of 1000 Hz is a typical PSK31 pitch and a fine starting point. Set it roughly where the signal you want sits in the receiver's audio; the waterfall display helps you see exactly where signals are.

Once you click **Start**, the green **tuning hint** tells you how close you are. It reads **'On frequency ✓'** when you are lined up, or **'Signal is N Hz above center'** / **'Signal is N Hz below center'** when you are a little off. 'Above' means the tone is higher than your Center setting, so tune down a touch (or raise Center); 'below' means the opposite. Nudge until it reads on frequency and the text cleans up.

> **The decoder fine-tracks for you.** — The decoder has a built-in **Automatic Frequency Control (AFC)** that follows a signal drifting within about 6 Hz of the Center tone, so once you are close it holds the lock automatically. Beyond roughly 6 to 7 Hz off, retune the radio to bring the signal nearer Center — PSK31 is so narrow that a tiny dial move is all it takes.


## Transmitting (Sending PSK31)

1. Make sure the radio is on **USB** and set to the frequency and audio level you want (see Calibrating the Transmit Drive below).
2. Make sure the **Mode** matches the station you are working.
3. Type your text in the box at the bottom of the window (it shows 'Type to transmit (PSK31)' when empty).
4. Click **Send**. The program keys the radio, plays your text as PSK audio in the Mode you picked, and unkeys automatically.
5. The sent text is echoed into the decoded-text area with a '>>' in front of it, so you can see exactly what went out, and the status line reads 'Sent.'

> **Transmit always obeys the safety switches.** — Send always honors the master **TX-Inhibit** safety switch and the **Standing Wave Ratio (SWR)** guard (covered in the Main Dashboard and SWR Protection chapters). If transmit is inhibited — the red banner is showing — **Send does nothing**, nothing can key the radio, and the status line tells you so ('Busy transmitting — try again in a moment,' or similar). Clear the inhibit only when it is safe to transmit.


## Calibrating the Transmit Drive

PSK31's famous narrowness depends on a **clean, low-drive** transmit signal. If your transmit audio is too loud it over-drives the radio and your signal splatters across the band — other operators will report it as 'wide' or 'distorted.' The **Calibrate Drive…** button in the bottom row helps you set the right level automatically.

Clicking **Calibrate Drive…** opens the shared drive-calibration window. It keys the radio with a short test tone and adjusts the transmit audio level until the radio's **Automatic Level Control (ALC)** reads clean — that is, barely moving. Because it keys the radio, do this into a **dummy load** if you can, so you are not putting a test tone on the air. The level it finds is saved and applied to every PSK transmission after that.

> **The goal is a barely-moving ALC.** — Whether you use **Calibrate Drive…** or set the level by hand, aim for the radio's ALC meter just flickering, not pinned. A low, clean drive is what keeps PSK31 narrow and readable. If you set it by hand, reduce the computer's output level and the radio's audio-input (ACC/USB MOD) gain until the ALC barely moves.


## Saving and Printing the Text

Click **Save…** to write everything in the decoded-text area to a file named `PSK31_<timestamp>.txt` in your **Documents\IcomRigControl\Decoded** folder. The status line shows the exact path it saved to. Open that file in any text editor or word processor to read or print it.

This is the same approach the CW and RTTY readers use. There is no direct-to-printer button, because printing is not something the cross-platform screen framework does the same way on every operating system — saving a plain text file you then open and print is the reliable, works-everywhere answer. You can also simply select and copy text out of the window by hand.


## Honest Limitations

PSK31 decode is a genuine help, but it is not magic. Knowing where it falls short keeps you from fighting it.

- **Tune close — the AFC is not a substitute for tuning.** The AFC pulls in only about 6 Hz. Use the waterfall display to see where signals are and land near one before relying on the fine-tracking.
- **One signal at a time.** This reader decodes the single signal nearest the Center tone, not every PSK31 signal in the passband at once. Big contest programs show many at once; this is a single-channel reader, which is what a normal contact needs.
- **Clean signals copy best.** Like any software reader, it copies strong, clean PSK31 very well and degrades on very weak signals, heavy interference (QRM), or over-driven 'splattery' transmitters — the same conditions that are hard for your ear.
- **Send is whole-buffer.** Clicking Send transmits the text you have typed as one over; it is not yet a live, character-by-character 'type while transmitting' terminal. That is a planned refinement, as it was for RTTY.
- **Confirmed on test signals, pending on-air confirmation.** The decoder and the transmit audio are built and verified against known reference signals; full confirmation against another station's real over-the-air PSK31 is part of the live hardware testing still to come.


## Troubleshooting

- **"Nothing decodes, or only garbage."** Confirm the radio is on **USB**. Watch the tuning hint — if it never says 'On frequency,' nudge the dial or change the **Center** value to match where the signal actually is. Make sure the radio's receive audio is reaching the computer (the same USB audio device the waterfall and other decoders use).
- **"The text starts as garble, then cleans up."** This is normal — the AFC and symbol timing take a second or two to lock, especially if you started in the middle of someone's transmission. Wait for the sender's next idle or over.
- **"The very first character is often wrong."** Also normal at the start of a transmission while the decoder acquires the signal. Real operators lead in with 'CQ' or their callsign, which absorbs it.
- **"I can't change the Mode or Center."** They are locked while receiving. Click **Stop** first, change the setting, then click **Start** again.
- **"Transmit does nothing / the status says busy or inhibited."** The red **TX-Inhibit** banner is on, or the SWR guard has tripped. Clear the inhibit once it is safe to transmit. Nothing can key the radio while the banner shows.
- **"Other stations report my signal is wide or distorted."** Your transmit audio drive is too high and is over-driving the radio. Use **Calibrate Drive…**, or reduce the computer's output level and the radio's audio-input gain by hand until the ALC is barely moving.
- **"QPSK31 won't decode even though I'm tuned in."** QPSK31 is sideband-sensitive. Confirm you are on **USB** and that the other station is also using QPSK31 — plain PSK31 and QPSK31 cannot read each other.
- **"It works on Windows but not on my Pi."** On a Raspberry Pi the audio device is often given to one program at a time. Close other audio features (the web remote, Band DVR, CW/RTTY decode) and try again.

The next chapter covers MT63 — the rugged, wide, 64-tone text mode used for emergency traffic nets.


# 27. MT63 Digital Mode (Transmit and Receive)

*Sending and reading the rugged 64-tone EMCOMM text mode, straight through the radio's USB sound card with no extra software.*

> **In a nutshell** — MT63 is a tough text mode for noisy bands. To send: open the **MT63 Transmit** window from the **DECODE & KEYER** menu, put the radio in **USB**, set **Bandwidth** and **Interleave** to match the net, type a line, and click **Send**. To read: open the **MT63 Receive** window from the same menu, set the same **Bandwidth** and **Interleave**, tune the signal in, and click **Start** — when the **LOCKED** indicator lights, decoded text scrolls in, and **Save…** keeps it. Both stations must use the exact same bandwidth and interleave or nothing decodes.


## What MT63 Is

**MT63** is a keyboard-to-keyboard **High Frequency (HF)** text mode. On the air it sounds like a wide, rushing waterfall instead of a single tone, because it carries your message on **63 to 64 separate tones side by side** at the same time. That is where the name comes from.

Spreading the message over many tones is only half of what makes MT63 so hard to knock out. It also adds **Forward Error Correction (FEC)** — extra information woven into the signal so the far end can rebuild characters that noise has damaged — and **time interleaving**, which smears each character out over time so a short burst of noise only nicks a letter instead of erasing it. Together these let MT63 keep copying through noise, fading, and interference that would wipe out a narrower mode. That toughness is why it is a favorite for **emergency communications (EMCOMM)** traffic nets.

The price for the toughness is that MT63 is **wide** and **slow to start**. A 2000 Hz MT63 signal takes up as much room on the band as a voice signal, and the interleaving adds a short built-in delay before text comes out. That trade is exactly why nets like it for passing written messages under bad conditions — ruggedness matters more than speed when the band is rough.

> **No extra software needed.** — IcomRigControl both sends and reads MT63 itself, using the radio's **USB** sound device — the same audio the CW, RTTY, PSK, and SSTV readers use. There is no external modem, no separate decoding program, and no hardware to add.


## Matching the Two Stations

MT63 has no single universal setting. Both stations must agree on **two** things, or nothing decodes. This is true whether you are sending or receiving, so it is always the first thing to check.

| Setting | Choices | What it means |
| --- | --- | --- |
| **Bandwidth** | 500, 1000, or 2000 Hz | How wide the signal is. **1000 Hz** is the common general-purpose HF setting and a frequent EMCOMM choice. 500 Hz is narrower and slower (good when the band is crowded); 2000 Hz is wider and faster (good when there is room and you want speed). |
| **Interleave** | Short or Long | How far in time each character is smeared for burst protection. **Short** (32 symbols) has less delay; **Long** (64 symbols) rides through rougher conditions but adds more delay before text comes out. Many nets specify "1000 Long" or "2000 Long" for difficult paths. |

A common shorthand you will hear on the air is "MT63-1000L" (1000 Hz bandwidth, Long interleave) or "MT63-2000S" (2000 Hz, Short). Set the two pickers to match whatever the net control station announces. If your bandwidth or interleave differs from the sending station — even by one step — you copy nothing. There is no auto-detect for these.


## Transmitting MT63

On the main dashboard, in the **DECODE & KEYER** menu, click **MT63 Transmit**. A window titled **MT63 Transmit** opens. It is non-modal, so the main dashboard — meters, the transmit indicator, the Push-To-Talk (PTT) controls, and the red TX-Inhibit banner if it is on — stays visible beside it.

![The MT63 Transmit window: the Bandwidth and Interleave pickers and the Clear and Calibrate Drive… buttons across the top, the scrolling sent-text area, and the type box with its Send button along the bottom.](images/4070-mt63_01.png)

1. Put the radio in **USB** (Upper Sideband). MT63 is operated on USB on every band. Tune so the net's MT63 signal sits in your receiver's passband (its low edge near about 1500 Hz audio is typical).
2. Set the **Bandwidth** picker (500, 1000, or 2000) and the **Interleave** picker (Short or Long) to match the net. They are locked while a transmission is in progress and are saved as your defaults for next time.
3. Type your message in the box at the bottom, next to the placeholder text **Type to transmit (MT63)**.
4. Click **Send**. The program keys the radio, sends a short lead-in so the far end's decoder can lock, plays your text as MT63 audio, sends a short tail to flush it, and unkeys automatically.
5. The sent text is echoed into the window prefixed with **>>** so you have a record of what went out, and the status line reads **Sent.**

> **Transmit always obeys the safety switches.** — **Send** always honors the master **TX-Inhibit** switch and the **Standing Wave Ratio (SWR)** guard (covered in the Safety and the SWR chapters). If transmit is inhibited, Send does nothing and the status line says it is busy or inhibited — nothing can key the radio while the red TX-Inhibit banner is showing.


## The MT63 Transmit Window Controls

| Control | What it does |
| --- | --- |
| **Bandwidth** | 500, 1000, or 2000 Hz. Must match the other station. Locked while sending. Saved as your default (starts at 1000). |
| **Interleave** | **Short** (32 symbols, less delay) or **Long** (64 symbols, more robust). Must match the other station. Locked while sending. Saved as your default (starts at Short). |
| **Clear** | Empties the sent-text area (the running record of what you have sent). |
| **Calibrate Drive…** | Opens the auto-drive / ALC calibration window, which sets your transmit audio level so the radio's **Automatic Level Control (ALC)** reads clean. It keys the radio with a test tone, so use a dummy load. |
| Type box | Where you type the line to transmit. Shows the hint **Type to transmit (MT63)** when empty. |
| **Send** | Transmits the typed line as one over, echoes it with **>>**, then clears the box. Disabled while a transmission is already in progress. |
| Status line (green text) | Tells you what is happening — "Transmitting MT63-1000 Short…", "Sent.", or an error. |


## Honest Limits of Transmit

- **Send is whole-buffer.** Clicking Send transmits the text you have typed as one complete over. It is not yet a live "type while you transmit" terminal.
- **Mind the drive level.** MT63 has a high peak-to-average level, so over-driving it makes it splatter and defeats its ruggedness. Keep the computer's output and the radio's audio-input gain low enough that ALC barely moves — use **Calibrate Drive…** to set this once.
- **It is wide — pick your spot.** A 2000 Hz MT63 signal is as wide as an SSB voice signal. Make sure the frequency is clear before you send, especially at 2000 Hz.
- **On-air confirmation is pending.** The transmit audio is built to the MT63 specification and self-checks correctly, but a real over-the-air exchange with another operator's MT63 program is still on the hardware-testing list.


## Receiving MT63

On the main dashboard, in the **DECODE & KEYER** menu, click **MT63 Receive**. A window titled **MT63 Receive** opens, also non-modal, so you can keep tuning the radio on the dashboard while the receive window listens. Receiving never transmits, so it is always safe to leave running.

![The MT63 Receive window: the Start, Stop, Clear, and Save… buttons and the Bandwidth and Interleave pickers across the top, the large scrolling decoded-text area, and the LOCKED indicator, tuning hint, and status line along the bottom.](images/4070-mt63_02.png)

MT63 carries no "push to start" marker, so the receiver has to find the signal on its own — where its grid of tones sits in time, and how many hertz off your tuning is — before it can decode. There is nothing to click at exactly the right moment: just set the two pickers, tune close, click **Start**, and leave it. When it has found the signal it is **locked**, and text begins to appear.

1. Put the radio in **USB** (Upper Sideband). MT63 is operated on USB on the HF bands.
2. Set the **Bandwidth** and **Interleave** boxes to match the station you are listening to — commonly **MT63-1000 Long** for EMCOMM nets. If you set them wrong you will copy nothing, so check this first.
3. Use the **waterfall** on the dashboard to tune the MT63 signal into the audio passband. It looks like a solid rectangular block of tones; aim to sit it squarely in your filter. You do not have to be perfect — the program corrects small tuning errors on its own — but closer is better.
4. Click **Start**. The indicator reads **Listening…** while it hunts for the signal.
5. When it locks, the indicator changes to **● LOCKED — copying** and text scrolls in. The tuning hint tells you how far off you were. Expect a short delay before text appears, especially on Long interleave.
6. Click **Save…** at any time to keep the text, and **Stop** when you are done.


## The MT63 Receive Window Controls

| Control | What it does |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio and hunting for an MT63 signal to lock onto. |
| **Stop** | Stops listening. Any text already decoded stays in the window so you can still save it. |
| **Clear** | Empties the decoded-text area. |
| **Save…** | Writes the decoded text to a timestamped `.txt` file in your Documents, under `IcomRigControl/Decoded`, ready to open and print. |
| **Bandwidth** | 500, 1000, or 2000 Hz. Set it to match the sending station before you click Start (it is locked while receiving). |
| **Interleave** | Short (32) or Long (64). Set it to match the sending station before you click Start (it is locked while receiving). |
| Lock indicator (green text) | Reads **Listening…** while it is still hunting, and **● LOCKED — copying** once it has locked and is decoding. |
| Tuning hint (blue text) | Once locked, shows how far off your tuning is — "On frequency ✓" or, for example, "Signal is 2 Hz above center." The program corrects small offsets itself; this just tells you how close you are. |
| Status line (gray text) | Tells you what is happening — which mode it is decoding, when it stopped, and where a saved file went. |


## Reading, Locking, and Saving

Decoded letters scroll through the main text area as they are copied. The whole point of the **LOCKED** indicator is to tell you the difference between "still searching" and "copying now": while it reads **Listening…**, no text is coming out yet because the receiver has not found the signal; once it reads **● LOCKED — copying**, you are in business. Because MT63 spreads characters out in time, there is a built-in gap between the lock and the first letters — that is normal, not a fault.

The three bandwidths, each in Short or Long interleave, are the standard MT63 set and are decoded exactly as every other MT63 program sends them. The tone layout and the error-correction math are grounded on Pawel Jalocha (SP9VRC)'s original MT63 code as carried in the widely used fldigi program, so IcomRigControl copies the same signals that are on the air.

**Save…** writes a plain-text file to `Documents/IcomRigControl/Decoded`, named with the mode and the date and time (for example `MT63_2026-12-05_143212.txt`). You can open it in any text editor or word processor, print it, or attach it to an email. The status line shows the exact path after a save.

> **Where the saved file really is on Windows.** — On Windows your Documents folder may be redirected into OneDrive. If you cannot find the saved file, search your computer for the file name shown in the status line — it is always the name the program reported.


## Honest Limits of Receive

- **Bandwidth and interleave must match the sender.** There is no auto-detect. If either box is set differently from the sending station, you copy nothing. Confirm both before you start.
- **Tune reasonably close.** The program measures and corrects a few hertz of mistuning on its own (about plus or minus 2.5 Hz at the 1000 Hz bandwidth, less at 500 Hz and more at 2000 Hz). Beyond that it will not lock, so tune the signal in on the waterfall first.
- **It locks once and holds.** For this first version the receiver locks onto the signal's timing and frequency once, then copies from there. It does not continuously re-track a drifting signal. If conditions change a lot and it stops copying, click **Stop** and **Start** to re-lock.
- **One signal at a time.** It locks onto the clearest MT63 signal on the frequency you are tuned to. If several are close together, tune the one you want in cleanly.
- **A weak or garbled signal gives garbled text.** MT63's error correction is strong, but a very weak or badly interfered signal will still produce wrong characters. That is inherent to copying a weak signal, not a fault in the program.
- **On-air confirmation is pending.** Decoding is built to the MT63 specification and verified by decoding the app's own transmitted signal — including after lead-in silence, fed in live-sized chunks, and with a deliberate few-hertz tuning error — but copying a real station over the air is the final confirmation, still on the hardware-testing list.


## Troubleshooting

- **"The other station cannot decode me."** Confirm you are both on the **same Bandwidth and Interleave** and both on **USB**. A mismatch in either setting means nothing decodes.
- **"Send does nothing / the status says inhibited."** The red **TX-Inhibit** banner is on, or the **SWR** guard tripped. Clear the inhibit once it is safe to transmit.
- **"My signal is reported as wide or distorted."** Transmit audio drive is too high. Lower the computer's output level or the radio's audio-input gain until ALC barely moves — or run **Calibrate Drive…** into a dummy load.
- **"There is a delay before my text appears at the far end."** That is normal for MT63, especially on **Long** interleave — the interleaving deliberately spreads characters over time. Use Short interleave if the band is good and you want less delay.
- **"Receive never leaves 'Listening…'."** It is not finding a signal to lock. Check that you actually hear MT63 (a steady block of tones) on **USB**, that **Bandwidth** and **Interleave** match the sender, and that the signal is tuned into the passband on the waterfall.
- **"It locks but the text is garbage."** Almost always a Bandwidth or Interleave mismatch — Stop, fix them to match the sending station, and Start again. If they are correct, the signal may simply be too weak or interfered to copy.
- **"Text appears, then stops."** The signal may have drifted or faded. Click **Stop** and **Start** to re-lock; a fading or drifting signal is harder to hold.
- **"The tuning hint shows a large offset."** You are mistuned near the edge of what it can correct. Nudge the radio so the hint reads closer to "On frequency ✓."
- **"No audio is reaching the decoder."** Confirm the receive audio is going to the same input device the other decoders use (the one set in Settings). On a Raspberry Pi, run only one audio feature at a time — the audio device may be exclusive there.

The next chapter covers Feld-Hell — another rugged mode, this one painting letters as a dot picture rather than decoding them as text.


# 28. Feld-Hell Digital Mode (Transmit and Receive)

*Sending and reading Hellschreiber, the old-fashioned "fuzzy" mode that paints letters as a picture you read by eye.*

> **In a nutshell** — Feld-Hell paints letters as a picture instead of sending them as data, so you read it with your own eyes. To send, open **Feld-Hell Transmit** from the **DECODE & KEYER** menu, set the radio to **USB**, type a line, and click **Send**. To read, open **Feld-Hell Receive**, tune the signal onto the **Center (Hz)** tone, and click **Start** — the text scrolls across a grey strip as a picture. There is no decoded-text box and no **Save** on the receive side, because Feld-Hell is a picture mode by design.


## What Feld-Hell Is

**Feld-Hell** (also written "Feld Hell" or **Hellschreiber**) is a wonderfully old-fashioned text mode. It does not send letters as data at all — it *paints* them, dot by dot, the way an old fax machine draws a picture. The receiving station's screen shows the letters as little pictures made of dots, and the human eye reads them straight off the screen. The name "Hell" is the surname of its inventor, Rudolf Hell, who created the mode in the 1920s and 1930s — it is not the English word.

A character is drawn on a small grid — 7 dots wide by about 14 dots tall — and sent one vertical column at a time, left to right, by switching a single audio tone on and off (on paints a dot, off leaves a gap). This on-and-off method is called **On-Off Keying (OOK)**. The whole thing runs at a steady **245 dots per second**, which works out to about **2.5 characters per second** — deliberately slow and sturdy. A Feld-Hell signal is about as narrow as a **CW (Continuous Wave, i.e. Morse)** note, so it is a polite, narrow mode that fits wherever CW does.

IcomRigControl can both **send** and **read** Feld-Hell straight through the radio's **USB (Universal Serial Bus)** sound connection, with no extra software, no external modem, and no added hardware. The same radio audio feeds the CW, RTTY, PSK, MT63, and SSTV readers; Feld-Hell is just another use of it. This one chapter covers both directions: transmitting from the **Feld-Hell Transmit** window and reading from the **Feld-Hell Receive** window.


## An Honest Word On A Picture Mode

> **A human eye is the decoder — and that is the point.** — A "smart" digital mode has to get every bit right or it prints nothing. Feld-Hell just paints dots, and your brain fills in a letter even when several dots are missing or smeared by noise. That is why Feld-Hell stays readable in interference that defeats cleverer modes — there is nothing to decode wrong, you simply read it. The trade-off is that the computer never turns the picture into text, so there is nothing in letter form to copy out or save. On receive you read with your eyes; on transmit you keep the signal clean so the far-end picture is crisp.


## Transmit: Opening The Window

On the main dashboard, in the **DECODE & KEYER** menu, click **Feld-Hell Transmit**. A window titled **Feld-Hell Transmit** opens. It is non-modal, so the main dashboard — the meters, the transmit indicator, the **PTT (Push-To-Talk)** controls, and the red TX-Inhibit banner if it is on — stays visible beside it. Across the top are the **Tone** box with its **Hz** label, a **Clear** button, and a **Calibrate Drive…** button. The large dark panel below echoes what you have sent. At the bottom is the type box and the **Send** button, with a green status line underneath.

![The Feld-Hell Transmit window: the Tone (Hz) box, the Clear and Calibrate Drive buttons, the echoed sent-text panel, the type box with the Send button, and the green status line.](images/4080-feldhell_01.png)


## Transmit: The Controls

| Control | What it does |
| --- | --- |
| **Tone**  (Hz box) | The audio pitch, in Hertz (Hz), that the dots are keyed on. Range 300 to 3000 Hz; the default is **1500 Hz**, the usual Feld-Hell tone. Locked while sending, and saved as your default so it is the same next time. |
| **Clear** | Empties the sent-text panel (the record of what you have transmitted). It does not affect anything on the air. |
| **Calibrate Drive…** | Opens the shared auto-drive / ALC calibration window to set your transmit audio level so the radio's ALC reads clean. It keys the radio with a test tone, so use a dummy load (see below). |
| Type box | Where you type the line to transmit. It shows the hint *Type to transmit (Feld-Hell)* when empty. |
| **Send** | Transmits the typed line as one over. The text is echoed into the panel above, prefixed with *>>*, so you keep a record of what went out. Disabled while a transmission is in progress. |


## Transmit: Sending Step By Step

1. Put the radio in **USB (Upper Sideband)**. Feld-Hell is operated on USB on every band. Tune to a clear spot — the signal is narrow, so it fits where CW does.
2. Check the **Tone** box. The default **1500 Hz** is fine; the other station only needs to be roughly on the same pitch, because a human reads the picture — there is no exact tuning to get wrong.
3. Type your text in the box at the bottom of the window.
4. Click **Send**. The program keys the radio, paints your text as Feld-Hell tones, and unkeys automatically. Your line appears in the panel above prefixed with **>>**, and the status line shows *Transmitting Feld-Hell…* and then *Sent.*

> **Transmit respects the safety switches.** — **Send** always honors the master **TX-Inhibit** safety switch and the **SWR (Standing Wave Ratio) guard**. If transmit is inhibited, nothing keys the radio — the status line reports it (for example *Busy transmitting — try again in a moment.*), and the red TX-Inhibit banner on the dashboard tells you it is blocked. Clear the inhibit once it is safe to transmit.

> **Send is whole-buffer, for now.** — Clicking **Send** transmits the text you have typed as one complete over. It is not yet a live "type while transmitting" terminal — you compose a line, then send it. This is an honest limitation, not a bug; a live keyboard terminal is a future refinement.


## Calibrate Drive And Keeping It Clean

Feld-Hell's clean, narrow signal depends on a low, undistorted transmit audio level. Over-driving it smears the dots and makes the text hard to read at the far end. As with every audio mode, set your computer's output and the radio's audio-input gain so the radio's **ALC (Automatic Level Control)** meter is barely moving.

The **Calibrate Drive…** button opens a shared tool that sets the transmit audio drive for you automatically, so the ALC reads clean. Because it keys the radio with a test tone, connect a **dummy load** (a device that absorbs your transmit power instead of radiating it) before you run it, so you do not put a test tone on the air. The calibrated drive is then used by this and the other audio-transmit modes.


## Receive: Opening The Window

On the main dashboard, in the **DECODE & KEYER** menu, click **Feld-Hell Receive**. A window titled **Feld-Hell Receive** opens. It is non-modal, so the dashboard — the meters, the waterfall, and the tuning controls you need to find the signal — stays visible beside it, and you can tune the radio while the receive window keeps listening. Receiving never transmits, so it is always safe to leave running. Across the top are the **Start**, **Stop**, and **Clear** buttons, the **Center (Hz)** box, and a green signal hint. The large light panel below is the strip the picture scrolls across.

![The Feld-Hell Receive window: the Start, Stop, and Clear buttons, the Center (Hz) box, the green "Signal present / No signal" hint, and the light strip where the dot-raster text scrolls.](images/4080-feldhell_02.png)


## Receive: The Controls

| Control | What it does |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio and painting the strip. |
| **Stop** | Stops listening. Whatever is already on the strip stays visible. |
| **Clear** | Wipes the strip clean so you can start a fresh line. |
| **Center (Hz)** | The audio pitch the Feld-Hell tone sits on — 300 to 3000 Hz, **1500 Hz** by default. Tune the radio so the signal lands here. Saved as your default, and locked while receiving. |
| **Signal present** / **No signal**  (green text) | A hint that a clear tone is being heard. It is not a "lock" — Feld-Hell has nothing to lock onto — just a sign that something is coming in. |
| The strip  (light panel) | The scrolling picture of the incoming text. Newest dots arrive on the right and scroll left, like a ticker tape. Read the letters off it by eye. |
| Status line  (green text, bottom) | Tells you what is happening — listening, stopped, or any problem starting up. |


## Receive: Reading Text Off The Strip

1. Put the radio in **USB (Upper Sideband)**. Feld-Hell is operated on USB on every band.
2. Set the **Center (Hz)** box to the tone you expect — **1500 Hz** is the usual value. You do not have to be exact, because a human reads the picture; close is good enough.
3. Use the **waterfall** on the dashboard to tune the Feld-Hell signal in. It is narrow, about as wide as a CW note; aim to put its tone at the Center pitch you set.
4. Click **Start**. The strip begins scrolling. When a clear signal is present the hint reads **Signal present**.
5. Read the letters off the strip as they scroll by. If they look too high or too low, that is normal — see the note below.
6. Click **Clear** to wipe the strip for a fresh line, or **Stop** when you are done.

> **The strip is drawn twice-tall on purpose.** — Feld-Hell has no vertical sync, so the rows of a letter can land anywhere top-to-bottom. To spare you fiddling with alignment, the strip paints each line once and then repeats it just below — so however the dots happen to line up, a full, readable line always appears in one of the two bands. This is the same trick the popular fldigi program uses. You never have to adjust any vertical alignment by hand.

> **The picture never "guesses wrong."** — Because the program is not trying to recognize letters, it cannot turn a good signal into wrong text. What you see is exactly the pattern of tone-strong and tone-weak moments it heard: a clean signal paints crisp dark letters on a light background, and a weak one paints fainter, grainier letters. There is no hidden interpretation step to go wrong — part of why experienced operators trust the mode.


## Why There Is No Save On Receive

The Feld-Hell Receive window deliberately has **no Save button**. The CW, RTTY, PSK, and MT63 readers produce actual text that can be written to a file, so they have a **Save…** button. Feld-Hell never turns the picture into letters inside the program — *you* are the reader — so there is nothing in text form to save. This is not a missing feature; it is simply how the mode works.

If you want to keep what you saw, use your operating system's screenshot feature to capture the strip. On Windows, press the **Windows key + Shift + S** to grab a region of the screen.


## Honest Limitations

- **It shows a picture; it does not type text.** There is no decoded-text box and no Save-to-file on receive, by design. Feld-Hell is read by eye.
- **Send is whole-buffer.** Transmit sends the line you typed as one over, not a live keyboard terminal (yet).
- **Tune the tone onto Center.** The receiver listens on the one Center pitch you set. If the signal's tone is well away from it, the dots are faint or missing — tune it in on the waterfall.
- **Noise shows as speckle.** A weak or noisy signal paints grainy dots, exactly as it does in every Feld-Hell program. A clear signal reads cleanly; a poor one you squint at — which is still often more readable than a "smart" mode gives up on.
- **One signal at a time.** Receive paints whatever tone sits on the Center frequency. If several signals are close, tune the one you want onto Center.
- **Keep transmit drive low.** Over-driving smears the dots at the far end. Set the ALC barely moving, and use **Calibrate Drive…** into a dummy load to set it automatically.
- **Pending a live on-air check.** The timing (245 dots per second, 14 rows per column) is grounded on fldigi's own figures and verified by painting the app's own transmitted signal back onto the strip. Reading a real station over the air is the final confirmation and is on the hardware-testing list.


## Troubleshooting

- **"The strip stays blank."** Nothing is being heard. Check the radio is on **USB**, that you actually hear the Feld-Hell "buzz," that you clicked **Start**, and that the receive audio reaches the input device the other decoders use (set in Settings).
- **"The letters are faint or broken up."** The tone is off the **Center** pitch, or the signal is weak. Tune the signal onto Center on the waterfall; a stronger, cleaner signal paints darker dots.
- **"The letters sit high or low on the strip."** That is normal and nothing to fix — the strip is drawn twice-tall so a full line is always readable in one of the two bands.
- **"It says Signal present but I only see speckle."** The signal is weak or noisy. Feld-Hell shows noise as grain; read what you can, or wait for the signal to improve.
- **"The other station says my text is hard to read."** Lower your transmit audio drive until the ALC barely moves — smeared or doubled dots are almost always over-drive. Run **Calibrate Drive…** into a dummy load.
- **"Send does nothing / status says it is busy or inhibited."** The red **TX-Inhibit** banner is on, or the SWR guard tripped. Clear the inhibit once it is safe to transmit.
- **"The other station can't find my signal."** Feld-Hell is narrow — tell them the exact frequency. Unlike voice, there is no wide signal to stumble onto.
- **"I want to keep what I received."** There is no Save (Feld-Hell is a picture you read). Use a screenshot — on Windows, **Windows key + Shift + S**.

That completes Feld-Hell in both directions. Open the Transmit and Receive windows side by side on a Feld-Hell frequency to both send and read a contact.


# 29. SSTV Image Mode (Transmit and Receive)

*Sending still pictures over the air as sound, and receiving incoming pictures that build on the screen line by line.*

> **In a nutshell** — SSTV sends a still picture over the radio as sound. To **send** one, open **SSTV Transmit**, set the radio to USB, pick a **Mode**, click **Choose Image…**, then click **Send Image** — the picture goes out over about half a minute to two minutes. To **receive**, open **SSTV Receive**, tune in a signal, and click **Start** — the program detects the mode by itself and paints the picture on screen as it arrives; click **Save Image…** to keep it. Both windows open from the **DECODE & KEYER** menu on the main dashboard.


## What SSTV Is and How It Works

**Slow-Scan Television (SSTV)** is a classic ham-radio way to send a *picture* over the radio as sound. It does not send video — it sends one still image, slowly, as a stream of audio tones, the way an old fax machine sends a page. "Slow-scan" means it takes tens of seconds to a couple of minutes to send one frame, unlike ordinary (fast-scan) television, which sends many frames every second.

SSTV turns the brightness of each dot in the picture into an audio pitch — a low tone for dark, a high tone for bright — and sweeps across the image one line at a time, top to bottom, exactly like the beam in an old television set, only far slower. IcomRigControl does both halves with no extra software and no external hardware: it can **send** a picture, and it can **receive** and display an incoming one. The same radio audio the CW, RTTY, and PSK readers use carries the SSTV tones too.

A little vocabulary you will see in this chapter: a **Mode** is the exact recipe for turning a picture into tones — how many lines, how wide, how the colors are sent, and how fast. Both stations must use the **same mode** or the picture comes out scrambled. The **VIS code (Vertical Interval Signaling)** is a short burst of tones at the very start of every SSTV transmission that announces which mode is coming; receiving software reads it and switches itself to the right mode automatically. A **sync pulse** is a brief low tone (1200 Hz) at a fixed spot in every scan line that keeps each line lined up with the one above it, so the picture stays straight.


## The Three Modes

IcomRigControl sends and receives the three most common amateur SSTV modes. In the **Mode** drop-down each one shows its pixel size in parentheses, for example **Martin M1 (320×256)**.

| Mode | Size (dots) | Time to send/receive | What it means |
| --- | --- | --- | --- |
| Martin M1 | 320 × 256 | about 1 min 54 s | The most common color mode on the HF (High Frequency) bands; excellent quality. A good default when you are calling. |
| Scottie S1 | 320 × 256 | about 1 min 50 s | The other very common HF color mode; equally good quality. |
| Robot 36 | 320 × 240 | about 36 s | Fast — handy when the band is busy or conditions are marginal; slightly lower color detail. |

All three are built to the published SSTV mode specification (JL Barber, N7CXI, "Proposal for SSTV Mode Specifications," Dayton 2000), so the tones and timing match what every other SSTV program — such as the free MMSSTV on a computer, or the Robot36 app on a phone — expects.


## Opening the Two Windows

On the main dashboard, in the **DECODE & KEYER** menu, there are two SSTV buttons. **SSTV Transmit** opens the sending window; **SSTV Receive** opens the receiving window. Both open as non-modal windows, so the main dashboard — the meters, the waterfall, the transmit indicator, and the red TX-Inhibit banner if it is on — stays visible beside them. You can even leave both windows open at once.

![The SSTV Transmit window: the Mode drop-down, the Choose Image… and Calibrate Drive… buttons, the large preview area showing the letterboxed picture, the Send Image button, and the green status line at the bottom.](images/4090-sstv_01.png)

![The SSTV Receive window: the Start and Stop buttons, the green Mode readout, the blue progress readout, the large picture area filling in from the top, and the Save Image… button.](images/4090-sstv_02.png)


## Transmit: Choosing a Mode

In the **SSTV Transmit** window, the **Mode** drop-down at the top left picks which SSTV mode to send — **Martin M1 (320×256)**, **Scottie S1 (320×256)**, or **Robot 36 (320×240)**. If you are answering someone, use the mode they are using. If you are calling, Martin M1 or Scottie S1 are the usual choices on HF, and Robot 36 is a good fast option. Your choice is saved as your default for next time.

> **You rarely have to announce the mode.** — Because every SSTV transmission starts with the VIS code, the receiving program usually detects your mode by itself. You still both need to be set to the same mode — but you normally do not have to tell the other operator which one to pick, and they do not have to guess.


## Transmit: Choosing an Image and Letterboxing

1. Click **Choose Image…**. A file picker opens; choose a picture from your computer (PNG, JPG, BMP, or GIF all work).
2. The picture appears in the large preview area, already fit to the mode's frame. This preview is **exactly** what will be transmitted — what you see is what the other station receives.
3. If you change the **Mode** after picking an image, the preview re-fits to the new mode's size automatically.

SSTV pictures are a fixed shape — 320 dots wide by 240 or 256 tall, which is roughly a 4:3 "squarish" rectangle. Most photos from a phone or camera are a different shape. Rather than stretch and distort your picture, IcomRigControl scales it to fit *inside* the frame without changing its proportions and fills the leftover space with black. This is called **letterboxing**, and it is exactly what dedicated SSTV programs do. If you want the picture to fill the whole frame with no black bars, crop it to a 4:3 shape in any photo editor before you load it.

> **Set a clean transmit level once.** — Next to **Choose Image…** is **Calibrate Drive…**, which opens the shared Auto-Drive / ALC (Automatic Level Control) helper. It keys the radio with a test tone to set the transmit audio level so the radio's ALC barely moves — do this **into a dummy load**. Over-driving smears the tones and makes the received picture noisy and streaky. This setting is shared with the other digital modes, so if you have already calibrated, you can skip it.


## Transmit: Sending a Picture Step by Step

1. Put the radio in **USB** (Upper Sideband). SSTV is operated on USB on the HF bands.
2. Tune to a clear spot and listen first. Common SSTV calling frequencies on 20 meters are 14.230 MHz and 14.233 MHz.
3. Pick a **Mode** and click **Choose Image…** to load a picture. Check the preview looks right.
4. Click **Send Image**. IcomRigControl keys the radio, sends the VIS code and then the picture line by line, and unkeys automatically. The green status line shows roughly how long it will take and tells you when it has finished.
5. **Do not touch the dial or the mode while it is sending.** SSTV is sensitive to timing; changing frequency mid-picture tears the image at the receiving end. The **Send Image** button is disabled while a picture is going out.

> **Sending keys the radio for up to two minutes.** — A picture is a long transmission that ties up the frequency. Make sure the spot is clear, and identify your station per the rules before and after. Sending honors the **Receive-Only / TX-Inhibit** banner and the SWR (Standing Wave Ratio) protection guard — if TX-Inhibit is on, nothing is sent and the status line says so.


## Receive: The Controls

The **SSTV Receive** window listens to the radio's receive audio, detects the mode by itself, and paints the picture as it scrolls in. It never transmits, so it is always safe to leave running.

| Control | What it does |
| --- | --- |
| Start | Begins listening to the radio's receive audio. The program hunts for an SSTV VIS header and, once it hears one, locks to that mode and starts drawing. |
| Stop | Stops listening. Any picture already on screen stays visible so you can still save it. |
| Mode (green text) | Shows the mode detected from the signal — "—" until a picture starts, then "Martin M1," "Scottie S1," or "Robot 36." You do not set this; it is read from the signal's VIS header. |
| Progress (blue text) | How much of the current picture has arrived, as a line count and percentage, for example "128 / 256 lines (50%)." |
| Picture area | The large panel where the received picture builds, scan line by scan line, from the top down as the audio comes in. |
| Save Image… | Saves the picture currently on screen as a PNG file. Enabled once a picture has started arriving. |
| Status line (green) | Tells you what is happening — listening, which mode it locked, when an image is complete, and where a saved file went. |


## Receive: Receiving a Picture Step by Step

1. Put the radio in **USB** (Upper Sideband). On 20 meters, tune to the SSTV calling frequency **14.230 MHz** (14.233 MHz is also common). You should hear the warbling, fluttering tones of SSTV.
2. Use the **waterfall** on the dashboard to center the signal — SSTV fills the audio passband, so aim for the signal sitting squarely in the filter, not off to one edge. Good tuning gives the cleanest picture.
3. Click **Start**. The status line says it is listening. Nothing appears until a transmission actually begins — pictures start with the VIS header, so drawing only begins when a new one starts. If a picture is already halfway through, wait for the next one.
4. When a transmission begins, the **Mode** shows what was detected and the picture starts filling from the top. The **Progress** readout climbs toward 100%.
5. When the picture is complete, the status line says so. Click **Save Image…** to keep it. The window keeps listening for the next picture automatically.
6. Click **Stop** when you are done.

> **The mode is detected, not chosen.** — Unlike transmitting, you never pick a mode when receiving. The program reads the VIS header at the start of each transmission and sets itself to Martin M1, Scottie S1, or Robot 36 automatically. If the signal uses a mode this version does not support, the picture will not decode correctly.


## Where Saved Pictures Go

**Save Image…** writes a PNG file to `Documents\IcomRigControl\SSTV`, named with the mode and the date and time, for example `SSTV_Martin_M1_2026-12-05_143212.png`. You can open these in any picture viewer, email them, or print them.

> **Can't find the saved file on Windows?** — On Windows the Documents folder is sometimes redirected into OneDrive. If the picture is not where you expect, search your computer for the exact file name shown in the green status line after you saved it.


## Honest Limitations

- **Three modes only.** Martin M1, Scottie S1, and Robot 36 cover the great majority of HF SSTV activity. Other modes (Scottie S2, PD120, and so on) are neither sent nor received in this version.
- **One signal at a time.** When receiving, the program locks to the first clear SSTV transmission it hears on the frequency you are tuned to. If several stations are close together, tune the one you want in cleanly.
- **Slant is not auto-corrected yet.** The receiver re-aligns every line to its own sync pulse, so pictures stay straight under normal conditions. But if your sound card and the sending station's run at slightly different speeds, the picture can lean very slightly (a "slant"). Automatic slant correction is a planned future refinement.
- **Noise shows as speckle.** Static, fading, and interference show up as speckles, streaks, or torn lines in the picture. This is inherent to any SSTV decoder receiving a weak signal — there is no fix other than a better signal.
- **Keep the transmit drive low.** As with every audio mode, over-driving smears the tones. Use **Calibrate Drive…** so the radio's ALC barely moves.
- **Pending a live on-air check.** The tones and timing are built to the published SSTV specification and verified by sending and receiving the app's own test images (including with the mode hidden from the decoder), but exchanging pictures with a real SSTV program over the air is the final confirmation and is on the hardware-testing list.


## Troubleshooting

- **"The received picture is scrambled or shows the wrong colors."** When sending, the other station is decoding in a different mode — tell them which mode you are sending, or let their software read the VIS code (do not send until they are ready). When receiving, the sender may be using a mode this version does not support.
- **"The picture is slanted or torn diagonally."** Either the dial was moved during the transmission, or the two sound cards differ slightly in speed. Do not touch the dial while sending. This version does not auto-correct slant on receive; tune carefully and try again on a stronger signal.
- **"The picture is grainy, streaky, or washed out."** On transmit the audio is over-driven — lower the output or use **Calibrate Drive…**. On receive the signal is weak, noisy, or has interference; a better signal is the only fix.
- **"Nothing is transmitted and the status line mentions TX-Inhibit."** The red **Receive-Only / TX-Inhibit** banner is on. Turn it off on the main dashboard to allow transmitting.
- **"My photo has black bars around it."** That is normal letterboxing. Crop the photo to a 4:3 shape first if you want it to fill the frame.
- **"The file will not load when sending."** Use a common image format — PNG, JPG, BMP, or GIF. Very large images are fine (they are scaled down), but an unusual or corrupt file may not load; try saving it as a PNG first.
- **"Nothing appears after I click Start to receive."** The picture only starts drawing when a new SSTV transmission begins with its VIS header. Wait for the current over to end and the next picture to start. Confirm you actually hear SSTV tones and the radio is on USB.
- **"The Mode stays '—' and no picture starts."** The program is not hearing a clean VIS header. Tune the signal in better on the waterfall, check the receive audio is reaching the same input device the other decoders use, and make sure the signal is strong enough to copy.
- **"Save Image… is greyed out."** No picture has started arriving yet. It becomes available as soon as a picture begins.

The next chapter covers WSPR — a tiny beacon mode that reports how far your signal is reaching.


# 30. WSPR Transmit (Beacon Your Signal Worldwide)

*Send a tiny beacon and let listening stations all over the world report back where your signal landed and how strong it was.*

> **In a nutshell** — Open the **WSPR Transmit** window, set your radio to **Upper Sideband (USB)** on a WSPR dial frequency (14.0956 MHz on 20 meters is the usual starting point), type your **Callsign**, your 4-character **Grid (4)**, and your **Power**, then click **Transmit**. The app waits for the next even minute on the clock and beacons for about one minute and fifty-one seconds. To see who heard you, open a web browser and go to **wsprnet.org**. This chapter covers the transmit side; decoding other stations' WSPR on your own screen is covered in the next chapter, WSPR Receive.


## What WSPR Is

**WSPR (Weak Signal Propagation Reporter, pronounced "whisper")** is a tiny beacon mode. You send one short, fixed message — your callsign, your grid square, and how much power you are using — over and over, and automated listening stations all over the world report back where your signal was heard and how strong it was. It is the easiest way to see, on a map, which bands are open to where right now, even with a fraction of a watt.

WSPR is a *one-way* mode. You are not having a conversation — you are putting out a beacon and letting the network tell you where it went. IcomRigControl can *send* WSPR with no extra software and no external modem, straight through the radio's USB sound card, exactly the way the other in-app digital modes work.


## How The Beacon Works

A WSPR transmission is always the same length and always carries the same three pieces of information:

- **Your callsign** — a plain callsign such as K1ABC or W8ZLW. (Callsigns with a slash, like a portable or prefix call, use a different internal format that this window does not build yet. Use your plain callsign.)
- **Your grid square** — the first **4 characters** of your Maidenhead locator, such as FN42 or EN52. Four characters is all WSPR sends; it is enough to place you on the map to within about 70 miles.
- **Your power** — the power you are actually feeding the antenna, given in **dBm (decibels relative to one milliwatt)**. Report it honestly — the whole point of WSPR is a fair comparison of how far a known power reaches, and other people's propagation conclusions depend on your number being true.

Under the hood the app turns those three items into a fixed sequence of **162 tones** — a four-tone signal only about six hertz wide — and plays them into the radio's transmit-audio input while it keys the radio. The whole transmission takes about **1 minute 51 seconds**.

> **WSPR is strict about timing.** — Every WSPR transmission must start **one second into an even-numbered minute** on the **Coordinated Universal Time (UTC)** clock, because the listening stations all line up their decoders to that same boundary. The app handles this for you — when you click **Transmit** it shows a countdown and waits for the next even minute before it keys the radio. This is why your computer's clock must be accurate (see Honest Limitations).


## Opening The Window

On the main dashboard, in the **DECODE & KEYER** menu, click **WSPR Transmit**. A window titled **WSPR Transmit** opens. At the top is a one-line reminder — "WSPR beacon — reports your signal to weak-signal monitors worldwide." Below it are the fields: **Callsign**, **Grid (4)**, **Power**, a **Tone (Hz)** box, and a **Start on even minute** toggle. Under those is the **Beacon message** preview box, and at the bottom are the **Transmit**, **Cancel**, and **Calibrate Drive…** buttons with a green status line beneath them.

The window is non-modal, so the main dashboard — the meters, the waterfall, and the tuning controls you need to get on the right frequency — stays visible beside it. You can tune the radio on the dashboard while the WSPR window is open.

![The WSPR Transmit window: the Callsign and Grid (4) boxes, the Power dropdown, the Tone (Hz) box and the Start on even minute toggle, the Beacon message preview, and the Transmit, Cancel, and Calibrate Drive buttons with the status line below.](images/4100-wspr_01.png)


## The Controls

Every control in the window, and what it does:

| Control | What it does |
| --- | --- |
| **Callsign** | Your plain callsign (for example K1ABC). Lower case is accepted and converted to upper case. If you leave it blank, the app uses the callsign from Settings. Slashed or compound callsigns are not supported here. |
| **Grid (4)** | The first 4 characters of your Maidenhead grid (for example FN42). The box is limited to 4 characters. If you leave it blank, the app uses the first 4 characters of the grid from Settings. |
| **Power** | A dropdown of common power levels, each shown in dBm with the watt equivalent (for example "37 dBm (5 W)"). Pick the one that matches the power you are really transmitting. |
| **Tone (Hz)** | The audio pitch of the lowest WSPR tone inside USB. Leave this at **1500**, the standard value — it places your ~6 Hz signal in the middle of the 1400–1600 Hz window every WSPR receiver listens across. The box accepts 1400 to 1600 in steps of 10. |
| **Start on even minute** | On by default. Leave it on: WSPR transmissions must begin on an even UTC minute or no one will decode them. Turn it off only for a bench test into a dummy load, where you just want to hear the tones. |
| **Beacon message** | A read-only preview of the exact message that will be sent (callsign, grid, power), or a plain-language warning if it cannot be encoded. |
| **Transmit** | Builds the message, waits for the next even minute (unless you turned that off), then keys the radio and sends the beacon. Honors Receive-Only (TX-Inhibit) and the SWR guard, so if transmitting is blocked the radio will not key. |
| **Cancel** | Stops a beacon that is waiting for its even-minute window, or one in progress. It is grayed out until a beacon is running. |
| **Calibrate Drive…** | Opens the shared drive/ALC calibration window so your transmit audio level is set correctly. Keys the radio with a test tone — use a dummy load. |


## The Beacon Message Preview

The **Beacon message** box shows the exact message you are about to send, in plain text — for example `K1ABC FN42 37` — so you can check it before you transmit. It updates live as you type the callsign, grid, or power. Below it the window reminds you: "One beacon takes about 1 minute 51 seconds."

> **A warning in the preview means stop.** — If the **Beacon message** box shows a warning (a ⚠ symbol and a short message) instead of your three-part message, the callsign or grid cannot be encoded. Fix it before sending — use a plain callsign with no slash, and a valid 4-character grid (two letters A–R then two digits, for example FN42). See Troubleshooting.


## Choosing Your Power

The **Power** dropdown lists the common WSPR power levels in dBm, with the watt equivalent next to each, so you do not have to do the math. Pick the one that matches the power you are really feeding the antenna. Common values:

| Setting | In watts |
| --- | --- |
| 23 dBm | 200 milliwatts |
| 30 dBm | 1 watt |
| 33 dBm | 2 watts |
| 37 dBm | 5 watts |
| 40 dBm | 10 watts |
| 43 dBm | 20 watts |

The full dropdown runs from 0 dBm (1 milliwatt) all the way to 50 dBm (100 watts). WSPR is a weak-signal mode built for tiny power — many operators run a single watt or less and are still heard across oceans, so there is no need to run high power.


## Sending A Beacon, Step By Step

1. **Set the radio to USB on a WSPR dial frequency.** WSPR has a standard dial frequency on each band (see the table below). For 20 meters, set the radio to **14.0956 MHz, USB**. These are the *dial* frequencies — the actual tones sit about 1500 Hz above them.
2. **Make sure your transmit drive is set.** If you have not already, click **Calibrate Drive…** once (into a dummy load) so the radio's ALC reads clean. WSPR must be a clean, low-distortion signal — do not overdrive it.
3. **Fill in Callsign, Grid (4), and Power.** Check that the **Beacon message** box shows your message correctly, for example `K1ABC FN42 37`.
4. **Leave Start on even minute on.**
5. **Click Transmit.** The green status line shows a countdown — "Waiting for the even-minute start window — 23 s…" — while it waits. You can click **Cancel** during the wait.
6. **The beacon sends.** When the even minute arrives the radio keys and the status line shows it is transmitting (about 1 min 51 s). Leave it alone until it finishes and unkeys itself — the line then reads "Beacon sent."
7. **See where you were heard.** Open a web browser and go to **wsprnet.org** (see below).

> **Take turns on the frequency.** — A common practice is to beacon once every ten or twenty minutes rather than every two, so you are not hogging the frequency — WSPR is shared by many stations taking turns. For hands-off repeated beaconing, leave this window open and click **Transmit** each cycle, or set up a **Beacon** action in the Scheduler.


## WSPR Dial Frequencies (USB)

Set the radio to the **dial** frequency below, in USB. The WSPR activity sits in a 200 Hz window starting 1400 Hz above the dial. If you are not sure which band is worth trying, 20 meters (14.0956 MHz) is active almost all day and is the usual place to start.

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


## Seeing Who Heard You

WSPR reports go to a public website, not back into the app. To see who heard you, open a web browser and go to **wsprnet.org**. Click **Database**, enter your callsign, and look at the list of stations that reported you — with their distances and signal levels. Reports usually appear within a couple of minutes of your transmission. There is also a map view on the site that plots every reception as a line from you to the listener, which is the clearest way to see which parts of the world a band is open to.


## Honest Limitations

> **What this window can and cannot do.** — This is the **transmit** side of WSPR. It is grounded in the published WSPR specification and verified against known reference values, but a real over-the-air decode by the WSPRnet network is the final confirmation.

- **This is the transmit window.** It sends WSPR; to decode other stations' WSPR off the air on your own screen, use the WSPR Receive window (the next chapter). To see where your own beacon reached, use wsprnet.org in a browser.
- **Plain callsigns only.** Compound or slashed callsigns (portable, prefix) use WSPR's separate hashed message format, which this window does not build yet. Use your plain home callsign.
- **Your clock must be right.** WSPR depends on accurate time. If your computer's clock is more than about a second off, your beacon starts in the wrong place and decoders may miss it. Keep your PC clock synced to internet time (Windows does this automatically; the dashboard clock has a check button too).
- **Keep it clean and low.** WSPR is a weak-signal mode designed for tiny power. Overdriving it spreads the signal and spoils it for everyone on the frequency. Calibrate your drive and resist the urge to run high power.
- **Transmitting is still gated.** The beacon honors **Receive-Only (TX-Inhibit)** and the **Standing Wave Ratio (SWR)** guard — if either is blocking transmit, the radio will not key, by design.


## Troubleshooting

- **"The Beacon message box shows a warning instead of a message."** The callsign or grid cannot be encoded. Use a plain callsign (no slash) whose number is the 2nd or 3rd character, and a 4-character grid (two letters A–R then two digits, for example FN42).
- **"I clicked Transmit but nothing happens for a while."** That is normal — it is waiting for the next even UTC minute. Watch the countdown in the status line. It can be up to two minutes.
- **"The radio never keys when the countdown reaches zero."** Check that **Receive-Only (TX-Inhibit)** is off and that the SWR guard has not tripped — both block keying on purpose. The dashboard shows a red banner when Receive-Only is on.
- **"No one reports hearing me on wsprnet.org."** Confirm your PC clock is accurate; confirm the radio is in USB on the correct dial frequency for the band; make sure the band is actually open (try 20 m); and check your transmit audio drive is reaching the radio. Low reports in a dead band are normal — try a different band or time of day.
- **"The tones sound distorted or the SWR meter jumps."** Your drive is too high. Click **Calibrate Drive…** into a dummy load, or lower the transmit audio level, and send again.
- **"I want to beacon automatically on a schedule."** This window sends on demand. For unattended repeated beaconing, leave the window open and click **Transmit** each cycle, or use the Scheduler for a Beacon action.

WSPR rounds out the in-app digital modes with a mode built for the quietest signals of all — one you can leave running at a watt and watch reach the other side of the world.


# 31. WSPR Receive (See Who You're Hearing)

*Listen on a WSPR frequency and let the app decode the tiny beacons other stations are sending — their callsign, grid, power, and how strong they reached you.*

> **In a nutshell** — Open the **WSPR Receive** window (menu: **DECODE & KEYER > WSPR Receive**), set your radio to **Upper Sideband (USB)** on a WSPR dial frequency (14.0956 MHz on 20 meters is the usual starting point), make sure your computer's clock is accurate, and click **Start**. Every even minute on the clock the app decodes whatever WSPR beacons it heard and adds them to a list — callsign, grid, power, signal strength, and audio frequency. Because WSPR works in two-minute cycles, the first stations can take up to two minutes to appear. This window only listens; it never transmits.


## What WSPR Receive Is

**WSPR (Weak Signal Propagation Reporter, pronounced "whisper")** is a tiny beacon mode. Stations around the world send one short, fixed message — their callsign, their grid square, and the power they are using — and listeners decode those beacons and report where each one was heard. The companion chapter, WSPR Transmit, covers sending your own beacon. This chapter is the other half: using IcomRigControl to *decode* the WSPR beacons other stations are sending, right on your own screen.

It works with no extra software and no external modem, straight off the radio's **Universal Serial Bus (USB)** sound card, exactly the way the other in-app digital modes do. Each station the app decodes becomes one row — called a *spot* — in a list, so you can watch, live, which parts of the world are reaching you on the band you are tuned to.

This is a genuinely different thing from the WSPR Transmit window. Transmitting puts your beacon out and relies on the worldwide WSPRnet website to tell you where it landed. Receiving decodes other people's beacons locally — nothing leaves your computer, and you see the results immediately, even with no internet connection.


## How It Works (The Two-Minute Rhythm)

WSPR runs on a strict clock. Every transmission starts one second into an **even-numbered minute** on the **Coordinated Universal Time (UTC)** clock and runs for about one minute and fifty-one seconds. Every station transmits and every receiver decodes lined up to that same boundary.

So the WSPR Receive window does not decode continuously. When you click **Start** it listens, waits for the next even minute, records one full transmission's worth of audio, and then — in the background, so it never interrupts the audio — works out every beacon hidden in that two-minute slot. Any it finds drop into the list. Then it waits for the next even minute and does it again.

> **The first spots take up to two minutes.** — Because the app only decodes on the even-minute boundary, nothing appears the instant you click **Start** — it has to wait for the next slot to begin, collect the whole slot, then decode it. Give it two to four minutes before deciding the band is quiet. The green status line at the bottom tells you exactly what it is doing ("waiting for the next even UTC minute", "collecting", "decoding").

WSPR is buried deep in the noise on purpose — you often cannot hear it by ear at all — and it leans on heavy error-correction to dig the message out. That is why the decode takes a few seconds of computer work at the end of each slot, and why a signal far too weak to hear can still decode perfectly.


## Opening The Window

On the main dashboard, open the **DECODE & KEYER** menu and click **WSPR Receive**. A window titled **WSPR Receive** opens. Across the top is a one-line reminder of what the window does. Below it is a row of buttons — **Start**, **Stop**, **Clear**, and **Open wsprnet.org** — followed by an **Audio tone (Hz)** box. Under that is the spot list with its column headings, and a gray status line runs along the bottom.

The window is non-modal, so the main dashboard — the meters, the waterfall, and the tuning controls — stays visible beside it. Tune the radio to the right WSPR frequency on the dashboard, then come back to this window and click **Start**.

![The WSPR Receive window: the Start, Stop, Clear, and Open wsprnet.org buttons and the Audio tone (Hz) box across the top; the spot list with its UTC, Call, Grid, Power, SNR, Freq, and Map columns; and the status line at the bottom.](images/4105-wspr-receive_01.png)


## The Controls

Every control in the window, and what it does:

| Control | What it does |
| --- | --- |
| **Start** | Begins listening. The app captures the radio's receive audio and decodes once per even UTC minute. Grayed out while already receiving. |
| **Stop** | Stops listening. Grayed out until you have started. The spots already in the list stay on screen. |
| **Clear** | Empties the spot list. It does not stop receiving — new spots keep arriving if you are still listening. |
| **Open wsprnet.org** | Opens the worldwide WSPR spot map and database in your web browser — handy for comparing what you are hearing with the global picture. |
| **Audio tone (Hz)** | The audio pitch of the lowest WSPR tone inside USB. Leave this at **1500**, the standard value — the decoder searches about 110 Hz either side of it, which covers the whole 1400–1600 Hz window WSPR lives in. Set it before you click Start; it is locked while receiving. The box accepts 300 to 3000 in steps of 10. |


## The Spot List, Column By Column

Each station the app decodes is one row, newest at the top. The columns are:

| Column | What it means |
| --- | --- |
| **UTC** | The time (hours:minutes, in **UTC**) the spot was decoded — the even-minute slot it came from. |
| **Call** | The transmitting station's callsign, in green. This is the plain callsign the beacon carried. |
| **Grid** | The station's 4-character **Maidenhead** grid square (for example FN42 or JO65) — enough to place them to within about 70 miles. |
| **Power** | The power the station reported transmitting, in **dBm (decibels relative to one milliwatt)**. WSPR is a low-power mode, so this is often a watt or less. It is the station's own honest declaration, not something the app measures. |
| **SNR** | The **Signal-to-Noise Ratio** — how far the signal stood above the background noise, in decibels (dB), as you received it. More negative means weaker; WSPR routinely decodes down to about −28 dB, well below what you can hear. This is an estimate (see Honest Limitations). |
| **Freq** | The audio frequency, in hertz, where the app found the signal inside the USB passband. Normally near your Audio tone setting (around 1500 Hz). |
| **Map** | A button, shown when the grid could be placed, that opens OpenStreetMap centered on that station's grid square (see below). |


## Mapping A Station

Each spot whose grid the app recognizes has a **Map** button at the end of its row. Click it and your web browser opens **OpenStreetMap** centered on that station's grid square, so you can see at a glance where the signal came from. This window deliberately has no built-in map of its own — a single click to a real map in your browser is simpler and always up to date. The **Open wsprnet.org** button at the top is the other way to see locations: it opens the worldwide WSPR map and database, which plots every reception as a line between stations.


## Listening, Step By Step

1. **Set the radio to USB on a WSPR dial frequency.** WSPR has a standard dial frequency on each band (see the table below). For 20 meters, set the radio to **14.0956 MHz, USB**. These are the *dial* frequencies — the actual tones sit about 1500 Hz above them, which is why the Audio tone box is set to 1500.
2. **Make sure your computer's clock is accurate.** WSPR depends on precise time (see Honest Limitations). Windows keeps the clock synced automatically; the dashboard clock also has a check button.
3. **Leave Audio tone at 1500 Hz** unless you have a specific reason to change it.
4. **Click Start.** The status line shows "Listening — waiting for the next even UTC minute…", then "Collecting the HH:MM UTC window…", then "Decoding…".
5. **Wait for the first decode.** At the end of the first full even-minute slot, any stations found drop into the list. If the band is open and busy you may see several at once; if it is quiet you may see none — that is normal.
6. **Leave it running.** New spots arrive every two minutes. Use **Clear** whenever you want a fresh list, or **Stop** when you are done.
7. **Click Map on any spot** to see where that station is, or **Open wsprnet.org** for the worldwide picture.


## WSPR Dial Frequencies (USB)

Set the radio to the **dial** frequency below, in USB. The WSPR activity sits in a 200 Hz window starting 1400 Hz above the dial. If you are not sure which band to try, 20 meters (14.0956 MHz) is active almost all day and is the usual place to start.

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


## Seeing More On wsprnet.org

The spots in this window are what *your* station heard. To compare with the rest of the world — who else heard the stations you are hearing, how far their beacons reached, and which bands are open where — click **Open wsprnet.org**. On the site, the **Map** view plots every recent reception as a line between the transmitter and the listener, and the **Database** view lets you look up any callsign. It is the best way to turn what you are seeing locally into the global propagation picture.


## Honest Limitations

> **What this window can and cannot do.** — WSPR receive is grounded in the published WSPR specification and verified by decoding the app's own (independently checked) WSPR transmitter back perfectly, including through added noise. A real, sustained over-the-air session on your radio is the final confirmation, and is part of the on-air testing pass.

- **Your clock must be right.** WSPR lines every station up to the even-minute boundary. If your computer's clock is more than about a second off, the app looks in the wrong place and decodes little or nothing. Keep the PC clock synced to internet time (Windows does this automatically; the dashboard clock has a check button).
- **Plain callsigns only.** Compound or slashed callsigns (portable, prefix) use WSPR's separate hashed message format, which this window does not decode yet — those stations simply will not appear. Plain callsigns decode normally.
- **One signal pass per slot.** The window decodes each two-minute slot; a very weak or garbled beacon may not come through, exactly as on any WSPR receiver. Nothing appearing in a slot usually just means nothing decodable was there.
- **The SNR is an estimate.** The Signal-to-Noise figure is a good relative guide — bigger (less negative) is stronger — but it is not calibrated to the exact reference the WSPRnet network uses, so treat it as approximate rather than an exact match to what the website would report.
- **It only listens.** Nothing in this window keys the radio. To send your own beacon, use the WSPR Transmit window.
- **The decode takes a few seconds of computer work** at the end of each slot. On a slower computer (such as a Raspberry Pi) that is still well within the two-minute window, but it is the heaviest thing the app does.


## Troubleshooting

- **"Nothing appears after I click Start."** That is normal for the first couple of minutes — the app has to wait for the next even minute, collect the whole slot, then decode it. Watch the status line. Give it two to four minutes.
- **"I never get any spots at all."** Check your PC clock is accurate (the single most common cause); confirm the radio is in USB on the correct WSPR dial frequency for the band; make sure the receive audio from the radio is actually reaching the computer (the waterfall should show the band); and try 20 meters, which is active most of the day.
- **"The waterfall shows signals but nothing decodes."** Most likely the clock, or the audio tone is off — leave Audio tone at 1500 and make sure the dial frequency is exactly right (WSPR is only 200 Hz wide). A band full of SSB voices is not WSPR; find the WSPR dial frequency.
- **"A station I can see on wsprnet.org isn't in my list."** You will only decode stations whose signal actually reaches your antenna in that slot. The worldwide site shows everyone; your window shows only what you heard.
- **"The decode seems slow."** On a slower computer the end-of-slot decode can take several seconds. That is expected and still finishes well inside the two-minute cycle.
- **"I want to see a station's location."** Click the **Map** button on its row to open OpenStreetMap at its grid square, or use **Open wsprnet.org** for the full worldwide map.

With receive added, IcomRigControl now does both halves of WSPR — beacon your own signal and watch the world's tiniest beacons arrive on your screen — the quietest conversation in all of radio, carried on a fraction of a watt.


# 32. Saving & Printing Decoded Text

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


# 33. The DX Cluster

*A live feed of who's on the air where — with one-click tuning, 'new one!' highlighting, and spot posting.*

> **In a nutshell** — A **DX cluster** is a shared, live list of stations other operators are hearing right now. Open the **DX Cluster** window, enter a cluster **Host** and your **Login call**, click **Connect**, and spots stream in. Click **Tune** on any spot to jump the radio straight to it. A gold **★** marks spots that would be a 'new one' for you, and you can post your own spots with the **Spot It** button.


## What a DX Cluster Is

A DX cluster is a worldwide network where operators post 'spots' — short reports saying 'I'm hearing this station on this frequency right now.' Connect to one and you get a live stream of what's active across the bands, contributed by hams everywhere. It's the fastest way to find rare DX, see which bands are open, and pounce on a station the moment someone hears it — without endlessly tuning around yourself.

IcomRigControl connects to a cluster over the internet, shows the spots in a table, lets you click straight onto any of them, highlights the ones you still need, and lets you contribute spots back to the network.


## Opening the Window

On the dashboard, click **DX Cluster**. A window titled **DX Cluster** opens. Along the top are the connection controls; below them a 'report a spot' row; then the live spots table; and a spot count at the bottom. It stays open beside the dashboard so you can watch the waterfall and your meters while spots roll in.

![The DX Cluster window: the Host/Port/Login call connection row with Connect, the ★ New only filter and new count, the 'Report a spot' row, and the spots table with UTC/kHz/DX/Comment/Spotter columns and Tune buttons](images/5010-dx-cluster_01.png)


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


# 34. Smart DX Spot Alerts & "New One!" Detection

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


# 35. Propagation & Band Conditions

*The solar numbers and band outlook that tell you which bands are likely open right now.*

> **In a nutshell** — Click **Propagation** to see the current solar numbers — **SFI** (solar flux), **Sunspots**, **A index**, and **K index** — a per-band day/night conditions list, and a **live band forecast** that estimates, from today's real numbers, which bands are usable **right now** from your location (or to a DX station's grid you type in), plus a color-coded **next-24-hours outlook**. In short: higher solar flux and sunspots mean the higher bands are more likely open, while high A/K numbers (geomagnetic disturbance) hurt propagation, especially on the low bands and near the poles. Click **Refresh** to pull the latest. This window is about **right now** — for planning a path on a future date, use the companion **ActivationPlanner** (see below).


## What This Tells You

Which bands are 'open' — usable for long-distance contacts — depends heavily on the Sun. Solar activity energizes the ionosphere, the upper-atmosphere layer that reflects HF signals back to Earth. The Propagation window gathers the key solar numbers and a band-by-band outlook so you can decide where to operate before you spend time tuning around: if 10 meters is wide open, that's where the DX is; if conditions are disturbed, you might drop to a lower band.

It's an at-a-glance operating assistant that pairs naturally with the DX cluster (what's being heard) and the grey-line window (when the low bands peak).


## Opening the Window

On the dashboard, click **Propagation**. A window titled **Propagation** opens, headed **Band conditions & solar data**. At the top are four big solar-number tiles; below them a list of bands with their conditions; and at the bottom a **Refresh** button and a status line.

![The Propagation window: the SFI, Sunspots, A index, and K index tiles across the top; the Live band forecast section with its DX-grid box, Forecast button, and color-coded per-band chips; the Next 24 hours (UTC) outlook grid with its legend; the modeled band-conditions list; the 'What this is' note pointing to ActivationPlanner; and the Refresh button with its status line](images/5030-propagation_01.png)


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

That list (from the solar-data service) is a broad, worldwide day/night model. The next section turns it into something aimed at **you** — your location, your paths, and the next 24 hours.


## The Live Band Forecast (Right Now)

Below the band-conditions list is the **Live band forecast — right now** section. This is IcomRigControl's own estimate, computed on your computer from today's real solar flux and K index, of how each HF band looks for **your** station at this moment. It lists every HF band (160, 80, 40, 30, 20, 17, 15, 12, and 10 meters) with a colored rating chip and a short reason.

| Chip color | Rating | What it means |
| --- | --- | --- |
| Green | Good | The band should be usable now — worth calling or tuning across. |
| Amber | Fair | Marginal — openings are possible but patchy or weak. |
| Orange | Poor | Unlikely, but not impossible on a strong signal or a brief opening. |
| Gray | Closed | Effectively shut right now — don't expect contacts. |

The short reason beside each chip tells you *why* — for example 'night — F2 ionization faded' for a high band after dark, 'daytime D-layer absorption' for 80 meters at noon, 'grey-line enhancement' when you're in the sunrise/sunset window, or 'geomagnetic storm (K=6)' when the field is disturbed. A yellow summary line above the list names the best bands right now and whether it's day or night on the path.

> **It uses your real location.** — The forecast needs to know where you are. It uses the latitude/longitude from **Settings**, or failing that your Maidenhead **grid**. If you haven't set either, the section asks you to — set your location in Settings and it will fill in. (This is the same location the Grey Line and Satellite windows use.)


## Choosing a Path (Your Location or a DX Grid)

By default the forecast is for your own location — a general 'what can I work from here' picture. But propagation is really about a **path** between two points, so you can aim it at a specific DX station.

1. In the **DX grid** box, type the Maidenhead grid square of the station or area you want to work — at least the first four characters, for example **IO91** (England) or **PM95** (Japan). Leave it blank for a general forecast from your location.
2. Click **Forecast**.
3. The line below the box shows the path: its distance in kilometers and the beam heading in degrees (for example 'Path to IO91: 6,340 km, bearing 46°'). The band ratings and the outlook then reflect that path — its length and whether it's in daylight or darkness at the midpoint.

A grid square is the short letter-and-number location code hams exchange (yours is on your QRZ page, or the program can show it). Four characters is enough; more is fine and simply ignored for this estimate.

> **Why the midpoint matters.** — For a long path, what counts is the ionosphere in the *middle* — a path from a dark evening here to a sunlit morning there is 'lit' where it bounces. The forecaster figures day or night at the path's midpoint, which is why a DX path can rate differently from your local conditions.


## The Next-24-Hours Outlook

Under the forecast is the **Next 24 hours (UTC)** grid — one row per band, and across each row 24 small colored cells, one per hour, left-most = now. The colors are the same green/amber/orange/gray Good/Fair/Poor/Closed scale, so you can see at a glance when a band opens and closes through the day and night. Hover a cell to see its hour. A legend sits just below the grid.

Read it to time your operating: a band that's gray now but turns green in a few hours tells you when to come back; the low bands greening up after dark and the high bands greening at your midday are the classic daily rhythm, shown at a glance.

> **The outlook moves the Sun, not the space weather.** — Across those 24 hours only **day and night** change — today's solar flux and K index are held **steady** the whole way across. That's deliberate and honest: nobody can predict tomorrow's solar weather from a live number, so the outlook shows how the openings shift purely as the Sun sweeps the path, assuming conditions hold. If a solar storm blows in overnight, reality will differ — predicting *that* is exactly the job of the forward-looking VOACAP planner described next.


## What This Is — and What ActivationPlanner Is For

It's worth being clear about what this forecaster is, so you trust it for the right things. It is a **live, right-now estimate** — a transparent rule of thumb that combines today's actual solar numbers with the deterministic geometry of day, night, and the grey line. It is **not** a physics simulation: it does not compute an exact Maximum Usable Frequency (**MUF**, the highest frequency the ionosphere will reflect on a path) or predicted signal strengths. Treat its ratings as a well-informed starting point, not a guarantee — real openings can beat it, and the DX cluster and waterfall always show you what's truly happening.

If what you want is the **other** kind of answer — 'for a trip three weeks from now, statistically what are my best bands and times from this spot to that one?' — that is a forward, statistical prediction, and it's the job of a full propagation engine called **VOACAP (Voice of America Coverage Analysis Program)**, the long-established model the serious planning tools use.

> **The companion planner: ActivationPlanner.** — IcomRigControl is the **live, at-the-radio** tool — 'what can I work right now?' For forward planning — picking the band and hour for a path on a future date, with real VOACAP point-to-point predictions and antenna modeling — use the author's companion program **ActivationPlanner** (KE4CON), which is built around exactly that. It's free and open source at github.com/KE4CON/ActivationPlanner. The two pair up: this window for now, ActivationPlanner for planning ahead. They're separate programs on purpose — different jobs — and you only need ActivationPlanner when you want the forward-looking view.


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
- **"The live forecast says to set my location."** It needs your latitude/longitude or grid. Open **Settings**, enter your location (or grid), save, then reopen the Propagation window. It's the same location the Grey Line and Satellite windows use.
- **"I typed a DX grid but the path didn't change."** Enter at least the first four characters of a valid Maidenhead grid (e.g. **IO91**), then click **Forecast**. If the box is blank or too short, the forecast stays on your own location and the line says so.
- **"The 24-hour outlook looks the same no matter the solar numbers I imagine."** The outlook holds today's solar flux and K index steady and moves only day/night — so across the row, only the Sun changes. For a forecast that accounts for *future* solar weather on a future date, use ActivationPlanner's VOACAP (see 'What this is').

The next chapter covers grey-line timing — using sunrise and sunset to catch the enhanced low-band DX window.


# 36. Grey-Line DX Timing

*Catching the enhanced propagation window along the sunrise/sunset line.*

> **In a nutshell** — The **grey line** is the band of twilight that circles the Earth at sunrise and sunset, where low-band (160/80/40 m) propagation is briefly enhanced and DX can be worked that's impossible at other times. The **Grey Line** window shows your sunrise and sunset, tells you whether a grey-line window is **active now** (or how long until the next one), and reminds you the low bands are the place to be. It uses your location from Settings, so set your latitude and longitude there first.


## What the Grey Line Is

As the Earth turns, there's always a line where day meets night — the **terminator**, or 'grey line'. Right along that twilight band, the ionosphere is in a special state: the layer that absorbs low-band signals by day (the D layer) fades just as the reflecting layers are still up, so for a window of roughly half an hour around your sunrise and sunset, signals on 160, 80, and 40 meters can travel enormous distances with little loss.

The practical upshot: at your sunrise or sunset you can often work low-band DX — especially stations whose own sunrise/sunset lines up with yours — that simply isn't reachable in full daylight or the dead of night. The grey line is a favorite trick of low-band DX chasers, and this window tells you when yours is happening.


## Opening the Window

On the dashboard, click **Grey Line**. A window titled **Grey Line**, headed **Grey-line DX timing**, opens. It shows your location, your sunrise and sunset times, a live status line, a low-band note, and a **Refresh** button.

![The Grey Line window: your location, the Sunrise and Sunset times, the gold live-status line (grey line now, or next in …), and the low-band DX note](images/5040-grey-line_01.png)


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


# 37. Phone Push Alerts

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

That completes the DX and propagation tools so far. The next chapter covers the NCDXF Beacon Monitor — following the international beacon network to see which bands are open.


# 38. NCDXF Beacon Monitor (Propagation by Region)

*Watch 18 worldwide beacon stations take turns on five bands, and let the program show you which parts of the world you can reach right now.*

> **In a nutshell** — Click **Beacons** in the **DX & PROPAGATION** menu. A window opens that always knows which of 18 worldwide beacon stations is transmitting this very second. Click a band button — **20m**, **17m**, **15m**, **12m**, or **10m** — and IcomRigControl tunes your radio to that beacon frequency in CW so you can listen. As each beacon comes around, the window reads your S-meter and colors a table: green means you're hearing that part of the world strongly, red means barely, gray means not at all. Click **🗺 World map** to see the same thing drawn on a map of the globe. In plain terms, it tells you where on Earth the band is open right now.


## What The Beacon System Is

The **Northern California DX Foundation (NCDXF)** and the **International Amateur Radio Union (IARU)** jointly run the **International Beacon Project (IBP)**: 18 small beacon transmitters spread around the world, all keeping a shared, tightly-synchronized schedule. They take turns on five frequencies, one beacon at a time, so that at any given second you know exactly which beacon is on the air and on which band — no decoding and no guesswork needed.

Each beacon, when its turn comes, sends its callsign in Morse code (CW) at 22 words per minute, then four one-second dashes at decreasing power: 100 watts, 10 watts, 1 watt, and 100 milliwatts. So even *how much* of the sequence you can hear tells you how strong the path is — hearing only the callsign and the first dash means a marginal opening, while hearing all four dashes means a very strong one.

Because the whole system is driven by clocks locked to satellite time, it is a free, always-on, worldwide propagation probe. It answers the everyday operating question: if I call CQ on 15 meters right now, who out there will actually hear me? IcomRigControl uses that fixed schedule to show you the answer, band by band and region by region.


## The Five Frequencies And The Eighteen Beacons

The beacons rotate through five frequencies, one for each of the five upper high-frequency bands. The band buttons in the window carry these exact labels:

| Band button | Frequency | Amateur band |
| --- | --- | --- |
| 20m | 14.100 MHz | 20 meters |
| 17m | 18.110 MHz | 17 meters |
| 15m | 21.150 MHz | 15 meters |
| 12m | 24.930 MHz | 12 meters |
| 10m | 28.200 MHz | 10 meters |

There are 18 beacon stations, and each has a fixed place in the rotation. Here they are in their schedule order (the number on the left is the slot number you'll see in the table's **#** column) and where each one sits in the world:

| # | Call | Location | Region |
| --- | --- | --- | --- |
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

Each beacon transmits for **10 seconds** on a band, then steps up to the next band while the next beacon takes its place. Every beacon returns to any given band once every **3 minutes**. The whole cycle is locked to the clock, so IcomRigControl can work out exactly who is where at any instant without having to hear anything at all.


## Opening The Window

On the main dashboard, find the **DX & PROPAGATION** menu and click **Beacons**. A window titled **NCDXF Beacon Monitor** opens. It is non-modal — it stays open beside your main dashboard, so your meters, PTT indicator, and TX-Inhibit banner all stay visible while you watch the beacons.

![The NCDXF Beacon Monitor window: the “Transmitting now” banner with its “Next in” countdown, the 20m/17m/15m/12m/10m band buttons, the color legend (strong/fair/weak/none), the 18-row beacon table with its #, Call, Location, Region and Best signal (session) columns, and the Stop tuning, Reset signals and 🗺 World map buttons along the bottom.](images/5060-ncdxf-beacon-monitor_01.png)

At the very top the window shows the heading **NCDXF / IARU International Beacon Project** and a one-line reminder: “18 beacons share 5 frequencies on a 3-minute cycle. Tune a band to hear who's propagating.”


## Reading The “Transmitting Now” Banner

Just below the heading is a dark banner with two readouts:

- **Transmitting now** — the beacon that is on the air this second on the band you have tuned (or on 20 meters as a reference if you haven't tuned yet). It reads as callsign, location and band together, for example “JA2IGY (Japan) on 20m”.
- **Next in** — a countdown in seconds (for example “7s”) to the end of the current 10-second slot, so you know how long the beacon on the air has left before the next one takes over.

> **The clock does the work.** — You do not have to hear anything for the **Transmitting now** banner to be correct. The schedule is fixed and tied to the clock, so the banner is driven entirely by your computer's time. It is live and ticking the moment you open the window, even before you tune to a band.


## Listening To A Band

The row of band buttons — **20m**, **17m**, **15m**, **12m**, **10m** — is how you start actually listening. Click one and IcomRigControl tunes your radio to that beacon frequency and switches it to **CW** mode.

1. Make sure you are connected to the radio (see the Connecting chapter). If you are not, clicking a band shows a status line asking you to connect first.
2. Click the band you want to survey — for example **15m**.
3. The program tunes the radio to 21.150 MHz in CW. The label at the bottom right changes to, for example, “Listening on 15m (21.150 MHz, CW)”.
4. Leave it running. From now on, every beacon that comes up on that band gives the window a chance to measure your signal and fill in the table.

At the bottom of the window are two more controls for this. **Stop tuning** stops the signal measuring (the schedule banner and table keep running, but the radio is left where it is and no more readings are taken); the label returns to **Not tuned**. **Reset signals** clears every measured signal from the table so you can start a fresh survey — handy when you switch bands or antennas.

> **Clicking a band moves your radio.** — The band buttons retune your actual radio and switch it to CW. That is the whole point — the window has to put the radio on the beacon frequency to hear the beacons. If you want to keep your radio where it is and only watch the schedule, don't click a band button (or click **Stop tuning** after you have). This window never transmits — it only listens and reads your meter.


## Reading The Beacon Table

The main table has one row per beacon, 18 in all. The beacon transmitting right now on the tuned band is highlighted with a soft gold background that moves down the list as the cycle advances, so you can see the rotation step through the stations. The columns are:

| Column | What it means |
| --- | --- |
| # | The beacon's slot number (0 to 17) in the fixed schedule. |
| Call | The beacon's callsign, in a monospace font. |
| Location | Where the beacon is (country or territory). |
| Region | The broad part of the world — North America, Europe, Asia, Africa, Oceania or South America. This is what makes the table a propagation map in words. |
| Best signal (session) | The strongest reading your S-meter showed from that beacon since you started listening, with the local time it was heard. Blank until the beacon has been heard at least once. |

To avoid being fooled by the Morse callsign burst at the start of each slot, the window only samples your S-meter during the steady middle of a beacon's 10-second turn (roughly seconds 3 through 8). It keeps the *best* reading it has seen, so a brief fade later on doesn't erase a good measurement.


## The Color Legend

The **Best signal** value is color-coded like a traffic light, and the same four colors appear in the legend row above the table (labeled **Signal:** with the swatches **● strong**, **● fair**, **● weak** and **● none**):

| Color / swatch | Legend word | Meaning | S-meter |
| --- | --- | --- | --- |
| Green | strong | The band is wide open to that region. | S7 and up |
| Amber | fair | A workable but modest opening. | S4 to S6 |
| Red | weak | Marginal — only the strongest signals will make it through. | S1 to S3 |
| Gray | none | Nothing heard from that beacon yet. | no signal |

So after a cycle or two of listening, a glance down the colored column tells you the story: lots of green next to “Europe” and “Asia” means the band is open long-distance to the east; everything gray except your own region means the band is short or closed.


## The World Propagation Map

The table tells you propagation by *region* in words. The **🗺 World map** button turns that same information into a picture. Click it (it's at the bottom of the Beacons window, next to **Stop tuning** and **Reset signals**) and a window titled **NCDXF Beacon Propagation Map** opens.

You are looking at a map of the world with the 18 beacon stations drawn where they actually sit on the globe. The best signal you've heard from each beacon this session — the same thing the table measures — is shown as the *color of each beacon's dot*. A legend across the top of the map spells out every mark:

| Mark on the map | Meaning |
| --- | --- |
| Green dot (● strong) | Strong path — you're hearing that part of the world well. |
| Amber dot (● fair) | A fair opening. |
| Red dot (● weak) | Weak, marginal. |
| Gray dot (● not heard yet) | Nothing heard from that beacon yet this session. |
| White ring + callsign (○ transmitting now) | The beacon transmitting right now on the band you are tuned to. |
| Red diamond (◆ your station) | Your own station, placed from the latitude and longitude in Settings. |

The white ring is the live part: every 10 seconds it jumps to the next beacon, so it travels around the map as the rotation steps through all 18 stations. The colored dots fill in as you listen — after a full 3-minute cycle (or a few), the map shows your propagation footprint at a glance: which continents are green (open), which are red (marginal), and which are gray (closed) right now, on that band.

The map window carries the same explanation in a panel at the bottom titled **What this map shows (click to open)**, so it explains itself even away from this manual. The coastline is real public-domain map data, drawn plainly so it reads the same under every app theme, and the whole thing works offline — there is nothing to download and no internet map service involved.

> **The map only draws — it never touches the radio.** — The World map window is purely a display. It shows what the Beacons window has already measured; it never tunes or keys the radio. All the tuning happens back in the Beacons window with the band buttons. You can leave the map open beside the Beacons window and watch both at once.


## How To Use It In Practice

1. Open **Beacons** and click the band you're thinking of operating — say **15m**.
2. Let it run for one full 3-minute cycle so every beacon has had at least one turn.
3. Look down the **Region** and color columns (or open the **🗺 World map**). Lots of green in “Europe” and “Asia” means 15 meters is open long-distance to the east; all gray except North America means the band is short or closed.
4. Click **Reset signals**, switch to another band button, and compare. If **20m** shows green everywhere but **10m** stays all gray, work the lower band.

> **One glance tells the story.** — Leave the Beacons window tuned to a band and open the **🗺 World map** beside it. A map that turns green across Europe and Asia means the band is open to the east. A map that stays gray except near your own red diamond means the band is short or closed. You don't have to read a single number to know whether it's worth calling CQ.


## Honest Limitations

> **What the signal colors can and can't tell you.** — The S-meter reading is relative. It tells you strong-versus-weak-versus-nothing reliably, which is exactly what you need to judge an opening — but the exact dBm number shown depends on the radio's meter calibration (an ongoing accuracy item) and shouldn't be treated as a laboratory measurement. Trust the green/amber/red/gray verdict; don't read too much into the precise decibel figure.

- **One band at a time.** The signal survey (the colors) applies only to the band you have tuned. The schedule banner — who's on the air — is always live for all bands, but the colored measurements are for the tuned band only.
- **The colors come from what you've heard.** A dot or table cell is only as good as the listening you've done on that band. Give it a full cycle before reading too much into the gray entries — gray can simply mean “not heard *yet*” rather than “no path”.
- **Beacon positions are approximate.** Each dot is placed from the beacon's published grid-square locator, accurate to within a few miles — plenty for a world propagation picture, but not a survey-grade position.
- **Receive only.** Nothing in this window or the map transmits. It tunes the radio to listen, reads your meter, and draws the result — that's all.


## Troubleshooting

- **"Clicking a band does nothing, or the status says to connect first."** You are not connected to the radio. Connect (see the Connecting chapter), then click the band button again.
- **"The table never fills in any signals."** Make sure you actually clicked a band button — the bottom label should read “Listening on …”, not **Not tuned**. Then confirm the radio really is on that frequency and in CW, and that an antenna is connected.
- **"All rows stay gray even though the band sounds busy."** Beacons are low-power signals and only register in their own 10-second slot. Random activity on the frequency won't count. Give it a full 3-minute cycle, and check that your S-meter is reading at all on the main dashboard.
- **"The 'Transmitting now' beacon doesn't match what I hear."** The schedule is locked to world time. If your computer's clock is off by several seconds, the displayed beacon can be one slot early or late. Check your PC clock (the dashboard clock's sync button can tell you if it's off).
- **"I want it to stop tuning my radio around."** Click **Stop tuning**. The schedule banner keeps displaying, the radio is left exactly where it is, and no more signal sampling happens.
- **"The map is all gray."** You either haven't tuned a band yet, or haven't listened long enough. Go back to the Beacons window, click a band button, and let a full cycle run; the dots will color in as each beacon is heard.
- **"My own station (the red diamond) is in the wrong place or missing."** The diamond comes from the latitude and longitude in Settings. Set your station location there and reopen the map.

The next chapter covers Satellite Tracking and Doppler auto-tune — predicting amateur-satellite passes and following a bird through the sky.


# 39. Satellite Tracking and Doppler Auto-Tune

*Predict amateur-satellite passes over your location, see where a bird is in the sky, and let the program keep your receiver tuned through a pass by itself.*

> **IC-705 only** — The **Satellites** item appears only when your selected radio is the **IC-705**. Amateur satellites work on the 2-meter and 70-centimeter bands, which the HF-only IC-7300 and IC-7300MK2 cannot tune — so the window is hidden on those radios, the same way D-STAR and GPS are. Pick your radio in **Settings**.

> **In a nutshell** — Click **Satellites** on the main dashboard (the **DX & PROPAGATION** menu). Pick an amateur satellite from the list, click **Update elements** once (it needs internet) to download the latest orbit data, and the window shows a round sky map, a list of the satellite's next passes over your location, and the exact frequencies to listen on — already corrected for Doppler. Turn on **Doppler auto-tune** and the program keeps your receiver tuned through the whole pass by itself. It only tunes for listening — it never transmits for you. A **World map** button draws the satellite's path over the Earth.


## What This Does and Why Doppler Matters

Amateur-radio satellites are small radios in **Low Earth Orbit (LEO)** — a few hundred kilometers up, circling the whole planet in about 90 minutes. For roughly 5 to 15 minutes at a time, one is above your horizon and you can talk through it. To work it you need to know two things: where to point an antenna, and what frequency to use.

The frequency is the tricky part. Because the satellite is moving fast — thousands of kilometers per hour — the **Doppler shift** moves the frequency you hear, exactly the way a passing siren drops in pitch. When the satellite is coming toward you its signal arrives higher than its true frequency; as it moves away, lower. Over one pass the shift can swing several kilohertz on the 70-centimeter band, more than enough to lose the signal if you just park on the published frequency. Doppler correction means continuously nudging your dial to follow that swing. Doing it by hand is fiddly; this window does the arithmetic and, if you let it, the tuning.

> **This predicts and tunes — it does not aim or transmit.** — The window tells you where to point, but it does not turn an antenna rotator (there is none in this version) and it never transmits for you. For the popular **FM voice** satellites, a handheld beam pointed roughly the right way plus the corrected receive frequency is usually enough to get started.


## Opening the Window

On the main dashboard, click **Satellites** in the **DX & PROPAGATION** menu. A window titled **Satellite Tracking** opens. It is non-modal — it stays open beside your main dashboard, so your meters, PTT indicator, and TX-Inhibit banner remain visible. Across the top are the satellite picker and the **Update elements**, **Import TLE…**, and **World map** buttons; below them a line showing your location and a status line about the orbit data. Below that, a green status line tells you what the selected satellite is doing. The left side holds the round sky plot; the right side holds the live readout and the next-passes list; and along the bottom is the **Doppler auto-tune** toggle.

![The Satellite Tracking window: the satellite drop-down with Update elements, Import TLE and World map buttons, the location and element-status lines, the green sky-status line, the circular sky plot on the left, the Az/El/Range/Downlink/Uplink readout and the next-passes table on the right, and the Doppler auto-tune toggle along the bottom.](images/5070-satellite_01.png)


## Loading Orbit Data (TLE)

Before anything can be tracked, the program needs **orbital elements** — a small text description of each satellite's orbit, called a **Two-Line Element set (TLE)**. These change slightly every few days as orbits drift, so they must be kept fresh. The status line under the buttons tells you what is loaded, for example "Loaded 90 satellite element set(s). (elements from 2026-12-05 09:14)".

1. Click **Update elements**. The program downloads the current amateur-satellite TLE set from Celestrak (a long-standing free public source) and saves it on your computer. You will see the status line change to show how many satellites were loaded and the date of the data.
2. The data is cached under **Documents\IcomRigControl\tle**, so the next time you open the window it loads automatically.
3. Refresh it (click **Update elements**) every week or so, and always before an important pass — stale elements point at the wrong part of the sky.

> **No internet in the field? Import by hand.** — On a computer that does have internet, open `https://celestrak.org/NORAD/elements/gp.php?GROUP=amateur&FORMAT=tle` in a web browser and save the page as a file (for example `amateur.tle`). Copy it to the field computer, then click **Import TLE…** in the Satellite window and choose that file. This is the exact same data, loaded by hand.

Your location comes from **Settings** — the APRS latitude and longitude (the same location the APRS and Grey Line features use). If it is not set, the line near the top reads "Location not set — set your latitude/longitude in Settings (the APRS location)." and the window cannot compute passes. Set your location in Settings first; otherwise the top of the window shows the location it is using, such as "Observer: 40.100, -88.200".


## Choosing a Satellite

Pick a satellite from the drop-down list at the top (its placeholder reads "Select a satellite…"). IcomRigControl ships with a curated list of satellites an IC-705 — or any 2-meter / 70-centimeter radio — can actually work, with their published frequencies already built in. Your choice is remembered for next time.

| Satellite | Kind | Uplink (you transmit) | Downlink (you listen) | Notes |
| --- | --- | --- | --- | --- |
| SO-50 | FM voice | 145.850 MHz (67.0 Hz tone) | 436.795 MHz | The most popular beginner FM bird. |
| AO-91 | FM voice | 435.250 MHz | 145.960 MHz | Avoid during eclipse (battery). |
| ISS (FM repeater) | FM voice | 145.990 MHz (67.0 Hz tone) | 437.800 MHz | The Space Station's cross-band voice repeater, when active. |
| PO-101 | FM voice | 437.500 MHz (141.3 Hz tone) | 145.900 MHz | Active by schedule. |
| RS-44, FO-29, AO-7, AO-73, JO-97, TO-108 | Inverting linear (SSB/CW) | ~145 or ~435 MHz band | opposite band | A band of frequencies, not one channel. |
| ISS (APRS) | Packet | 145.825 MHz | 145.825 MHz | The Space Station's APRS digipeater (simplex). |

The two broad kinds matter. **FM voice** satellites work like a cross-band repeater in the sky: you transmit FM on the uplink (often with a sub-audible **Continuous Tone-Coded Squelch System (CTCSS)** tone the table lists), and you listen on the downlink. These are the easy ones. **Inverting linear** satellites carry a whole slice of spectrum for SSB and CW; as your uplink frequency goes up, your downlink frequency goes down. The readout shows the center of each band, and you pick a clear spot within it.


## Reading the Sky Map and Live Readout

On the left is the **sky plot** — a radar-style circular map of your sky. The center is straight up (90° elevation); the outer rim is the horizon (0°). North is at the top, and the compass runs clockwise (east to the right). A bright green dot is the satellite's position right now; when it is below the horizon the dot is absent. A faint green arc traces the path of the next pass across your sky, so you can see from which direction it will rise and set. The green status line above reads "★ [name] is UP — [N]° elevation." when the bird is overhead, or tells you it is below the horizon and to see the next pass below.

To the right, the live readout updates every second while the satellite is up. It shows four lines:

| Line | What it means |
| --- | --- |
| Az / El | Azimuth (compass bearing, 0–360°) and elevation (height above the horizon, 0–90°) — where to point an antenna. |
| Range | Distance to the satellite in kilometers, and whether it is approaching or receding, and how fast (in km/s). |
| Downlink | The frequency to set your receiver to right now, already Doppler-corrected, with the mode and the current shift in kHz. This is the important number. |
| Uplink | The frequency to transmit on so the satellite hears you on channel, also corrected. Use this to set your transmit dial by hand — the program does not transmit for you. |


## The Next-Passes List

Below the readout is a table headed **Next passes (24 h)** — the satellite's passes over your location for the next day. Favor the high-elevation passes; they are the ones worth setting an alarm for. The columns are:

| Column | What it means |
| --- | --- |
| Start (local) | When the satellite rises above your horizon (acquisition of signal), shown as day and time in your local time. |
| Max el | The highest elevation the pass reaches. A higher number means a longer, stronger, easier pass; a 10° pass skims the horizon, an 80° pass goes nearly overhead. |
| Dir | The compass direction it rises from and sets toward, for example "SW→NE". |
| Length | How long the satellite is above the horizon, in minutes and seconds. |


## Doppler Auto-Tune (Receive Only)

Along the bottom is the **Doppler auto-tune** toggle. When off it reads "Doppler auto-tune: OFF". Turn it on and it reads "Doppler auto-tune: ON (RX)". Whenever the selected satellite is above the horizon and your radio is connected, the program sets the radio to the downlink mode once (FM for the FM birds, USB for the linear ones), then continuously retunes the radio to the Doppler-corrected downlink frequency as the satellite moves, so the signal stays put in your speaker. It re-tunes only when the correction has moved enough to matter (about 20 Hz), so it is gentle on the radio. The status line beside the toggle shows the frequency it last set, for example "Auto-tuning downlink: 436.7950 MHz (receive only)."

> **This is receive-only by design.** — Auto-tune never keys your transmitter — it only moves the dial so you can listen. For the uplink you watch the **Uplink** readout and set your transmit frequency by hand (and, on the FM birds, switch on the CTCSS tone the table lists). This keeps you in control of every transmission, which is why the SWR guard and TX-Inhibit are never in question here. Turn the toggle off at any time to take the dial back.

> **It needs a connected radio and a satellite that is up.** — If you turn the toggle on without a satellite selected, or with the radio not connected, the status line tells you the missing condition ("Connect the radio first.") and the toggle switches itself back off. While waiting for a pass, it shows "Waiting for the satellite to rise…".


## Working Your First FM Satellite

1. In **Settings**, make sure your latitude and longitude are set.
2. Open **Satellites**, click **Update elements**, and pick **SO-50** from the list.
3. Look at the **Next passes (24 h)** table and wait for one with a decent **Max el** (30° or more is comfortable).
4. A few minutes before the start time, connect the radio and turn on **Doppler auto-tune** so your receiver is ready.
5. When the pass begins you will hear activity on the auto-tuned downlink. To call, set your transmit frequency to the **Uplink** value shown, enable the listed CTCSS tone on the radio, and make short calls with your callsign — point your antenna toward the **Az** bearing in the readout.
6. As the pass goes on, the downlink keeps itself tuned; nudge your uplink by hand to match the **Uplink** readout if signals drift.


## The World Map

The sky plot shows the satellite in your sky — handy for aiming an antenna. The **World map** shows the bigger picture: where the satellite is over the Earth, where it is heading, and whether it can hear you at all. Click the **World map** button at the top of the Satellite window (next to **Import TLE…**). A separate window titled **Satellite World Map** opens for the satellite you have selected; its heading reads "[name] — ground track". It updates once a second and is non-modal, so you can leave it open beside everything else.

The map is a flat map of the world (the common equirectangular view: longitude left-to-right, latitude top-to-bottom, with the equator across the middle). A small color key across the top — **● satellite**, **● footprint**, **— ground track**, **◆ your location** — matches four things on the map:

| On the map | What it is |
| --- | --- |
| Green dot | The sub-satellite point — the spot on the ground directly beneath the satellite right now. As the satellite orbits, this dot moves. |
| Green shaded circle | The footprint — the area of the Earth that can currently hear the satellite (and that it can hear). If your red diamond is inside this circle, the satellite is above your horizon and workable. |
| Yellow line | The ground track — the path the sub-satellite point follows over roughly one full orbit. The line breaks where it runs off one edge of the map and continues on the other; that is the same orbit wrapping around the globe, not a gap. |
| Red diamond | Your location, from your latitude and longitude in Settings. If they are not set, the diamond does not appear. |

The map's coastlines are drawn from public-domain world map data built into the program, so the map works with no internet connection once the orbit data is loaded. Underneath the map, a line of text gives the exact numbers for this instant — the sub-satellite point's latitude and longitude, the satellite's altitude in kilometers, and the radius of its footprint in kilometers — for example: "Sub-point 12.4°N, 73.9°W   altitude 806 km   footprint radius 3100 km".

> **The map only draws.** — This window does not tune or key the radio — it just shows where the satellite is. Watch the green footprint circle sweep toward your red diamond: when its edge reaches you, the pass is starting; when the circle covers you, the satellite is workable; when it moves past you, the pass is ending. Close the window any time; it stops updating when closed.


## Honest Limitations

- **No antenna rotator control** in this version. The window tells you where to point (the Az/El readout and the sky map); aiming a motorized antenna is still manual. Automatic az/el tracking is a planned future addition built on the same orbital math.
- **Receive-only auto-tune.** The uplink is shown only for manual tuning; the program never transmits for you, by design.
- **LEO satellites only.** The tracker uses the near-earth orbital model, which covers essentially every workable amateur satellite. It deliberately refuses deep-space or geostationary objects (it will say "is in a deep-space orbit this tracker doesn't support") rather than show wrong numbers.
- **Elements must be fresh.** Orbit data more than a week or two old points at the wrong place. Click **Update elements** regularly.
- **Not yet confirmed against a real pass.** The orbital math is verified against the official industry test vectors, and the frequencies against AMSAT's published data, but the sky plot, the world map, and end-to-end operation against a live satellite are still pending a real on-air session on the hardware.


## Troubleshooting

- **"No orbital elements loaded."** Click **Update elements** (needs internet), or **Import TLE…** with a file you downloaded by hand (see Loading Orbit Data above).
- **"No elements found … Try Update elements."** The satellite you picked is not in the loaded TLE file — it may be inactive, or the file is old. Click **Update elements** to refresh.
- **"Location not set" and no passes appear."** Set your latitude and longitude in **Settings** (the APRS location), then reopen the window.
- **"The passes list is empty even with a location set."** The satellite may simply have no passes in the next 24 hours from your location, or the elements are stale — refresh them with **Update elements**.
- **"Auto-tune does nothing."** Check the radio is connected, the satellite is above the horizon (the green line shows it is UP), and the satellite actually has a downlink. The status line beside the toggle names whichever condition is not met.
- **"The downlink frequency looks a few kHz off the published value."** That is the Doppler correction doing its job — the shift is largest at the start and end of a pass and passes through zero at the closest point.
- **"I don't want it tuning my radio."** Turn **Doppler auto-tune** off. The sky map, passes, and readouts keep working.
- **"Clicking World map does nothing / it says to pick a satellite first."** Select a satellite that has orbit data loaded first, then click **World map**.
- **"The world map shows the grid and overlays but no continents."** The built-in coastline data could not be read. The satellite dot, footprint, and track are still correct; this only affects the background.
- **"The yellow track looks like it jumps across the map."** That break is the orbit crossing the left/right edge of the map (the ±180° line); it is the same continuous orbit, just wrapped.

The next chapter opens the APRS, D-STAR & IC-705 section, starting with the HF APRS station — receiving and messaging APRS on the high-frequency bands.


# 40. The HF APRS Station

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

![The HF APRS window: the Start Receive / Stop buttons with the frequency reminder, the station list (Heard / Station / Position / Info-Comment columns with an aprs.fi button per row), the Messages panel with the To/Message boxes, Send, and Auto-ACK, and the green status line at the bottom](images/6010-hf-aprs-station_01.png)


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


# 41. The APRS Beacon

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

![The dashboard APRS beacon row: the blue status text, the Send Beacon button, and the Auto Beacon: ON/OFF toggle](images/6020-aprs-beacon_01.png)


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

The next chapter covers D-STAR digital voice on the IC-705.


# 42. D-STAR (DV) — IC-705 Only

*Setting your digital-voice call signs and message, switching to DV mode, and seeing who is calling you — on the IC-705.*

> **In a nutshell** — If your radio is an IC-705, a **D-STAR** item appears in the **DECODE & KEYER** menu. Click it to open a window where you type your call signs and a short message, send them to the radio, switch the radio to **DV** mode, and watch who is calling you. For a simple local contact, click **Simplex CQ**, then **Set TX Calls**, then **Switch radio to DV mode**, and talk. This window appears only for the IC-705 — the IC-7300 and IC-7300MK2 do not have D-STAR.


## What D-STAR Is

**D-STAR (Digital Smart Technologies for Amateur Radio)** is a **Digital Voice (DV)** mode. Instead of your voice going out as an old-fashioned analog signal, the radio turns it into digital data. Along with your voice, the radio also sends four **call signs** that tell the D-STAR network who you are and where you want your signal to go.

This window is where you set those four call signs, set a short text message that rides along with your transmission, put the radio into DV mode, and read back the call signs and message from stations you hear. It does not control audio — you still talk into the microphone and the radio does the digitizing. Think of it as the 'who am I and who am I calling' control panel for D-STAR.

| Call sign | Full name | What it means |
| --- | --- | --- |
| MY | My call sign | Your own call sign, plus an optional short 4-character note (a location or radio name). |
| UR | Your call sign | Who you are calling. For a general call this is the special word CQCQCQ (D-STAR for 'calling anyone'). |
| RPT1 | Repeater 1 (access repeater) | The D-STAR repeater your radio talks to directly. Leave blank for a direct (simplex) contact. |
| RPT2 | Repeater 2 (gateway / link) | The repeater's internet gateway or linked repeater. Leave blank for a direct contact. |

For a **direct (simplex) contact** — two radios talking to each other with no repeater in between — you only need **MY** set and **UR** = CQCQCQ, with RPT1 and RPT2 left blank. For a **repeater contact**, you also fill in RPT1 and RPT2 (your local D-STAR repeater's own documentation lists the exact call signs to use).


## This Window Is IC-705 Only

> **The button only shows for the IC-705.** — D-STAR is a feature of the IC-705 radio. The IC-7300 and IC-7300MK2 do not have D-STAR, so the **D-STAR** button is hidden when the program is set to one of those radios. If you do not see the button, the program is not set to the IC-705 — see the Troubleshooting section at the end of this chapter.


## Opening The Window

First, make sure the program is set to the IC-705. The radio model is chosen in **Settings**, and it takes effect after you restart the program; the model badge at the top of the main window should read **IC-705**. Then click **D-STAR** in the **DECODE & KEYER** menu. A window titled **D-STAR (DV) — IC-705** opens. It is non-modal, so it stays open beside your main dashboard and you can keep using everything else.

![The D-STAR (DV) — IC-705 window: the Switch radio to DV mode button at top, the MY call sign box with its note box and Set MY Call button, the TX routing call signs area with UR/RPT1/RPT2 and the Set TX Calls and Simplex CQ buttons, the TX message box with Set Message, and the Received (DV) panel with Caller/Called/Repeaters/Message, Read last RX, and the Auto RX toggle](images/6030-dstar_01.png)

Across the top of the window is a short reminder line: set your call signs and message, then switch to DV mode, and for a local or simplex contact use **UR = CQCQCQ** with the repeater fields blank. Below that the window is laid out top to bottom in the order you normally use it.


## Switching The Radio To DV Mode

At the very top is a **Switch radio to DV mode** button. D-STAR only works when the radio is in DV mode, so click this once — usually after you have your call signs set. The status line at the bottom of the window confirms 'Switched to DV mode.' You can also change to DV from the main dashboard's mode controls; this button is just the handy one right here.


## Setting Your MY Call Sign

In the **MY call sign (your own)** box, type your own call sign — for example, KE4CON. In the small box to the right of it you may type a 4-character **note**: a short label such as your state (IL) or a radio name. The note is optional and can be left blank. When you have both the way you want them, click **Set MY Call**. The status line confirms 'MY call set to …'.

> **You only set this once.** — The program remembers your MY call sign, note, UR/RPT call signs, and TX message between sessions, so you do not have to retype them every time you open the window. They are filled in for you the next time.


## Setting The TX Routing Call Signs

The **TX routing call signs** area has three boxes, one per line:

| Box | What to type | What it means |
| --- | --- | --- |
| UR | CQCQCQ for a general call, or a specific station's call sign | The destination — who you are calling. |
| RPT1 | Your access repeater's call sign, or blank | The D-STAR repeater your radio reaches directly. Blank = simplex (no repeater). |
| RPT2 | The gateway or link repeater's call sign, or blank | The repeater's internet gateway or linked repeater. |

After you fill in the boxes, click **Set TX Calls**. The status line confirms 'TX call signs set (UR=…)'. For anything beyond a simple simplex call, your local D-STAR repeater's web page or newsletter will tell you exactly what to put in RPT1 and RPT2 — those values are specific to each repeater, so copy them from the repeater's own documentation rather than guessing.


## The Simplex CQ Helper

The most common thing you will do is a local simplex D-STAR call, with no repeater. For that, there is a one-click shortcut: click **Simplex CQ**. It fills **UR** with CQCQCQ and clears **RPT1** and **RPT2** for you, so the call is set to 'calling anyone, directly, no repeater'. The status line reminds you to click **Set TX Calls** afterward to actually send those call signs to the radio.

> **Simplex CQ fills the boxes — Set TX Calls sends them.** — Think of **Simplex CQ** as filling in the form and **Set TX Calls** as the Send button. Clicking **Simplex CQ** alone only sets the boxes on screen; you still have to click **Set TX Calls** so the radio actually gets the new call signs.


## Setting The TX Message

In the **TX message (up to 20 characters)** box, type a short message — for example, KE4CON Illinois. The box will not let you type more than 20 characters, because that is all D-STAR carries. Click **Set Message**. This short text rides along with your D-STAR transmissions, so the stations hearing you can see it on their radios' displays. To clear the message, empty the box and click **Set Message** again.


## Seeing Who Is Calling You (Received)

The **Received (DV)** panel shows the call signs and message from the last D-STAR signal the radio decoded. It has four rows:

| Row | What it shows |
| --- | --- |
| Caller | The call sign (and note, in parentheses) of the station transmitting. |
| Called | Who they were calling — often CQCQCQ. |
| Repeaters | The repeaters the call came through, if any. |
| Message | The short text message the calling station set. |

A dash (—) in a row means nothing has been received for that field yet. There are two ways to fill the panel in:

- **Read last RX** — click it to ask the radio, right now, for the most recently received call signs and message.
- **Auto RX** — turn this toggle on and the radio pushes received call signs to the window automatically as D-STAR signals come in, with no clicking. The toggle turns gold when it is on. Turn it off to stop the automatic updates.

> **You must actually be hearing a D-STAR signal.** — The Received panel only fills in when a D-STAR station is really transmitting and your radio is in DV mode. If it stays all dashes, there is simply nothing being decoded yet — it is not a fault. Click **Read last RX**, or turn on **Auto RX**, while a station is on the air.


## A Typical Simplex D-STAR Contact, Step By Step

1. Confirm the model badge at the top of the main window reads **IC-705**, then click **D-STAR** in the **DECODE & KEYER** menu.
2. Type your call sign in the **MY call sign (your own)** box (and an optional note), then click **Set MY Call**.
3. Click **Simplex CQ**, then click **Set TX Calls**.
4. Optional: type a short **TX message** and click **Set Message**.
5. Click **Switch radio to DV mode**.
6. Tune to a D-STAR simplex frequency, key up, and talk. Turn on **Auto RX** to watch who answers in the Received panel.


## Honest Limitations

> **TX frames are pending real-hardware confirmation.** — The call-sign and message commands are built exactly as Icom's official IC-705 CI-V reference specifies, but they have not yet been confirmed against a real IC-705 (that happens in the hardware testing session). The window itself shows a small reminder of this at the bottom. Everything is byte-correct on paper; the on-air confirmation is the step still outstanding.

- **IC-705 only.** D-STAR is a feature of the IC-705; the IC-7300 and MK2 do not have it, so the button is hidden for those radios.
- **Repeater and reflector linking** (the radio's DR function, linking to reflectors, gateway routing) is set up on the radio itself. This window sets the raw call signs, which covers simplex and basic repeater use.
- **Positions and GPS** (D-PRS and the radio's own built-in GPS) are handled in a separate window — see the next chapter.


## Troubleshooting

- **"There is no D-STAR button."** The program is not set to the IC-705. Open **Settings**, choose IC-705 as the radio model, and restart the program. The badge at the top of the main window should then read **IC-705**.
- **"The status says 'Connect to the radio first.'"** You are not connected. Connect on the main dashboard, then try the action again.
- **"Nothing appears in the Received panel."** You must be receiving a D-STAR signal in DV mode for anything to show. Click **Read last RX**, or turn on **Auto RX**, while a D-STAR station is actually transmitting.
- **"The other station can't decode me."** Confirm the radio is in **DV** mode (use **Switch radio to DV mode**), that your **MY** call is set, and — for a repeater — that RPT1 and RPT2 match the repeater's published call signs.
- **"Simplex CQ didn't seem to do anything on the radio."** Simplex CQ only fills the UR/RPT1/RPT2 boxes on screen. You must click **Set TX Calls** afterward to send them to the radio.

The next chapter covers GPS and D-PRS on the IC-705 — showing your own position, listing nearby stations' positions, and beaconing your location over D-STAR.


# 43. GPS and D-PRS — IC-705 Only

*Reading your own GPS fix, seeing other stations' positions over D-STAR, and setting up a position beacon.*

> **In a nutshell** — If your radio is an IC-705, a **GPS / D-PRS** item appears in the **DECODE & KEYER** menu. Click it to open a window that does three things: shows **your own GPS position** (click **Read my GPS**); lists **other stations' positions** heard over D-STAR (turn on **Auto RX**); and sets up the radio to **beacon your own position** (the **Transmit — D-PRS beacon setup** section at the bottom). Each heard station has an **aprs.fi** button that opens it on a web map, and your own fix has a **Show on map** button. Reading never keys the radio; turning the beacon on does, so that one control is blocked while Receive-Only is on.


## What GPS and D-PRS Are

The **Global Positioning System (GPS)** is the satellite system that works out where you are on the Earth. The IC-705 has a GPS receiver built in, so it can know its own latitude and longitude with no extra equipment.

**D-PRS (D-STAR Packet Reporting System)** is the way a D-STAR radio sends its position to other stations along with its digital voice. It is the D-STAR cousin of **APRS (Automatic Packet Reporting System)**, the long-running ham system for sending positions over the air. When another operator's D-STAR radio sends its position, your IC-705 decodes it, and this window lists that station with where it is. Because D-PRS positions are gatewayed onto the internet by many D-STAR repeaters, the same stations usually show up on the public aprs.fi map — which is why each station has an aprs.fi link.

This window can both **read** positions (your own and others') and **set up transmitting** your own position as a D-PRS beacon. Reading never keys the radio. Turning the beacon on (**GPS TX Mode**) does cause the radio to transmit on its own schedule, so that one control is blocked while Receive-Only (TX-Inhibit) is on — see the Transmitting section below.

> **D-STAR voice has its own window.** — This window is only for positions. For D-STAR digital-voice call-sign routing (MY, UR, RPT1/RPT2 call signs and messages), see the D-STAR chapter — that is a separate window, also IC-705 only.


## Who Has This Feature

GPS and D-PRS are features of the **IC-705**. The IC-7300 and IC-7300MK2 do not have a GPS receiver or D-STAR, so the **GPS / D-PRS** button is hidden for those radios. The button, and this whole window, appear only when the selected radio model is the IC-705.


## Opening the Window

Make sure the program is set to the IC-705. Open **Settings**, choose the IC-705 as the radio model (this takes effect on restart), and confirm the model badge at the top of the main window reads **IC-705**. Then click **GPS / D-PRS** in the **DECODE & KEYER** menu. A window titled **GPS / D-PRS — IC-705** opens. It is non-modal, so it stays open beside your main dashboard.

![The GPS / D-PRS window: the My GPS position box with Read my GPS and Show on map buttons; the Received D-PRS stations list with Read last and Auto RX; and the Transmit — D-PRS beacon setup section with GPS source, GPS TX Mode, identity, and manual position controls.](images/6040-gps-dprs_01.png)

From top to bottom the window has three stacked sections: **My GPS position**, **Received D-PRS stations**, and **Transmit — D-PRS beacon setup**. A status line under the station list reports what just happened, and a separate status line at the bottom of the transmit section reports the result of each transmit-setup action.


## Reading Your Own GPS Position

In the **My GPS position** box, click **Read my GPS**. The radio reports its current fix and the window shows it in plain latitude and longitude, for example `40.44612°N, 87.65000°W`. North and east show as `N`/`E`; south and west show as `S`/`W`.

Below the coordinates, a details line shows any of the following that the radio reported: altitude (in meters and feet), course (direction of travel in degrees), speed (in kilometers per hour), and the GPS time in **Coordinated Universal Time (UTC)**. Fields the radio does not send are simply left out.

- **Show on map** opens your position on the OpenStreetMap website at those exact coordinates, in your default web browser. This button is greyed out until you actually have a fix.
- If the radio has no fix yet, the box reads **No GPS fix**. Turn GPS on in the radio's own menu, give it a minute with a clear view of the sky, then click **Read my GPS** again.


## Setting Your Station Grid From GPS

Your **Maidenhead grid locator** (also called a grid square, for example **EN60ek**) is the short code that says where in the world your station is. The program uses it in several places: it is logged with your contacts, it counts as a multiplier in grid-based contests, and it is part of the message your **WSPR (Weak Signal Propagation Reporter)** beacon sends out. If you operate from more than one place — home, a park, a summit — that grid changes, and a wrong grid gives other operators the wrong location.

Because the IC-705 has a built-in GPS, the program can fill in your grid for you, so you never have to look it up or work it out by hand. The **My GPS position** box shows the grid worked out from your current fix, and a single button saves it as your station grid.

1. Click **Read my GPS**. Once the radio reports a fix, the coordinates appear in green and, just below them, the grid appears in amber — for example **Grid: EN60ek**.
2. Click **Set as my station grid**. The program saves that grid as your station's grid locator.
3. A confirmation appears at the bottom of the window, for example "Saved your station grid as EN60ek." That is all there is to it — the new grid is now used everywhere the program needs your grid.

> **TIP** — Do this again whenever you move to a new operating location. One click re-reads the GPS and updates the grid everywhere at once — your log, your contest multipliers, and your WSPR beacon — so you are never beaconing an old grid from your last outing.

> **GOOD TO KNOW** — The saved grid is six characters (field, square, and subsquare), which pins your location to a few kilometers — plenty for logging and awards. The WSPR beacon automatically uses just the first four characters, which is the length that mode expects. The **Set as my station grid** button stays grayed out until you have read a GPS fix, so you cannot save a blank or stale grid by accident.


## Seeing Other Stations (Received D-PRS)

The middle section, **Received D-PRS stations**, is a live list of stations the radio has heard sending D-PRS positions over D-STAR. One row appears per call sign, and each row updates in place every time that station is heard again. There are two ways to fill the list.

| Control | What it does |
| --- | --- |
| Auto RX | Turn this toggle on and the radio pushes received positions to the window automatically as D-STAR signals come in, with no clicking. This is the normal way to use the list. Turn it off to stop the automatic updates. |
| Read last | Asks the radio once for the most recent D-PRS station it decoded. Useful for a one-off check without leaving Auto RX on. |

Each row in the list shows the station and where it is:

| Item | What it means |
| --- | --- |
| Call sign | The station's call sign (for example KE4CON-9). Shown in green monospace at the top of the row. |
| Time | The local time you last heard this station. The row's time updates each time the station is heard again. |
| Position | The station's latitude and longitude, in the same plain format as your own fix. |
| Details | Altitude, course, speed, and the station's reported UTC time, when the station sent them. |
| aprs.fi button | Opens that station on the aprs.fi map in your web browser. This is the map — there is no map inside the program. |

> **The map is a web link, by design.** — Like the HF APRS window, this window does not draw a map inside the program. Your own fix links out to OpenStreetMap (**Show on map**) and each heard station links out to **aprs.fi**. That keeps the window simple and uses the full, up-to-date public maps your browser already knows.


## How to Use It in Practice

1. Confirm the model badge reads **IC-705**, and make sure the radio's GPS is on in its own menu.
2. Click **GPS / D-PRS** in the **DECODE & KEYER** menu.
3. Click **Read my GPS** to confirm your own position looks right.
4. Put the radio on a D-STAR frequency in **DV** mode where D-PRS traffic is active.
5. Turn on **Auto RX**. As stations are heard, they appear in the list below.
6. Click a station's **aprs.fi** button to see where it is on the map and its track history.


## Transmitting Your Own Position (D-PRS Beacon)

The bottom section, **Transmit — D-PRS beacon setup**, configures the radio to send your own position over D-STAR, the same way the stations in the list above are sending theirs. Once it is set up and the radio is in **DV** mode, the radio beacons your position automatically on its own schedule — you do not press a key each time.

> **This makes the radio transmit.** — Turning **GPS TX Mode** to anything other than **Off (no beacon)** lets the radio key up on its own. If **Receive-Only (TX-Inhibit)** is on (the red banner on the main dashboard), the program refuses to enable it, snaps the picker back to **Off**, and tells you why. Clear TX-Inhibit on the dashboard first if you really want to beacon.


## GPS Source, TX Mode, Identity, and Manual Position

The transmit section has four parts, top to bottom. **GPS source** tells the radio where its position comes from — pick one and click the **Apply** next to it.

| GPS source | What it means |
| --- | --- |
| Off | The radio has no position source, so it will not beacon a position. |
| Internal GPS | Use the radio's own built-in GPS receiver. This is the normal choice if your IC-705 has a GPS fix. |
| Manual position | Use a fixed position you type in (see below). Use this for a home or fixed station, or when there is no sky view for GPS. |

**GPS TX Mode** is the beacon on/off switch. Pick a choice and click its **Apply**.

| GPS TX Mode | What it means |
| --- | --- |
| Off (no beacon) | The radio does not transmit its position. |
| D-PRS | The radio beacons your position as D-PRS — the amateur position format, so you show up on aprs.fi and on other operators' radios. This is the usual choice. |
| NMEA | The radio sends raw NMEA GPS sentences instead. Rarely needed; D-PRS is the usual choice. |

**My D-PRS identity** is how you appear to other stations. Fill these in and click **Set identity**. Your symbol, SSID, and comment are saved and restored the next time you open the window.

| Field | What it means |
| --- | --- |
| Symbol | The two-character map symbol that stands for your station (the same symbols APRS uses). Examples: /> a car, /- a house, /[ a person on foot. |
| SSID | A number from 0 to 15 that tells your stations apart (for example, -9 is the usual number for a mobile or portable station). |
| Comment | A short status message, up to 43 characters (for example, KE4CON portable). |

**Manual position** is only needed when **GPS source** is set to **Manual position**. Type a **Latitude** and **Longitude** in decimal degrees — north and east are positive, south and west are negative (for example, `41.85` and `-87.65`). If you have already read your GPS fix at the top of the window, click **Use my GPS fix** to copy it into these boxes. Then click **Set manual position**.


### Putting It Together — Beacon With the Internal GPS

1. Make sure Receive-Only (TX-Inhibit) is off and the radio is (or will be) in **DV** mode.
2. Set your identity: fill in **Symbol**, **SSID**, and **Comment**, then click **Set identity**.
3. Set **GPS source** to **Internal GPS** and click its **Apply**.
4. Set **GPS TX Mode** to **D-PRS** and click its **Apply**.
5. The radio now beacons your position over D-STAR on its own schedule. To stop, set **GPS TX Mode** back to **Off (no beacon)** and click **Apply**.


## Honest Limitations

> **Built to the reference, not yet confirmed on a real radio.** — Both the position decoding and the transmit-setup commands are built exactly as Icom's official IC-705 CI-V reference specifies, and the position math was verified against known coordinates — but they have not yet been confirmed end-to-end against a real IC-705 (that happens in the hardware testing session). The transmit section shows a small reminder of this at the bottom of the window.

- **IC-705 only.** The IC-7300 and MK2 have no GPS and no D-STAR, so the button is hidden for them.
- **The radio runs the beacon.** The program sets the radio up; the radio decides exactly when to transmit, using its own beacon timer. There is no "send one beacon right now" button here — that is simply how the IC-705's D-PRS works.
- **Reading is receive-only.** Nothing in the top two sections ever keys the radio; only enabling **GPS TX Mode** does, and that is gated by Receive-Only.
- **D-PRS activity is sparse.** In many areas there is little or no D-STAR/D-PRS traffic, so an empty station list is often normal, not a fault.


## Troubleshooting

- **"There is no GPS / D-PRS button."** The program is not set to the IC-705. Open **Settings**, choose IC-705 as the radio model, and restart. The top badge should then read "IC-705".
- **"Status says Connect to the radio first."** You are not connected. Connect on the main dashboard, then try again.
- **"Read my GPS shows No GPS fix."** Turn GPS on in the radio's own menu and let it acquire satellites (a clear view of the sky helps), then click **Read my GPS** again.
- **"No stations appear in the list."** You must be receiving D-STAR stations that are actually sending D-PRS positions, in **DV** mode. Turn on **Auto RX** while D-PRS traffic is present. In many areas this traffic is sparse.
- **"The aprs.fi page shows no track for a station."** Not every D-PRS station is gatewayed to the internet; one heard only direct (not through an internet-linked repeater) may not be on aprs.fi. The position in the list is still what your radio decoded.
- **"Enabling GPS TX Mode is refused."** Receive-Only (TX-Inhibit) is on. Clear the red TX-Inhibit banner on the main dashboard, then try again.
- **"The radio is set to D-PRS but is not beaconing."** Confirm the radio is in **DV** mode, that **GPS source** is set (Internal GPS with a fix, or Manual with a position written), and give the radio's beacon timer time to fire.

The next chapter covers the IC-705 battery and power monitor.


# 44. IC-705 Battery and Power — IC-705 Only

*Seeing whether the radio is on external power or its battery pack, watching the live supply voltage, and getting a low-battery warning.*

> **In a nutshell** — If your radio is an IC-705, an **IC-705 Battery** item appears in the **TOOLS & SETUP** menu. Click it to open a small window that shows two honest facts the radio actually reports: whether it is running on an **external power supply** or its **battery pack**, and the **live supply voltage**. When the radio is on battery and the voltage drops to the level you set, a red **Battery low** warning appears. It is read-only — nothing here ever keys the radio. There is deliberately no "percent full" or "hours remaining", because the radio does not send that over the cable and a made-up number could mislead you in the field.


## What This Window Is For

The IC-705 is a portable radio: it can run from an external power supply (a bench supply, a battery pack with a regulator, a car) or from its own clip-on **battery pack**. When you are operating away from the mains — in the field, during an emergency, on a summit — the one thing you most want to know is **how your power is holding up**. This window gives you the honest answer the radio itself provides: which source you are on, and what the voltage is right now.

The reading comes straight from the radio over the same USB control cable that carries everything else. The program asks the IC-705 two questions: "Are you on external power or the battery?" and "What is your supply voltage?" It shows exactly those two answers and nothing it had to guess.

> **This is about the radio's power, not the computer's.** — The voltage shown is the IC-705's own supply voltage, measured inside the radio. It is not your laptop's battery, and it is not affected by how the computer is powered.


## Who Has This Feature

The power source and battery pack belong to the **IC-705**. The IC-7300 and IC-7300MK2 are base/desktop radios with no battery pack and no external-versus-battery choice — they simply run from whatever supply you connect. So the **IC-705 Battery** button is hidden for those radios. The button, and this whole window, appear only when the selected radio model is the IC-705.


## The Supply Voltage Is Also on the Main Screen (All Radios)

You do not need this window just to keep an eye on your voltage. The main dashboard's **meter strip** — the row of readings that is always visible, below the waterfall — includes a **SUPPLY** tile showing the supply voltage (for example **13.8V**) for **every** radio, the IC-7300 and MK2 included. That is the at-a-glance health check: if your power supply sags or spikes, you will see it there without opening anything.

So on an IC-7300 or MK2, the SUPPLY tile is the whole story — a steady number near 13.8 V means the supply is healthy. On an IC-705 you get that same tile **plus** this dedicated window, which adds the two things only a portable radio needs: whether you are on battery, and a warning when that battery runs low.

> **The voltage number is grounded, not approximate.** — The supply-voltage reading uses the radio's published measurement scale (its voltage meter reads true volts at the calibration points Icom specifies), so the number you see is the radio's real supply voltage, not a rough estimate.


## Opening the Window

Make sure the program is set to the IC-705. Open **Settings**, choose the IC-705 as the radio model (this takes effect on restart), and confirm the model badge at the top of the main window reads **IC-705**. Then click **IC-705 Battery** in the **TOOLS & SETUP** menu. A window titled **IC-705 Battery / Power** opens. It is non-modal, so it stays open beside your main dashboard while you operate.

![The IC-705 Battery / Power window: a Power source box showing "External power supply" or "Battery pack" with a Refresh button; a large live Supply voltage reading; and a Low-battery warning level box with a volts spinner.](images/6050-ic705-battery_01.png)

From top to bottom the window has three boxes: **Power source**, **Supply voltage (live)**, and **Low-battery warning level**. A status line underneath reports what just happened, and a short note at the very bottom explains why there is no percentage or hours figure.


## Power Source (External vs Battery)

The **Power source** box tells you whether the IC-705 is running on an **External power supply** or its **Battery pack**. The radio decides this itself from its supply voltage and reports it; the program just shows the answer. When you open the window it asks the radio automatically, and you can ask again at any time with the **Refresh** button — handy right after you plug in or unplug an external supply, to confirm the radio noticed the change.

Until the first answer comes back, the box reads **Unknown — click Refresh**. If it stays Unknown, the radio is not connected or not answering; connect on the main dashboard and press Refresh.

| What it shows | What it means |
| --- | --- |
| External power supply | The radio is being fed from an outside source (bench supply, car, regulated battery through the DC jack). You are not drawing down the clip-on battery pack. |
| Battery pack | The radio is running on its own clip-on battery pack. This is when the low-voltage warning matters — watch the voltage. |
| Unknown — click Refresh | No answer yet. The radio is not connected or has not reported its power source. Connect and press Refresh. |


## Supply Voltage (Live)

The **Supply voltage (live)** box shows the radio's supply voltage as a big number, updating continuously as the program polls the radio's meters. On an external supply it will sit near your supply's voltage (around 13.8 V is typical). On the battery pack it will show the pack's voltage, which falls gradually as the pack discharges — that falling number is your fuel gauge.

If the box shows a dash (**—**), no voltage has been read yet (not connected, or the meter poll has not run). Connect on the main dashboard and the number will begin updating on its own; there is no button to press for voltage.


## The Low-Battery Warning and Its Level

When the radio is on its **battery pack** and the voltage drops to or below the level you set, a red **⚠ Battery low — charge or swap the pack.** message appears under the voltage. This is your prompt to plug in or change the pack before the radio shuts itself down mid-contact.

You choose the level in the **Low-battery warning level** box, in volts, with the spinner. The default is **6.5 V**, which suits the IC-705's standard two-cell lithium pack and gives you an early heads-up before the radio's own low-battery cutout. Set it higher if you want more warning time, lower if you want to run the pack further down. Your choice is saved and remembered the next time you open the window.

> **The warning is deliberately battery-only.** — On an external supply the voltage sits near 13.8 V, which is a perfectly healthy number — so no warning shows there, even though 13.8 is well above the 6.5 battery threshold. The warning only makes sense against a battery that is discharging, so it appears only when the radio reports it is on battery. On external power you will simply see the voltage and no warning, which is correct.

> **Want a sound or phone alert too?** — This window shows the warning on screen. If you want the program to speak the warning aloud or push it to your phone, add a **Supply V** rule in the **Alerts** window (TOOLS & SETUP → Alerts): set it to warn at or below your chosen voltage. That runs whether or not this window is open.


## Why There Is No Percent or Hours-Remaining

You might expect a "battery 60% full" bar or an "about 2 hours left" estimate, the way a phone shows. This window does not have one, and that is a deliberate honesty choice, not a missing feature.

- **The radio does not send its charge level over the cable.** The IC-705 has a fuel-gauge display on its own front panel, but it does not make that percentage available to a computer over the control connection. The only power facts it shares are the source (external/battery) and the voltage — so those are the only ones shown.
- **A percent guessed from voltage alone would be wrong.** A lithium pack's voltage does not track its remaining charge in a straight line — it holds fairly flat for most of the discharge, then falls off near the end. Turning a single voltage reading into a percentage would mislead you, especially in the flat middle where it would barely move and then plunge.
- **An 'hours remaining' figure needs the current draw, which is not reliably available.** How long a battery lasts depends on how hard you are using the radio moment to moment (receiving sips power; transmitting at full output gulps it). Without a trustworthy live current figure, any hours number would be a guess dressed up as a fact — the last thing you want in an emergency.

So the window sticks to what the radio truly measures: the source and the voltage. For an emergency station, a real voltage you can trust beats a comforting but invented percentage every time.


## Honest Limitations

- **IC-705 only.** The IC-7300 and MK2 have no battery pack, so the button is hidden for them; their supply voltage still shows in the main meter strip.
- **No percent, no hours-remaining.** By design — the radio does not provide the data and a guess could mislead (see above).
- **Read-only.** Nothing in this window keys or changes the radio; it only reads the power source and voltage.
- **Pending real-hardware confirmation.** The power-source command is built exactly as Icom's official IC-705 CI-V reference specifies, and the voltage scale is grounded on the reference's calibration points, but the end-to-end behavior has not yet been confirmed against a real IC-705 (that happens in the hardware session). The number and the source should be correct; this note is simply the project's standard honesty gate.


## Troubleshooting

- **"There is no IC-705 Battery button."** The program is not set to the IC-705. Open **Settings**, choose IC-705 as the radio model, and restart. The top badge should then read "IC-705".
- **"Power source stays Unknown."** The radio is not connected or not answering. Connect on the main dashboard, then press **Refresh**.
- **"The voltage shows a dash."** No voltage has been read yet. Make sure you are connected; the number updates on its own once the meter poll runs.
- **"It says Battery pack but I'm on my power supply."** The radio decides the source from its voltage. Confirm your supply is actually powering the radio (not just plugged into the wall), then press **Refresh**. If an external supply is feeding the DC jack properly, the radio should report External.
- **"The Battery low warning won't go away."** Either the pack really is low — charge or swap it — or your warning level is set too high for the pack you are using. Raise or lower the **Low-battery warning level** to suit your battery.
- **"I want the warning even when this window is closed."** Add a **Supply V** rule in the **Alerts** window; it runs in the background.

The next chapter opens the Remote & Networking section with the Rig Server — using this radio from WSJT-X, N1MM+, and other programs over the network.


# 45. Rig Server (Use This Radio From WSJT-X, N1MM+, and Other Programs)

*Let other ham programs drive your radio over the network, through IcomRigControl, with nothing extra to install.*

> **In a nutshell** — Your radio has one control cable, and only one program can hold it at a time. The **Rig Server** solves that: it makes IcomRigControl the single owner of the radio, then serves the radio to other programs over the network. Open the **Rig Server** window, click **Start**, and in WSJT-X, N1MM+, JTDX, fldigi, or Log4OM choose the radio type **Hamlib NET rigctl** and type the address shown (by default **127.0.0.1:4532**). That other program now tunes, changes mode, and keys your radio through IcomRigControl — while IcomRigControl keeps running its waterfall, meters, logging, and decoders.


## What The Rig Server Is For

A radio has only one **Computer Aided Transceiver (CAT)** connection — one Universal Serial Bus (USB) cable that carries control commands — and only one program on your computer can hold that connection at a time. If WSJT-X grabs it, IcomRigControl loses it, and the other way round. That is the problem the Rig Server fixes.

The Rig Server makes **IcomRigControl the one program that owns the radio**, and then lets every other program talk to the radio through IcomRigControl over the network. It does this by speaking the same standard control language that a dedicated **Hamlib (Ham Radio Control Libraries) 'rigctld' network server** speaks — the exact language WSJT-X, N1MM+, JTDX, fldigi, and most loggers already know. To those programs, IcomRigControl simply looks like a radio they can connect to.

This is the clean way to run FT8 in WSJT-X, or a contest in N1MM+, at the same time as IcomRigControl — with no virtual serial ports and no splitter software to set up. Everything flows through this one window.


## Opening The Window

On the main dashboard, find the **REMOTE** menu and click **Rig Server**. A window titled **Rig Server (Hamlib / rigctl)** opens. At the top is a one-line summary and a short explanation, then the **Port** box and the **Allow other computers on my network (not just this PC)** toggle. Below those are the **Start** and **Stop** buttons and a **Connected programs** count. A dark panel in the middle lists the exact address(es) to type into the other program, and a green status line runs along the bottom.

![The Rig Server (Hamlib / rigctl) window: the Port box (4532), the Allow other computers on my network toggle, the Start and Stop buttons with the Connected programs count, the address list panel, and the status line.](images/7010-rig-server_01.png)


## The Controls, One By One

Here is every control in the window and what it does.

| Control | What it is | What it means / what to do |
| --- | --- | --- |
| **Port** | A number box, default **4532**. | The network port other programs connect to. **4532** is the usual rigctld port and is already filled in — leave it unless something else on your computer already uses that port. You can only change it while the server is stopped. |
| **Allow other computers on my network (not just this PC)** | An on/off toggle (off by default). | Off = only programs on **this same computer** can connect (safest). On = any computer on your network can connect. Leave it off unless you specifically need another computer to reach this radio, and only turn it on on a network you trust. See 'A Word About Security'. |
| **Start** | A button. | Turns the server on. The address list fills in and the status line turns green. Disabled (greyed) while the server is already running. |
| **Stop** | A button. | Turns the server off. Disabled until the server is running. Closing the window also stops the server. |
| **Connected programs** | A live count (only shown while running). | How many other programs are connected right now. It ticks up as WSJT-X and the like connect — purely informational. |
| Address list | A read-only panel of monospace addresses. | The exact address(es) to enter in the other program, such as **127.0.0.1:4532 (this computer)**. Copy the one you need. |
| Status line | Green text at the bottom. | Plain-language state: off, running, stopped, or an error. Read it if something will not connect. |


## Turning The Server On And Off

1. Start IcomRigControl, connect to your radio as usual, and confirm the frequency reads correctly.
2. Open the **Rig Server** window from the **REMOTE** menu.
3. Check the **Port** box (leave it at **4532** unless you have a reason to change it) and decide whether you need the **Allow other computers on my network** toggle (usually leave it off).
4. Click **Start**. The address list fills in — for example **127.0.0.1:4532 (this computer)** — and the status line turns green and reads that it is running.
5. When you are finished, click **Stop**, or simply close the window (closing it also stops the server).

> **Keep the window open while in use.** — The server runs only while the **Rig Server** window is open. **Closing the window stops the server**, and any connected program instantly loses the radio. Leave the window open (you can minimize it) for as long as the other program needs the radio.


## Pointing WSJT-X At IcomRigControl

WSJT-X is the most common program people connect this way (for FT8 and the other digital modes). Here is the exact sequence.

1. In IcomRigControl, open the **Rig Server** window and click **Start**. Note the address it shows — by default **127.0.0.1** and port **4532**.
2. In WSJT-X, open **File > Settings** and click the **Radio** tab.
3. In the **Rig** dropdown, choose **Hamlib NET rigctl**.
4. In the **Network Server** box, type the address and port from step 1, joined by a colon — for example **127.0.0.1:4532**. Use your real values; if you changed the port, use that port.
5. Set **PTT Method** to **CAT** so WSJT-X keys the transmitter through IcomRigControl.
6. Click **Test CAT**. The button should turn green and WSJT-X should read your radio's frequency. Click **Test PTT** to confirm it can key and unkey — it transmits briefly, so make sure your antenna or dummy load is connected first.
7. Click **OK**. WSJT-X now controls the radio through IcomRigControl.

> **Watch the Connected programs count.** — When WSJT-X connects, the **Connected programs** count in the Rig Server window ticks up to 1. That is your confirmation that the link is live. If it stays at 0, WSJT-X has not reached the server yet — recheck the address and port.


## Pointing N1MM+, JTDX, fldigi, And Others

The idea is always the same: in the other program, pick its **Hamlib network / rigctld** radio option and give it the address from the Rig Server window. The menu wording differs by program.

- **N1MM Logger+** — open **Config > Configure Ports, Mode Control, Audio, Other**, go to the **Hardware** tab, add a radio, choose the **Hamlib / rigctld** option for its type, then enter the same **127.0.0.1:4532** address.
- **JTDX** — identical to WSJT-X (it shares the same settings screen): choose **Hamlib NET rigctl** and enter the address.
- **fldigi** — open **Configure > Rig Control > Hamlib** and point it at the rigctld host and port.
- **Log4OM and most other loggers** — choose their **Hamlib / rigctld (network)** radio option and enter the host and port.
- **Pat (Winlink)** — in Pat's configuration, add a Hamlib rig whose address is the one shown here, with its network option turned on.

> **One window does it for you.** — Rather than setting up each program by hand, the dashboard's **Companion Programs** menu item (also in the **REMOTE** menu) can find your station programs, launch them, and — for WSJT-X — write its settings to point here automatically. That window is covered in its own chapter.


## Running It On A Raspberry Pi (Headless)

If you keep a Raspberry Pi next to the radio with no screen attached, you can run the rig server there from the command line. Start the app with the `--rigctldport` option:

```
IcomRigControl.UI --headless-server --port /dev/ttyUSB0 --rigctldport 4532
```

- Replace `/dev/ttyUSB0` with your radio's actual serial device.
- Add `--rigctldlan` to let other computers on the network connect. On a headless Pi you will usually want this — without it, only the Pi itself could connect, which defeats the purpose — so add it **and** make sure you are on a trusted network.
- Add `--model IC705` (or `--model IC7300MK2`) if the radio is not the default IC-7300.
- You can run the rig server and the phone/tablet web page together by adding both `--rigctldport` and `--webport` — they share the one radio connection.

The console prints the exact address to point your other software at.


## A Word About Security

> **The rigctl language has no password.** — The Hamlib rigctl protocol was designed for a trusted local setup and has **no authentication of any kind**. That is why the Rig Server defaults to **this computer only** (**127.0.0.1**), where nothing outside your PC can reach it. If you turn on **Allow other computers on my network**, then anyone who can reach that port can retune your radio and key your transmitter. Only enable it on a network you control — your own home network or a Virtual Private Network (VPN) — never on open or public Wi-Fi.

This is the same trade-off as the app's other network features. When you do turn LAN access on, the status line changes to a clear warning and the address list adds the network address(es) that other computers should use, each marked **(other computers on your network)**.


## Transmit Safety Still Applies

Everything that normally protects your radio still works when another program is driving it through the Rig Server, because the other program's commands pass through IcomRigControl's own radio code — they do not reach the radio directly.

- If **Receive-Only (TX Inhibit)** is on (the big red banner on the dashboard), a connected program's attempt to key the transmitter is **refused** — IcomRigControl will not key.
- If the **SWR guard** trips, transmit is cut off exactly as it would be for a local transmission.

> **Tune without transmitting.** — Because keying is still gated, you can safely leave **Receive-Only (TX Inhibit)** on to let another program change frequency and mode while keeping transmit completely locked out. Turn it off only when you want the other program to be able to transmit.


## An Honest Word On Split Operation

> **Simple split only, and still being confirmed on real hardware.** — The Rig Server handles frequency, mode, and keying reliably. It does **not** drive the radio into true hardware split (separate transmit and receive frequencies). For WSJT-X this is fine: its **Split Operation** setting **None** or **Fake It** needs only ordinary frequency commands, which the Rig Server handles — so leave WSJT-X on **Fake It** rather than **Rig**. The wider protocol is built to the published Hamlib specification but has not yet been confirmed against every real WSJT-X / N1MM+ setup on live hardware, so if a program behaves oddly, note it and fall back to **Fake It** / **None** split.


## Troubleshooting

- **"The other program's Test CAT fails or times out."** Confirm the Rig Server window shows it is running (green status line). Check the address and port match exactly — **127.0.0.1:4532** by default. If the other program is on a different computer, you must turn on **Allow other computers on my network** and use the network address shown, not 127.0.0.1.
- **"Test PTT does nothing / the radio will not key."** Transmit is being blocked on purpose. Check whether **Receive-Only (TX Inhibit)** is on (the red banner) and turn it off if you want the other program to transmit. Also confirm the other program's **PTT Method** is set to **CAT**.
- **"It says the port is already in use / the server will not start."** Another program is already using that port. Stop the other rigctld or program, or change the **Port** box to a free port (while the server is stopped), and use that same port in the other program.
- **"The Connected programs count stays at 0."** The other program has not reached the server. Recheck the address and port, make sure you clicked **Start**, and (for a different computer) that LAN access is on and your firewall allows the app.
- **"The frequency in the other program lags a moment behind the real dial."** That is normal refresh timing — it catches up within about a second and is not an error.
- **"A program on another computer cannot connect."** LAN access is off or a firewall is blocking it. Turn on **Allow other computers on my network**, use the network address shown in the window, and allow IcomRigControl through your firewall for that port.
- **"Everything stops working when I close the window."** That is by design — the server runs only while the **Rig Server** window is open. Leave it open (minimized is fine) while the other program uses the radio.

The next chapter covers the Companion Programs window, which can launch your other station programs and point WSJT-X at this rig server for you in one place.


# 46. Companion Programs, Sharing One Radio & CAT Port Sharing

*Running IcomRigControl alongside WSJT-X, N1MM+, Ham Radio Deluxe, and your other station software — and the helpers that make them share one radio.*

> **In a nutshell** — Your radio has one control cable, and only one program can hold it at a time. The easiest fix is to let IcomRigControl own the radio and serve it to the others over the network (the **Rig Server**). The **Companion Programs** window — the **Companion Programs** menu item in the **REMOTE** menu — finds your station software, launches it, and for WSJT-X writes its settings to point at IcomRigControl automatically. A few old Windows programs can only talk to a serial port; for those, the **Advanced: CAT port sharing (com0com)…** button writes the exact scripts to split one cable into several. Sharing your *log* between programs needs none of this.


## The One-Cable Problem In Plain Words

Many operators run several programs on one radio at once — **Ham Radio Deluxe (HRD)** for everyday logging, **WSJT-X** for FT8, **N1MM Logger+** for contests. This chapter explains, in plain language, what is possible and the easiest way to set it up. IcomRigControl plays nicely with all of them.

It helps to separate two things people mix up. One is **controlling the radio** — reading and setting the frequency and mode, and keying the transmitter. This is called **Computer Aided Transceiver (CAT)** control; on Icom radios the control language is **Communications Interface, version 5 (CI-V)**. This is the hard one to share. The other is **sharing your contacts** — getting a logged contact (a **QSO**) to appear in several programs. That one is easy and needs no tricks at all.

Your radio connects to the computer as a single serial port — on Windows it has a name like `COM5`; on macOS or Linux it looks like `/dev/tty.usbserial-XXXX`. A serial port can be opened by only **one** program at a time. The moment one program opens it, the others get an “access denied” or “port in use” error if they try the same port. So “three programs, one port” cannot work as-is — something has to share it.

> **The simplest way to share.** — Let IcomRigControl own the radio and offer it to the other programs over the network, exactly the way a dedicated **Hamlib “rigctld”** server does. In the other program you choose the radio type **“Hamlib NET rigctl”** and type in the address the **Rig Server** window shows (by default `127.0.0.1:4532`). This is covered in full in the Rig Server chapter; the Companion Programs window ties it all together for you.


## Sharing Your Log Needs None Of This

Getting your contacts into several programs is completely separate from the control-cable problem, and it is easy. Logging messages travel over the local network as small broadcasts (using the **User Datagram Protocol (UDP)**), and **any number of programs can listen at once**. So if your real goal is “when I log a contact, show it in HRD and N1MM too,” that works with no com0com, no virtual ports, and no splitting the control cable — see the External Program Integration chapter.

Remember too that IcomRigControl keeps its **own** local log no matter what — that is the whole point of its backup-of-record design. Even if HRD, N1MM, or WSJT-X is closed, crashed, or unreachable, your contact is still saved here.


## The Receive-Only / TX-Inhibit Rule

Even after several programs can all reach the radio, do **not** let two of them try to transmit at the same moment — they will fight, and the transmitter may key unexpectedly. The rule: pick **one** program to be the “boss” that keys the transmitter, and use the others to read or at different times.

IcomRigControl’s safety net for this is the **Receive-Only / TX-Inhibit** switch — the big red banner on the dashboard when it is on. Turn it on and IcomRigControl will not key the transmitter under any circumstance, so another program (for example APRS-Command) can safely own transmit on a shared radio. It is about who gets to key the transmitter, not about the control cable, so it works alongside every sharing method below.


## The Companion Programs Window

Rather than opening and setting up each program by hand, the dashboard gathers it all in one place. On the menu bar, find the **REMOTE** menu and click **Companion Programs**. A window titled **Companion Programs** opens. It finds your station software on your computer, launches it, and — for WSJT-X — writes its settings to point at IcomRigControl automatically.

![The Companion Programs window: a header with the “Rig address to enter” (for example 127.0.0.1:4532) and the “Advanced: CAT port sharing (com0com)…” button at the top, then one card per program, each with a Program file box, a Re-detect button, a Launch button, the per-program note, and a status line.](images/7020-companion-programs_01.png)

At the very top the window shows the exact **Rig address to enter** in any program (for example `127.0.0.1:4532`), with a reminder to start the Rig Server first (**REMOTE → Rig Server**). Beside it is the **Advanced: CAT port sharing (com0com)…** button, which opens the serial-splitter helper described later. Below that is one card per program, each with the same set of controls:

| Control | What it does |
| --- | --- |
| **Program file** box | Where IcomRigControl thinks that program is installed. It fills in automatically if the program is in a normal place; its placeholder reads “auto-detected, or paste the full path.” If it is blank, paste the full path to the program’s file, for example `C:\Program Files\WSJT-X\bin\wsjtx.exe`. |
| **Re-detect** button | Looks again for the program on disk. Click it after installing the program or after pasting a path. The status line then reads “Found.”, “Found — already running.”, or asks you to paste the path. |
| **Launch** button | Starts that program. The status line reads “Launched.” on success. |
| **Point WSJT-X at IcomRigControl** button | Appears on the **WSJT-X** card only. Writes WSJT-X’s settings so its radio becomes “Hamlib NET rigctl” at the rig address shown. See the next section. |
| Note line | A short plain-language note on how (or whether) that program shares the radio with IcomRigControl. |
| Status line | The plain-language result of your last action — a backup file name, “Launched.”, or what to fix. |


## Each Program And How It Shares The Radio

As of this build the window covers ten programs. Each card’s note tells you the sharing method; here they are side by side:

| Program | How it shares the radio with IcomRigControl |
| --- | --- |
| **WSJT-X** | Pointed at IcomRigControl automatically by the button on its card (over the Rig Server). One setting you do by hand once: in WSJT-X, **Settings → Radio**, set **PTT Method** to **CAT**. |
| **N1MM Logger+** | Launch-and-guide. In N1MM+: **Config → Configure Ports… → Hardware** tab, add a radio, choose the Hamlib/rigctld option, and enter the rig address shown. |
| **Ham Radio Deluxe** | Its **Logbook** works alongside with no setup (it reads/writes through the bridge, no control cable). Its own **Rig Control**, **DM780**, and **Satellite** cannot take their radio from the Rig Server, so give HRD a second CI-V path — the IC-7300MK2’s two ports, or com0com + a splitter. |
| **APRS-Command** | Your VHF/UHF APRS program (IcomRigControl stays HF). To share one radio, turn on **Receive-Only** (TX-Inhibit) here so APRS-Command owns transmit, and give each program its own CI-V path with com0com + a splitter. |
| **ActivationPlanner** | A planning tool — it does not control the radio at all, so it simply runs alongside with nothing to set up. |
| **fldigi** | Drives the radio over its own CAT (RigCAT / Hamlib / flrig), not a network rigctld, so it cannot use the Rig Server. Give fldigi its own CI-V path (com0com + a splitter), or let IcomRigControl keep CAT and use fldigi for audio only. |
| **Pat (Winlink)** | Can use the Rig Server directly: in Pat’s configuration add a Hamlib rig at the rig address shown, with network turned on. Start the Rig Server first. |
| **GridTracker** | Attaches to WSJT-X’s decode stream, **not** the radio — nothing to share. Runs alongside; see the WSJT-X decode companions section below. Windows, macOS, and Linux. |
| **JTAlert** | Also attaches to WSJT-X’s decode stream, not the radio. Runs alongside; see the WSJT-X decode companions section below for the HRD coexistence rule. Windows only. |
| **JS8Call** | Keyboard-to-keyboard weak-signal messaging. Like WSJT-X it uses the radio’s USB sound card itself and controls the radio over CAT, so point it at the Rig Server: in JS8Call **File → Settings → Radio**, set **Rig** to **Hamlib NET rigctl**, enter the rig address shown, and **PTT Method** to **CAT**. Don’t run it at the same time as another sound-card digital mode. Windows, macOS, and Linux. |


## WSJT-X Decode Companions: GridTracker And JTAlert

Two popular programs ride along with **WSJT-X**: **GridTracker**, which paints the FT8 and FT4 stations being decoded right now on a live world grid map, and **JTAlert**, which pops up alerts when WSJT-X decodes something you want (a needed callsign, a new DXCC entity, a new state or grid, a CQ). Both are listed in the Companion Programs window so you can launch them from one place.

The important thing to understand is that **neither one controls the radio**. They listen to the stream of decode and contact messages that WSJT-X sends out over the local network (using the User Datagram Protocol, UDP). So in this setup IcomRigControl is the **radio** (through the Rig Server), WSJT-X runs FT8, and GridTracker and JTAlert sit downstream of WSJT-X. That means they **already work alongside IcomRigControl** with nothing to configure on the radio side — there is no control cable to share.

> **If more than one program listens to WSJT-X, use multicast.** — WSJT-X normally sends its UDP messages to one place. IcomRigControl has its own WSJT-X listener (for logging), and GridTracker and JTAlert each want the stream too. To let them all receive it, in WSJT-X open **Settings → Reporting** and set the **UDP Server** to a multicast address such as 239.255.0.0 (any of the programs’ own docs will confirm a value). Then every listener gets every decode — no program steals the stream from the others.

> **JTAlert and Ham Radio Deluxe: one rule avoids the classic clash.** — Both JTAlert and HRD can log WSJT-X contacts, and operators have long hit conflicts (port contention, double-logged QSOs) when both try to grab the WSJT-X stream at once. The fix is simple: let **JTAlert** own the WSJT-X stream and have JTAlert log **into** HRD (JTAlert has a built-in HRD logging option). Do **not** also turn on HRD’s own WSJT-X capture. One program reads the stream; one write reaches the log. JTAlert and HRD are both Windows-only; on a Mac, Linux, or Raspberry Pi, use GridTracker instead (it is cross-platform).

GridTracker also pairs naturally with IcomRigControl’s own **Grid Map (VUCC)** window: GridTracker shows what is on the air this minute from live decodes, while the Grid Map shows the grid squares you have already worked, from your log. Different questions, side by side.


## Pointing WSJT-X At IcomRigControl

The WSJT-X card has an extra button, **Point WSJT-X at IcomRigControl**. It edits WSJT-X’s settings file so its radio becomes “Hamlib NET rigctl” at the rig address shown at the top of the window. It makes a **dated backup of your WSJT-X settings first**, and changes only the two rig lines — it never touches your other WSJT-X settings.

1. Start IcomRigControl, connect to your radio, and open the **Rig Server** window (REMOTE menu) and click Start so the server is actually running.
2. **Close WSJT-X** if it is open. WSJT-X rewrites its settings when it closes, which would undo the change.
3. On the WSJT-X card, click **Point WSJT-X at IcomRigControl**. The status line reports the backup file name, or what to fix.
4. Start WSJT-X. Open **Settings → Radio** and set **PTT Method** to **CAT** (the one thing the button deliberately does not change).
5. Click **Test CAT** (it should turn green and read your frequency), then **Test PTT** to confirm keying — with an antenna or dummy load connected.

> **Why PTT Method is left to you.** — The auto-configure button sets the radio type and the network port, but it deliberately does **not** change WSJT-X’s **PTT Method**. That setting is stored in a packed binary form that is unsafe to edit from outside WSJT-X, so hand-editing it could corrupt the file. You set **PTT Method = CAT** once in the WSJT-X screen; WSJT-X remembers it. This is the honest trade-off, not a bug.


## Launch-And-Guide: N1MM+ And HRD

**N1MM Logger+** and **Ham Radio Deluxe** are “launch and guide”: the window starts them and the card shows the exact setting to enter, but it does **not** edit their configuration files. For N1MM+, that means choosing the Hamlib/rigctld option and typing the rig address yourself.

For HRD, remember that its own **Rig Control** cannot take its radio from IcomRigControl’s Rig Server, so **DM780** and the **Satellite** program need HRD’s own second control path. On an IC-7300MK2, use its two built-in control channels — one for IcomRigControl, one for HRD. On a single-port IC-7300 or IC-705, use the com0com helper below to mirror the one cable into two virtual ports. HRD **Logbook** needs no control cable and just works alongside.


## The com0com / hub4com Helper

A few older Windows programs can only talk to a serial COM port and cannot use a network connection — chiefly HRD’s Rig Control, DM780, and Satellite. For those, click **Advanced: CAT port sharing (com0com)…** in the Companion Programs window. A window titled **CAT Port Sharing (com0com)** opens and writes the exact commands to split your one radio cable into several virtual COM ports using two free Windows tools, **com0com** and **hub4com**.

> **Try the Rig Server first.** — Virtual COM ports are fiddly and are a last resort. If a program offers a **“Hamlib NET rigctl”** or network radio option, use that with the Rig Server instead — it is simpler, needs no extra software, and works on every operating system. Use com0com only when a program genuinely has no network radio option.

In plain words: **com0com** creates pairs of pretend (“virtual”) COM ports wired together inside Windows — whatever goes in one end comes out the other. You give each program its own virtual port to open (COM14, COM15, and so on). **hub4com** is the traffic cop: it opens the **real** radio port once and copies everything between it and all the virtual ports, both directions, so every program thinks it has the radio to itself.

The helper only **writes the commands and scripts** for you. You install com0com yourself (choose the **signed** version from SourceForge — it adds a Windows kernel driver, so Windows asks your permission), then run the scripts. Fill the window in top to bottom:

| Field or button | What to do |
| --- | --- |
| **Step 1 — com0com / hub4com programs** | The **setupc.exe:** and **hub4com.exe:** boxes. They fill in automatically if the tools are in the normal place; otherwise paste the full paths, for example `C:\Program Files (x86)\com0com\setupc.exe`. Click **Re-detect** after installing them. The green line below reports what was found. |
| **Step 2 — your radio’s CAT port** | The **Radio CAT port:** box (type it exactly as Device Manager shows it, e.g. `COM5`) and the **Baud:** spinner (match the radio’s CI-V menu setting; the default 115200 is usual for these radios over USB). |
| **Step 3 — one virtual COM port per program** | One row per program: a name box and, after “→ opens”, a virtual COM number (COM14 and up are usually safe). Use **Add a program** to add a row and **Remove** to delete one. The window starts you with two rows (Ham Radio Deluxe (Rig Control) and DM780 or another program). |
| **Generate the setup scripts** button | Builds the two ready-to-run scripts from your choices. They appear below, and the status line lists the virtual ports it created. |


## Running The Two Scripts

The helper makes **two** scripts, because the two tools are used differently. Each has its own read-only text box and a Save button.

1. Under **Install script (run ONCE, as Administrator)**, click **Save install script (.bat)…** and pick a place to save it. This script creates the virtual COM port pairs. In Windows, right-click the saved file and choose **Run as administrator** — creating COM ports needs admin rights. You run this only once; Windows remembers the ports.
2. Under **Startup script (runs the splitter — every time Windows starts)**, click **Save startup script (.bat)…**. This starts hub4com, the traffic cop, and must run every time Windows starts. Put it (or a shortcut to it) in your Windows **Startup** folder — press **Windows key + R**, type `shell:startup`, and press Enter.
3. In each program, set its radio COM port to the virtual port you gave it (for example set Ham Radio Deluxe to COM14). They can then all use the radio at the same time.

> **hub4com must stay running.** — While hub4com runs it keeps a small black console window open. Closing that window stops the sharing, and no program can reach the radio until it runs again. Make sure nothing else — including IcomRigControl — holds the real radio port directly; hub4com must be the only thing that opens the real port.


## Running On Mac Or Linux

com0com and hub4com are **Windows-only** (com0com is a Windows driver). If you open the **CAT Port Sharing (com0com)** window on a Mac or Linux machine, it does not show the Windows setup — it shows the cross-platform advice instead: use the Rig Server, or, for a serial-only program, the `socat` tool to make virtual serial ports.


## Honest Limitations

> **What these helpers do and do not do.** — The WSJT-X auto-config writes a Windows-path settings file by default and **refuses while WSJT-X is running** (close it first). **N1MM+ and HRD are launch-and-guide only** — the window starts them and tells you the setting, but it never edits their configuration. The com0com helper **needs a kernel driver you install yourself**, and the commands it writes are byte-correct to the com0com/hub4com documentation but are **not hardware-verified** here, so confirm the ports behave once set up. And on **Mac or Linux**, use the Rig Server — com0com simply does not exist there.

One more honest point: because all the programs’ traffic and the radio’s replies travel down one real cable with com0com, programs can see each other’s traffic. CI-V tolerates this (each command is addressed), but it is exactly why the Rig Server is the better choice whenever a program supports it.


## Troubleshooting

- **"A program says the port is in use or access denied."** Another program already holds the radio’s control port. Close it, or share the radio through the Rig Server (choose “Hamlib NET rigctl” there) instead of the raw port.
- **"The dial jumps around or the radio keys on its own."** Two programs are both trying to control the radio. Pick one boss; set the others to read-only or use them at different times. Turn on **Receive-Only / TX-Inhibit** here to lock IcomRigControl out of transmit.
- **"Companion Programs says WSJT-X was not found."** It is installed somewhere unusual. Paste the full path to `wsjtx.exe` in the **Program file** box (for example `C:\Program Files\WSJT-X\bin\wsjtx.exe`), click **Re-detect**, then use the buttons.
- **"Point WSJT-X at IcomRigControl says it could not change the file."** WSJT-X is open, or it has not been run yet. Close WSJT-X and try again (it overwrites its settings on exit). If it says there is no configuration section, run WSJT-X once so it writes its settings, then retry. Your original is always backed up first.
- **"The com0com helper says com0com / hub4com were not found."** Install com0com (the signed version) and hub4com from SourceForge, then paste the full paths to `setupc.exe` and `hub4com.exe` and click **Re-detect**.
- **"The install script flashes and closes with an error."** It was not run as Administrator. Right-click the saved `.bat` file and choose **Run as administrator** — creating COM ports needs admin rights.
- **"It worked, then stopped after a reboot."** The startup script did not run. Put it (or a shortcut) in the `shell:startup` folder so hub4com restarts at every login. The install step does not need repeating.
- **"Contacts are not showing up in my other logger."** That is a logging (UDP) setting, not a control-cable problem. Check the External Program Integration settings and that the other program listens on the same address (usually `127.0.0.1`).
- **"I opened the com0com window on my Mac and it looks different."** It is showing the cross-platform advice on purpose — com0com is Windows-only. Use the Rig Server, or `socat`.

The next chapter covers Winlink — sending and receiving email and forms over the radio, with IcomRigControl driving the Pat engine for you.


# 47. Winlink (Radio Email and Forms)

*Send and receive email and ICS/Winlink forms over the radio, with IcomRigControl driving the Pat engine for you.*

> **In a nutshell** — **Winlink** is email over the radio — it works when the internet is down, which is why emergency groups rely on it. IcomRigControl does not reinvent Winlink; it runs the trusted open-source **Pat** program as the engine and gives you the buttons. Open the **Winlink** window from the **REMOTE** menu, choose how you want to carry the traffic (**Pactor**, **VARA**, or **Telnet**), point it at the **Pat** program on your computer, click **Start**, then click **Open Winlink** to write a message or fill in a form in your web browser. Your radio's frequency and transmit are handled through IcomRigControl's Rig Server, so Receive-Only and the SWR guard still protect you.


## What Winlink Is, In Plain Words

**Winlink** is a worldwide system for sending and receiving email using a radio instead of (or as well as) the internet. You write an ordinary email — to a real email address, or to another ham's call sign — and your radio carries it to a gateway station, which passes it on. When a hurricane, wildfire, or power cut takes the internet away, Winlink keeps messages moving. That is why it is a backbone of emergency communications (EMCOMM).

Winlink also carries **forms** — the standardized Incident Command System (ICS) message forms and Winlink's own templates that served agencies expect, such as a damage report or a request for supplies. You fill the form in on screen, and it travels as a structured message the receiving station can read the same way you sent it.

> **Jargon, in plain words** — **A gateway** (also called a Radio Mail Server, or **RMS**) is a station, run by a volunteer, whose radio is always listening and whose computer is on the internet. Your message hops to the nearest gateway by radio, and the gateway puts it onto the wider network. You do not run a gateway — you connect to one.


## How IcomRigControl Fits In

IcomRigControl is the **cockpit**; **Pat** is the **engine**. Pat is a free, open-source Winlink program that already does the Winlink job correctly on Windows, macOS, Linux, and the Raspberry Pi. Rather than build a second, unproven Winlink program, IcomRigControl runs Pat for you and wraps it in simple controls: pick a transport, start it, watch the status, and open the message screen. You get one place to operate from, and Pat does the part that must be exactly right.

Two things are shared with the rest of the program so your station stays consistent. First, your call sign and grid come from **Settings**, so you set them once. Second, the radio's frequency and transmit are driven through IcomRigControl's **Rig Server** (covered in its own chapter), which means the same Receive-Only and SWR protections that guard every other transmission also guard a Winlink session.

> **Pat comes bundled — and you need a Winlink account.** — The **Pat** program ships **inside** IcomRigControl, so the **Pat program** box in this window is already filled in and you don't have to install anything. (In the rare case your copy didn't come with Pat, you'll find a note named `INSTALL-PAT.txt` in the program's folder; then install Pat yourself once and point this window at it. **On a Mac the simplest way to install Pat is Homebrew:** run `brew install la5nta/tap/pat` in Terminal — it builds a native copy for your Mac, Apple Silicon or Intel — then run `which pat` and enter that path here. On Windows and Linux, download Pat from the official Pat releases page.) You also need a free **Winlink account** (a registered call sign) to use the network end to end; register at the official Winlink site. Serious over-the-air use also needs the right modem for your chosen transport (see the next section).


## Opening The Window

On the main dashboard, open the **REMOTE** menu and click **Winlink**. A window titled **Winlink (radio email & forms)** opens. At the top is a short plain-language summary. Below it is a panel where you choose how to carry the traffic and see whether it is ready, then a row for the **Pat** program path and the **Start**, **Stop**, and **Open Winlink** buttons, and at the bottom a live session status with a coloured dot and (when it matters) a sound-card warning.

![The Winlink window: the transport picker with its Check button and readiness line, the Pactor modem port and baud boxes, the Pat program path box, the Start / Stop / Open Winlink buttons, and the session-status panel with the connection dot.](images/7025-winlink_01.png)


## Choosing How To Carry The Traffic

Winlink can travel over the radio in more than one way, and you choose which — the program never switches silently behind your back, so you always know what is on the air. The picker offers them in a sensible order, best first, following the emergency-communications rule of always having a fallback.

| Transport | What it is | What you need |
| --- | --- | --- |
| **Pactor (SCS modem)** | The primary path. **PACTOR** is a robust radio data mode carried by a hardware modem made by **SCS**. | An SCS PACTOR modem connected to your computer and radio. Works on every operating system. This is the preferred choice when you have the modem. |
| **VARA HF / VARA FM** | A software modem that turns your computer's sound card into the data modem — no extra hardware box. | The separate **VARA** program, which runs on **Windows only**. On a Mac, Linux, or Raspberry Pi these options are hidden because they cannot run there. |
| **Telnet (internet)** | Straight over the internet, no radio at all — the last resort, and the way to test that everything else works. | An internet connection. Handy for practice and for sending when you happen to have internet, but it is not radio email. |

Pick a transport and click **Check**. The line beneath turns **green** with a short confirmation when that path looks ready, or **red** with a plain reason when it is not — for example, "VARA HF is not running. Start the VARA program first, then connect," or "No SCS Pactor modem serial port detected." Fix what it says, then check again.

> **Why VARA is Windows-only here.** — VARA is a Windows program with no Mac, Linux, or Raspberry Pi version, so IcomRigControl hides the VARA choices entirely on those computers rather than offer a path that cannot run. On a Mac or a Pi, use **Pactor** (with an SCS modem) or **Telnet**.


## The Controls, One By One

| Control | What it is | What it means / what to do |
| --- | --- | --- |
| **Carry traffic over** | A dropdown of the available transports. | Choose Pactor, VARA, or Telnet. The list only shows what can run on this computer. You can only change it while Pat is stopped. |
| **Check** | A button. | Tests whether the chosen transport is ready right now and shows a green or red reason line. |
| **SCS modem port** / **Baud** | Text boxes, shown only for Pactor. | The serial port your SCS modem uses (for example **COM3** on Windows, or **/dev/ttyUSB0** on Linux/Mac) and its speed (**57600** is the usual value). Use your real port name. |
| **Pat program** | A text box. | The full path to the **pat** program on this computer. Comes pre-filled with the copy bundled inside IcomRigControl; only change it if you installed Pat yourself. It is remembered. |
| **Start** | A button. | Points Pat at IcomRigControl, then launches it. Disabled while Pat is already running. |
| **Stop** | A button. | Shuts Pat down. Closing the window also stops it. |
| **Open Winlink (compose & forms)** | A button. | Opens Pat's own message-and-forms screen in your web browser. Enabled once Pat is running. |
| Connection dot + status | A coloured dot and a line of text. | Green dot = connected to a station; the line says what is happening (ready, calling, connected, or starting up). |


## Starting Pat And Connecting

1. In **Settings**, make sure your call sign and 6-character grid are filled in — Winlink needs both.
2. Start IcomRigControl and connect to your radio as usual.
3. Open the **Rig Server** window from the **REMOTE** menu and click **Start**, so Pat can control the radio through IcomRigControl (leave that window open).
4. Open the **Winlink** window. Choose your transport and click **Check** until the line is green.
5. If you chose **Pactor**, type your SCS modem's **port** and **baud**. If you chose **VARA**, start the VARA program first.
6. Leave the **Pat program** box as it is — it's already filled in with the bundled Pat. (Only type a path if it's empty because your copy didn't include Pat; on a Mac, `brew install la5nta/tap/pat` then `which pat` gives you that path.)
7. Click **Start**. IcomRigControl writes Pat's settings to point at itself (keeping all your other Pat settings untouched) and launches Pat. The status line reports it starting up, then **Ready**.
8. Click **Open Winlink** to work with your messages.

> **Keep both windows open while you operate.** — Pat runs only while the **Winlink** window is open — closing it stops Pat. And because the radio is driven through the **Rig Server**, keep that window open too. Minimizing is fine.


## Composing A Message And Filling In A Form

The actual writing of a message, and the filling-in of an ICS or Winlink form, happens on **Pat's own screen**, which opens in your web browser when you click **Open Winlink**. This is deliberate: Pat already has the complete, correct message and forms screens — the same forms Winlink Express uses — so IcomRigControl sends you there rather than copy them imperfectly.

- **Write a message** — on Pat's screen, start a new message, enter the recipient (an email address or a call sign), a subject, and your text, and attach a file if you need to. It waits in your outbox.
- **Fill in a form** — choose the form you need (for example an ICS 213 general message), fill in the fields, and it is attached to a message for you.
- **Send and receive** — tell Pat to connect; it calls a gateway over your chosen transport, sends anything waiting, and picks up anything addressed to you. The **Winlink** window's status dot turns green while that session is live.
- **Downloading the forms** — the first time you use forms, Pat downloads the official template set from Winlink; after that they are on your computer.


## The VARA Sound-Card Handover

> **Only one program can use the sound card.** — VARA turns your computer's **sound card** into the radio modem, and it takes that sound card over for the whole session. Only one program can use the sound card at a time. So while a VARA Winlink session is live, you must **stop IcomRigControl's own audio features** — the CW, RTTY, PSK, and other decoders, the Band DVR, and Remote Audio — until the session ends, or they will fight over the device.

The window helps you here. When a VARA session goes live, a red banner appears in the Winlink window reminding you to stand those features down; when the session ends, the banner clears. **Pactor** and **Telnet** do not use the sound card at all (Pactor uses the SCS modem's own cabling; Telnet uses the internet), so with those there is nothing to give up and no banner appears.


## Transmit Safety Still Applies

Because the radio is driven through IcomRigControl's **Computer Aided Transceiver (CAT)** connection — the control link carried over the **Universal Serial Bus (USB)** cable — by way of the Rig Server, every protection that guards a normal transmission guards a Winlink session too.

- If **Receive-Only (TX Inhibit)** is on (the red banner on the dashboard), Winlink cannot key your transmitter — the same block as everywhere else in the program.
- If the **SWR guard** trips, transmit is cut off to protect the radio's output stage.
- The one exception to know about: if you ever set VARA to key the radio over its own line or by voice-operated switching (VOX) instead of through the Rig Server, those protections are bypassed for that path. Leaving the radio's keying on the Rig Server keeps them in force — which is the default this window sets up.


## Troubleshooting

- **"Start does nothing / it says to set the Pat path."** The **Pat program** box is empty or points at a file that is not there. It normally comes pre-filled with the bundled Pat; if it's empty, your copy didn't include Pat. On a Mac, install it with `brew install la5nta/tap/pat`, run `which pat`, and paste that path. On Windows/Linux, download Pat from the official releases page and enter its full path. Then try again.
- **"The readiness line is red."** Read what it says and fix that one thing: start VARA first; connect and select your SCS modem's port; or check your internet for Telnet. Then click **Check** again.
- **"Open Winlink is greyed out."** Pat is not running yet. Click **Start** first; once the status shows it is up, the button enables.
- **"The status says Pat is not responding."** Pat may still be starting, or it may have failed to launch. Give it a few seconds; if it does not come up, confirm the Pat path and that nothing else is already using Pat's web port.
- **"My audio decoders stopped working during a VARA session."** That is expected — VARA has the sound card. They are available again as soon as the Winlink session ends (the red banner clears).
- **"It will not key the radio."** Transmit is being blocked on purpose. Check whether **Receive-Only (TX Inhibit)** is on, and make sure the **Rig Server** window is open and started so Pat can reach the radio.
- **"It says it would not touch Pat's settings file."** Pat's settings file on your computer is not valid and IcomRigControl refused to overwrite it rather than risk destroying it. Open Pat once on its own to let it repair the file, then come back.

The next chapter covers the Home Assistant (MQTT) feature — showing and controlling the radio from your smart-home setup.


# 48. Home Assistant (Show and Control the Radio From Your Smart Home)

*Publish the radio's live status to Home Assistant over MQTT, and let Home Assistant change mode and key the transmitter — safely.*

> **In a nutshell** — This feature puts your radio into **Home Assistant** — the popular free smart-home program — so you can see its frequency, signal, and other meters on a wall dashboard or your phone, and even change mode or key the transmitter from an automation. Open the **Home Assistant (MQTT)** window from the **REMOTE** menu, type the address of your **MQTT** broker (usually the computer running Home Assistant, port **1883**), and click **Connect**. The radio shows up in Home Assistant on its own, with no files to edit. Keep the window open while Home Assistant is using the radio.


## What This Feature Is For

**Home Assistant** is a widely used, free, open-source program for running a smart home — lights, sensors, thermostats, and dashboards, often on a small computer or a Raspberry Pi that is always on. Many hams already run it. This feature lets your radio join that world as just another device.

The link is made with **Message Queuing Telemetry Transport (MQTT)** — a simple, lightweight messaging system that smart-home gadgets use to publish their status and receive commands. A central program called an **MQTT broker** (most commonly the free **Mosquitto** add-on that installs inside Home Assistant) passes those messages around. IcomRigControl connects to that broker, publishes the radio's live status, and listens for commands coming back.

The clever part is **MQTT Discovery**: IcomRigControl announces each piece of the radio to Home Assistant in the exact form Home Assistant expects, so the radio appears automatically as a device with named sensors and controls. You do not edit any Home Assistant configuration files, and you do not write any code.

With the radio in Home Assistant you can, for example, show its frequency and signal strength on a kitchen tablet, flash a light when the transmitter keys up, have a dashboard button switch the radio to a calling frequency, or log supply voltage over time on a graph.


## What You Need Before You Start

- **Home Assistant**, already set up and running on your network (on its own box, a Raspberry Pi, or a computer).
- **An MQTT broker** reachable on your network. The easiest is the **Mosquitto broker** add-on inside Home Assistant (install it from Home Assistant's **Settings > Add-ons** store, then start it). Any other MQTT broker works too.
- **The MQTT integration** turned on in Home Assistant (**Settings > Devices & services > Add integration > MQTT**), pointed at that broker. This is what makes discovered devices appear.
- **The broker's address** — the **Internet Protocol (IP) address** of the computer running it, such as **192.168.1.50** — and, if your broker requires one, a **username and password**.

> **Not sure of the broker address?** — If Mosquitto runs inside Home Assistant, the broker address is simply the address of your Home Assistant machine. You can find that in Home Assistant under **Settings > System > Network**, or it may be a name like **homeassistant.local**. The port is almost always **1883**.


## Opening The Window

On the main dashboard, open the **REMOTE** menu and click **Home Assistant (MQTT)**. A window titled **Home Assistant (MQTT)** opens. At the top is a short explanation. Below that is a settings panel with the broker address, port, username, password, station name, base topic, and discovery prefix. Under the settings are the **Connect** and **Disconnect** buttons and a green **● Connected** indicator. A panel lists exactly what will appear in Home Assistant, and a green status line runs along the bottom.

![The Home Assistant (MQTT) window: the broker address and port boxes, username and password, station name, base topic and discovery prefix, the Connect and Disconnect buttons, the 'what shows up in Home Assistant' panel, and the status line.](images/7027-home-assistant_01.png)


## The Settings, One By One

Here is every box in the window and what to put in it. Most people only need to fill in the broker address and, if their broker asks for one, a username and password — everything else has a sensible default.

| Setting | What it is | What it means / what to do |
| --- | --- | --- |
| **Broker address** | A text box. | The address of the computer running your MQTT broker. Type its real IP address, for example **192.168.1.50**, or a name such as **homeassistant.local**. Do not type the words shown as a hint — put your own value. |
| **Port** | A number box, default **1883**. | The network port the broker listens on. **1883** is the standard MQTT port and is almost always correct. Change it only if you know your broker uses a different one. |
| **Username** | A text box. | The broker login name, if it requires one. Leave it blank if your broker allows anonymous connections. For Mosquitto in Home Assistant, this is usually a Home Assistant user you created for it. |
| **Password** | A hidden text box. | The matching password, if any. It is stored on this computer only (see 'A Word About Security'). Leave blank if the broker needs none. |
| **Station name** | A text box (optional). | A short name that labels the radio's device in Home Assistant, such as **shack** or **ic705**. Leave it blank to use this computer's own name. Letters, numbers, and dashes only — anything else is turned into an underscore. |
| **Base topic** | A text box, default **icomrigcontrol**. | The first part of the MQTT message addresses IcomRigControl uses. The default is fine. Change it only if it would clash with something else on your broker. |
| **Discovery prefix** | A text box, default **homeassistant**. | Must match the 'discovery prefix' set in Home Assistant's MQTT integration — which is **homeassistant** unless you changed it. Leave it alone unless you know you changed it in Home Assistant. |


## Connecting For The First Time

1. Make sure your MQTT broker is running and the MQTT integration is set up in Home Assistant (see 'What You Need Before You Start').
2. In IcomRigControl, connect to your radio as usual and confirm the frequency reads correctly.
3. Open the **Home Assistant (MQTT)** window from the **REMOTE** menu.
4. Type your broker's **Broker address** (for example **192.168.1.50**) and check the **Port** is **1883**.
5. If your broker needs a login, fill in **Username** and **Password**. Otherwise leave them blank.
6. Optionally type a **Station name** so the device has a friendly label in Home Assistant.
7. Click **Connect**. The status line turns green and reads that the radio is published, and the **● Connected** indicator appears.
8. Switch to Home Assistant and open **Settings > Devices & services > MQTT**. A new device named **IcomRigControl (your station name)** appears, with the radio's sensors and controls under it.
9. When you are finished, click **Disconnect**, or simply close the window (closing it disconnects).

> **Keep the window open while in use.** — The radio stays in Home Assistant only while this window is open. **Closing the window disconnects**, and Home Assistant then shows the radio as **unavailable** until you connect again. Leave the window open (minimized is fine) for as long as you want Home Assistant to see the radio.


## What Appears In Home Assistant

Once connected, Home Assistant shows a single device for the radio with the following items (called 'entities' in Home Assistant). Five are read-only displays; two can also control the radio.

| Entity | Type | What it shows / does |
| --- | --- | --- |
| **Frequency** | Sensor (read-only). | The current receive frequency in megahertz, such as **14.074000**. |
| **Signal** | Sensor (read-only). | The received signal strength in decibels relative to a milliwatt (dBm), from the S-meter. |
| **SWR** | Sensor (read-only). | The **Standing Wave Ratio (SWR)** — how well the antenna is matched — read while transmitting. |
| **Power output** | Sensor (read-only). | Transmit power as a percentage of full output. |
| **Supply voltage** | Sensor (read-only). | The radio's supply voltage in volts. |
| **Mode** | Selector (shows and sets). | The current mode (USB, LSB, CW, RTTY, FM, and so on). Picking a new one changes the radio's mode. |
| **Transmit (PTT)** | Switch (shows and sets). | Whether the radio is transmitting. Turning it on keys the transmitter (**Push-To-Talk, PTT**); turning it off unkeys it — subject to the safety rules below. |

The values update live as you tune and operate the radio, so a Home Assistant dashboard tracks the real dial within about a second.


## Using It In Dashboards And Automations

Because the radio is now ordinary Home Assistant entities, you use them exactly like any other. A few ideas:

- Put the **Frequency**, **Signal**, and **SWR** sensors on a dashboard card so you can glance at the band from another room or your phone.
- Make an automation that flashes a lamp or sends a phone notification when the **Transmit (PTT)** switch turns on — a simple 'on air' light.
- Add a dashboard button that sets **Mode** to **USB** and (with the radio's own controls) jumps to a favorite net frequency.
- Graph **Supply voltage** over time to watch a battery during portable or emergency operation.

> **The Mode selector and Transmit switch reflect reality.** — If something changes the radio's mode — you, or another program — the **Mode** selector in Home Assistant follows it. And if Home Assistant asks to key the transmitter but keying is blocked (see below), the **Transmit** switch snaps back to **off**, so the dashboard never lies about whether the radio is actually on the air.


## Transmit Safety Still Applies

Commands from Home Assistant pass through IcomRigControl's own radio code — they do not reach the radio directly — so every transmit protection still works.

- If **Receive-Only (TX Inhibit)** is on (the big red banner on the dashboard), Home Assistant turning the **Transmit** switch on is **refused** — IcomRigControl will not key, and the switch returns to off.
- If the **SWR guard** trips, transmit is cut off exactly as it would be for a local transmission.

> **Watch-only mode.** — If you want Home Assistant to see the radio but never key it, leave **Receive-Only (TX Inhibit)** on. The sensors and the **Mode** selector keep working; only keying is locked out.


## A Word About Security

> **Anyone who can reach your broker can control the radio.** — MQTT does not, by itself, protect the messages. Anyone who can connect to your broker and knows the topics could retune your radio and key your transmitter. Run your broker on a network you control — your own home network or a Virtual Private Network (VPN) — and give it a **username and password** rather than allowing anonymous access. Do not expose your broker directly to the internet.

Your broker password is saved on this computer in the program's secrets file (secrets.json, in the private settings folder), which is kept out of the project's shared code and out of Documents. Even so, treat it like any other password and use a broker only on a trusted network.


## Running It On A Raspberry Pi

This feature uses a fully managed MQTT library with no special system parts, so it runs on every platform IcomRigControl supports, including a Raspberry Pi. If your station computer is a Pi running the full IcomRigControl window, open the **Home Assistant (MQTT)** window there and connect exactly as above. This is a natural fit when Home Assistant and the radio share one always-on Pi in the shack.


## Troubleshooting

- **"It says it could not connect."** Check the **Broker address** and **Port** are right (usually the Home Assistant machine and **1883**). Make sure the broker (for example the Mosquitto add-on) is actually running. If the broker needs a login, fill in **Username** and **Password**. The status line shows the broker's own error message to help.
- **"It connects, but nothing shows up in Home Assistant."** The MQTT **integration** must be set up in Home Assistant (**Settings > Devices & services**), not just the broker add-on. Also confirm the **Discovery prefix** here matches the one in Home Assistant's MQTT integration — both should be **homeassistant** unless you changed it.
- **"The radio shows as unavailable in Home Assistant."** Either this window is closed (reopen it and click **Connect**), or the connection dropped. Reconnecting republishes everything.
- **"The Transmit switch flips back to off by itself."** Keying was refused on purpose — **Receive-Only (TX Inhibit)** is on, or the **SWR guard** tripped. Turn off Receive-Only if you want Home Assistant to transmit, and fix any antenna problem behind an SWR trip.
- **"Two of my radios both show as the same device."** Give each one a different **Station name** so each gets its own device in Home Assistant.
- **"The frequency lags a moment behind the real dial."** That is normal refresh timing — it catches up within about a second and is not an error.
- **"I changed a setting but it did not take effect."** Settings are applied when you **Connect**. Click **Disconnect**, change the value, then **Connect** again.

The next chapter covers the Band DVR — recording and rewinding the radio so you can replay what you just heard.


# 49. The Band DVR — Record & Rewind the Radio

*"Who was that? — rewind." Instant replay, continuous recording, automatic per-QSO clips, and a waterfall rewind.*

> **In a nutshell** — The **Band DVR** records the radio's receive audio so you can rewind it — the answer to 'who was that?'. Click **Start Monitor** and it keeps the last 60 seconds ready; click **Replay last 30s** or **Replay last 60s** to hear it again. Turn on **Record to file** to save continuously, replay the **waterfall**, and let it save a short audio clip automatically for each QSO you log. A built-in recordings manager lets you play, delete, and open the saved files. Everything is stored as compact WAV files in your Documents folder.


## What the Band DVR Is

A DVR for your radio works just like a TV DVR. It continuously listens to the receive audio and keeps a rolling buffer of the recent past, so when someone says something you missed — a callsign, a signal report, a net check-in — you can rewind and hear it again instead of asking them to repeat. On top of that instant-replay buffer it can record continuously to a file, replay the spectrum waterfall, and automatically clip a few seconds of audio around each contact you log, so your log entries have the actual audio attached.

It's a genuinely useful operating aid: in a pileup, a contest, or a busy net, information goes by faster than you can write it down, and the ability to rewind a few seconds turns 'sorry, say again?' into a quiet glance back.


## Opening the Window

On the dashboard, click **Band DVR**. A window titled **Band DVR** opens, headed with the reminder **'Record and rewind the radio. Monitor keeps the last 60 seconds ready to replay.'** It has monitor controls, replay buttons, an embedded waterfall for replay, a record-to-file toggle, a recordings manager, and a status line.

![The Band DVR window: Start Monitor / Stop, the Replay last 30s / 60s / waterfall buttons, the embedded replay waterfall strip, the Record to file toggle, and the recordings manager list (audio clips and transcripts) with per-file Open/Del buttons](images/7030-band-dvr_01.png)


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


## Automatic Transcripts of Your Contacts

When the DVR saves a per-QSO clip, the program also **transcribes it to text** in the background — turning the spoken words of the contact into a written note you can read, search, and keep. The transcription runs entirely **on your own computer** (no internet, nothing uploaded), using an offline speech-to-text engine, so it works in the field with no connection. It happens a few seconds after you log the contact, quietly, without you doing anything.

- The transcript is saved as a plain **.txt** file right next to the audio clip, with the same name (for example `QSO_W1AW_2026-12-08_143000.wav` gets `QSO_W1AW_2026-12-08_143000.txt`).
- In the QSO Logger, a contact whose audio has been transcribed shows a **📝** button on its row — click it to read the transcript, or hover over it to see the text in a tooltip (see the QSO Logger chapter).
- Transcripts appear in the recordings manager below, alongside the audio clips, so you can open or delete them the same way.

> **Transcripts are a helpful hint, not a court record.** — Software speech-to-text is very good but not perfect — it can mis-hear callsigns, numbers, and words on a noisy or weak signal, and it is tuned for English. Treat a transcript as a quick written reminder of what was said, and fall back to the audio clip itself (the ♪ button) when the exact words matter. The first time it runs, the engine downloads its language model once (about 140 MB) to your Documents folder; after that it works offline.


## The Recordings Manager

The lower part of the window is a built-in file manager for everything the DVR has saved, so you never have to go digging in folders. It lists the continuous recordings, the per-QSO audio clips, **and the per-QSO transcripts**, each with its name and size, and a running **total size** so you can see how much disk you're using at a glance.

| Control | What it does |
| --- | --- |
| Refresh | Re-scans the folders and updates the list and total size. |
| Open folder | Opens the recordings folder in your system's file browser. |
| Delete all | Deletes every listed file — recordings and transcripts (asks you to confirm first). |
| Open (per row) | Opens that file: an audio clip plays, a transcript opens in your text editor. |
| Del (per row) | Deletes just that one file (asks you to confirm first). |


## Opening and Deleting Recordings and Transcripts

1. Click **Refresh** to make sure the list is current.
2. Click **Open** on any row — an audio clip (.wav) plays through your speakers; a transcript (.txt) opens in your text editor.
3. Click **Del** on a row to delete just that file, or **Delete all** to clear everything. Either way, a confirmation box appears first (see below).
4. Use **Open folder** if you'd rather work with the files directly — copy them elsewhere, email one, or open them in another program.


## The "Are You Absolutely Sure?" Safety Check

Deleting a file here removes it from disk for good — there is no trash step inside the app. So that a stray click can never wipe a recording you wanted, **every delete asks you to confirm first.** When you click **Del** on a row, or **Delete all**, a box pops up headed **'⚠ Are you absolutely sure?'** naming what will be removed, with the reminder **'This cannot be undone.'** and two buttons:

| Button | What it does |
| --- | --- |
| Cancel | Closes the box and deletes nothing. This is the safe choice if you clicked by mistake. |
| Delete | Confirms — the file (or all files) are permanently removed. |

> **Deletes are permanent once confirmed.** — After you click Delete in the confirmation box, the file is gone — there's no undo and no recycle bin inside the app. The confirmation is there to catch an accidental click, but once you confirm, a recording or transcript that matters is only recoverable if you copied it somewhere safe first (Open folder makes that easy).


## A Note on the Audio Device

The DVR captures the radio's receive audio through the same USB sound-card connection the CW decoder, RTTY decoder, HF APRS receiver, and web remote use. On Windows (and macOS) several of these can share the one audio device at once. On a Raspberry Pi, the Linux audio system (ALSA) is stricter and may report the device busy if two features try to capture at the same time — if that happens, stop one feature before starting another.


## Troubleshooting

- **"Replay buttons are grayed out."** You're not monitoring. Click Start Monitor first — the buffer only fills while monitoring.
- **"I clicked Replay but heard nothing."** There may have been near-silence on the band in that window, or your computer's output volume is down. Check the band is active and your speaker volume is up.
- **"Record to file won't turn on."** Recording requires monitoring. Start Monitor first, then the Record toggle becomes available.
- **"My QSOs don't have audio clips."** The DVR must be monitoring at the time you log for a clip to save. Start Monitor before operating, and keep it running while you log.
- **"The DVR won't start / audio device busy."** Another audio feature may hold the capture device, especially on a Pi (ALSA). Stop CW/RTTY decode, HF APRS, or the web-remote audio, then start the DVR.
- **"The recordings folder is filling up."** Continuous recording adds ~80 MB/hour, and per-QSO clips and transcripts add up over time. Use the recordings manager to delete what you don't need (each delete asks you to confirm), or turn off Record to file and rely on instant replay (which uses no disk).
- **"My contacts don't get transcripts."** Transcripts come from the per-QSO audio clips, so the DVR must be monitoring when you log. Also, the very first transcript downloads a ~140 MB language model, which needs an internet connection once; after that it works offline. A clip with no clear speech (silence, data modes, very weak signal) may produce an empty transcript and no 📝 button.
- **"The 📝 transcript button shows the wrong words."** Speech-to-text mis-hears on noisy or weak audio and is tuned for English. Use the ♪ audio clip for the exact words; the transcript is a quick reminder, not a precise record.
- **"I clicked Del/Delete all by accident."** You didn't lose anything — a confirmation box appears first. Click **Cancel** and nothing is deleted. Files are only removed after you click **Delete** in that box.
- **"Where exactly are my files?"** Click Open folder — it takes you straight to them, wherever your Documents folder actually lives (including a cloud-synced location).

The next chapter covers remote audio — streaming the radio's live audio to and from another computer over the network.


# 50. Remote Audio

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

![The Remote Audio window: the Server host box, Audio UDP port, the Microphone dropdown, Connect / Disconnect buttons, the large Transmit (push to talk) button, and the green status line](images/7040-remote-audio_01.png)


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


# 51. The Phone / Tablet Web Remote

*Operate the radio from any phone or tablet browser — nothing to install, just open a web page.*

> **In a nutshell** — The web remote turns IcomRigControl into a little web server, so any phone or tablet on the same network can control the radio from its browser with **nothing to install**. Open the **Phone / Tablet** window, pick a **port**, set an **access token** (or click **New token** to have one made for you), and click **Start**. The window shows you a web address like http://192.168.1.50:8080 — open it on your phone and you get live frequency, mode, meters, a waterfall you can tap to tune, live receive audio, and (over HTTPS) push-to-talk. It's beyond what RS-BA1 offers, which needs its own app on the client.


## What the Web Remote Is

The web remote is a self-contained web page that IcomRigControl serves directly. Any device with a browser — a phone, a tablet, a laptop, even a smart TV — can open that page over your network and operate the radio: see and set the frequency and mode, watch the meters and the spectrum waterfall, tap the waterfall to tune, listen to the receive audio, and (with HTTPS) talk back through the radio. There is nothing to download or install on the device; the browser it already has is all it needs.

This makes it the 'operate from anywhere in the house, from whatever's in your hand' feature. Pick up your phone on the couch and you're controlling the rig.


## Why It's Special

Most remote-control solutions, including Icom's own RS-BA1, require installing dedicated software on the controlling device. The web remote needs none — it works through the plain browser every phone and tablet already has, on any platform. And the page is entirely self-contained: it loads no outside content, so it works on an isolated field network with no internet at all.

> **It serves the page itself — no cloud, no account.** — There's no third-party service, no sign-up, and nothing leaves your network. Your radio's computer is the web server, and your phone talks straight to it over your LAN. That's private by design and works off-grid.


## Opening the Window

On the dashboard, click **Phone / Tablet**. A window titled **Phone / Tablet Remote** opens, headed **'Control this radio from a phone or tablet browser on the same network.'** It has the port/token/HTTPS settings, Start and Stop buttons, the list of web addresses to open, and a status line.

![The Phone / Tablet Remote window: the Port box, the Access token box, the Use HTTPS toggle, Start / Stop, the list of URLs shown in green, and the security note](images/7050-web-remote_01.png)


## The Settings — Port, Token, HTTPS

| Setting | What it does |
| --- | --- |
| Port | The network port the web page is served on (the default is 8080). Your phone's URL will end in this number. Change it only if 8080 is in use. |
| Access token | A password-like code the phone or tablet must give before it can see or control anything. **Required** — the server will not start with the box empty. Click **New token** next to the box to make a random one that is easy to type on a phone (three groups of four letters and numbers, like k7dm-x3qa-9fwe). |
| Use HTTPS | Serves the page encrypted, with a self-signed certificate. Required for the phone's microphone (push-to-talk). Browsers show a one-time security warning you accept. |

The port, token, and HTTPS choice can only be changed while the server is stopped — set them first, then Start.


## Starting the Server

1. Set the **Port** (8080 is fine for most people), and an **access token** — type one, or click **New token**. If the box is empty, Start shows 'Set an access token first (or click New token).' and does nothing else.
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

- **Keep the access token private.** The program always requires one, so a stranger who finds the address cannot operate the radio without it. The token is a simple shared secret in the URL — use a non-obvious one, or let **New token** make one.
- **Plain HTTP is unencrypted.** The window's own note warns of this: use HTTP only on a network you trust, or over a VPN. HTTPS encrypts the link (though with a self-signed certificate, so the browser flags the issuer).
- **Don't expose it to the open internet** without a VPN or other protection. For remote-from-afar use, a VPN into your home network is the safe way — then open the LAN address as if you were home.

> **Same security posture as the network control link.** — This matches how the remote CI-V control feature (next chapter) is secured: a token for access, and either a trusted network/VPN or self-signed encryption for the link. Neither is meant to be hung directly on the public internet unprotected.


## Running It on the Headless Pi

For an always-available web remote, run it from the headless server on the Raspberry Pi at the radio, instead of from the desktop window. Start the headless server with a web port (`--webport <port>`), a web token (`--webtoken <token>`, required — without it the server prints an error with a suggested token and does not start), and `--webhttps` for HTTPS. The Pi then serves the same phone page continuously, with no desktop app running and nothing to keep open.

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


# 52. Operating Over the Network

*Running a full IcomRigControl against a radio that lives on another computer — the remote CI-V control link.*

> **In a nutshell** — IcomRigControl can control a radio that's attached to a different computer. The computer at the radio runs the **headless server** (`--headless-server`), which shares the radio over the network; your computer sets **Connection Mode** to **Remote** in Settings, enters the server's **host**, **port**, and **auth token**, and then operates as if the radio were local. This is the control (CI-V) link; pair it with remote audio (an earlier chapter) to also hear and talk. It's ideal for a Raspberry Pi sitting silently at the radio. An IC-7300MK2 or IC-705 can skip the computer at the radio entirely: **Network** mode logs in to the radio's own Ethernet or Wi-Fi port, and carries its control and audio (see the section near the end).


## What This Is

Normally IcomRigControl talks to a radio plugged into the same computer over USB. Network mode lets the radio and the controlling computer be different machines: a small computer at the radio shares it over the network, and your computer — anywhere on that network — runs the full IcomRigControl UI against it. Everything you'd do locally (tune, change mode, read meters, watch the waterfall, log contacts) works over the link.

The classic use is a station you don't want to sit beside: a radio in a shack, attic, or remote site with a good antenna, controlled from your comfortable operating position or from away. The computer at the radio can be a tiny, fanless Raspberry Pi with no screen attached.


## The Four Connection Modes

In Settings, under **Radio Connection**, the **Connection Mode** dropdown chooses how IcomRigControl reaches a radio:

| Mode | Meaning |
| --- | --- |
| Demo | No hardware at all — a simulated radio for trying the app, learning the UI, or developing. Nothing is transmitted. |
| Serial | A radio plugged into this computer over USB (the normal local setup). |
| Network | Log in directly to the radio's own network port — the IC-7300MK2's Ethernet jack or the IC-705's Wi-Fi — with no computer at the radio. See *Network Mode* near the end of this chapter. |
| Remote | Connect over the network (TCP) to a computer sharing a radio — the main subject of this chapter. |

The Settings note states it plainly: 'Demo: no hardware needed. Serial: local USB radio. Network: the radio's own network port, the way RS-BA1 connects (IC-7300MK2 Ethernet jack, IC-705 Wi-Fi; the original IC-7300 has none). Remote: connect to a CivTcpServer over TCP (e.g. a Pi running --headless-server, possibly over 44Net/AMPRNet). Takes effect after an app restart.'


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


## Network Mode: The Radio's Own Network Port

The IC-7300MK2 and the IC-705 can be reached over the network **with no computer at the radio at all**. The IC-7300MK2 has an Ethernet jack on its back panel (labeled LAN — a Local Area Network socket, the RJ45 kind that a home router uses); the IC-705 has built-in Wi-Fi. Icom's own remote program, RS-BA1, uses this port. IcomRigControl's **Network** connection mode logs in to the same port the same way, so you can run the full program on any computer on your home network and control the radio directly. (The original IC-7300 has no network port; use Serial, or Remote with a small computer at the radio.)

> **What works in this version — and what is still being tested.** — Network mode carries radio control (CI-V, Icom's radio-control language): frequency, mode, the meters, the scope and waterfall, logging, and the radio-control drawer. It also carries the radio's audio both ways. **Receive audio** (what you hear) feeds the decoders, the Band DVR, the RX Audio window and the phone web remote. **Transmit audio** (the sound IcomRigControl sends) carries the digital-mode transmitters, the APRS beacon, the voice keyer and the phone web remote's Talk. No USB cable is needed for either; the radio needs one setting for transmit audio (Step 5). Network mode has **not yet been tried on a real radio**. It was built from two open-source programs that already talk to these radios (see Licenses & Credits), but until it has been tested, treat it as a trial and keep USB as your backup.


### Step 1 — Get the radio on your network

- **IC-7300MK2:** plug an Ethernet cable from the radio's **LAN** jack (back panel) into your home router or network switch. Then press **MENU**, touch **SET**, and open **Network** — its settings are described on page 59 of the IC-7300MK2 Basic Manual.
- **IC-705:** turn on its Wi-Fi and join your home network: press **MENU**, touch **SET**, then **WLAN Set**, and turn **WLAN** ON (IC-705 Advanced Manual, chapter 11, Wireless LAN operation). Then connect it to your Wi-Fi access point as that chapter describes.


### Step 2 — Turn on network control and make a login

The radio only answers a remote program after you allow it and give it a user name and password. These are the radio's own login — **not** your Wi-Fi password.

- **IC-705:** MENU → SET → **WLAN Set** → **Remote Settings**. Set **Network Control** to **ON**. Under **Network User1**, enter an **ID** (the user name, up to 16 characters) and a **Password** (8 to 16 characters). Leave the three ports at their defaults: **Control Port 50001**, **Serial Port 50002**, **Audio Port 50003**. Network Control and the ports say *Valid after Restart*: turn the radio off and on again.
- **IC-7300MK2:** MENU → SET → **Network**. Enter **Network User 1 ID** and **Network User 1 Password** (the password must be at least 8 characters), and turn on network control as described on page 59 of the Basic Manual. Leave the ports at their defaults.
- **Write down the radio's IP address** (its network address, four numbers such as 192.168.1.50). The radio shows it in the same network settings. Your router can also show it, and it is a good idea to ask the router to always give the radio the same address.


### Step 3 — Set IcomRigControl to Network

1. Open **Settings**. Under **Radio Connection**, set **Radio Model** to your radio (**IC7300MK2** or **IC705**).
2. Set **Connection Mode** to **Network**.
3. In **Radio Address (Network mode)**, type the radio's IP address, for example `192.168.1.50`.
4. Leave **Control Port** at **50001** unless you changed it on the radio.
5. In **Network User Name** and **Network Password**, type the ID and password you set on the radio in Step 2, exactly as you entered them (capital and small letters matter).
6. Click **Save**, then **close IcomRigControl and open it again** — the connection mode only takes effect on restart.
7. Watch the status line under the frequency. You will see it log in, name the radio it found (for example *Logged in to IC-7300MK2*), and then *Connected*. The frequency readout then shows the radio's real frequency.

> **Your password is kept apart from your other settings.** — Like every password in IcomRigControl, the network password is saved in a separate secrets file in your user folder, readable only by you, never in the ordinary settings file.

> **One program at a time.** — The radio's network port serves one program at a time. Close RS-BA1, wfview, or any other remote program before connecting with IcomRigControl, or the radio will refuse the connection. If a program was just closed, the radio can take a minute to free the port.


### Step 4 — Hear the radio over the network

While IcomRigControl is in Network mode, every audio-input list in the program offers one extra input, **Radio over the network (Network mode)**. It is the radio's receive audio, arriving over the same connection. You do not have to pick it: any feature that listens to the radio uses it automatically in Network mode, as long as you have not chosen a different input for that feature.

1. To **listen on your computer's speakers**, open **RX Audio EQ / Notch** from the **DECODE & KEYER** menu. Leave the input at its default (or pick **Radio over the network (Network mode)**) and click **Start**. You hear the radio through your computer; the tone sliders and notch work as usual.
2. To **decode**, open any decoder (CW, RTTY, PSK31, MT63, Feld Hell, SSTV, WSPR, HF APRS) and click its start button. It listens to the radio over the network.
3. The **Band DVR**, per-QSO audio clips, and **Listen** on the phone web remote work the same way.

> **If you chose a USB audio input before.** — If you earlier picked the radio's USB audio device (for example *USB Audio CODEC*) as the input in the Remote Audio window, the features keep using that device, because a choice you made always wins. Set that input back to **Default**, or pick **Radio over the network (Network mode)**, to use the network audio instead.


### Step 5 — Send transmit audio over the network

IcomRigControl's transmit features (RTTY, PSK31, MT63, Feld Hell, SSTV, WSPR, the HF APRS beacon, the voice keyer, and Talk on the phone web remote) send their sound to the radio over the same connection in Network mode. The output named **Radio over the network (Network mode)** appears in Settings' audio output list, and it is used automatically unless you chose a different output. Keying the radio works exactly as before, including Receive-Only.

The radio decides where its transmit sound comes from with its **modulation input** (MOD Input) setting. For the network sound to reach the transmitter, set it to the network:

- **IC-7300MK2:** MENU → SET → **Connectors** → **MOD Input**. Set **DATA MOD** to **LAN** for the data modes (the -D modes such as USB-D). The level of the network audio is **LAN MOD Level** in the same list.
- **IC-705:** MENU → SET → **Connectors** → **MOD Input**. Set **DATA MOD** to **WLAN** for the data modes. The level is **WLAN MOD Level** in the same list.
- **For voice through the computer** (the voice keyer or phone Talk in SSB, AM or FM without -D), set **DATA OFF MOD** to **LAN** (IC-7300MK2) or **WLAN** (IC-705) as well. While it is set that way the radio's own microphone is not used, and on the IC-705 the radio's own Voice TX memories cannot be sent; set it back to **MIC** when you operate at the radio.

> **Check the ALC before you transmit for real.** — As with the USB cable, too much audio overdrives the transmitter. The first time, transmit into a dummy load or at low power, watch the **ALC** meter, and lower the **LAN MOD Level** / **WLAN MOD Level** on the radio (or IcomRigControl's transmit drive) until the ALC barely moves. Transmit audio over the network has **not yet been tried on a real radio**.

You do not have to choose one way forever. USB (Serial mode) keeps working exactly as before; switch Connection Mode back to Serial and restart whenever you want the cable instead.


## Troubleshooting

- **"The client won't connect."** Check Remote Host, Remote Port, and Auth Token all exactly match the running server, that the server is actually running, and that the network path (and any firewall/router) allows the control port through.
- **"Connection refused or unauthorized."** Almost always a token mismatch. Re-enter the token on both ends so they're identical, and make sure the server wasn't started with a blank token (which it won't allow anyway).
- **"It connects but the radio doesn't respond."** On the server, confirm the --port names the right serial device and the --model matches your actual radio, and that the radio is powered and its CI-V is enabled (see the Installation Guide's CI-V setup).
- **"It works on the LAN but not remotely."** Don't expose the port to the bare internet. Use a VPN into your network, then connect to the LAN address. Over 44Net, use the 44.x.x.x address directly.
- **"Can I run the web remote and this at the same time on one Pi?"** Not on the same radio — web mode and the raw control relay each want to own the serial port. Choose one per radio. Control + audio together is fine (audio is a separate link).
- **"The headless server prints nothing on Windows."** It attaches to the launching terminal's console; run it from a command prompt so you can see its messages. On a Pi/Linux this is automatic.
- **"Network mode: the radio did not answer."** Check the Radio Address is the radio's current IP address, that the computer and the radio are on the same network, that Network Control is ON on the radio (the IC-705 needs the radio turned off and on after changing it), and that Control Port matches the radio (normally 50001). A firewall on this computer can also block the reply; allow IcomRigControl when your system asks.
- **"Network mode: the radio rejected the user name or password."** Retype the radio's Network User1 ID and password in Settings exactly as set on the radio — capitals matter, and this is the radio's login, not your Wi-Fi password.
- **"Network mode: the radio refused the connection."** Another program (RS-BA1, wfview) is connected, or one just disconnected. Close it, wait a minute, and restart IcomRigControl. If it persists, turn the radio off and on.
- **"Network mode: the status line says the radio uses a different CI-V address."** The Radio Model in Settings does not match the radio on the network (or the radio's CI-V Address menu was changed). Pick the matching Radio Model and restart.
- **"Network mode connects, but a decoder hears nothing."** Check that the decoder's input is the default or **Radio over the network (Network mode)**, not a USB audio device you chose earlier (see the note under Step 4). The radio sends its audio only while IcomRigControl is connected, so check the status line says *Connected* first. To hear it yourself, start the RX Audio window.
- **"Network mode: the sound is choppy."** The radio sends its audio uncompressed, about 0.8 megabits per second (Mbps). A wired connection handles that easily; on Wi-Fi (the IC-705), move the radio or the computer closer to the access point.
- **"Network mode: the radio keys but sends no audio."** Set the radio's MOD Input to the network (Step 5): **DATA MOD** = LAN (IC-7300MK2) or WLAN (IC-705) for data modes, and **DATA OFF MOD** for voice. Also check the audio output in Settings is the default or **Radio over the network (Network mode)**, not a USB device you chose earlier, and that the LAN/WLAN MOD Level is not at 0%.
- **"Network mode: my microphone at the radio stopped working."** DATA OFF MOD is set to LAN or WLAN (Step 5). Set it back to MIC when you operate at the radio.
- **"Which port should I use?"** Any free port both ends agree on; 7300 is a sensible default for the control link. Just make the client's Remote Port match the server's --tcpport.

The next chapter covers the station scheduler — having the radio carry out timed actions automatically, which pairs naturally with an unattended remote station.


# 53. The Station Scheduler

*Having the radio carry out timed actions automatically — for nets, skeds, and unattended operation.*

> **In a nutshell** — The **Scheduler** makes the radio do things at set times without you — tune to a frequency, change mode, send an APRS beacon, start or stop recording, or power the radio on or off. Open the **Scheduler** window, enter a time in **HH:MM (UTC)**, pick an **action**, add a **parameter** if the action needs one (like a frequency or mode), and click **Add**. Each task fires once per day at its time. It's built for nets, scheduled contacts, and unattended or remote stations.


## What the Scheduler Is

The scheduler runs station actions on a daily timer. Instead of remembering to be at the radio at the right minute, you set up a task — 'at 01:00 UTC, tune to the net frequency' or 'at 13:30 UTC, start recording' — and IcomRigControl carries it out. Tasks repeat every day at their appointed time, so a weekly net or a daily listening window can be set once and left.

It's especially valuable for an unattended or remote station: a Raspberry Pi at the radio can power the rig on, tune it, record a window, beacon your position, and power down again, all on schedule, with nobody present.


## Opening the Window

On the dashboard, click **Scheduler**. A window titled **Scheduler** opens, headed **'Scheduled station actions (UTC, once per day)'**. Along the top is the row for adding a task (time, action, parameter, Add); the middle is the list of current tasks; and a status line runs along the bottom.

![The Scheduler window: the HH:mm time box, the action dropdown, the parameter box, and the Add button across the top; the task list below showing Time (UTC) / Action / Parameter with a Del button per row; the status line at the bottom](images/8010-scheduler_01.png)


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

The next chapter covers Set Radio Clock — setting your radio's date and time from the computer, the cure for a radio with a weak backup battery that forgets the clock.


# 54. Set Radio Clock

*Setting your radio's date and time from the computer — the cure for a radio that forgets the clock when a weak backup battery can no longer hold it.*

> **In a nutshell** — **Set Radio Clock** writes the date and time into your radio from the computer, so the radio shows the right time. Open **Tools & Setup > Set Radio Clock**, pick where the time should come from — **this computer's clock**, **internet time**, or (on the IC-705) the radio's **GPS** — and click **Set clock now**. You can also tick **Set automatically when the radio connects** so it happens by itself every time. It does not transmit, so it is safe even with Receive-Only on.


## What This Does

Your radio keeps its own clock, shown on its display and stamped onto features like the voice recorder and the spectrum scope's time markers. **Set Radio Clock** sends the current date, the time of day, and your time-zone offset from the computer into the radio over the control cable, so the radio's clock matches reality in one click. There is nothing to type in by hand on the radio's own menus.

It talks to the radio using the same control connection the rest of IcomRigControl uses — the **Icom Communications Interface (CI-V)** link over your USB cable. You do not need to know anything about that; you just pick a time source and press a button.


## Why You'd Want It (the Dead-Battery Problem)

Inside the IC-7300 (and its relatives) is a tiny coin-shaped backup battery whose only job is to remember the clock while the radio is switched off. These batteries are famous for going flat after a few years. When that happens, the radio forgets the date and time every single time you turn it off, and powers back up showing a default date and a wrong time.

That is annoying on its own, and it also quietly spoils anything that records the time — logged timestamps read from the radio, time-stamped recordings, and so on. Replacing the battery is the permanent fix, but it means opening the radio. **Set Radio Clock** is the easy answer: leave the battery alone and just set the clock from the computer each time you start up — or let the program do it for you automatically (see below).

> **You don't have to have a dead battery to use this.** — Even with a healthy battery, this is the quickest way to get the radio's clock exactly right — handy before time-sensitive operating like digital modes or a logged contest, especially if you set it from internet time or GPS.


## Opening the Window

From the menu bar at the top of the main window, click **Tools & Setup**, then **Set Radio Clock**. A window titled **Set Radio Clock** opens. It has a short explanation, a **Time from:** dropdown, a **Set clock now** button, a **Set automatically when the radio connects** toggle, and a status box along the bottom that tells you what happened.

![The Set Radio Clock window: the 'Time from:' dropdown showing the time-source choices, the 'Set clock now' button, the 'Set automatically when the radio connects' toggle beside it, and the status box below](images/8015-set-radio-clock_01.png)


## Choosing Where the Time Comes From

The **Time from:** dropdown is how you pick the source of the correct time. Open it and choose one. Whatever you pick is remembered for next time.

When you choose **Internet time (NTP)**, a second box, **Time server:**, appears so you can change which internet time server is used. The default, **pool.ntp.org**, is a free public service and works almost everywhere — leave it alone unless you have a reason to change it.


## The Three Time Sources

| Source | Where the time comes from | When to use it |
| --- | --- | --- |
| This computer's clock | Your PC's own date and time, exactly as Windows, macOS, or Linux reports it. | The everyday choice. As good as your computer's clock is. |
| Internet time (NTP) | The exact time from an internet time server, using the Network Time Protocol (NTP). Corrects for a computer clock that has drifted. | When you want the time dead-on and you're online. |
| IC-705 GPS | The time straight from the satellites, read from the IC-705's built-in GPS receiver. | In the field on the IC-705, especially with no internet. |

> **Acronyms, in plain words.** — **Network Time Protocol (NTP)** is the standard way computers get the exact time from the internet. **Global Positioning System (GPS)** is the satellite system that also carries an extremely accurate clock — which is why the IC-705, with its built-in GPS, can tell your radio the time without any internet at all.

> **The GPS option only shows on the IC-705.** — GPS time is read from the radio's own GPS receiver, which only the IC-705 has. On the IC-7300 and IC-7300MK2 the dropdown simply doesn't list it — those radios use the computer clock or internet time.


## Setting the Clock Now

1. Make sure the radio is connected (the main window shows it as connected).
2. Open **Tools & Setup > Set Radio Clock**.
3. In **Time from:**, choose your source — **This computer's clock**, **Internet time (NTP)**, or **IC-705 GPS**.
4. If you chose internet time and want a different server, type it in the **Time server:** box; otherwise leave **pool.ntp.org**.
5. Click **Set clock now**.
6. Read the status box. On success it tells you the exact local time and offset it set and where that time came from — for example 'Radio clock set to 2026-12-08 13:05 (UTC-05:00) from this computer's clock.'

Look at the radio's own display to confirm the time now reads correctly. That's it — the clock is set.


## Letting the Radio Get Internet Time Itself (IC-705 and IC-7300MK2)

The IC-705 and the IC-7300MK2 can fetch the time from the internet on their own, over their own network connection (Wi-Fi on the IC-705, the Ethernet jack on the IC-7300MK2). The window shows a button for this, **Radio gets internet time itself**, on those two radios only. The original IC-7300 has no network connection, so it does not show the button.

1. Make sure the radio is connected to IcomRigControl, and that the radio itself is on your network with an internet time server set in its own menu (the radio's SET menu > Network > NTP settings).
2. Open **Tools & Setup > Set Radio Clock**.
3. Click **Radio gets internet time itself**.
4. The status box says **Asking the radio to get the time from the internet…**. The program then asks the radio every two seconds how it went.
5. Within a few seconds the status box says **The radio set its clock from the internet.** If the radio could not reach the time server, it says so instead, with what to check.

> **Which one should I use?** — **Set clock now** sends the time from this computer (or from internet time that the computer fetches). **Radio gets internet time itself** asks the radio to fetch it with its own network connection, so it works even when the computer's clock is wrong. Both set the same clock. Neither transmits.


## Setting It Automatically on Connect

If your backup battery is dead, setting the clock by hand at every startup gets old fast. Turn on the **Set automatically when the radio connects** toggle and IcomRigControl will set the clock for you — from whichever source you last chose — every time it connects to the radio. Set it and forget it: the radio's clock is corrected the moment the program links up, with no clicks.

> **The best 'dead battery' setup.** — Choose **Internet time (NTP)** (or **IC-705 GPS** in the field) as your source and switch on **Set automatically when the radio connects**. Now, no matter that the radio forgot the time overnight, it's put right to the exact second as soon as you start operating — automatically.


## What Actually Gets Sent to the Radio

Setting the clock sends the radio three small pieces of information:

- **The date** — year, month, and day.
- **The time** — the local time of day, on a 24-hour clock.
- **The UTC offset** — how far your local time is ahead of or behind world time, so the radio's world-time readout is right too.

All three are read from the source you picked and sent in one go. You don't enter any of them by hand.


## The UTC Offset and Daylight Saving

Ham radio runs on **Coordinated Universal Time (UTC)** — the single world time zone everyone shares, so stations in different countries agree on when a contact happened. Your radio stores both your local time and your offset from UTC, so it can show either. IcomRigControl works out the offset for you from your computer's time-zone setting, and it gets Daylight Saving Time right — if your clocks have 'sprung forward' or 'fallen back', the offset it sends reflects that automatically.

> **Keep your computer's time zone correct.** — Because the offset is taken from your computer's time-zone setting, that setting needs to be right for your location. If the radio's UTC readout looks off by a whole number of hours after setting the clock, check your computer's time zone first.


## This Never Transmits

Setting the clock only writes numbers into the radio's settings — it never keys the transmitter. That means it works even when **Receive-Only** (the big red transmit-inhibit banner) is switched on. You can safely set the clock at any time without worrying about going on the air.


## Which Radios

This works on all three supported radios — the **IC-7300**, the **IC-7300MK2**, and the **IC-705** — because all three let the computer set their clock over the control link. The only difference you'll notice is that the **IC-705 GPS** source appears only when you're using an IC-705.

> **Confirm on your own radio the first time.** — The exact commands for each model are taken from Icom's own control references, and the date and time are the well-proven part. The world-time (UTC offset) direction on the original IC-7300 is the one detail worth a quick check on real hardware: after setting the clock, glance at the radio's UTC readout and make sure it's ahead/behind correctly. If it's reversed, let us know — it's a one-line fix.


## Troubleshooting

- **"Nothing happened / it says the radio isn't connected."** The radio has to be connected first. Connect it on the main window, then set the clock.
- **"Internet time failed."** The status box will say it couldn't reach the time server. Check your internet connection, or switch the source to **This computer's clock**, which needs no internet.
- **"GPS says there's no fix yet."** On the IC-705, the GPS needs a clear view of the sky and a minute or two to lock on. Turn the radio's GPS on (see the GPS / D-PRS chapter), wait for a fix, then set the clock.
- **"The date/time is right but world time (UTC) looks an hour off."** That's usually your computer's time zone or Daylight Saving setting. Fix the computer's time zone and set the clock again.
- **"The radio still forgets the time when I turn it off."** That's the dead backup battery itself — setting the clock from the computer doesn't recharge or replace it. Either replace the coin battery, or just leave **Set automatically when the radio connects** switched on so the clock is corrected at every startup.
- **"I don't see the IC-705 GPS choice."** That source only appears on the IC-705; the IC-7300 and MK2 don't have a GPS receiver to read.
- **"The radio could not reach its internet time server."** This comes from the radio itself. Check that the radio is on your network (on the IC-705, Wi-Fi is connected; on the IC-7300MK2, the network cable is plugged in and the radio has an address), and that a time server is set in the radio's own NTP setting. Or use **Set clock now** instead, which takes the time from this computer.
- **"The radio did not say whether it got the time within 30 seconds."** Look at the radio's clock: it may have worked anyway. If not, try again, or use **Set clock now**.

The next chapter covers the Radio Menu — your radio's own SET menu, mirrored on the computer screen so you can read and change any setting with a click.


# 55. Radio Menu

*Your radio's own SET menu, mirrored on the computer's big screen — read every setting live and change any of them with a click, instead of squinting at the radio's tiny display.*

> **In a nutshell** — **Radio Menu** shows your radio's own built-in settings menu on the computer screen — styled black with white lettering, and laid out in the same groups and order as the rig's own display, so it feels familiar. Open it from the **☰ Radio Menu** button on the main window (or **Tools & Setup > Radio Menu**). Tap a group heading to open it, and the settings underneath read live from the radio. Change one — flip a switch, pick a choice, drag a slider — and it is sent to the radio straight away, exactly as if you had changed it on the radio's own menu. It never transmits, so it is safe even with Receive-Only on.


## What This Does

Every Icom radio has a built-in **SET menu** — the long list of settings you reach by pressing the radio's MENU button and scrolling through screens of options: beep volume, meter peak-hold, the CW keyer's speed, what the front sockets do, display colors, and dozens more. On the radio itself you reach these through a small touch screen or a tuning knob, one tiny screen at a time.

The **Radio Menu** window brings that whole list onto your computer. It reads the current value of each setting live from the radio, lays them out by group on a page you can scroll, and lets you change any of them with an ordinary mouse click. There is nothing to memorize and nothing to type in codes for — you see a plain-English name and a normal control (a switch, a dropdown, or a slider) for each setting.

It talks to the radio over the same control connection the rest of IcomRigControl uses — the **Icom Communications Interface (CI-V)** link that runs over your USB cable. You never see any of that; you just read and change settings on a tidy screen.


## The Radio's Own Menu, on the Big Screen

The point of this window is comfort and clarity. The radio's own menu is perfectly capable, but it is small, it is deep, and finding one setting can mean paging through several screens with a knob. On the computer you get the whole menu at once: big readable text on a black screen with white lettering, exactly like the rig's own display; the settings grouped under the same headings, in the same order, as the radio uses; and a scroll bar — so a setting that takes five button presses on the radio is a tap and a scroll away. We matched the radio's colors and ordering on purpose, so you never have to re-learn where things live.

It is also the place that will keep growing. Rather than build a separate little window for every single radio setting, IcomRigControl mirrors them all here, in one data-driven screen. As more of the radio's menu is covered, it simply appears in this window — no new screens to learn.

> **This is the 'big-screen duplicate' of the radio.** — The whole idea behind IcomRigControl is to give you, on the computer, everything the radio shows on its own screen — only bigger and easier. The Radio Menu window is the clearest example: it is the radio's settings menu, duplicated where you can actually read it.


## It Loads Your Radio's Menu

The three supported radios do not number their menu settings the same way — the very same setting can live at a different internal address on each model. Because of that, the Radio Menu does not show a generic one-size-fits-all list. It loads the menu that belongs to the radio you have selected in Settings, so what you see matches your actual radio. Pick the IC-705 and you get the IC-705's menu; pick the IC-7300 and you get the IC-7300's.

This is why you may see different groups on different radios. The IC-705, for example, has settings for its D-STAR digital voice and its GPS that the IC-7300 and IC-7300MK2 simply do not have, so those groups appear only when an IC-705 is selected. You never choose which list to load — the program picks the right one for your radio automatically.

> **If you change radios, restart the program.** — The Radio Menu loads the menu for whichever radio is chosen in Settings at the time. If you switch the selected model in Settings, close and reopen IcomRigControl so the correct menu is loaded.


## Opening the Window

There are two ways to open it, and they do exactly the same thing. The quickest is the **☰ Radio Menu** button on the main window itself — it sits on the controls line just under the menu bar, highlighted in your accent color so it's easy to spot, because this is a screen you'll reach for often. The other way is through the menus: click **Tools & Setup**, then **Radio Menu**. Either way, a window titled **Radio Menu** opens with your radio's model name at the top. The moment it opens, it reads every setting's current value from the radio, so after a short pause the controls fill in with the values the radio is actually using right now.

![The Radio Menu window: a black screen with white lettering, the radio model name and a short explanation at the top, a 'Re-read from radio' button and a status line, and below them a list of collapsed group headings (Tone Control/TBW, Function, Connectors, Display, and so on) each with a small arrow and a count; one group is tapped open to show its settings as plain-named rows with a switch, dropdown, or slider](images/8017-radio-menu_01.png)


## How the Screen Is Laid Out

The screen is deliberately black with white lettering, the way the radio's own menu looks. The settings are organized into the same groups the radio uses, listed in the same order — headings such as **Tone Control/TBW**, **Function**, **Connectors**, **Display**, and more. Each heading is a bar you can tap.

The groups start **closed**, so you first see just the list of group names — a tidy table of contents, exactly like scrolling the radio's top-level menu. A small arrow (▸) sits at the left of each heading, and the number on the right tells you how many settings that group holds. **Tap a heading to open it** (the arrow turns to ▾) and the settings drop down underneath; tap it again to close it. This is the same drill-in, drill-out feel as the radio: pick a group, see what's inside, back out, pick another.

Inside a group, settings that the radio keeps in a sub-section — for example Tone Control/TBW's separate **RX** and **TX** halves — appear under a small grey sub-heading, just as they are nested on the rig. Each setting is a row: its name on the left, and the control you use to change it on the right.

A radio's full menu has well over a hundred settings, so the window scrolls. Use the scroll bar or your mouse wheel to move through the groups. A status line near the top tells you how many settings are shown and in how many groups.


## The Kinds of Settings You'll See

Every setting is shown with the kind of control that fits it, so you always know what you are choosing:

| Control | What it looks like | What it's for |
| --- | --- | --- |
| On/off switch | A button that reads **On** or **Off** and highlights when on. | A setting that is simply turned on or off — a beep, a confirmation, a feature enable. |
| Choice list | A dropdown you open to pick one named option. | A setting with a short list of named choices — a display pattern, a meter style, a socket's function. |
| Trim slider | A small slider that runs from −5 through 0 to +5, with the number shown beside it. | A fine adjustment around a center point — a reference level, a color tint, a timing nudge. |
| Level slider | A slider from 0 to 100% with the percentage shown beside it. | A setting that runs over a range — a volume, a gain, a brightness, a speed. |
| Two dropdowns (a pair) | Two little labeled dropdowns side by side on the one row — for example **HPF** and **LPF**, or **Higher edge** and **Lower edge**. | A setting that is really two numbers at once — the low and high edges of a receive filter (the **HPF/LPF** rows under Tone Control/TBW), or the two edges of a transmit bandwidth (the **TBW** rows). Pick a value in each dropdown; the radio is updated as soon as you change either one. |
| Offset box | The current offset (for example **+0.600 MHz**), a box to type a new one in megahertz, and a **Set** button. | A signed frequency offset — the **SPLIT Offset** on the IC-705 and the two **FM SPLIT Offset** rows (HF and 50 MHz) on the IC-7300MK2, used for repeater work with split. Type, for example, **-0.600** and click **Set**; the range is −9.999 to +9.999 MHz in 1 kHz steps. |

You do not need to know which kind a setting is in advance — the right control is simply there on each row. The percentage on a level slider is a friendly way to show the radio's own 0-to-maximum range, so 50% means 'halfway up', whatever the underlying units are.


## Changing a Setting

Changing a setting here works exactly like changing it on the radio's own menu: the change takes effect immediately. There is no separate 'Save' or 'Apply all' button — the moment you flip a switch, pick from a list, or let go of a slider, that one setting is sent to the radio, and the radio acts on it at once. This is deliberate: it mirrors the real menu, where turning a knob changes the setting there and then, with no surprise batch of changes applied later.

1. Make sure the radio is connected (the main window shows it as connected).
2. Open the Radio Menu (the **☰ Radio Menu** button on the main window, or **Tools & Setup > Radio Menu**).
3. Tap the group heading you want — for example **Function** or **Display** — to open it; the settings drop down and fill in with their current values.
4. Change the setting: click an on/off button, open a dropdown and choose, or drag a slider.
5. Look at the radio to confirm the change took — the radio's own display or behavior will reflect it straight away.

> **One setting at a time, just like the real menu.** — Because each change is sent on its own, you can never accidentally apply a whole screen of changes at once. Change one thing, see it happen, move on — exactly the rhythm of the radio's own menu, only easier to read.


## It Stays in Step with the Radio

The window does not just push changes one way. If you change one of these same settings on the radio's own front panel while the Radio Menu window is open, the matching control on screen updates itself to match. The computer and the radio show the same thing, whichever one you change it on — so the window is always a true picture of the radio, not a stale snapshot.


## Re-reading From the Radio

The window reads everything once when it opens. If you want to refresh the values at any time — say the radio has been doing a lot on its own, or you just want to be certain the screen matches the radio — click **Re-read from radio**. It asks the radio for the current value of every setting again and updates the controls. The status line shows while it is working.


## What You'll See — and What You Won't

The Radio Menu shows the settings the radio lets the computer read and change over the control link. That is the large majority of the SET menu, but not quite every line on the radio, and it is worth being honest about the edges:

- **Settings the computer can read and change** make up the list you see here — the great bulk of the menu.
- **Read-only information** the radio reports but won't let you change (for example a firmware version or an internal voltage) is not shown here as an editable control; you'll find live readings like voltage on the main window's meters instead.
- **A few radio-only housekeeping items** that have no control-link command at all — things that only make sense while standing at the radio — simply aren't present. Nothing is hidden to deceive you; if a setting can't be reached over the cable, it can't appear here.

> **Some of the less-common settings await a real-hardware check.** — Every setting here is built from Icom's own published control references, and the everyday ones are well proven. A handful of the less-common settings are byte-correct per the reference but have not yet been confirmed against a real radio. If one of them doesn't behave as its name suggests on your rig, that's worth reporting — treat the unusual ones with a little care until you've seen them work on your own radio.

> **Key settings now included.** — The settings that choose what a key does are now in the list as pick-lists: on the IC-7300MK2, the **[VOX/BK-IN]**, **[AUTOTUNE]**, **[▲]** and **[▼]** front keys, the microphone's **[UP]** and **[DN]** keys, and the **CW [KEYER/DECODE]** key; on the IC-705, the remote microphone's **[A]**, **[B]**, **[▲]** and **[▼]** keys. The color settings, the network address settings and the IC-705's settings after its scope edges (audio scope, decode, GPS and display) are still being added.


## Grounded in the Radio's Own Reference

Nothing in this window is guesswork. The exact command used to read and change each setting comes straight from Icom's official CI-V reference for your radio model — the same documents the manufacturer publishes for programmers. For the IC-705 and IC-7300MK2, the setting names, their groups, their sub-sections, and their order were in addition read from each radio's own operating manual, so the menu matches the wording and layout you see on the rig's screen. The small print at the top of the window names the references the list was built from, so you can always trace a setting back to its source.

> **A note on the IC-7300's labels.** — On all three radios the groups and the everyday settings now read just like the rig's own screen. The IC-7300's Tone Control / TBW group (its per-mode Bass and Treble controls) has been restored, and its common settings — the beep and RF/SQL controls, the ACC/USB and CI-V connector settings, the display settings, and so on — are named to match the radio. A handful of the deeper, less-common IC-7300 settings (some of the RTTY-decode, scan, and QSO-recorder options that do not appear on the rig's main settings screen) still show the more technical wording from Icom's programmer reference. One setting is left out on purpose: the USB-to-REMOTE CI-V address, because changing it from the computer would break the very connection the program uses to talk to the radio. Everything else — including the ACC/USB audio-output and microphone-input levels, the speech level, and the screen backlight — is listed with its real name.


## This Never Transmits

Reading and changing menu settings only moves numbers in and out of the radio's memory — it never keys the transmitter. That means the Radio Menu works even when **Receive-Only** (the big red transmit-inhibit banner) is switched on. You can open it and change settings at any time without any risk of going on the air.


## Which Radios

The Radio Menu works on all three supported radios — the **IC-7300**, the **IC-7300MK2**, and the **IC-705** — and, as described above, loads the correct menu for whichever one you have selected. The IC-705 will show the most settings, because it has the extra D-STAR, GPS, and connectivity features the two IC-7300 models do not.


## Troubleshooting

- **"The controls are blank / nothing filled in."** The radio has to be connected first, and the values take a moment to arrive. Connect the radio on the main window, open the Radio Menu, and wait a few seconds; if it still looks empty, click **Re-read from radio**.
- **"A value on screen doesn't match the radio."** Click **Re-read from radio** to pull every current value again. If you changed something on the radio's front panel and the screen didn't follow, re-reading will sync it.
- **"I changed a setting and nothing happened on the radio."** Confirm the radio is still connected. A very small number of less-common settings are pending a real-hardware check (see the note above) — if an everyday setting won't take, re-read and try once more; if an unusual one won't, please report it.
- **"I can't find a setting I know is on my radio's menu."** It may be a read-only or radio-only item that has no control-link command (see 'What you'll see'). Live readings such as supply voltage live on the main window's meters, not here.
- **"I switched radios in Settings and the groups look wrong."** The menu is loaded for the model selected when the program started. Close and reopen IcomRigControl after changing the selected radio.

The next chapter covers TX Band Edges — the frequency ranges your radio will transmit in, and its own user band edges.


# 56. TX Band Edges

*Seeing the frequency ranges your radio will transmit in, and changing its own user band edges from the computer.*

> **In a nutshell** — Open **TOOLS & SETUP > TX Band Edges** and click **Read from radio**. The window lists the radio's fixed TX bands and its user band edges. To change a user band edge, type the new lower and higher edge in MHz and click **Write**. Nothing in this window transmits.


## What Band Edges Are

Your radio only transmits inside certain frequency ranges, its **TX bands**. The **fixed TX bands** are set at the factory for your country. The radio also keeps a list of **user band edges**: ranges you choose yourself, for example to keep transmissions inside the part of a band your license class allows. IcomRigControl reads and sets both lists with CI-V (Computer Interface V, Icom's remote-control language) command 1E, the same command on all three radios.


## Opening the Window

Click **TOOLS & SETUP** in the menu bar, then **TX Band Edges**. A window titled **TX Band Edges** opens. It has a short explanation, a status line, a **Read from radio** button, and two lists: **Fixed TX bands** and **User band edges**.

![The TX Band Edges window: the explanation and status line at the top with the Read from radio button, then the Fixed TX bands list and the User band edges list, each edge with a lower and higher box in MHz and a Write button](images/8018-tx-band-edges_01.png)


## Reading the Edges

1. Connect to the radio.
2. Click **Read from radio**.
3. The status line says how many fixed TX bands and user band edges the radio has. The **Fixed TX bands** list shows each band as a number with its lower and higher edge in MHz. The **User band edges** list shows one row for each user edge, with its two edges in boxes you can change.


## Changing a User Band Edge

1. Read the edges first (above). A user edge row only appears after it has been read, so you always see what you are about to replace.
2. Click in the lower box of the edge you want and type the new lower edge in MHz, for example **14.000000**.
3. Type the higher edge in the second box, for example **14.350000**. It must be higher than the lower edge.
4. Click **Write** on that row. The program sends the edge to the radio, then reads it back, so the boxes show what the radio really kept.

> **Write changes where the radio may transmit.** — A wrong user band edge can stop the radio transmitting where you expect it to. Write down the old edges before you change them, and check the radio's own band edge screen afterward.


## This Never Transmits

Reading and setting band edges only changes the radio's settings. Nothing in this window keys the radio, so it works even with Receive-Only (TX inhibit) on.

> **Not yet tried on a real radio.** — Command 1E is taken from Icom's CI-V references for the IC-705 and IC-7300MK2 and the IC-7300 manual's command table, but it has not been tried on a real radio yet. If a list stays empty or an edge does not change, please report it.


## Troubleshooting

- **"The status line says the radio did not answer."** Check that the radio is connected (the main window shows its frequency), then click **Read from radio** again.
- **"The user band edges list is empty."** The radio reported no user band edges, or did not answer in time. Click **Read from radio** again.
- **"I clicked Write but the boxes went back to the old numbers."** The radio did not accept the new edge and kept the old one. Check that the lower edge is below the higher edge and that both are inside one of the fixed TX bands.

The next chapter covers Operating Profiles — one-click saved frequency-and-mode setups for the spots you visit most.


# 57. Operating Profiles

*One-click saved setups that jump the radio to a favorite frequency and mode in an instant.*

> **In a nutshell** — An **operating profile** is a one-click favorite — a name, a frequency, a mode, and (if you want) a filter. Open the **Operating Profiles** window from the **Profiles** item in the **TOOLS & SETUP** menu, build a short list of the spots you visit often, and click **Apply** on any row to jump the radio straight there. Profiles only retune the radio for listening — they never key the transmitter — so they are always safe to click. They live inside IcomRigControl and change the live dial; they are not the radio's own memory channels.


## What An Operating Profile Is

An operating profile is a saved shortcut to a place on the bands. Instead of dialing in the frequency and picking the mode by hand every time, you save that setup once under a name — for example "40m FT8", "20m SSB DX", or "2m FM calling" — and from then on a single click on **Apply** takes the radio there. Think of it as a personal favorites list for the spots you keep coming back to.

A profile holds four things: a frequency, a mode, an optional receive filter, and a short note. When you apply it, IcomRigControl sets the radio's frequency, then its mode, then the filter if you chose one. That is all it does — it tunes you in for listening. It does not transmit, and it does not touch any other radio setting.


## Profiles Vs. Radio Memory Channels

It is easy to confuse operating profiles with the radio's **memory channels**, but they are different tools for different jobs. A memory channel is stored **inside the radio** and can hold repeater offsets and tones; you manage those in the Memory Channels chapter. An operating profile lives **inside IcomRigControl**, takes effect the instant you click **Apply**, and only changes the live **Variable Frequency Oscillator (VFO)** — the frequency and mode you are actually tuned to right now.

> **Which one do I want?** — Use a **memory channel** when you want something written into the radio's own memory banks (a repeater with its tone and offset, say) that stays there even on another computer. Use an **operating profile** when you just want a fast way to retune to a favorite HF spot from this program. Profiles are quicker to make and change, but they do not store tones or offsets — see the Memory Channels chapter for those.


## Opening The Window

On the main dashboard menu bar, find the **TOOLS & SETUP** menu and click **Profiles**. A window titled **Operating Profiles** opens. It has two parts stacked top to bottom: an **Add a profile** form at the top for building new entries, and your saved profile list below it. A status line runs along the very bottom and confirms each action in green. The window is non-modal, so you can leave it open beside the dashboard and click **Apply** whenever you like.

![The Operating Profiles window: the Add a profile form with Name, Frequency (MHz), Mode, Filter, and Note fields and the Add profile / Save current radio setup / Add starter FT8 presets buttons, above the scrolling profile list where each row shows the name, a one-line summary, and Apply and Delete buttons, with the green status line at the bottom.](images/8020-operating-profiles_01.png)


## What A Profile Holds

The **Add a profile** form has five fields. Here is what each one means:

| Field | What it means |
| --- | --- |
| **Name** | A label you choose, shown in bold in the list. Leave it blank and IcomRigControl names the profile for you from its mode and frequency — for example "USB 14.074.000". If a name is already taken, the program adds " (2)", " (3)", and so on, so names never clash. |
| **Frequency** | The dial frequency. The box sits next to a **MHz** label, so type it in megahertz with a dot — for example **14.074** for 14.074 MHz. The full grouped form **14.074.000** works too. See "Typing a Frequency" below for the exact rules. |
| **Mode** | The radio mode to switch to, chosen from the drop-down. On the IC-705 the choices are LSB, USB, CW, CW-R, RTTY, RTTY-R, AM, FM, and DV (D-STAR); on the HF-only IC-7300 and IC-7300MK2 the list stops at FM, because those radios do not do D-STAR. For digital modes that ride on a sideband — FT8, PSK31, RTTY on audio — pick **USB**. |
| **Filter** | Which receive filter width to select, from the drop-down: **0** means "leave the filter alone" (the usual choice), while **1**, **2**, or **3** switch the radio to FIL1, FIL2, or FIL3 — whatever widths you set up in the radio's own menus. |
| **Note** | Optional free text, shown after the frequency in the list — a reminder like "FT8 dial frequency" or "club net". |


## Typing A Frequency

The **Frequency** box reads what you type using one simple, unambiguous rule, so you never have to guess which number means what:

| What you type | How it is read | Example |
| --- | --- | --- |
| A number with one dot | Megahertz (MHz) — the normal way to type it | **14.074** means 14.074 MHz |
| A grouped display with two dots | The full MHz.kHz.Hz grouped form | **14.074.000** also means 14.074 MHz |
| A plain number with no dot | Plain hertz (Hz) | **14074000** means 14.074 MHz |

> **Just use MHz with a dot.** — The box shows a faint hint of **14.074** for a reason — a single dot, read as megahertz, is how operators normally type a frequency and the easiest to get right. The grouped and plain-hertz forms are there if you prefer them, but you never need them.


## Three Ways To Add A Profile

Under the form are three buttons, each a different way to build your list:

| Button | What it does | When to use it |
| --- | --- | --- |
| **Add profile** | Creates a profile from what you typed in the form — name, frequency, mode, filter, and note. If the frequency box is blank or unreadable, it reminds you to type one. | When you know the exact frequency and mode you want to save. |
| **Save current radio setup** | Captures the radio's **current** frequency and mode as a new profile, right now. Type a name first if you want one; otherwise it auto-names it. The filter is left at 0. | When you have tuned to a good spot on the radio and want to remember it without retyping the numbers. |
| **Add starter FT8 presets** | Adds four ready-made FT8 profiles (see below). It skips any whose name you already have, so clicking it twice does no harm. | When the window is empty and you want a few useful entries to start from. |

> **Everything saves itself.** — Every profile you add, and every one you delete, is written to disk the moment you make the change. There is no Save button for the list — your profiles are simply there again the next time you open IcomRigControl.


## Applying And Deleting A Profile

Each row in the list shows the profile's **Name** in bold and, underneath it in a blue monospace line, a plain summary — the frequency in MHz, the mode, the filter if any (shown as "FIL2", for example), and your note. Two buttons sit on the right of each row:

- **Apply** — tunes the radio to that profile immediately. It sets the frequency, then the mode, then the filter if the profile specifies one. The green status line at the bottom confirms what it did. Applying a profile only **receives** — it never keys the transmitter — so it is always safe to click.
- **Delete** — removes that profile from the list. It is gone at once; there is no undo, but you can always add it again with the form or **Save current radio setup**.

> **Apply is always receive-only.** — Applying a profile changes only the frequency, the mode, and (optionally) the filter. It does not transmit, and it does not depend on whether Receive-Only (TX-Inhibit) is switched on. You can click **Apply** freely without any risk of accidentally putting the radio on the air.


## The Starter FT8 Presets

If you are new to the window, **Add starter FT8 presets** gives you four ready-made profiles for the standard **FT8** dial frequencies, all in **USB**:

| Name | Frequency | Mode |
| --- | --- | --- |
| **40m FT8** | 7.074 MHz | USB |
| **20m FT8** | 14.074 MHz | USB |
| **15m FT8** | 21.074 MHz | USB |
| **10m FT8** | 28.074 MHz | USB |

These are the conventional FT8 calling frequencies used worldwide, and they each carry the note "FT8 dial frequency". They are only a convenient starting point — once they are in your list you can edit, rename, or delete them like any other profile, and add your own for the bands and modes you actually use.

> **Check your privileges first.** — The starter frequencies are the standard FT8 dial frequencies, but they know nothing about your license class or your region's band plan. Before you transmit anywhere, confirm you are allowed to operate on that frequency and mode.


## Honest Limitations

Operating profiles are a deliberately simple tool, and it helps to know their edges:

- A profile stores a frequency, a mode, and an optional filter — **not** every radio setting. It does not change power, passband edges, tones, or menu items. It is a fast way to get to a spot, not a full station snapshot.
- The **Mode** drop-down lists only the modes the selected radio actually understands, so picking from the list (rather than typing a mode) guarantees the radio will accept it. On the IC-705 the list is LSB, USB, CW, CW-R, RTTY, RTTY-R, AM, FM, and DV (D-STAR); on the HF-only IC-7300 and IC-7300MK2 it stops at FM, because those radios do not do D-STAR.
- **Save current radio setup** needs the radio connected and tuned. If the program has not read a frequency yet, the status line tells you to connect first, and nothing is saved.
- There is no undo on **Delete**. The change is immediate, so delete carefully — though re-adding a profile takes only a few seconds.


## Troubleshooting

- **"Clicking Apply does nothing."** The radio may not be connected. Confirm it is connected on the main dashboard (you should see the frequency change there when a profile applies), and read the green status line at the bottom of the window — it reports any error by name.
- **"Enter a frequency, for example 14.074."** The **Frequency** box was blank or unreadable when you clicked **Add profile**. Type the frequency in MHz with a dot, such as **14.074**, then click **Add profile** again.
- **"No current frequency yet — connect to the radio first."** You clicked **Save current radio setup** before the program had read a frequency from the radio. Connect and tune the radio so the dashboard shows a frequency, then click **Save current radio setup** again.
- **"The mode did not change."** Choose the mode from the **Mode** drop-down rather than typing it — the list only offers modes the radio supports. If you applied a DV profile on an IC-7300 or IC-7300MK2, note that DV (D-STAR) works only on the IC-705.
- **"My starter presets did not appear."** **Add starter FT8 presets** skips any whose name you already have, so if "40m FT8" and the others are already in your list, nothing is added and the status line says so.
- **"A profile I deleted is gone."** Delete is immediate and has no undo. Add it again with the form, or use **Save current radio setup** if you are tuned there right now.

The next chapter covers Macros & Scripts — saving a list of radio actions under a name and running the whole list with one click or a function key.


# 58. Macros & Scripts (Make the Radio Do a List of Things for You)

*Save a list of radio actions under a name, then run the whole list with one click or a function key.*

> **In a nutshell** — A **macro** is a saved list of things you want the radio to do, written one action per line — for example "go to 14.074, switch to USB, wait two seconds." You write it once, give it a name, and from then on the program does the whole list for you at one click of **Run**, or when you press a **function key** (F1–F12) you assigned to it. Open it from the top menu: **TOOLS & SETUP > Macros & Scripts**. Everything a macro can do is on this page, with ready-made examples you can copy.


## What A Macro Is (In Plain Words)

Think of a macro as a little to-do list you hand to the program. Each line is one instruction, written in plain, short words — set the frequency, set the mode, wait, send some Morse, and so on. The program reads your list from top to bottom and carries out each line in order, exactly as if you had clicked the buttons yourself, but in a fraction of a second and without missing a step.

Nothing about a macro is hidden or clever. There is no programming to learn in the usual sense: you type one instruction per line, in the order you want them to happen, and that is the whole idea. If you can write a shopping list, you can write a macro. The rest of this chapter shows you every instruction you are allowed to use, what each one does, and gives you finished examples you can paste in and change to suit yourself.

A **script** is just a longer or fancier macro — for instance one that repeats part of itself several times. In this program the two words mean the same thing, and they are written and run in the same window. Wherever this chapter says "macro," a longer "script" works exactly the same way.


## Why And When You Would Use One

A macro saves you from doing the same little dance on the radio over and over. Any time you catch yourself repeating a set of steps, that set of steps is a good candidate for a macro. Some everyday examples:

- **Jump to a favorite spot.** One click puts you on your usual digital-mode frequency in the right mode, ready to go.
- **Call CQ hands-free.** Have the radio send your CQ on CW several times with a pause between each, so you can listen instead of tapping a key.
- **Run a net.** Switch to the net frequency and mode, and have the computer remind you out loud when it is time to call for check-ins.
- **Check the bands.** Step through 40, 20, 15, and 10 meters with a short pause on each, to hear where the activity is.
- **Start your session.** Power the radio on, set a comfortable frequency and mode, and you are operating — all from one button.

None of these need a macro — you can always do each step by hand. A macro simply does the whole set for you, the same way every time, so you cannot forget a step or fumble it while you are busy with something else.


## Opening The Macros Window

On the main dashboard, open the **TOOLS & SETUP** menu at the top and click **Macros & Scripts**. A window titled **Macros & Scripts** opens. It is split into two halves:

- **On the left** is the list of macros you have saved, and an **+ Add macro** button beneath it.
- **On the right** is the editor for whichever macro is selected: a **Name** box, an optional function-**Key** picker, a large typing area for the macro's lines, a row of buttons (**Save**, **Run**, **Stop**, **Insert example**, **Delete**), a **run log** that shows what happened as a macro runs, and a status line at the very bottom.

![The Macros & Scripts window: the saved-macro list and Add macro button on the left; on the right the Name box, the function-key picker, the script editor, the Save / Run / Stop / Insert example / Delete buttons, the run log, and the status line.](images/8025-macros_01.png)


## Your First Macro, Step By Step

Let us make a macro that tunes to the 20-meter FT8 calling frequency and sets the mode, so you can get there in one click. Follow along exactly.

1. Open **TOOLS & SETUP > Macros & Scripts**.
2. Click **+ Add macro** on the left. A new macro called "New macro" appears in the list and is selected, and the editor on the right fills with a short starter example.
3. In the **Name** box, select the text and type a name you will recognize, for example: Go to 20m FT8
4. Click in the big typing area, remove the starter lines, and type these three lines exactly, one per line:
5. FREQ 14.074
6. MODE USB
7. LOG On 20 m FT8
8. Click **Save**. The status line at the bottom reads that it saved and that it looks good, with the number of steps.
9. Click **Run**. Watch the run log: it shows each line as it happens, then a line saying it finished. The radio is now on 14.074 MHz in USB.
10. That is a working macro. From now on, open this window, click the macro in the list, and click **Run** — or assign it a function key (shown later) and just press that key.

> **What those three lines mean.** — `FREQ 14.074` sets the frequency to 14.074 MHz (the dot means megahertz). `MODE USB` sets Upper Sideband, which is what the digital modes use. `LOG On 20 m FT8` simply writes a note into the run log so you can see it ran — it does not touch the radio. You will meet every command in the reference further down.


## The Rules Of Writing A Macro

There are only a handful of rules, and they are all simple:

- **One instruction per line.** Each line is a single command. Press Enter to start the next instruction on its own line.
- **The order is top to bottom.** Lines run in the order you write them. If you want to change frequency before you send CW, put the FREQ line above the CW line.
- **Capital letters do not matter for commands.** `mode usb`, `MODE USB`, and `Mode Usb` all work. (The text you send with CW or speak with SAY is kept exactly as you type it.)
- **Blank lines are ignored,** so you can space things out to make a long macro easier to read.
- **Notes to yourself start with # or //.** Anything after a `#` or `//` on a line is a note for you and is ignored when the macro runs. A whole line that starts with `#` is a comment.
- **Every line is checked when you Save.** If you mistype a command or leave something out, Save will not save it — instead the run log lists each problem with its line number and plain-English explanation, so you can fix it and Save again. A saved macro is always a runnable macro.

> **Use the example button.** — The **Insert example** button drops a complete, working example macro into the editor so you can see how a real one looks — including a REPEAT loop. Click it, read the lines, Save, and Run to watch it work, then change it to suit yourself.


## A Cookbook Of Ready-To-Use Macros

Here are complete macros you can copy straight into the editor and adjust. Each one is followed by a line-by-line explanation. Change the frequencies, text, and times to your own needs.


### 1. Jump To 20-Meter FT8

```
FREQ 14.074
MODE USB
LOG Ready on 20 m FT8
```

Line 1 sets 14.074 MHz. Line 2 sets Upper Sideband (used by FT8 and most digital modes). Line 3 writes a note into the run log so you can see it finished. This is the one-click "take me there" macro.


### 2. Call CQ On CW Three Times

```
FREQ 14.030
MODE CW
REPEAT 3
  CW CQ CQ DE KE4CON KE4CON K
  WAIT 3
END
LOG Finished calling CQ
```

Lines 1 and 2 put you on 14.030 MHz in CW. The `REPEAT 3` ... `END` block runs the two lines inside it three times: each time it sends your CQ on the radio's built-in keyer, then waits 3 seconds so you can hear if anyone comes back. After three rounds it writes a note and stops. Replace KE4CON with your own call sign. (The indentation of the inside lines is only to make it easy to read — it is optional.)


### 3. Quick Band Check

```
MODE USB
FREQ 7.074
WAIT 4
FREQ 14.074
WAIT 4
FREQ 21.074
WAIT 4
FREQ 28.074
WAIT 4
LOG Band check done
```

This steps you through the FT8 calling frequencies on 40, 20, 15, and 10 meters, pausing 4 seconds on each so you can glance at the waterfall and hear the activity. Change the frequencies or the wait time to taste.


### 4. Net Reminder (Speaks Out Loud)

```
FREQ 3.820
MODE LSB
SAY Net frequency set. Time to call for check ins.
LOG On the net frequency
```

Lines 1 and 2 put you on 3.820 MHz in Lower Sideband (the usual choice on 80 meters). The `SAY` line makes the computer speak the words aloud through your PC speakers, as a hands-free reminder. (SAY needs speech to be available on your computer — see the reference below.)


### 5. Start Of Session

```
POWER ON
WAIT 2
FREQ 14.200
MODE USB
FILTER 2
LOG Good morning, ready to operate
```

`POWER ON` wakes the radio (this only works if the radio is in its standby state — see the Remote Power note in the reference). The `WAIT 2` gives it a moment to come up. Then it sets a comfortable 20-meter voice frequency, Upper Sideband, and the middle IF filter, and writes a cheerful note. One button to go from cold to operating.


## Every Command, Explained

This is the complete list of everything a macro line can say. Each command is one word, usually followed by a value. Type one per line.

| Command | What to type | What it does |
| --- | --- | --- |
| **FREQ** | FREQ 14.074  (or FREQ 14074000) | Sets the frequency. A number with a dot is read as megahertz (14.074 means 14.074 MHz). A plain number with no dot is read as hertz (14074000 is the same frequency). A grouped form with two dots also works (14.074.000). |
| **MODE** | MODE USB | Sets the mode. Allowed modes: LSB, USB, AM, CW, RTTY, FM, CW-R, RTTY-R, DV. (DV is for the IC-705's digital voice.) |
| **PTT** | PTT ON  /  PTT OFF | Keys (ON) or unkeys (OFF) the transmitter. Use this to transmit audio you are feeding in, or to hold the radio in transmit briefly. A macro always unkeys for you when it ends, so you can never leave the radio stuck transmitting (see Staying Safe). |
| **CW** | CW CQ CQ DE KE4CON K | Sends the text that follows on the radio's own CW keyer, in Morse, at the radio's set speed. Up to 30 characters. This is cleaner than keying by audio because the radio generates the Morse itself. |
| **WAIT** | WAIT 2   /  WAIT 500ms  /  WAIT 2.5s | Pauses before the next line. A plain number is seconds (WAIT 2 is two seconds). Add 'ms' for milliseconds (WAIT 500ms is half a second) or 's' to be explicit about seconds. The longest single wait is one hour. |
| **FILTER** | FILTER 1  /  FILTER 2  /  FILTER 3 | Selects the radio's IF filter number 1, 2, or 3 (as set up in the radio's own menus — typically wide, medium, narrow). |
| **SPLIT** | SPLIT ON  /  SPLIT OFF | Turns split operation on or off (transmit and receive on different VFOs). |
| **POWER** | POWER ON  /  POWER OFF | Turns the radio on or off over the control cable. POWER ON only works if the radio is in its low-power standby state (see the Remote Power chapter); it cannot wake a radio that is fully switched off or unplugged. |
| **SAY** | SAY Ready to operate | Speaks the words that follow out loud through the computer's speakers. Useful as a hands-free reminder. Needs text-to-speech on your computer (built in on Windows and macOS; on Linux/Raspberry Pi it needs 'espeak'). If speech is not available, the line is simply skipped. |
| **LOG** | LOG Starting sweep | Writes the words that follow into the run log in this window. It does not touch the radio — it is just a note so you can see where the macro got to. |
| **REPEAT ... END** | REPEAT 3  ...  END | Runs the lines between REPEAT and END a set number of times. REPEAT FOREVER runs them over and over until you click Stop. See the next section. |


## Repeating A Block With REPEAT ... END

To do the same group of lines more than once, put them between a `REPEAT` line and an `END` line. `REPEAT 3` runs the block three times; `REPEAT FOREVER` runs it over and over until you press **Stop**.

```
REPEAT 5
  CW TEST DE KE4CON
  WAIT 10
END
```

That sends a short CW identification five times, ten seconds apart. The two lines inside the block are indented only to make the block easy to see — the spaces are not required.

A REPEAT block can contain another REPEAT block inside it (this is called nesting), and each `REPEAT` must have its own matching `END`. If you forget an `END`, Save will tell you "REPEAT without a matching END" and point at the line; if you have an extra `END`, it will say "END without a matching REPEAT."

> **REPEAT FOREVER keeps going until you Stop it.** — A `REPEAT FOREVER` block never ends on its own. It keeps running the block until you click the **Stop** button (or close the window). If the block has no `WAIT` in it, it will run as fast as the radio can accept commands — always put a sensible `WAIT` inside a FOREVER loop.


## Running A Macro (Run, Stop, And The Log)

With a macro selected and saved, click **Run**. As it runs, the **run log** shows each line as it happens, prefixed with an arrow, plus any `LOG` notes, and finally a line saying it finished, stopped, or hit an error. Click **Stop** at any time to halt it — a running macro stops promptly, and the radio is unkeyed for you.

- **Run** is greyed out while a macro is already running, so you cannot start the same one twice on top of itself.
- **Stop** ends the run as soon as the current line finishes (a long `WAIT` is cut short immediately).
- If a line cannot be carried out (for example the radio is not connected), the run stops at that line and the log shows the error — the lines after it do not run.


## Running A Macro With A Function Key

You can tie a macro to a function key so you can fire it from the main window without opening the Macros window at all.

1. In the Macros window, select the macro.
2. Open the **Key** picker (next to the Name box) and choose a function key, F1 through F12.
3. Click **Save**.
4. Now, with the main dashboard window in front, pressing that function key runs the macro. The dashboard's status line shows it starting and finishing.

> **One at a time, and no double-booking.** — Only one function-key macro runs at a time — pressing another function key while one is already running does nothing until it finishes. Give each macro a different key; if you assign the same key to two macros, the first one found is the one that runs. Leave the Key set to blank for macros you only want to run with the Run button.


## Staying Safe While A Macro Runs

A macro drives the radio through exactly the same safety checks as everything else in the program, so it can never do something you have told the program not to do.

- **Receive-Only (TX Inhibit) is obeyed.** If the big red Receive-Only banner is on, any `PTT ON` or `CW` line in a macro is refused — the radio will not key. Turn Receive-Only off when you want a macro to be able to transmit.
- **The SWR guard still protects the radio.** If the antenna match is bad and the SWR guard trips, transmit is cut off just as it would be for a manual transmission.
- **A macro never leaves the radio keyed.** However a macro ends — finished, stopped, or an error — the program always unkeys the transmitter as the last thing it does. You cannot get a stuck transmit from a macro.

> **Test new macros into a dummy load.** — A macro that transmits (uses PTT or CW) will put a real signal on the air. When you are trying out a new macro that transmits, do it into a dummy load first, or turn on Receive-Only so the keying is blocked while you watch the run log, until you are sure it does what you meant.


## When Something Is Wrong (The Messages)

When you click **Save** and a line is not right, the macro is not saved; instead the run log lists each problem with its line number. The messages are written in plain words. The common ones:

| Message | What it means and how to fix it |
| --- | --- |
| Unknown command "..." | The first word of that line is not a command. Check the spelling against the command list above (for example FREQ, MODE, WAIT). |
| FREQ needs a frequency ... | The FREQ line does not have a readable number. Use a form like 14.074 (MHz) or 14074000 (Hz). |
| MODE must be one of ... | The mode is not one the radio understands. Use one from the allowed list (LSB, USB, AM, CW, RTTY, FM, CW-R, RTTY-R, DV). |
| PTT must be ON or OFF | A PTT (or SPLIT, or POWER) line must say ON or OFF and nothing else. |
| WAIT needs a time ... | The WAIT line does not have a readable time. Use 2, 2s, or 500ms (up to one hour). |
| FILTER must be 1, 2, or 3 | A FILTER line must choose filter 1, 2, or 3. |
| CW text is limited to 30 characters | The CW line is too long for the radio's keyer. Split it into two shorter CW lines. |
| REPEAT without a matching END | You opened a REPEAT block but did not close it. Add an END line at the end of the block. |
| END without a matching REPEAT | There is an END with no REPEAT above it. Remove the extra END, or add the REPEAT it belongs to. |
| REPEAT needs a whole number ... or FOREVER | Write REPEAT followed by how many times (REPEAT 3) or the word FOREVER. |


## Troubleshooting

- **"Save will not save it."** A line has a problem — read the run log, which lists each one with its line number, fix them, and Save again.
- **"Run does nothing / the radio does not move."** Make sure you are connected to the radio (the main window shows the frequency). A macro drives the real radio, so it needs the radio connected just like the buttons do.
- **"A CW or PTT line did not transmit."** Transmit is being blocked on purpose: check whether **Receive-Only (TX Inhibit)** is on (the red banner) and turn it off if you want the macro to transmit.
- **"A SAY line was silent."** Text-to-speech is not available on this computer. On Windows and macOS it is built in; on Linux or a Raspberry Pi, install 'espeak'. The macro skips the SAY line rather than stopping.
- **"My REPEAT FOREVER will not stop."** Click the **Stop** button in the Macros window. If you started it with a function key from the main window, open the Macros window and click Stop there, or it stops when the program decides the run is cancelled.
- **"The function key does nothing."** Make sure you chose a key in the **Key** picker and clicked **Save**, and that the main dashboard window (not another window) has the focus when you press the key.
- **"The macro ran too fast to see."** Add `WAIT` lines, or `LOG` notes, so you can follow it in the run log. Computers are quick; a macro with no waits finishes almost instantly.

The next chapter covers Alerts — rules that watch the radio's meters and warn you on-screen, by phone, or by voice the moment a value crosses a limit you set.


# 59. Alerts (Meter Watch Rules)

*Rules that watch a radio meter and warn you — on screen, on your phone, or out loud — the moment a value crosses a limit you set.*

> **In a nutshell** — An **alert rule** watches one of the radio's meters and tells you the instant a value crosses a limit you choose — a rising Standing Wave Ratio, a sagging battery, a strong signal. It can warn you three ways at once: a message **on-screen**, a push to your **phone**, or a **spoken** announcement. Open the window with the **Alerts** item in the **TOOLS & SETUP** menu, fill in the **Add a rule** form, and click **Add rule**. Alert rules only *watch and warn* — they never key the transmitter or change a single radio setting.


## What An Alert Rule Is

An alert rule is a little watcher you set up once and forget. You tell it which meter to watch, which direction to care about, and the number that matters — for example, "tell me when the **Standing Wave Ratio (SWR)** reaches 2.0 or higher." From then on, IcomRigControl keeps an eye on that meter in the background. The moment the value crosses your limit, it fires the alert and tells you however you asked to be told.

You can have as many rules as you like, each watching a different meter or the same meter with a different limit. Rules keep working whether or not the Alerts window is open, because the watching happens in the background, not in the window.


## Alerts Versus The SWR Guard

IcomRigControl has a second, separate safety feature called the **SWR guard** (in **Settings**, under Protection). It is important not to confuse the two.

> **A rule warns you; the SWR guard protects the radio.** — The **SWR guard** is a safety cutout: if SWR climbs dangerously high while you are transmitting, it instantly unkeys the radio and blocks transmit to protect the finals (the output transistors). An **alert rule** does not touch the radio at all — it only notifies you. Use the SWR guard to *protect* the radio, and an alert rule to *keep an eye* on anything you care about. They are independent; you can run both.


## Opening The Window

On the menu bar across the top of the dashboard, find the **TOOLS & SETUP** menu and click **Alerts**. A window titled **Alerts** opens. It has four parts, top to bottom: a short explanation, an **Add a rule** form, your list of rules, and an **Alerts fired this session** log that fills in as rules trigger. A green status line sits at the very bottom and reports what just happened.

![The Alerts window: the Add a rule form (Name box, the When metric and comparison drop-downs, threshold box, the On-screen / Phone / Voice notify toggles, Cooldown (s) box, Message box, and the Add rule and Add starter rules buttons), the scrolling rule list with each row's Enable/Disable and Delete buttons, and the Alerts fired this session log at the bottom.](images/8030-alerts_01.png)

The window is non-modal — leave it open beside the dashboard, or close it; your rules keep working either way.


## What A Rule Holds

The **Add a rule** form at the top of the window has one box or control for each part of a rule. Here is what each one means.

| Control | What it means |
| --- | --- |
| **Name** | A label you choose, shown in bold in the list. Leave it blank and IcomRigControl names the rule after the meter it watches (for example "SWR"). The box even hints "e.g. High SWR (optional — auto-named)". |
| **When** (first drop-down) | Which meter value to watch. The choices are listed in the next section. |
| **When** (second drop-down) | The comparison: **at or above  ≥** fires when the value rises to the threshold or higher; **at or below  ≤** fires when it falls to the threshold or lower. |
| **Threshold** (the box after the drop-downs) | The number the value is compared against — for example 2.0 for an SWR rule, or 11.0 for a low-supply-voltage rule (in volts). Type a plain number; the box shows a faint 2.0 as a hint. |
| **Notify** | How you want to be told, one or more of three toggles: **On-screen**, **Phone**, and **Voice**. Turn on any combination. |
| **Cooldown (s)** | The shortest time, in seconds, before the same rule can fire again. This stops a value hovering right at the limit from alerting over and over. The box hints 60; that is the default if you leave it blank or type something that is not a number. |
| **Message** | Optional free text shown and spoken when the rule fires. Leave it blank and IcomRigControl writes a plain-language line for you, such as "SWR at or above 2.0 — now 2.3". |


## The Meters You Can Watch

The first **When** drop-down lists the seven meter values a rule can watch. These are the same readings the dashboard meters show.

| Choice (as shown) | What it watches |
| --- | --- |
| **SWR** | Standing Wave Ratio — how well the antenna is matched. A rising SWR warns of an antenna or feedline problem. |
| **Signal (dBm)** | Received signal strength in decibels-milliwatts. Useful for catching a strong signal appearing on a quiet band. |
| **S-meter (S-units)** | Received signal strength on the traditional S-unit scale (S1 through S9 and beyond). |
| **Power (%)** | Transmit power output, as a percentage of full power. |
| **ALC** | Automatic Level Control — the radio's own drive-level reading on transmit. High ALC can mean you are overdriving. |
| **Supply voltage** | The radio's DC supply voltage. A sagging value warns of a weak battery or power supply. |
| **Current draw** | The current the radio is pulling, in amps. |


## How A Rule Fires

A rule fires **once** when the value first crosses into the alerting range — not continuously while it stays there. For example, an "SWR at or above 2.0" rule fires the instant SWR climbs past 2.0. It will not fire again until SWR has dropped back below 2.0 and then crossed up again (and never sooner than the cooldown allows). This is deliberate: you get told when something *changes*, without a storm of repeat alerts while the condition lingers.

Plainly: the rule arms itself when the value is on the safe side of the limit, fires when the value crosses to the other side, then re-arms once the value comes back. The **Cooldown (s)** value is a backstop on top of that — even after a cross-and-return, the same rule will not fire again until the cooldown seconds have passed.

> **Disabling a rule re-arms it.** — If you switch a rule off and back on, it starts fresh — it re-arms, so it will fire the next time the value crosses the limit even if the value was already over the limit when you re-enabled it.


## The Three Ways To Be Told

Each rule's **Notify** toggles decide how you hear about it. You can turn on any combination of the three.

- **On-screen** shows the alert on the main dashboard's status line with a bell. This needs nothing set up — it always works.
- **Phone** sends a push notification through **ntfy** (a free, no-signup push service). You must first turn on push in **Settings** and set your ntfy topic there, and install the ntfy app on your phone subscribed to that same topic. If push is off or no topic is set, a Phone alert simply does nothing — the on-screen and voice parts still work.
- **Voice** speaks the alert aloud. This uses the same **Voice** announcements feature as the rest of the app, so the Voice toggle (by the dashboard clock) must be on with its alerts option enabled, and your computer must have a working text-to-speech voice.

> **Phone and Voice need their features switched on elsewhere.** — A Phone alert needs **Settings** → push turned on with a topic. A Voice alert needs the **Voice** feature on. Without those, the matching notify choice silently does nothing — the rule still fires and still shows on-screen, but the phone stays quiet or the computer stays silent. Turn those features on first if you want those channels.


## Adding And Managing Rules

Fill in the form, then use the buttons underneath it.

| Button | What it does |
| --- | --- |
| **Add rule** | Creates a rule from what you typed. If the threshold box is blank or not a number, it reminds you instead and no rule is added. |
| **Add starter rules** | Adds two ready-made, editable rules (see the next section). It skips any whose name you already have. |

Each row in the rule list shows the rule's **Name** in bold and, underneath in blue, a plain-language summary of what it watches and how it notifies — for example "SWR ≥ 2 → on-screen + voice." A rule you have switched off also shows "(disabled)" in gray. Two buttons sit on the right of each row:

- **Disable** / **Enable** — switches the rule off or on without deleting it. The button reads **Disable** when the rule is on and **Enable** when it is off. A disabled rule never fires.
- **Delete** — removes the rule for good. There is no undo, but you can always add it again.

> **Changes save and apply instantly.** — Every add, delete, enable, or disable is saved automatically and pushed to the live watcher right away. You do not have to restart the app, and your rules are still there the next time you open it.


## Starter Rules

If you are not sure where to begin, click **Add starter rules**. IcomRigControl adds two sensible rules you can then edit freely:

| Rule | What it does |
| --- | --- |
| **High SWR** | Fires when SWR reaches 2.0 or higher. Notifies on-screen and by voice, with a 30-second cooldown. |
| **Low supply voltage** | Fires when the supply voltage falls to 11.0 volts or lower. Notifies on-screen and by phone, with a 120-second cooldown. |

> **These numbers are starting points, not rules of physics.** — The starter thresholds assume a nominal 12-volt station and a 2-to-1 SWR concern. They are operator *preferences*, not claims about your particular radio's limits. Edit them to taste — your setup may call for different numbers.


## The Fired-Alerts Log

Near the bottom of the window is a box labeled **Alerts fired this session**. Each time any rule fires, a line is added here, newest at the top, showing the local time and the alert text — for example "14:32:07  High SWR (2.3)." It is a running record of what has tripped while the app has been open, handy for spotting a meter that keeps flapping. The log holds the most recent couple of hundred entries and clears when you close and reopen the app.


## Honest Limitations

- Alert rules watch the radio's **meters**, which the app reads only a few times a second. A very brief spike between readings can be missed — this is a monitor, not a protection circuit. For transmit safety, rely on the SWR guard, which acts on the radio.
- Threshold values are your own preferences; the starter values assume a 12-volt station and a 2-to-1 SWR concern. Your radio and setup may call for different numbers.
- Meter *scaling* — the exact numbers behind SWR, ALC, dBm, and so on — depends on the radio. Alerts on "crosses a level" are reliable, but treat an exact ALC or dBm figure as approximate until you have confirmed it against your own hardware.
- Phone and voice alerts depend on features switched on elsewhere (push with a topic, and the Voice feature). Without them, that notify choice quietly does nothing.


## Troubleshooting

- **"A rule never fires."** The value may never actually cross the threshold, the rule may be disabled, or it may still be inside its cooldown. Check the live meter on the dashboard against your threshold, confirm the row does not say "(disabled)", and lower the **Cooldown (s)** value if you are testing.
- **"It says to enter a threshold number."** The **Threshold** box was blank or unreadable when you clicked **Add rule**. Type a plain number such as 2.0 or 11.0, then click **Add rule** again.
- **"On-screen alerts appear but my phone gets nothing."** Push is off, no ntfy topic is set, or the phone is not subscribed. In **Settings**, turn on push and set a topic; install the ntfy app and subscribe to that same topic.
- **"Nothing is spoken for a voice alert."** The **Voice** feature is off, or the computer has no text-to-speech voice. Turn on the **Voice** toggle by the dashboard clock, enable its alerts option, and confirm your operating system has a working voice.
- **"The same rule keeps alerting over and over."** The cooldown is very short and the value is flapping around the threshold. Raise the **Cooldown (s)** value for that rule, or move the threshold away from where the value normally sits.
- **"A rule fires but my radio does something unexpected."** That cannot be an alert rule — rules never touch the radio. Check the SWR guard (Settings → Protection), which does act on transmit.

The next chapter covers Backup and Restore — saving your settings and logs to a single file you can keep safe or move to another computer.


# 60. Backup and Restore

*Save your settings, logs, reference files, decoded text, and recordings into one ZIP file, and bring them all back later.*

> **In a nutshell** — Open the **Backup and Restore** window from the **Backup & Restore** item in the **TOOLS & SETUP** menu. To save a copy of everything, tick the parts you want in **What to include** and click **Create Backup…** — you get one **ZIP** file you can keep on a USB stick or in a cloud folder. To bring it back on a new computer or after a mishap, click **Restore from Backup…** and pick that file. By default a restore only fills in what's missing; turn on **Overwrite my current files** for a true put-it-back-exactly restore.


## What Backup And Restore Is For

Everything IcomRigControl remembers lives in one folder on your computer: your settings, your contact logs, the files you have imported, and your recordings. Hard drives fail, computers get replaced, and one wrong click can delete the wrong thing. This window makes a single **ZIP** file (a standard compressed archive, the same kind Windows, macOS, and Linux all open) that holds a copy of that folder, so you can put it somewhere safe and get it all back later.

It is the same "always have a backup plan" habit that good operators keep for their station, applied to the program itself. One file, saved somewhere other than your main computer, means a dead hard drive or a new PC never costs you your logbook.

> **It backs up your data, not the app.** — The backup holds your settings and files — it does not include IcomRigControl itself. On a new computer, install IcomRigControl first (see the Installation Guide), then restore your backup into it.


## Opening The Window

On the main dashboard, look at the menu bar across the top. In the **TOOLS & SETUP** menu, click **Backup & Restore** (it sits right next to **Settings**). A window titled **Backup and Restore** opens.

Across the window, from top to bottom, you will see: a **Data folder:** line showing where your data lives; a **What to include** box with five toggle buttons; a **Create a backup** box with the **Create Backup…** button; a **Restore from a backup** box with an **Overwrite my current files** toggle and the **Restore from Backup…** button; and a green status line at the very bottom that tells you what happened.

![The Backup and Restore window: the Data folder line at the top, the What to include box with the Settings, QSO logs + CSVs, Reference files, Decoded text, and Recorded audio (large) toggles, the Create Backup… button, the Overwrite my current files toggle with the Restore from Backup… button, and the green status line at the bottom.](images/8040-backup-restore_01.png)


## Where Your Data Lives

At the top of the window is a line that reads **Data folder:** followed by a path, for example `C:\Users\YourName\Documents\IcomRigControl`. That is the exact folder being backed up. You do not have to do anything with this path — it is shown only so you know precisely what is covered.

> **OneDrive is fine.** — On Windows this folder is often inside **OneDrive** (Microsoft's cloud storage) if you have OneDrive turned on. That is fine — the backup works exactly the same way. The path shown on the **Data folder:** line is the real location, wherever it is.


## Choosing What To Include

The **What to include** box has five toggle buttons. A button that is lit (highlighted blue) is included in the backup; click it once to turn it off, and click it again to turn it back on. The first four are on when you open the window; the last one, audio, is off. The same tick boxes are read again when you restore, so they control which parts come back as well.

| Button | What it holds | On by default? |
| --- | --- | --- |
| Settings | settings.json and secrets.json from the settings folder — every preference you have set (callsign, theme, ports, toggles) and your saved logins. | Yes |
| QSO logs + CSVs | The Logs folder: your contact logs in ADIF (Amateur Data Interchange Format, the standard ham-radio log file), your activity CSV (Comma-Separated Values) files, and any exports. This is the data that matters most. | Yes |
| Reference files | Files you have imported or downloaded: the contest list, the DXCC (DX Century Club) country file (cty.dat), the Super-Check-Partial master call-sign list (MASTER.SCP), and cached satellite orbit data (TLE, Two-Line Element sets). | Yes |
| Decoded text | The Decoded folder: the CW, RTTY, and PSK text you saved from the decode windows. | Yes |
| Recorded audio (large) | The Band DVR recordings and per-QSO audio clips. These can be very large (hours of audio), which is why this one is off unless you ask for it. | No |

For an everyday "keep my station safe" backup, leave the four defaults on and audio off — that captures everything that is hard to replace in a small, quick file. If you are moving to a brand-new computer and want absolutely everything, including your recordings, turn **Recorded audio (large)** on too.

> **Audio is off on purpose because it is big.** — Turning on **Recorded audio (large)** can make the backup file hundreds of megabytes or more, and it takes much longer to write. That is expected — it is a lot of audio. Leave it off for a fast everyday backup; turn it on only when you specifically want your recordings included.


## Keeping Your Backup Private

The window shows a short reminder in amber text under the toggles, and it is worth taking seriously.

> **A Settings backup can contain saved passwords.** — If **Settings** is included, the backup holds your settings.json and secrets.json exactly as they are stored on your PC — and secrets.json holds saved logins such as your QRZ or HamQTH password and the remote-access token. That is perfectly fine for a backup you keep on your own USB stick or drive. But treat the ZIP file as sensitive: do not post a Settings backup on a forum, and do not email it to a stranger. If you need to share a backup, turn **Settings** off first so only your logs and files go along.


## Making A Backup, Step By Step

1. Click **Backup & Restore** in the **TOOLS & SETUP** menu. The window opens.
2. In **What to include**, leave the four defaults on (or turn **Recorded audio (large)** on too if you want your recordings).
3. Click **Create Backup…**. A standard "Save backup as" window appears, with a file name already filled in like `IcomRigControl-backup-20261205-143000.ircbackup.zip`. The numbers are the date and time, so every backup gets its own unique name.
4. Choose where to save it. A USB (Universal Serial Bus) flash drive, an external drive, or a cloud-synced folder (OneDrive, iCloud Drive, Dropbox) is ideal — the whole point of a backup is that it survives if your computer does not. Click **Save**.
5. The status line at the bottom turns green and reads something like **Backup complete: 37 file(s), 2.4 MB.** You are done — you now have one file you can copy anywhere.

> **The file is an ordinary ZIP.** — The backup is a normal ZIP archive. You can double-click it to peek inside if you are curious, but you never need to — restoring is always done from this same **Backup and Restore** window, not by unzipping it by hand.


## Restoring From A Backup, Step By Step

1. Open **Backup & Restore**.
2. In **What to include**, tick the parts you want back. For a full restore, leave on everything you need. You can restore just your logs, for example, by turning everything else off.
3. Decide about **Overwrite my current files** (the toggle in the **Restore from a backup** box) — see the next section for what it does.
4. Click **Restore from Backup…**. A "Choose a backup to restore" window appears, already filtered to show IcomRigControl backups. Pick your `.ircbackup.zip` file and open it.
5. The status line reports what happened, for example **Restore complete: 37 file(s), 2.4 MB.  Some changes take effect after you restart IcomRigControl.**
6. Close and reopen IcomRigControl. Settings and some reference files are read when the program starts, so a restart makes everything take hold cleanly.

> **Close the program on the machine you are restoring to.** — If IcomRigControl is running while you restore, it can overwrite a just-restored file the next time it saves. Close and reopen it after restoring so the restored files are the ones that stick.


## Safe Merge Versus Overwrite

The **Overwrite my current files** toggle decides what happens when the backup contains a file you already have. It is off by default, which is the safe choice.

| Overwrite setting | What happens | When to use it |
| --- | --- | --- |
| Off (the safe default) | Your current files are kept. Only files that are missing are filled in from the backup. Nothing you have now is changed. | Recovering something you lost without disturbing anything else. |
| On | Files in the backup replace the matching ones you have now — a true put-it-back-exactly restore. | Setting up a new computer, or deliberately rolling everything back to the way it was. |

When Overwrite is off and the backup holds a file you already have, the status line notes it kept your existing copy (for example, **Kept your existing file (not overwritten)**). That is the safe merge working exactly as intended, not an error.


## Honest Limitations

- **It backs up data, not the program.** Install IcomRigControl first on a new PC, then restore.
- **Audio backups are big.** Including **Recorded audio (large)** can make the file hundreds of megabytes and slow to write.
- **A restart is needed for settings.** Settings and cached reference files load at startup, so restored settings appear after you restart, not instantly.
- **Problems come back as notes, not crashes.** If the program hits a file it cannot read or an entry it does not recognize, it skips just that item and lists it in the status line's **Notes** — the backup or restore still finishes. It is built to keep going rather than fail.

> **It protects you from unsafe backups too.** — If a backup file contains an entry that tries to write somewhere outside your data folder, IcomRigControl refuses it on purpose and notes **Skipped an unsafe path in the backup**. Your real files are left untouched. This matters only if you ever open a backup that did not come from IcomRigControl — the ones you make yourself are always safe.


## Troubleshooting

- **"That file is not a valid IcomRigControl backup."** You picked a file that is not a backup ZIP, or the file is damaged. Choose the `.ircbackup.zip` file you created earlier with **Create Backup…**.
- **"The backup is huge / takes a long time."** You have **Recorded audio (large)** turned on. Turn it off for a quick everyday backup; leave it on only when you specifically want your recordings included.
- **"The status says it kept my existing file."** That is the safe merge working as intended — **Overwrite my current files** was off, so your current file was left alone. Turn **Overwrite my current files** on and restore again if you want the backup's version to replace it.
- **"Restored settings didn't change anything."** Close and reopen IcomRigControl — settings are read at startup, so they take effect after a restart, not instantly.
- **"It says it skipped an unsafe path."** The backup contained an entry that tried to write outside your data folder, and IcomRigControl refused it on purpose. Your real files are untouched. Use a backup you made yourself.
- **"I want my backups somewhere automatic."** Save them into a cloud-synced folder (OneDrive, iCloud Drive, Dropbox). Each backup has a date-and-time name, so new ones sit alongside old ones rather than replacing them.
- **"The buttons are grayed out."** A backup or restore is already running (the status line shows a "…" message). Wait for it to finish; the buttons come back when it is done.

The next chapter covers the Voice Keyer — recording spoken messages and sending them with one click — after which the reference chapters begin.


# 61. The Voice Keyer

*Record spoken messages once — your CQ call, a contest exchange, a quick 73 — and send any of them with a single click.*

> **In a nutshell** — Open the **Voice Keyer**, pick your **microphone** at the top, click **Record** on a message (for example **CQ**), speak into the microphone, and click **Stop**. From then on, one click of **Send** transmits that recording through the radio — great for calling CQ over and over in a contest without wearing out your voice. Set the radio to a voice mode (**USB**, **LSB**, or **FM**) first. Sending always respects **Receive-Only** and the **SWR** guard, and the radio is never left keyed.


## What the Voice Keyer Is

A **voice keyer** plays a pre-recorded spoken message over the air for you, so you don't have to say the same thing again and again. It is the voice equivalent of the CW keyer's text memories. You record each message once in your own voice — 'CQ contest, CQ contest, this is …' — and afterward a single click sends it, keying the radio, playing the recording into its transmit audio, and unkeying when it's done.

This is handy for contesting and calling CQ (where you repeat the same call for hours), for a standard station announcement, or for a net where you give the same instructions each round. It saves your voice and keeps every call sounding exactly the same.

Your radio also has a few of its own built-in voice memories, which the **Keyer** window can trigger (see that chapter). The Voice Keyer here is different and complements them: it stores the recordings as ordinary sound files on your computer, so you can keep **as many messages as you like** — there is no small fixed number of slots — and the recordings travel with your computer, not the radio.


## Opening the Voice Keyer

On the dashboard, find the **DECODE & KEYER** menu and click **Voice Keyer**. A window titled **Voice Keyer** opens. It stays open alongside the dashboard, so you can watch your meters, the transmit indicator, and the waterfall while you send.

![The Voice Keyer window: the microphone picker at the top, the 'New message name' box with its Add message button, and the list of messages — each with its name, a recorded/not-recorded note, and Record, Send, and Delete buttons](images/8050-voice-keyer_01.png)


## Set the Radio First

The voice keyer sends your recording the same way your microphone does — as transmit audio — so the radio has to be ready for voice:

- Put the radio in a **voice mode**: **USB** (upper sideband) or **LSB** (lower sideband) on the HF bands, or **FM** on a repeater or simplex channel.
- Make sure the computer's transmit audio actually reaches the radio (the same USB sound-card connection the other digital modes use). If RTTY or the other in-app modes transmit for you, the voice keyer will too.
- Tune to a clear frequency and be ready — pressing **Send** transmits immediately.

> **Receive-Only and the SWR guard always win.** — Every Send goes through the same safe-transmit path as the rest of the program. If **Receive-Only (TX-Inhibit)** is on, nothing is transmitted and the status line tells you so. If the **SWR** (Standing Wave Ratio — a measure of how well your antenna is matched) guard trips during a send, the radio is unkeyed to protect it. And the transmitter is **always** released when the message finishes, so the voice keyer can never leave you stuck transmitting.


## A Tour of the Window

The window has three parts, top to bottom. Here is what each control does:

| Control | What it does |
| --- | --- |
| **Microphone (record from)** | The input device your messages are recorded from. Pick your headset or desk microphone here. Leave it on the first/blank entry to use the computer's default input. |
| **New message name** box | Type a name for a new message (for example `CQ Contest` or `QRZ`) before clicking Add message. |
| **Add message** | Creates a new, empty message with the name you typed. It starts out with no recording. |
| Message **name** | The friendly name of each saved message, shown in bold. |
| **(not recorded)** / **✓ recorded** | Tells you whether that message has a recording yet. You can't Send one that hasn't been recorded. |
| **Record** / **Stop ●** | Starts recording that message from your microphone; the button changes to **Stop ●** while recording. Click it again to finish. |
| **Send** | Transmits that message's recording. Greyed out until the message has been recorded. |
| **Delete** | Removes the message from the list. The sound file on disk is left in place. |


## Recording a Message

Recording captures your voice from the microphone you picked and saves it as the message. Here is the whole process:

1. At the top, choose your **Microphone** from the list. If you only have one microphone, the default is fine.
2. Find the message you want to record (or add a new one — see below) and click its **Record** button. The button changes to **Stop ●** and the status line says it's recording.
3. **Speak your message** clearly into the microphone — for example, 'CQ contest, CQ contest, this is Kilo Echo Four Charlie Oscar November.'
4. Click **Stop ●** when you're done. The row now shows **✓ recorded**, and **Send** becomes available.
5. Click **Send** to hear it go out (into a dummy load for a test, if you prefer) and confirm it sounds right. Re-record anytime by clicking **Record** again — the new take replaces the old one.

> **One recording at a time.** — You can only record one message at a time. If you click **Record** on a second message while another is still recording, the first one is stopped and saved automatically before the new one starts. Each recording is saved as a sound file the moment you click **Stop**.


## The Starter Messages

The first time you open the Voice Keyer it sets up four empty messages to get you going. They have no recordings yet — record each one in your own voice. Suggested uses:

| Message | What to record in it |
| --- | --- |
| **CQ** | Your general call, e.g. 'CQ CQ CQ, this is <your call>, calling and standing by.' (**CQ** is the long-standing on-air invitation meaning 'calling any station.') |
| **My Call** | Just your callsign, phonetically, for quickly identifying or answering. |
| **Exchange** | Your contest exchange — the standard information you pass in a contest, such as a signal report and your state or section. |
| **73** | A friendly sign-off. ('**73**' is amateur shorthand for 'best regards.') |

You are free to rename these, delete the ones you don't want, and add your own — they are only a starting point.


## Adding and Deleting Messages

To add a message: type a name in the **New message name** box and click **Add message**. The new message appears at the bottom of the list with no recording; click its **Record** button to record it. Names must be unique — if you reuse a name, the status line tells you.

To delete a message: click its **Delete** button. It is removed from the list right away. The sound file it used is left on your computer (in the folder described below), so if you delete a message by mistake you haven't lost the recording — you can add a message with the same name again to re-use the file, or simply re-record.


## Sending a Message (Transmitting)

Sending is the whole point: it keys the radio's **push-to-talk (PTT)**, plays the recording into the transmit audio, and releases PTT at the end — all automatically.

1. Make sure the radio is on a clear frequency and in a voice mode (USB/LSB/FM).
2. Click **Send** on the message you want. The status line shows 'Transmitting …' and the dashboard's transmit indicator lights while it plays.
3. When the recording finishes, the radio unkeys on its own and the status line shows 'Sent.'

> **What the status line tells you.** — After a Send, the status line reports exactly what happened: **Sent** (it went out), **Busy transmitting** (another send was still in progress — wait a moment and try again), **Receive-Only (TX-Inhibit) is on** (nothing was transmitted — turn Receive-Only off on the dashboard first), or that the message **has no recording yet** (record it first). You never have to wonder whether it keyed.


## Setting the Transmit Level (Drive)

The voice keyer plays into the radio at the same calibrated transmit-audio level as the other in-app modes, controlled by the shared transmit **drive** setting. If you have run **Calibrate Drive (ALC)** for digital modes (see the control panel and the digital-mode chapters), the voice keyer uses that same level, so your audio drives the radio cleanly without overdriving it. **ALC** (Automatic Level Control) is the radio's own meter that shows when you are feeding it too much audio; a clean level keeps your signal from splattering onto neighboring frequencies.

If your recorded voice sounds too quiet or too loud on the air, adjust your operating-system microphone level when recording, and/or re-run the drive calibration — the same level applies to voice and to the digital modes.


## Where Your Recordings Are Stored

Each message's recording is an ordinary **WAV** sound file saved on your own computer, under your **Documents** folder in **Documents\IcomRigControl\VoiceKeyer**. Backing up that folder (along with the rest of your Documents\IcomRigControl folder) backs up your voice messages too. Because they are standard sound files, you can also listen to them in any media player, or copy them to another computer.


## Troubleshooting

- **"Send is greyed out."** That message hasn't been recorded yet. Click its **Record** button, speak, then **Stop** — the row will show **✓ recorded** and Send will light up.
- **"Nothing was recorded."** The wrong microphone may be selected, or it may be muted in Windows/macOS. Pick the correct device in the **Microphone** box at the top, check your system's input level, and try again.
- **"It says Receive-Only (TX-Inhibit) is on."** The dashboard's master Receive-Only guard is on, which blocks all transmitting. Turn it off on the dashboard (the red banner), then Send again.
- **"It says Busy transmitting."** Another transmission — a beacon, another mode, or a previous Send — is still going. Wait a moment and click Send again.
- **"My voice is too quiet / too loud on the air."** Adjust your microphone level in your operating system when recording, and/or run **Calibrate Drive (ALC)** so the transmit level is set cleanly. The same drive level is shared with the digital modes.
- **"I deleted a message by mistake."** The recording file is still in Documents\IcomRigControl\VoiceKeyer. Add a message with the same name again to reuse it, or just re-record.
- **"The radio keyed but no audio went out."** Make sure the computer's transmit audio reaches the radio (the same USB sound-card path the other modes use) and that the radio is in a voice mode. If RTTY/PSK transmit works, voice will too.

The next chapter covers the FT8 Traffic monitor — a live view of what WSJT-X is hearing on the band.


# 62. The FT8 Traffic Monitor

*See the live FT8 decodes from WSJT-X right inside IcomRigControl — who is calling CQ, their grid and country, the real frequency, and how strong they are.*

> **In a nutshell** — Run **WSJT-X** alongside IcomRigControl and turn on its UDP reporting (**Settings → Reporting → Accept UDP requests**, server port **2237**). Then open **FT8 Traffic** from the **DX & PROPAGATION** menu and click **Start**. Every signal WSJT-X decodes appears here as it happens — stations calling **CQ** are highlighted in gold. This is a view-only monitor: it listens to WSJT-X and never transmits or touches your radio.


## What the FT8 Traffic Monitor Is

**FT8** (named for its designer Joe Taylor, call sign **K1JT**, and its **8**-tone signaling) is today's most popular weak-signal digital mode — short, automatic 15-second exchanges that get through when nothing else will. The program almost everyone uses to operate it is **WSJT-X**, a separate free application. The **FT8 Traffic monitor** shows you, live and inside IcomRigControl, every signal WSJT-X is decoding: a running list of who is on the air, where they are, and how strong they are.

It works by listening to the information WSJT-X already broadcasts over your computer's network. WSJT-X can send a small message to other programs each time it decodes a signal and each time its frequency or mode changes. IcomRigControl simply receives those messages and turns them into an easy-to-read table. This is the same mechanism WSJT-X uses to feed loggers and other companion tools — you are just pointing one more listener at it.

Because it only listens, the FT8 Traffic monitor is completely **receive-only**. It opens a network port and reads; it never sends anything back to WSJT-X, never transmits, and never changes your radio. You can leave it open with no risk to your station.


## What You Need in WSJT-X First

The monitor shows nothing until WSJT-X is actually broadcasting its decodes. You turn that on once inside WSJT-X:

1. In WSJT-X, open **File → Settings** (on some versions, **Preferences**) and click the **Reporting** tab.
2. In the **UDP Server** section, tick **Accept UDP requests**.
3. Note the **UDP Server port number** — it is **2237** by default. Leave it at 2237 unless you have a reason to change it; whatever it says here is the number you will enter in IcomRigControl.
4. Leave the **UDP Server** address on its normal setting. The default sends to your own computer (**localhost**), which is exactly what you want when WSJT-X and IcomRigControl are on the same machine.
5. Click **OK** to save. WSJT-X will now broadcast each decode.

> **WSJT-X keeps control of the radio.** — This feature does not connect IcomRigControl to your radio's data at the same time as WSJT-X. WSJT-X stays in charge of tuning and decoding; IcomRigControl just watches what WSJT-X reports. If you want IcomRigControl (or another logger) to share the radio's **CAT** control with WSJT-X at the same time, that is the separate job of the **Rig Server** and **Companion Programs** features (see those chapters).


## Opening the FT8 Traffic Monitor

On the dashboard, open the **DX & PROPAGATION** menu and click **FT8 Traffic**. A window titled **FT8 Traffic** opens. It stays open beside the dashboard, so you can watch your own meters and waterfall while the list fills in.

![The FT8 Traffic window: the UDP port box, the optional multicast box, Start/Stop/Clear buttons and the ★ CQ-only toggle across the top; a blue context line showing WSJT-X's frequency and mode; and the decode table below with a highlighted CQ row](images/8060-ft8-traffic_01.png)


## A Tour of the Window

The window has a row of controls at the top, a context line, the decode list, and a status line at the bottom. Here is every control:

| Control | What it does |
| --- | --- |
| **UDP port** | The port number to listen on. Set this to the **UDP Server port** you saw in WSJT-X (default **2237**). You can only change it while the monitor is stopped. |
| **Multicast (optional)** | Leave this **blank** for a normal setup. Fill it in only if you have deliberately set WSJT-X to send to a multicast group address (something starting 224 through 239); then type that same address here. |
| **Start** | Begins listening. The button greys out once it is running. |
| **Stop** | Stops listening and releases the port. |
| **Clear** | Empties the list. (It does not stop the monitor — new decodes keep arriving.) |
| **★ CQ only** | A filter: when on, the list shows only stations calling CQ. See below. |
| **★ N CQ** | A running count of how many CQ calls have been heard this session. |
| **Context line** (blue) | Shows what WSJT-X last reported about itself: its dial **frequency**, its **mode** (for example FT8), and whether it is decoding or transmitting right now. |
| **Status line** (green) | Plain-language messages: whether it is listening, on which port, or why it could not start. |


## Starting and Stopping

1. Confirm the **UDP port** matches WSJT-X's UDP Server port (2237 unless you changed it).
2. Click **Start**. The status line should say it is listening on that port.
3. Watch the list fill in as WSJT-X decodes each 15-second period. The blue context line updates to show WSJT-X's frequency and mode.
4. Click **Stop** when you are done, or just close the window — closing it releases the port automatically.

> **Only one program can hold the port.** — A single network port can be opened by one program at a time. If another listener on your computer (for example a logging program, or a second copy of this window) is already using port 2237, Start will report that it could not open the port. Close the other listener, or — better — set WSJT-X to a multicast address so several programs can share the feed, and enter that address in the **Multicast** box here.


## Reading the Decode List

Each row is one decoded signal, newest at the top. The columns are:

| Column | What it means |
| --- | --- |
| **UTC** | The time of the decode, in **Coordinated Universal Time (UTC)** — the worldwide standard clock hams log in — as reported by WSJT-X. |
| **dB** | The signal-to-noise report in **decibels (dB)**: how far the signal stands above the background noise. FT8 routinely decodes well below zero; -10 is a solid signal and -20 is still perfectly readable. |
| **Frequency** | The real on-the-air frequency of the signal, in megahertz, worked out from WSJT-X's dial frequency plus where the signal sits in the audio. See the note below. |
| **Call** | The station of interest on that line — the caller for a CQ, or the sender for a reply. A gold **★** marks a station calling CQ. |
| **Grid** | The station's **Maidenhead grid locator** when the message carries one — a short code such as FN42 that pinpoints their location on the globe to about 70 by 100 miles. |
| **Entity** | The **DXCC** country or territory the call belongs to. **DXCC** is the ARRL's **DX Century Club** list of the world's ~340 recognized entities — the standard way hams count countries worked. Shown as a best guess from the callsign's prefix. |
| **Message** | The exact text WSJT-X decoded, such as `CQ K1ABC FN42` or `K1ABC W9XYZ -11`. |

The **★** and the gold row color both mean the same thing: that station is calling **CQ** — the long-standing on-air invitation meaning 'calling any station, come back to me.' Those are the stations you can answer, so they are made easy to spot at a glance.

> **How the callsign and grid are picked out.** — WSJT-X does the hard part — it decodes the raw signal into text. IcomRigControl then reads that short text to pull out the callsign, grid, and report. FT8 messages are terse and sometimes ambiguous, so the grid or country is a best effort; when a line does not fit a standard FT8 message form, the Call may be blank. The **Message** column always shows the real decoded text, so you can read it yourself.


## The CQ-only Filter

In a busy band opening the list scrolls quickly, and most lines are two stations already in contact with each other. The **★ CQ only** toggle hides those and shows only stations calling CQ — the ones available to work. Turn it on to see your opportunities at a glance; turn it off to see all traffic again. The **★ N CQ** number keeps counting every CQ heard regardless of the filter, so you get a feel for how active the band is.


## Looking a Station Up on QRZ

Every row with a callsign has a **QRZ** button on the right. Click it to open that station's page on **QRZ.com** — the most widely used online callsign directory — in your web browser. It is a quick way to see the operator's name, location, and QSL (confirmation) preferences before or after you work them. This is a lookup, not a map: FT8 stations report a grid, not a live position, so there is no map pin the way the APRS windows have.

> **Pairs well with the DX Cluster and Awards windows.** — Keep the **DX Cluster** open to see spots others are posting, the **Awards** window to know which countries and states you still need, and this monitor to see what FT8 is actually hearing on your band right now. Together they tell you both what is possible and what is worth chasing.


## A Note on Frequencies

FT8 works differently from voice: in WSJT-X your radio's dial stays parked on a fixed **dial frequency** (for example 14.074 MHz on 20 meters), and every station lives at a different **audio** pitch within a 3-kHz slice above that. The **Frequency** column adds the two together to show each station's true **radio-frequency (RF)** spot on the band. So you will see a cluster of frequencies a couple of kilohertz apart even though your radio has not moved. This is normal and is why the monitor does not offer a 'tune to this station' button — in FT8 you answer a station by clicking it in WSJT-X, not by moving the dial.


## Troubleshooting

- **"Nothing appears in the list."** The most common cause is that WSJT-X is not broadcasting. In WSJT-X, open **Settings → Reporting** and make sure **Accept UDP requests** is ticked and the **UDP Server port** matches the **UDP port** here (both 2237 by default). Then make sure WSJT-X is actually decoding (you see new lines in its own Band Activity window).
- **"It says it could not open the port."** Another program is already listening on that port — often a logger (such as the one built into WSJT-X's companion tools) or a second copy of this window. Close the other listener, or set WSJT-X to a multicast address and enter that address in the **Multicast** box so several programs can share the feed.
- **"The port box is greyed out."** You can only change the port while the monitor is **stopped**. Click **Stop**, change the number, then **Start** again.
- **"The frequency column shows a dash."** No **Status** message has arrived from WSJT-X yet, so the dial frequency isn't known. It fills in as soon as WSJT-X reports its frequency (which it does on start-up and whenever you change bands). Until then the decode's audio offset alone can't be turned into a real frequency.
- **"Some rows have no callsign."** That line wasn't a standard FT8 message form (for example a free-text message or a contest exchange the parser doesn't recognize). The full decoded text is still shown in the **Message** column.
- **"The country (Entity) looks wrong."** The entity is guessed from the callsign prefix and isn't perfect for portable or unusual calls. Use the **QRZ** button for the authoritative location.
- **"WSJT-X and IcomRigControl are on different computers."** Point WSJT-X's **UDP Server** at the other computer's network address (or use a multicast group), and make sure your firewall allows that UDP port. On the same computer, the default localhost setting just works.

The next chapter covers the Band Map — the DX spots laid out by frequency around your dial.


# 63. The Band Map

*See the DX spots laid out by frequency around your dial — who is where on the band right now — and click any of them to jump straight there.*

> **In a nutshell** — Open the **Band Map** from the **DX & PROPAGATION** menu and click **Connect** (it reuses the same cluster login you set in the DX Cluster window). Stations spotted on your band appear in a list ordered by **frequency** — lowest at the top — with your dial marked and the nearest spot highlighted in green. Click **Tune** on any line to jump the radio there. Leave **Follow radio** on and the map always shows whatever band you're tuned to.


## What the Band Map Is

A **band map** is a picture of the band organized by **frequency**: it shows every station that has been spotted, stacked from the low edge of the band at the top to the high edge at the bottom, with your own dial frequency marked among them. At a glance you can see who is calling just above you, who is just below, and where the band is busy or quiet — then click a station to tune straight to it.

The spots come from a **DX cluster** — a shared internet service where operators (and automated receivers) post the stations they hear, each with a frequency and callsign. IcomRigControl connects to the cluster, collects those posts, and arranges them by frequency for the band you're on. A **DX** spot is simply a report that 'this station was heard on this frequency just now.'

The Band Map is a receive-and-tune tool: it reads spots and, when you click one, it tunes your radio. It never transmits on its own.


## How It Differs from the DX Cluster List

The **DX Cluster** window (its own chapter) and the Band Map use the same spots but show them differently, and they are good for different things:

|  | DX Cluster window | Band Map |
| --- | --- | --- |
| Order | Newest spot first (by time) | By frequency, low to high |
| Best for | Seeing what was just posted | Seeing who is where on the band |
| Your dial | Not shown | Marked, with the nearest spot highlighted |
| Bands | All bands mixed together | One band at a time (usually your current one) |
| Spot age | Kept until you clear it | Fades out after about 30 minutes |

You can run both at once — the Band Map makes its own cluster connection — but most of the time the Band Map alone is the quicker way to find a station to work on the band you're on.


## Opening the Band Map

On the dashboard, open the **DX & PROPAGATION** menu and click **Band Map**. A window titled **Band Map** opens and stays open beside the dashboard, so your meters and waterfall remain in view.

![The Band Map window: the cluster Host/Port/Login row with Connect, Disconnect and Clear across the top; a 'Follow radio' toggle, a Band picker and the gold VFO readout on the next line; and the frequency-ordered spot list below, with one row highlighted green as the nearest to the dial](images/8070-bandmap_01.png)


## Connecting to a Cluster

The Band Map shares the **same cluster login you already set** in the DX Cluster window, so the **Host**, **Port**, and **Login call** boxes are pre-filled. If you've never used the DX Cluster window, fill them in here — the values are saved and shared between the two windows.

1. Check the **Host** (for example `dxc.nc7j.com`) and **Port** (a typical cluster uses 23 or 7373). If you need a cluster to try, the DX Cluster window has a ready-made list you can pick from; whatever you choose there appears here.
2. Put your **Login call** — your own callsign — in the last box. Clusters require it to let you in.
3. Click **Connect**. The status line at the bottom reports the connection and login. Spots begin arriving within a few seconds on an active band.
4. Click **Disconnect** when you're done, or just close the window — closing it drops the connection automatically.

> **Where the spots come from matters.** — An ordinary DX cluster carries spots that people type in by hand. A **Reverse Beacon Network (RBN)** node, by contrast, is fed by automatic receivers that report every CW, RTTY, or FT8 signal they decode — so an RBN node fills the map far more densely and is excellent for seeing real-time activity. You pick which to use by the Host/Port; the ready-made list in the DX Cluster window includes both kinds.


## A Tour of the Window

From top to bottom, the controls are:

| Control | What it does |
| --- | --- |
| **Host** / **Port** / **Login call** | The DX cluster to connect to and the callsign you log in with. Shared with the DX Cluster window and saved for next time. |
| **Connect** / **Disconnect** | Open or close the connection to the cluster. |
| **Clear** | Empties the map. (New spots keep arriving while connected.) |
| **Follow radio** | When on (the default), the map automatically shows whichever band your radio is tuned to. Turn it off to pin the map to one band of your choosing. |
| **Band** | Picks which band to show. Enabled only when Follow radio is off. |
| **VFO** readout (gold) | Your radio's current dial frequency and band — the reference the map is built around. (**VFO** stands for Variable Frequency Oscillator, radio shorthand for 'the frequency the radio is tuned to.') |
| Spot list | The band map itself — one row per spotted station, ordered by frequency. |
| Status line (green) | Plain-language messages about the connection. |


## Following the Radio, or Picking a Band

With **Follow radio** on, you never have to think about which band to show — tune the radio and the map follows, instantly switching to the new band's spots. This is the normal way to use it: the map always reflects where you're operating.

Turn **Follow radio** off when you want to study a different band than the one you're on — for example, to see whether 15 meters is open while you listen on 20. The **Band** picker then lets you choose any band from 160 meters up to 70 centimeters, and the map stays on your choice until you change it or turn Follow radio back on.


## Reading the Map

Each row is one spotted station. The columns are:

| Column | What it means |
| --- | --- |
| **kHz** | The station's frequency in kilohertz. Rows are sorted by this, lowest at the top. |
| **Δ kHz** | How far the station is from your dial, with a sign: **+** means above your frequency, **-** means below. (The Greek letter **Δ**, delta, is math shorthand for 'the difference.') A spot at +3.5 is 3.5 kHz above where you're tuned. |
| **DX** | The spotted station's callsign. A gold **★** in front marks a **new one** — a DXCC country you haven't worked yet (see below). |
| **Comment** | Whatever the spotter typed — often the mode, a signal note, or a special-event name. |
| **Spotter** | The callsign of whoever posted the spot (or the automatic node that heard it). |
| **Tune** button | Jumps the radio to that station's frequency. See the next section. |

The row shaded **green** is the spot closest to your current dial frequency — 'where you are' on the map. As you tune, the green highlight moves to follow you, so you can always see which spot you're nearest and what's just above and below it.

> **The ★ means a country you still need.** — A gold **★** marks a spot whose **DXCC** entity isn't in your log yet. **DXCC** is the ARRL's **DX Century Club** — the standard list of the world's ~340 countries and territories that hams try to work them all. The Band Map checks each spot's country against this program's own QSO log; if you've never logged that country, it flags the spot as a 'new one' worth chasing. (The check uses this app's log; the DX Cluster window can additionally check your Ham Radio Deluxe history.)


## Tuning to a Spot

To work a station on the map, click the **Tune** button on its row. The radio immediately moves to that frequency (this is called a **QSY**, the old telegraph shorthand for 'change frequency'), and the status line confirms the station and frequency. The green 'nearest' highlight jumps to that row because your dial is now right on it.

> **Tuning doesn't change your mode.** — The Tune button sets the **frequency** only; it does not switch the radio's mode. If the spot is a CW or digital signal and you're in a voice mode (or the reverse), set the correct mode on the dashboard or the front panel after tuning. Tuning never transmits — it only changes where the radio is listening.


## How Spots Age Out

A band map is only useful if it shows who is on the band **now**, so spots don't pile up forever. About every half minute the Band Map drops any spot older than roughly **30 minutes**, so stale reports quietly disappear and the map keeps reflecting current activity. If the same station is spotted again — including at a new frequency because they moved — the map updates that station's single row rather than adding a duplicate, so each callsign appears once, at its latest reported frequency. The **N on band** count at the bottom tells you how many stations are currently on the map for the shown band.


## Troubleshooting

- **"No spots appear."** First make sure you clicked **Connect** and the status line shows you're connected and logged in. Then check that spots are actually being posted for your band — a quiet band (or the dead of night on the high bands) simply has few spots. Switch **Follow radio** off and pick a busy band like 20 meters to confirm the connection is working.
- **"It won't connect."** Check the **Host** and **Port** are right (try a different cluster from the DX Cluster window's list) and that your **Login call** is filled in. A firewall or network that blocks the cluster's port will also stop the connection; the status line shows the error.
- **"The map is empty even though I'm connected."** You may be on a band with no current spots, or Follow radio has put you on a band (or a frequency the app reads as an unknown band) with nothing posted. Turn Follow radio off and choose 20 or 40 meters to see activity.
- **"A station is shown at the wrong frequency."** The map shows the most recent spot for each callsign. If a station moved and someone re-spotted them, the row updates to the new frequency; until that happens it shows the last known one. Clusters also occasionally carry a mistyped spot — the Comment and Spotter columns help you judge.
- **"The green highlight isn't on the station I'm hearing."** The green row is the spot nearest your **dial** frequency, which isn't always the station you're listening to (especially with several signals close together). Use the **Δ kHz** column to see exactly how far each spot is from your dial.
- **"Tune moved the frequency but I hear nothing."** The mode may be wrong for that signal — Tune changes frequency only. Set the correct mode (CW, USB/LSB, or a digital mode) and check your filter width.

The next chapter covers ICS Forms — turning your contact log into the standard emergency-communications paperwork (ICS 309, ICS 214, and ICS 213).


# 64. ICS Forms (Emergency-Communications Paperwork)

*Turn your contact log into the standard incident forms — the ICS 309 Communications Log and the ICS 214 Activity Log — and compose an ICS 213 General Message, then save each as a text file or spreadsheet to print or hand in.*

> **In a nutshell** — Open **ICS Forms (EMCOMM)** from the **LOGGING** menu. Pick a form at the top: the **ICS 309** communications log or the **ICS 214** activity log (both built automatically from your contacts), or the **ICS 213** general message (which you type out). Fill in the incident details on the left, watch the **Preview** on the right, then click **Save as Text…** or **Save as CSV…** to write a file you can print or hand to a served agency. Everything is yours to fill in — the app never invents an incident name or a time.


## What the ICS Forms Window Is

When you operate during a drill, a public-service event, or a real emergency, the agency you are helping usually wants your radio traffic written up on a standard form. These are **Incident Command System (ICS)** forms — the Incident Command System is the common management structure that fire, police, and emergency-management agencies across the United States use to run any incident, large or small. The **ICS Forms** window takes the contacts already sitting in this program's own log and lays them out on the two forms radio operators are asked for most — and it also lets you write up a single message on a third form.

This is part of **emergency communications (EMCOMM)** — the volunteer radio work that groups like the **Amateur Radio Emergency Service (ARES)** and the **Radio Amateur Civil Emergency Service (RACES)** provide when normal communications fail. EMCOMM has its own paperwork conventions, and these three forms are the backbone of it.

The window does not talk to the radio and never transmits. It reads your log, arranges it, and writes a file. That is all — so it is completely safe to open at any time, even mid-contact.

> **It builds on your log — the backup of record.** — The ICS 309 and ICS 214 are built from this program's own **QSO** log (a QSO is a two-way radio contact; the term is old telegraph shorthand). Because this program always keeps its own local log no matter what other software is running, your forms are complete even if an external logger was closed or crashed. Log your contacts in the **QSO Logger** (or import an ADIF file into it), and they appear here.


## A Word About the Three Forms

The three forms do different jobs, and it helps to know which is which before you pick one:

| Form | What it is | Where it comes from |
| --- | --- | --- |
| **ICS 309** | A Communications Log: one line for every radio contact — when, from whom, to whom, and the subject. | An amateur-radio / ARES / RACES form, built from your contacts automatically. |
| **ICS 214** | An Activity Log: one line for every notable activity during your shift. Each of your contacts becomes one activity line. | A standard **Federal Emergency Management Agency (FEMA)** form, built from your contacts automatically. |
| **ICS 213** | A General Message: one single message, with a place for a reply. You type this one out by hand. | A standard FEMA form; you compose it. |

> **Why both a 309 and a 214?** — The ICS 309 is the amateur-radio community's traditional communications log and is what most **ARES**/**RACES** nets ask for. The ICS 214 is the official **FEMA National Incident Management System (NIMS)** activity log — the National Incident Management System is the federal framework the ICS belongs to — and an incident's paid staff are more likely to recognize it. This program offers both so you can hand over whichever the agency expects, from the same contacts, with no retyping.


## Opening the Window

On the dashboard, open the **LOGGING** menu and click **ICS Forms (EMCOMM)**. A window titled **ICS Forms (EMCOMM)** opens. It stays open beside the dashboard, so you can keep operating while you fill it in. The controls are on the left; a live **Preview** of the finished form fills the right.

![The ICS Forms window: on the left, the Form picker at the top, then the header fields (Incident/Task Name, Radio Operator, and for the ICS 214 also ICS Position and Home Agency), the 'Limit to an operational period' toggle, and a 'Build / Refresh' button; on the right, the monospaced Preview of the chosen form with 'Save as Text…' and 'Save as CSV…' buttons and a green status line beneath](images/8080-ics-forms_01.png)


## A Tour of the Window

| Control | What it does |
| --- | --- |
| **Form** (drop-down) | Picks which of the three forms to make: ICS 309, ICS 214, or ICS 213. The fields on the left change to match the form you pick. |
| **Incident / Task Name** | The name of the incident, event, or net — for example 'Winter Field Day 2026'. Appears at the top of every form. |
| **Radio Operator** | Your name or callsign. For the ICS 309 this is the operator line and also fills the Station ID; for the ICS 214 it is the 'Name' and 'Prepared by' line. |
| **ICS Position** (ICS 214 only) | Your role on the incident — for example 'Net Control' or 'Shelter Radio'. |
| **Home Agency (and Unit)** (ICS 214 only) | The group you belong to — for example 'Sangamon County ARES'. |
| **Limit to an operational period** | A toggle. Off, the form includes every contact in your log. On, two boxes appear so you can restrict it to a date-and-time window (see below). |
| **Build / Refresh** | Re-reads your log and rebuilds the Preview. The Preview also rebuilds whenever you switch forms, and again the moment you save. |
| **Preview** (right side) | The finished form, exactly as it will be saved, in a fixed-width font so the columns line up. |
| **Save as Text… / Save as CSV…** | Writes the form to a file. See 'Saving as text or spreadsheet' below. |
| **Status line** (green) | Tells you how many contacts went into the form, and confirms where a file was saved. |


## Filling In the Shared Header

The **Incident / Task Name** and **Radio Operator** boxes are used by both log forms (the ICS 309 and the ICS 214), so you only type them once — switching between those two forms keeps what you entered. The ICS 214 adds two more boxes, **ICS Position** and **Home Agency (and Unit)**, because the official form has those fields.

Everything you type in the header is **remembered between sessions**. The next time you open the window your incident name, operator, position, and agency are already filled in, so during a multi-day event you set them once and forget them. The boxes are always editable, so you can change them whenever the incident changes.

> **The operator is pre-filled from your callsign.** — The first time you open the window, the **Radio Operator** box is filled with your callsign from Settings (it uses your station callsign, falling back to your APRS or cluster-login call if that is blank). Change it to your name if the form you are handing in expects a person's name rather than a call.


## Limiting to an Operational Period

Incidents are run in **operational periods** — fixed blocks of time, often twelve hours, that a shift covers. When a form should show only the contacts from one shift rather than your whole log, turn on **Limit to an operational period**. Two boxes appear: **From** and **To**.

Type each time in **Coordinated Universal Time (UTC)** — the worldwide 24-hour clock that all incident logs use — in the form the box shows you, for example `2026-12-06 1400` for the 6th of December 2026 at 2:00 p.m. UTC. You can leave one box empty to make that end open: a From with no To means 'everything from this time onward.'

Only contacts whose time falls inside the window (including the exact start and end minute) go on the form. Turn the toggle back off to include your whole log again. When no period is set, the form's Operational Period line reads '(all logged contacts)' so a reader knows it is the complete log, not one shift.

> **If a time box is blank or unclear, it is ignored — not guessed.** — If you type something the program can't read as a date and time, it treats that end of the window as open rather than guessing what you meant. Check the From/To boxes and the contact count on the status line to be sure the form covers the shift you intended.


## The ICS 309 Communications Log

Pick **ICS 309** to produce the communications log. Each contact in your log (within the operational period, if you set one) becomes one row. The columns follow the standard communications-log layout:

| Column | What it holds |
| --- | --- |
| **Date/Time (UTC)** | When the contact happened, in UTC, as `YYYY-MM-DD HHMM`. |
| **From** | Your station — your callsign. |
| **To** | The station you contacted — their callsign. |
| **Subject** | A plain-language summary: the mode and band with the frequency, the signal reports exchanged, and the operator's name and any notes you logged. For example 'USB on 20M (14.074 MHz) · RST 59/57 · John · net check-in.' |

The header above the table carries the Incident Name, the Operational Period, the Radio Operator, the Station ID (your call), and the date and time the log was prepared. **Report Signal Strength and Tone (RST)** is the traditional readability/strength report hams exchange; it is shown as sent-over-received.

> **The ICS 309 is an amateur-radio form.** — Unlike the ICS 214 and ICS 213, the ICS 309 is not a current federal FEMA form — it is the communications log long used by ARES, RACES, and ACS (Auxiliary Communications Service) groups, and different copies vary slightly. This program follows the layout those copies agree on: a header block over a **Date/Time · From · To · Subject** table. If your agency uses its own ICS 309 template, the saved spreadsheet (CSV) is easy to copy into it.


## The ICS 214 Activity Log

Pick **ICS 214** to produce the activity log — the official FEMA NIMS form. Each contact becomes one entry in section 7, the Activity Log, with two columns exactly as the real form prints them:

| Column | What it holds |
| --- | --- |
| **Date/Time** | When the activity happened, in UTC, as `YYYY-MM-DD HHMM`. |
| **Notable Activities** | A sentence describing the contact — for example 'Contacted W1ABC — USB on 20M (14.074 MHz) · RST 59/57 · net check-in.' |

The header carries the official numbered fields: 1. Incident Name, 2. Operational Period, 3. Name, 4. ICS Position, 5. Home Agency (and Unit), and an 8. Prepared by line at the foot. These are the exact field names and numbers from the FEMA NIMS ICS Forms booklet, so an incident's planning staff will recognize the form immediately.


## The ICS 213 General Message

Pick **ICS 213** to compose a single message — a request, a report, or any note that needs to travel formally through the incident and come back with a reply. Unlike the two log forms, nothing here is filled from your contacts; you type the message. The fields are the official FEMA ones:

| Field | What to put in it |
| --- | --- |
| **Incident Name (optional)** | The incident or event, if the message is part of one. |
| **To (name and position)** | Who the message is for — for example 'John Smith, Net Control'. |
| **From (name and position)** | Who it is from — pre-filled with your callsign; add your name and role. |
| **Subject** | A short subject line. |
| **Message** | The message itself. This box grows to several lines — type as much as you need. |
| **Approved by — Name / Position/Title** | Who authorized the message, if your net requires an approver. |

When you save, the form prints in the official ten-block order (Incident Name, To, From, Subject, Date, Time, Message, Approved by, Reply, Replied by) with a date and time stamped from when you built it. The **Reply** and **Replied by** blocks are left blank with a signature line, so the recipient can hand-write their reply on the printed sheet — exactly how the paper form is used.


## Saving As Text or Spreadsheet

Two buttons on the right save whatever the Preview shows:

- **Save as Text…** writes a plain-text file (`.txt`) that looks just like the Preview — a tidy, fixed-width form ready to print or paste into an email or a Winlink message.
- **Save as CSV…** writes a **comma-separated values (CSV)** file — a simple spreadsheet format that opens in Excel, Numbers, Google Sheets, or LibreOffice. Use this when the agency wants the log in a spreadsheet, or when you want to copy the rows into their own form template.

1. Pick your form and fill in the header (or the message, for the ICS 213).
2. Check the **Preview** on the right and the contact count on the status line.
3. Click **Save as Text…** or **Save as CSV…**.
4. In the dialog that appears, choose where to put the file. A sensible file name — such as `ICS-309_20261206_1432.txt`, stamped with the UTC date and time — is already filled in; change it if you like.
5. Click **Save**. The green status line confirms the full path where the file was written.

> **Printing.** — This program does not print directly (printing differs on every operating system). Save the file, then open it and print from your usual program — Notepad or TextEdit for the text file, or your spreadsheet program for the CSV. The fixed-width text file prints cleanly in any monospaced font.


## Troubleshooting

- **"The form is empty / shows no contacts."** The ICS 309 and ICS 214 are built from this program's QSO log. If you haven't logged any contacts yet, log some in the QSO Logger (or import an ADIF file), then click **Build / Refresh**. The ICS 213 is always blank until you type a message — that is normal.
- **"My contacts aren't showing, but I know I made some."** Check the **Limit to an operational period** toggle. If it is on, only contacts inside the From/To window appear — widen the window or turn the toggle off to see your whole log. The status line shows how many contacts made it onto the form.
- **"The times look wrong / off by several hours."** All incident logs use UTC, and so does this form. The times shown are UTC, not your local clock, on purpose — that is what an incident expects.
- **"The operator or incident name is blank."** Type them in the boxes on the left; they are remembered for next time. The operator pre-fills from your callsign in Settings — set your callsign there (Settings → My Station) if it is empty.
- **"I set a From/To time but nothing changed."** The time must be readable, for example `2026-12-06 1400`. If the program can't read what you typed, it treats that end of the window as open. Re-type it in the shown format and click **Build / Refresh**.
- **"The agency uses a different ICS 309 layout."** The ICS 309 isn't a single federal form, so templates vary. Save as CSV and copy the rows into the agency's own template, or hand over the text version — the information is the same.
- **"The CSV looks jumbled in a text editor."** A CSV is meant for a spreadsheet, not a text editor. Open it in Excel, Numbers, Google Sheets, or LibreOffice and it lines up into columns. For something to read on screen, use **Save as Text…** instead.

The next chapter covers Net Control — running a directed net, taking check-ins, and turning the roster into these same ICS forms.


# 65. Net Control

*Run a directed net from one window — take check-ins, track who has priority traffic, call stations in turn, and hand the whole net over as a finished ICS form.*

> **In a nutshell** — Open **Net Control** from the **NET LOGGING** menu. Type the net's name and your callsign at the top and click **Save net details**. As each station calls in, type their callsign and click **Add check-in** — a station from an earlier net fills in their name and location by themselves, and you can fix those details or add notes in **NET LOGGING → Station address book**. Every check-in is saved to your computer the moment you add it, so if the program closes unexpectedly, the net comes back when you open the window again. Use each row's **Status** and **Role** menus to mark a station short time, checked out or not heard, or as a relay or logger, and **Mark called** when you've acknowledged them on the air. Pick **Calling order** in **List by** to see who to call next. When the net ends, click **Log all to QSO log**, then save the net as a report, an ADIF file or an ICS 309, and **Close net and start a new one** to keep it in **Past nets**. Save the nets you run often under **Saved nets**, and **Go to net** puts the radio on one (it only tunes). Give a saved net its own script and click **Read the net script** to read it in large print, one step at a time. To run a second net at the same time, use **NET LOGGING → Start another net (new window)**. This window never transmits — you still talk on the radio yourself.


## What Net Control Is

A **directed net** is an on-air meeting run by one station — the **Net Control Operator (NCO)**, also called Net Control Station. Everyone who wants to talk first "checks in" to the NCO, who writes them down and then calls on them one at a time, in an order that puts urgent traffic first. Nets are the backbone of **Emergency Communications (EMCOMM)**: when a storm or an exercise is on, the NCO keeps order so dozens of stations don't talk over each other, and keeps a written record of who was on and what they passed.

The Net Control window is the NCO's clipboard. It keeps a live list — a **roster** — of every station that checks in, remembers each one's priority and whether they have formal messages ("traffic") to pass, and lets you tick each station off as you call them. At the end it turns the whole roster into a finished, printable log. It is a logging and organizing tool only: it reads nothing from the radio except the frequency you are on, and it never keys the transmitter. You still run the net with your own voice.


## Who It Is For

Anyone running a net: a weekly club check-in net, an Amateur Radio Emergency Service (ARES) or Radio Amateur Civil Emergency Service (RACES) training net, a severe-weather (SKYWARN) net, or a real activation. If you are a station checking *in* to someone else's net, you don't need this window — you just call in and let the NCO write you down. This is the tool for the person running the show.


## Opening the Window

On the dashboard, open the **NET LOGGING** menu at the top (it sits right after **LOGGING**) and click **Net Control (run a net)**. A window titled **Net Control —** followed by the net's name opens and stays open beside the dashboard, so your meters, waterfall, and transmit indicator remain in view while you run the net. If a Net Control window is already open, clicking the menu item again brings it to the front. To run a second net at the same time, see "Running Several Nets at Once" below.

![The Net Control window: the net-name and NCO-call row with the Save and Close-net buttons, the Past nets list, the Saved nets list with Go to net and the net the radio is on, the collapsible saved-net form, and a collapsible scripts panel at the top; the 'Take a check-in' form (Call, Name, Location, County, State, Priority, Traffic, Mobile, QRP, Comment, Add); the List by picker, the find box and Load member list; the roster, here in calling order, with the station talking now outlined, status and role tags beside the calls, and each row's Status, Role, Mobile, QRP, Traffic, Log QSO and Remove buttons; and the running tally with Log all, Save net as ADIF and the report buttons at the bottom.](images/8090-net-control_01.png)


## Setting Up the Net

The top strip identifies the net. Fill it in once at the start; the values are remembered for next time.

| Control | What it does |
| --- | --- |
| **Net name** | A plain name for the net, for example "Tuesday Night ARES Net" or "County SKYWARN Net." It appears on every report you export. |
| **NCO call** | Your callsign as net control. It fills in automatically from your station callsign in Settings; change it here if a different operator is running this net. It appears as the "to" station on the ICS 309 export. |
| **Save net details** | Remembers the net name, your call, and the scripts (below) so they're already filled in the next time you open the window. |
| **Close net and start a new one** | Keeps the net you just ran in **Past nets**, then empties the roster and restarts the net's clock for a brand-new session. Keeps the net name and your call. See "Closing a Net and Starting a Fresh One" below. |
| **Past nets** and **Open** | A list of every net you have closed, newest first, showing its date and start time in UTC, its name and how many stations checked in. Pick one and click **Open** to bring it back on screen. See "Past Nets" below. |
| **Saved nets** and **Go to net** | A list of the nets you run often, each with its frequency, mode and filter (and, on the IC-705, its repeater settings). Pick one and click **Go to net** to put the radio there. It only tunes — nothing is transmitted. See "Saved Nets That Tune the Radio" below. |


## Saved Nets That Tune the Radio

If you run the same nets every week, save each one once and let the window put the radio on it. A **saved net** remembers the net's name, the NCO call, the frequency you listen on, the mode (for example **LSB**, lower sideband, for an 80-meter net, or **FM**, frequency modulation, for a repeater net) and, if you like, the radio's filter. On the **IC-705** it can also remember a repeater's settings: which way the transmit frequency moves (**DUP−** or **DUP+**, duplex minus or plus), by how much (the **offset**), and its tone. Saved nets are shared by every Net Control window.

To save a net:

1. Type the net's name and your call in **Net name** and **NCO call** at the top.
2. Click the **Save or change a saved net** heading to open the form.
3. Type the frequency in **megahertz (MHz)**, for example `3.940` or `146.940`, or tune the radio there and click **Use radio's frequency**. For a repeater, use the frequency you listen on (the repeater's output), as a repeater directory lists it.
4. Pick the **mode**, and a filter (**FIL1**, **FIL2** or **FIL3**) or **Leave as is**.
5. IC-705 repeater nets only: pick **DUP− (transmit below)** or **DUP+ (transmit above)**, type the offset in MHz (**0.600** is usual on 2 meters, **5** on 70 centimeters), then pick **TONE (send a tone)** or **TSQL (tone squelch)** and the repeater's tone. Leave **Simplex** and **No tone** for a net that isn't on a repeater.
6. Optionally type when the net meets (for example `Tuesdays 2000 local`) and a note.
7. Optionally type the words you read on the air in **Net script**, with a blank line between steps, or click **Use the sample script** to start from a sample (see **The Net Script on Screen** below).
8. Click **Save as a saved net**. The status line says **Saved the net …** — the radio is not changed when you save.

To use it, pick the net in **Saved nets** and click **Go to net**. The radio goes to the net's frequency and mode, then its filter, and on the IC-705 in FM its duplex, offset and tone. If this window has no check-ins yet, the net name and NCO call fill in from the saved net. The line under the picker then says which net you are on.

To change a saved net, pick it — its settings load into the form — change what you need and click **Save as a saved net** again with the same name; the status line says **Updated**. To remove one, pick it and click **Delete**. Nets you have already run under that name stay in **Past nets**.

> **Tones, explained.** — Many repeaters only open when your radio sends a low tone under your voice — a **CTCSS** (Continuous Tone-Coded Squelch System) tone, often called a **PL** tone. **TONE** sends that tone when you transmit. **TSQL** (tone squelch) sends it and also keeps your speaker quiet unless the signal you hear carries the same tone. The tone list holds the 50 standard tones. A simplex net turns both off, so a tone or offset left over from an earlier net can't surprise you.

> **If the radio is tuned away from the net.** — While you are on a saved net, a red line appears in the window if the radio is moved more than **1 kHz** (one kilohertz) away from the net's frequency — for example if you change band or bump the dial. It names both frequencies. Click **Go to net** to go back. Small nudges to tune in a station on SSB (single sideband) don't set it off.

> **Repeater settings are IC-705 only.** — The IC-7300 and IC-7300 Mark II have no repeater duplex or offset, so on those radios the form has no **Repeater** row and **Go to net** sets the frequency, mode and filter only. The IC-705 sends duplex and tone only in FM; a saved net in another mode keeps them but doesn't send them, and the status line says so.

> **Not yet checked on a real radio.** — The commands **Go to net** sends are written from Icom's own CI-V (Icom's computer-control system) reference and tested in the program, but the repeater duplex, offset and tone have not yet been checked on a real IC-705. Until they are, listen for the repeater and check the radio's display the first time you use a saved repeater net.


## The Net Script on Screen

A net goes better when the NCO reads the same words every week instead of working from memory. The window can show your net's script in large print, one step at a time, so you can read it straight off the screen. It works the same on all three radios. A script is only words for you to read: it is never transmitted, and opening it never changes the radio.

Each saved net can have its own script. To write one:

1. Pick the net in **Saved nets**, then click the **Save or change a saved net** heading to open the form.
2. Type your script in the **Net script** box. Leave a blank line between steps: each step is one part of the net, such as the opening, the call for emergency traffic, the check-ins and the closing. A line with only three dashes (`---`) also starts a new step.
3. If you'd like a starting point, click **Use the sample script** while the box is empty. It puts in a sample directed-net script that you can change to suit your net.
4. Click **Save as a saved net** to keep the script with the net.

To read it, click **Read the net script** (beside **Go to net**). A window titled **Net script** opens with the first step in large print and **Step 1 of …** at the top.

![The Net Script window: the net's name and Step 1 of 7 at the top with the A− and A+ text-size buttons; the first step of the sample script in large print, with the net name, call, frequency, date and times filled in; and Back, Start over and Next along the bottom.](images/8090-net-control_03.png)

| Control | What it does |
| --- | --- |
| **Next ▶** | Shows the next step. The right arrow key, the space bar and Page Down do the same. On the last step it reads **End of script**. |
| **◀ Back** | Shows the step before. The left arrow key and Page Up do the same. |
| **Start over** | Goes back to the first step. |
| **A−** and **A+** | Make the text smaller or bigger, so you can read it from your operating chair. |

You can type **fill-ins** in a script. When a step is shown, each fill-in is replaced with the real value, so the same script works every week. Type them with the curly brackets, in capital or small letters:

| Fill-in | Becomes |
| --- | --- |
| `{NET}` | The net's name, from **Net name** at the top. |
| `{NCS}` | The **Net Control Station (NCS)** call, from **NCO call** at the top. |
| `{DATE}` | Today's date, for example **Thursday, December 24, 2026**. |
| `{LOCAL}` | The time on your computer's clock, for example **8:02 PM**. |
| `{UTC}` | The time in **Coordinated Universal Time (UTC)**, for example **0102 UTC**. |
| `{FREQ}` | The net's frequency, for example **3.923.000 MHz**. |
| `{MODE}` | The net's mode, for example **LSB**. |
| `{COUNT}` | How many stations have checked in so far, handy for the closing. |

The times and the count are filled in again each time you move to a step, and every few seconds while a step is showing, so they are always current. If a value isn't known yet (for example no net name has been typed), the window shows a reminder such as **[net name]** instead, so you never read out a raw fill-in.

> **Which script is shown.** — **Read the net script** shows the script of the saved net you last sent the radio to with **Go to net**, or else the one picked in **Saved nets**. If that net has no script of its own, it shows your **preamble** and **closing** instead (below), as steps. If there is nothing to show, the status line says so.


### Preamble and closing

Click the **Preamble & closing scripts (read on air)** heading to expand two text boxes. A **preamble** is the announcement the NCO reads to open a net ("This is the Tuesday Night ARES Net. My name is … Is there any emergency or priority traffic? …"), and the **closing** is what you read to end it. Paste or type them here and click **Save net details** to keep them for next time. They are used by every net that has no script of its own, and **Read the net script** shows them in large print, with fill-ins, just like a saved net's script. These are for your eyes only: they are not transmitted and are not part of the exported report.


## Taking a Check-In

When a station calls in, fill in the **Take a check-in** form and click **Add check-in**. Only the callsign is required; everything else is optional and can be left blank when the net is moving fast.

1. Type the station's **Call** (for example `W1ABC`). It is stored in capital letters automatically.
2. Optionally add the operator's **Name**, **Location** (their town), **County** and **State** — whatever your net asks for. The state is stored in capital letters.
3. Pick a **Priority** from the drop-down — Routine, Welfare, Priority, or Emergency (see the next section). Most check-ins are Routine.
4. Turn on **Traffic** if the station has formal messages to pass. The button turns amber when it's on.
5. Turn on **Mobile** if the station is mobile or portable, and **QRP** if they are running low power. Like **Traffic**, each button turns amber when it's on.
6. Optionally type a **Comment** — anything you want to remember, like "2 messages for the EOC" or "mobile, weak signal."
7. Click **Add check-in** (or press **Enter**). The station drops into the roster below, stamped with the current time and with the frequency and mode the radio is on, and the form clears for the next caller.

> **Already on the list?** — If you type a callsign that is already in the roster, the window tells you so and does not add a duplicate. Use that station's existing row to update them or to call them again — one row per station keeps the log clean. The one exception is a station that had **checked out** or was marked **not heard** or **no response**: when they call in again, **Add check-in** puts their row back in the net and the status line says **… is back in the net**.


## Stations You Know Fill In by Themselves

As you type a callsign, the window looks it up in your **past nets** and in your **member list** (next section). If it finds the station, it fills in the name, location, county and state for you, and a line under the form says so — for example **Known station: checked in to 6 past nets, last on 2026-12-16. Details filled in; change any that are wrong.** It only fills boxes that are empty, so it never overwrites anything you typed. If you keep typing and the call changes to one it doesn't know, the filled-in details clear again.

When a station's details differ between nets, the newest net wins. A station marked **not heard** or **no response** on an earlier net isn't counted as having attended it. This works with no internet connection; it uses only the nets saved on your computer.


## Loading a Member List

If your club keeps a roster of members, you can load it so that even a member who has never checked in to one of your nets fills in by themselves. Make a plain text file, or save a spreadsheet as **CSV**, with one station per line in this order: **call, name, location, state, county**. Only the call is needed. Commas or tabs between the fields both work, and a first line of column headings (starting with **Call** or **Callsign**) is skipped.

```
Call,Name,Location,State,County
KE4CON,Jim,Knoxville,TN,Knox
W4ABC,Ann,Maryville,TN,Blount
K4XYZ,Bob
```

1. Click **Load member list…** (beside the find box, above the roster).
2. Pick your file and click **Open**.
3. The status line says how many stations were loaded, and names any line it skipped and why — for example a line whose first field isn't a callsign, or a call listed twice. Fix those lines in your file and load it again if you need them.
4. Beside the button you'll see **Member list:** and the number of stations. The list is kept, so it is still there the next time you open the window.

> **The member list wins.** — If the member list and a past net disagree about a station's name or location, the member list wins, because you typed it on purpose. A change you make in the **station address book** (next section) wins over both. Loading a new list replaces the old one. The list is kept as **members.json** in **Documents → IcomRigControl → Logs → Nets**, so the program's backup takes it too.


## The Station Address Book

The **station address book** lists every station that has checked in to your nets, plus everyone on your member list, in one place. It is kept on your computer only: there is no server and nothing goes on the internet. Use it to look a station up, fix a name or a place that was taken down wrong, add a note, or add a new member before their first net. **What you save here is what fills in the next time that station checks in**, in every Net Control window.

Open it from the dashboard: **NET LOGGING → Station address book**. You can keep it open beside Net Control while the net runs.

![The Station Address Book window: the find box with New station and Save as CSV at the top; the list of stations on the left, each with its call, name, MEMBER and CHANGED tags, place, how many nets it has been on and its note; the Station details form on the right with Save and Undo my changes; and the summary and status lines at the bottom.](images/8090-net-control_02.png)

| In the list | What it means |
| --- | --- |
| Call and name | The station's callsign and the name that fills in. |
| **MEMBER** | The station is on the member list you loaded. |
| **CHANGED** | You have changed or added this station here, so your details are the ones used. |
| Second line | Where the station is, how many of your nets it has checked in to, and the date of the last one (in UTC, Coordinated Universal Time). |
| Note (in italics) | Your note about the station, if you wrote one. |

To fix a station's details:

1. Type part of the call, name, place or note in the **Find** box to narrow the list, then click the station.
2. Its details appear on the right under **Station details**. Change the **Name**, **Location**, **County** or **State**, or type a **Note** (for example `EOC liaison` or `Prefers Dave, not David`).
3. Click **Save**. The status line says **Saved …. These details fill in the next time … checks in.** The station gets the **CHANGED** tag.

The next time that station checks in, typing its call in **Take a check-in** fills in your corrected details, and the line under the form ends with your note, for example **Note: EOC liaison**. A Net Control window that is already open picks up the change as soon as you click **Save**.

To add a station by hand (for example a new member), click **New station**, type the callsign and details, and click **Save**. To go back to the details from your past nets and member list, pick the station and click **Undo my changes**; a station you added by hand is removed from the book. **Save as CSV…** saves the whole book as a spreadsheet file.

> **Your changes win, even over a blank box.** — The details you save are used exactly as they stand. If you clear a box on purpose (for example a county that was wrong), it stays clear at the next check-in rather than filling in from an old net. The number of nets and the last date always come from your saved nets, so they keep counting. Your changes are kept as **stations.json** in **Documents → IcomRigControl → Logs → Nets**, with a backup copy, so the program's backup takes them too. Your past nets are never changed: their reports still show what was taken down on the night.


## Your Net Is Saved as You Go

You never need to press a Save button to protect the roster. The moment you add a check-in, mark a station called, or remove a row, the window writes the whole net to a file on your computer. If the program closes unexpectedly — a crash, a power cut, a laptop battery running flat, or you simply close the window by mistake — nothing is lost. Open **Net Control** again and the roster is back exactly as it was, with the same check-in times. The status line at the bottom says **Picked up the net you were running** and how many check-ins it found.

The file lives in your IcomRigControl data folder, in **Logs → Nets**: that is **Documents → IcomRigControl → Logs → Nets** on Windows, macOS and Linux. The net in progress is **current-net.json**; each time it is saved, the copy before the change is kept beside it as **current-net.json.bak**. Because the folder sits inside **Logs**, the program's own backup (**TOOLS & SETUP → Backup & Restore**, with the **QSO logs and activity CSVs** box ticked, which it is by default) takes your nets with it.

> **If the saved file is damaged.** — If the file can't be read (for example a disk error), the window does not delete it. It renames it to **current-net.json.damaged-** followed by the date and time, loads the copy from before the last change, and tells you so on the status line. At worst you lose the very last change, never the net.


## Understanding the Four Priorities

Priority is how the NCO decides who to call first. The window color-codes each level so the urgent ones jump out of the roster at a glance. The levels follow the standard message-precedence order used in amateur traffic handling:

| Priority | Badge color | What it means |
| --- | --- | --- |
| **Emergency** | Red | Danger to life or property right now. Call these first, always. |
| **Priority** | Amber | Important messages tied to an incident — logistics, safety, time-sensitive requests. Call after Emergency. |
| **Welfare** | Blue | Health-and-welfare messages — personal messages about the wellbeing of people in an affected area. Handled after the urgent levels. |
| **Routine** | Gray | Everything else — an ordinary check-in with nothing pressing. The default. |


## Reading the Roster

Each station is one row. From left to right, the top line of a row shows:

| On the row | What it shows |
| --- | --- |
| Priority badge | The color-coded priority (red/amber/blue/gray) with its label, so urgent stations stand out. |
| Callsign and tags | The station's call in bold, followed by a red **status** tag when the station is not simply in the net (Short time, Checked out, Not heard, No response), an accent-colored **role** tag (Net control, Relay, …), and the marks **MOBILE**, **QRP** and **LOGGED**. |
| Detail line | The check-in time in UTC, the name, location, county and state, a **TRAFFIC** flag if they have messages, and any comment — all on one line. |
| **Talking** | Outlines the row in your accent color while that station has the frequency, so you don't lose your place. Click it again (or click **Talking** on another station) to move the outline. The button reads **◉ Talking** on the outlined row. |
| **Mark called** / **✓ Called** | Your "I've acknowledged this station on the air" tick. The button reads **Mark called** while the station is waiting and **✓ Called** once you've ticked it; click again to put them back to waiting. |
| **Status ▾**, **Role ▾**, **Mobile**, **QRP**, **Traffic** | The second line of each row. The two menus set the station's status and role (next section); the three buttons switch the Mobile, QRP and Traffic marks on and off. |
| **Log QSO** | Writes this check-in into your own QSO log as a contact. See "Logging Check-Ins" below. |
| **Remove** | Takes the station off the roster (for a mistaken or doubled entry). |

> **UTC time.** — Check-in times are stamped in **Coordinated Universal Time (UTC)** — the single worldwide clock hams log in, so a net record lines up no matter which time zone the stations are in. The dashboard clock shows you both your local time and UTC.


## Status, Roles and Marks

Click **Status ▾** on a row to say where that station stands. Stations no longer in the net are dimmed, so the ones still waiting stand out.

| Status | When to use it |
| --- | --- |
| **In net** | The normal state after checking in. Pick it to undo any of the others. |
| **Short time (call early)** | The station has to leave soon and asked to be called early. **Calling order** lists them ahead of routine stations. |
| **Checked out** | The station has left the net. They still count as worked, so they stay in the report and in **Log all**. |
| **Not heard** | The station was on your list but you couldn't hear them. Left out of **Log all** and the ADIF file. |
| **No response** | You called the station and got no answer. Also left out of **Log all** and the ADIF file. |

Click **Role ▾** to give a station a job on the net: **Net control**, **Alternate NCO** (the backup net control), **Logger**, **Relay** (passes on stations net control can't hear) or **Liaison** (carries traffic to another net). Pick **No role** to take it off. The role shows as a tag beside the call and in every report.

**Mobile**, **QRP** and **Traffic** are on/off marks. Mobile means the station is mobile or portable, **QRP** means low power (5 watts or less is the usual meaning), and Traffic means they have formal messages to pass. Click a mark again to clear it, for example once a station has passed their traffic.


## Listing and Finding Stations

The **List by** picker above the roster changes only the order on screen; the saved net and every report keep the order stations checked in.

| List by | Order |
| --- | --- |
| **Check-in order** | First to check in at the top. The default. |
| **Calling order** | The order to work a directed net. Stations still waiting come first: Emergency, then Priority, then Welfare, then anyone with traffic, then short time, then everyone else by check-in time. Stations you've already marked called come next, and stations who have checked out, weren't heard or didn't respond go to the bottom. |
| **Callsign** | Alphabetical by call, handy for finding a station on a big net. |

Type in the **Find a call, name or place** box to show only the rows that contain that text, in any of the call, name, location, county, state or comment, in capitals or not. Clear the box to see everyone again. The tally still counts the whole net.


## Working the Net

Once stations are checking in, you run the net from the roster. Pick **Calling order** in **List by** and work down from the top: the window keeps Emergency and Priority stations first, then the rest. Click **Talking** on the station you're working so you don't lose your place. As you call each station on the air and take their check-in or traffic, click **Mark called** on their row — the button flips to **✓ Called** and, in calling order, the station drops below the ones still waiting. When a station passes their traffic, click **Traffic** on their row to clear the mark. When a station says goodbye, use **Status ▾ → Checked out**. Nothing here transmits: you speak on the radio, and the window keeps the paperwork.


## The Running Tally

The line above the buttons at the bottom is a live summary of the whole net — for example "**12 checked in · 1 EMERGENCY · 2 Priority · 3 with traffic · 1 short time · 4 not yet called · 2 checked out**." It updates every time you add, call, change or remove a station. Zero categories are left out, so a quiet routine net simply reads "8 checked in · 2 not yet called." "Not yet called" counts only stations still in the net, so it tells you how much work is left; stations who weren't heard or didn't respond show as "not heard / no response."


## Logging Check-Ins to Your QSO Log

Click **Log QSO** on a station's row to record that check-in as a contact in IcomRigControl's own log — the same durable, local log every other part of the program writes to. The contact is saved with the station's call, name and state, a signal report of 59/59 (599/599 when the radio is on CW or RTTY), the radio's frequency and mode at the moment you click, and a note that combines the net name with the check-in details. The row then shows **LOGGED**. A **QSO** is simply ham shorthand for a two-way contact. Because it writes to the program's own log file on disk, the record survives even if any other logging program you run is closed — the program's backup-of-record principle.

To log the whole net in one step, click **Log all to QSO log** at the bottom. It logs every station not yet marked **LOGGED**, and skips stations marked **not heard** or **no response**, so clicking it twice never logs anyone twice. The status line says how many were logged and how many were skipped. Like **Log QSO**, it uses the frequency and mode the radio is on when you click, so click it before you tune away from the net.

> **Log the net, not every ragchew.** — You don't have to log check-ins as QSOs — the net report (below) already captures everyone. Use **Log QSO** or **Log all** when you want the stations to appear among your worked contacts; otherwise skip it and just export the net report at the end. To put the net into another logging program instead, use **Save net as ADIF** (below).


## Exporting the Net

When the net ends (or any time you want a snapshot), save it with the buttons at the bottom. Each opens a normal Save dialog where you pick the folder and name; the window suggests a sensible filename built from the net name and start time.

| Button | What you get |
| --- | --- |
| **Save net as ADIF** | One contact per station worked, as an **ADIF** file (Amateur Data Interchange Format, the file every logging program can import). Each contact has the station's check-in time, the frequency and mode the radio was on when they checked in (or the net's frequency), a 59 or 599 report, name, state and a note with the net name. Stations marked **not heard** or **no response** are left out. A mode the program never saw is left blank rather than guessed. |
| **Save net report (text)** | A neatly aligned, printable log: the net header, the tally, and a table of every check-in with its time, call, priority, called/traffic flags, status, role, name/location/county/state, and comment. Open or print it in any text editor. |
| **Save net report (CSV)** | The same information as a spreadsheet file. **CSV** stands for comma-separated values — open it in Excel, Numbers, Google Sheets, or LibreOffice to sort, filter, or paste into another form. The State, County, Status, Role, Mobile, QRP and Logged columns come after Comment, so a spreadsheet set up for the older layout still lines up. |
| **Save as ICS 309 (text)** | The roster rendered as a standard **Incident Command System (ICS)** 309 Communications Log — the form an incident expects. Each check-in becomes a message row (the station in "From," you in "To," a plain-language subject). Printable text. |
| **Save as ICS 309 (CSV)** | The same ICS 309, as a spreadsheet file for copying into an agency's own template. |

The ICS 309 export uses exactly the same communications-log format as the ICS Forms window (previous chapter), so a net you run here drops straight into the incident paperwork with no retyping. For the Activity Log (ICS 214) or a General Message (ICS 213), use the ICS Forms window.

> **Where saved files go.** — You choose the folder in the Save dialog, so the file lands wherever you point it. A good habit is a dated folder per net or per incident, so a week of nets doesn't pile into one place. The status line at the bottom confirms the full path of whatever you just saved.


## Closing a Net and Starting a Fresh One

When the net is over, save any report you need (above), then click **Close net and start a new one**. The net you just ran moves into **Past nets**, the roster clears, and the net's clock restarts for a new session — for example the following week's net, or a second net on the same day. Your net name, callsign, and scripts stay put, so you're ready to take the first check-in immediately. If the program can't move the net into Past nets (for example the disk is full), it says so and leaves the roster on screen, so nothing is lost. A net with no check-ins isn't worth keeping, so it simply clears.


## Past Nets

Every net you close is kept, so you can look back at it later. Click the **Past nets** box at the top of the window to see them, newest first — for example **2026-12-23 0100 UTC · Tuesday Night ARES Net · 12 check-ins**. Pick one and click **Open**. The net you have on screen (if it has any check-ins) is closed into Past nets first, then the one you picked comes back on screen with its own name, start time, frequency and check-ins. You can save its report or ICS 309 again, or carry on adding check-ins. When you click **Close net and start a new one**, it goes back into Past nets and its entry is updated rather than copied.

> **Past nets are files too.** — Each past net is one file in **Logs → Nets → History**, named after its start time and net name, for example **net_20261223_010000_Tuesday_Night_ARES_Net.json**. Keep them, copy them to a thumb drive, or delete old ones you no longer need; the list simply shows whatever is in that folder.


## Running Several Nets at Once

You can run more than one net at the same time, each in its own window — for example an HF net and a 2 m repeater net on the same evening, or a resource net beside a tactical net during an activation. Open the **NET LOGGING** menu and click **Start another net (new window)**. A new, empty Net Control window opens beside the first one. Type its net name; the window's title changes to match, so you can tell the windows apart in your task bar or Dock. Up to six nets can be open at once.

Each window keeps its own roster, its own net name and NCO call, its own start time and its own saved file, and each one is saved as you go, exactly like the first. Past nets and your member list are shared: a net you close in either window goes into the same **Past nets** list, and the fill-in knows stations from every past net. A past net can be open in only one window at a time; if you try to open it in a second window, the status line says it's already open.

> **One radio, several nets.** — The program talks to one radio at a time. Each net records the frequency and mode the radio was on when each station checked in, so a report or ADIF file from either net is right even if you tune between them. Save each net as a saved net (see "Saved Nets That Tune the Radio") and click **Go to net** in a net's window to put the radio back on that net.

If the program closes unexpectedly while several nets are running, click **NET LOGGING → Net Control (run a net)** once: every net that was running comes back, each in its own window. The files are **current-net.json** for the first net and **current-net-2.json**, **current-net-3.json** and so on for the others, all in **Documents → IcomRigControl → Logs → Nets**.


## Troubleshooting

- **"Add check-in does nothing."** Make sure the **Call** box isn't empty — the callsign is the one required field. The status line at the bottom says "Type the station's callsign" when it's blank.
- **"Go to net says the radio isn't connected."** The radio must be connected to tune it. Connect it from the dashboard and click **Go to net** again.
- **"Save as a saved net says the frequency isn't one the radio can tune."** Type the frequency in MHz with a decimal point, for example `3.940` or `146.940`. The IC-7300 and Mark II don't cover 2 meters or 70 centimeters, so a VHF or UHF repeater net can be saved only on the IC-705.
- **"It says the tone isn't a standard CTCSS tone."** Pick the tone from the list rather than typing it; only the 50 standard tones are offered.
- **"The repeater doesn't hear me after Go to net."** Check the radio's display shows the DUP− or DUP+ sign and the tone you saved, and that the mode is FM. If the repeater needs tone squelch, use TSQL or TONE as its listing says. Fix the saved net and click **Save as a saved net** again.
- **"The red off-frequency warning won't go away."** It shows while the radio is more than 1 kHz from the saved net you picked. Click **Go to net** to go back, or pick a different saved net and click **Go to net**.
- **"It says the station is already checked in."** That callsign is already on the roster. Type it in the find box to find their row and update or re-call them there — the window keeps one row per station on purpose, so nobody is logged twice. A station who had checked out comes back in on the same row instead.
- **"A station's details filled in wrong."** The fill-in uses your station address book first, then your member list, then the newest past net. Type over the wrong box before you click **Add check-in**; to fix it for every net to come, open **NET LOGGING → Station address book**, pick the station, correct it and click **Save**.
- **"I changed a station in the address book but the old details still fill in."** Make sure you clicked **Save** in the address book (the station shows **CHANGED**). Then clear the **Call** box in Net Control and type the call again.
- **"New station says the station is already in the address book."** It is already there, from a past net or the member list. The window picks it for you; change its details and click **Save**.
- **"Undo my changes removed a station."** That station was one you had added by hand. If it has checked in to a past net it comes back from that net by itself; otherwise click **New station** and add it again.
- **"Load member list skipped some lines."** The status line names each line and why: the first field must be a callsign (letters and at least one digit, for example **KE4CON** or **VE3/W1ABC**), and a call listed twice keeps only its first line. Fix the file and load it again.
- **"I can't see a station."** Clear the **Find** box — while it has text in it, only matching rows show.
- **"Log all skipped a station."** It skips stations already marked **LOGGED** and those marked **not heard** or **no response**. Set the station's **Status** back to **In net** or **Checked out** and click **Log all** again.
- **"The ADIF file has a blank mode."** The program didn't know the radio's mode when that station checked in (for example in demo mode, or before the radio connected). Fix the mode in your logging program after importing.
- **"The NCO call is wrong / blank."** It fills in from your station callsign in **Settings → My Station**. Set your callsign there, or just type the correct call in the **NCO call** box and click **Save net details**.
- **"The frequency on the report says (not set)."** The report uses the frequency the radio was tuned to when you took the first check-in (and, before any check-in, wherever the radio is now). If you were in demo mode or not connected, there was no real frequency to record — connect to the radio before you take the first check-in.
- **"Log QSO says logging isn't available."** The QSO log wasn't passed to this window. Open Net Control from the dashboard's **NET LOGGING** menu (not from an unusual path) so it shares the main log, and try again.
- **"I closed the net by accident."** Nothing is lost: it is in **Past nets**. Pick it and click **Open** to bring it back on screen.
- **"The CSV looks jumbled."** A CSV is meant for a spreadsheet, not a text editor — open it in Excel, Numbers, Google Sheets, or LibreOffice and it lines up into columns. For something to read on screen, use one of the **text** buttons instead.
- **"The program closed in the middle of the net."** Open **Net Control** again from the **NET LOGGING** menu. The roster comes back as it was, and the status line says **Picked up the net you were running**.
- **"The status line says Warning: Could not save the net."** The window couldn't write to **Documents/IcomRigControl/Logs/Nets** (a full disk, or a folder you can't write to). The roster on screen is still there. Save a net report straight away as a copy, then free some disk space; the next change you make saves the whole net again.
- **"Start another net says six nets are already open."** Close a net you've finished (**Close net and start a new one**, then close its window), and try again.
- **"I closed a window by mistake while its net was running."** Nothing is lost. Click **NET LOGGING → Net Control (run a net)** and the net comes back in its own window.
- **"It says that net is already open in another Net Control window."** You picked a past net that one of your other windows is showing. Use that window, or close the net there first.
- **"Read the net script says there is no script."** The saved net you're on has no script, and the preamble and closing are empty. Type a script in the saved net's **Net script** box (or click **Use the sample script**) and click **Save as a saved net**.
- **"The script shows the wrong net's words."** It shows the net you last went to with **Go to net**. Pick the net you want and click **Go to net**, then **Read the net script** again.
- **"I see {WEATHER} in my script."** Only the fill-ins in the table above are replaced. Check the spelling, and use curly brackets `{ }`, not round or square ones.
- **"The time on the script is wrong."** **{LOCAL}** uses your computer's clock and time zone. Fix the clock in your computer's settings; **{UTC}** follows from it.

The next chapter covers the Radiogram window — composing and logging formal National Traffic System messages.


# 66. Radiogram (NTS)

*Write, count, and keep formal National Traffic System messages — the standard radiogram — with the word count figured for you and the preamble laid out to the ARRL standard.*

> **In a nutshell** — Open **Radiogram (NTS)** from the **LOGGING** menu. Fill in who the message is **To**, type the **Text**, and add your **Signature** — the window counts the words (the "check") for you and builds the formal preamble automatically. Click **Save to log** to keep it; the message number steps up on its own for the next one. Use **Save…** on any logged message to write it to a file you can print or hand off. This window never transmits — you pass the message yourself by voice, Morse, or a digital mode.


## What a Radiogram Is

A **radiogram** is the standard form for a formal written message carried by amateur radio — the message format of the **National Traffic System (NTS)**, the organized relay network run under the **American Radio Relay League (ARRL)**. When someone wants a message carried reliably from one place to another by radio — a birthday greeting, a welfare check after a disaster, a request for supplies during an emergency — it is written as a radiogram so that every operator who relays it handles it the same way and nothing is lost or changed along the route.

The power of the radiogram is its rigid structure. Every message carries a header (the "preamble") that says who it came from, how urgent it is, and — crucially — exactly how many words are in the message, so a receiving operator can confirm they copied it word-perfect. This window builds that structure for you: you type the plain parts (who it's to, the message, your name) and it formats the preamble and counts the words to ARRL's rules, so your radiograms are correct every time.


## Who It Is For

Anyone who passes traffic: operators active in the NTS or a local traffic net, **Emergency Communications (EMCOMM)** volunteers who carry health-and-welfare and logistics messages during an activation, or anyone learning to handle formal traffic. If you've never sent a radiogram, this window is also a good way to learn the format — it shows you a correct message as you build it.


## Opening the Window

On the dashboard, open the **LOGGING** menu and click **Radiogram / NTS (EMCOMM)**. A window titled **Radiogram (NTS)** opens and stays open beside the dashboard. On the left you compose and see your message log; on the right a live **Preview** shows the finished radiogram.

![The Radiogram window: on the left, a compose form (Number, Precedence, Station, Handling, Place, Date, Time; a To box; a Text box with a live Check count; a Signature box; TEST / ARL / Received toggles; Save to log) above a scrolling message log; on the right, a monospace Preview pane showing the formatted radiogram.](images/8100-radiogram_01.png)


## The Parts of a Radiogram

A radiogram has four parts. Reading a finished one top to bottom:

| Part | What it holds |
| --- | --- |
| **Preamble** | The header: the message number, its precedence, any handling instructions, the station of origin (your call), the check (word count), the place of origin, an optional time filed, and the date. This window builds it for you. |
| **Address** | Who the message is for — name, full mailing address, and phone number. |
| **Text** | The message itself, traditionally kept short (around 25 words) and written in capital letters. The word 'X' is used for a period so punctuation can't be misheard. |
| **Signature** | Who the message is from — the name (and often the callsign) of the person who originated it. |


## Composing a Message

Fill in the compose form on the left. Only the **Text** is strictly required to save; everything else fills in sensible defaults or is optional.

| Field | What to put |
| --- | --- |
| **Number** | The message number. It starts at 1 and steps up automatically each time you save, so you normally never touch it. Many operators restart numbering each month or year — set it by hand when you do. |
| **Precedence** | How urgent the message is — Routine, Welfare, Priority, or Emergency (see below). |
| **Station** | Your station of origin. It's filled in from your callsign in Settings and shown read-only; it goes into the preamble. |
| **Handling** | Optional handling instructions (an HX code — see below). Leave blank if none. |
| **Place** | The place of origin — the town and state the message came from, for example 'Springfield IL'. |
| **Date** | The date filed, as a month and day like 'DEC 6'. It defaults to today (UTC). |
| **Time** | Optional time filed, usually in UTC like '1830Z'. Leave blank if your net doesn't use it. |
| **To** | The addressee — name on the first line, then address and phone, one item per line. |
| **Text** | The message. Type it in capitals; the window counts the words for you. |
| **Signature** | Who it's from. |

When the message is ready, click **Save to log**. It drops into the message log below, the **Number** steps up, and the body clears so you can write the next one. Click **Save place/number** if you just want to remember the current place of origin and message number without saving a message.


## The Check, Counted for You

The **check** is the heart of a radiogram: it is the count of words and groups in the **Text** (not the address or signature). Receiving operators use it to prove they copied the message exactly — if your check says 10 and they counted 9, something was dropped. As you type the Text, the green **Check: N** readout updates live, and the same number appears in the preamble. Each run of characters separated by a space counts as one — a word, an initial, or a number group each count once — which is the standard counting convention. You never have to count by hand.

> **The check must match the text.** — Because the window always computes the check from the words you actually typed, it can never disagree with your message — edit the Text and the check re-counts itself. If a receiving station gives you a different count, re-read the message together word by word to find the difference; don't just change the number.


## Precedence

Precedence tells every operator how urgent the message is, so the most important traffic moves first. On the form the window writes the standard letter (or the full word for Emergency):

| Precedence | On the form | What it means |
| --- | --- | --- |
| **Emergency** | EMERGENCY | Any message about the immediate safety of life or protection of property. Spelled out in full, never abbreviated. Handled first, ahead of everything. |
| **Priority** | P | Important messages with a time limit — official traffic during an emergency, press, and urgent personal messages tied to an incident. |
| **Welfare** | W | An inquiry about, or a reassurance from, someone in an affected area. Handled after Emergency and Priority. |
| **Routine** | R | Everyday traffic — most messages, including greetings and ordinary personal messages. The default. |


## Handling Instructions

The optional **Handling** field carries an ARRL handling instruction — an 'HX' code that tells relaying and delivering stations to do something special with the message. Use one only when there's a real need; leave it blank otherwise. Type the code (for example `HXG`) into the box. The standard codes are:

| Code | Meaning |
| --- | --- |
| **HXA** | (followed by a number) Collect landline delivery authorized within that many miles; if farther, get the originating station's okay first. |
| **HXB** | (followed by a number) Cancel the message if not delivered within that many hours of filing, and tell the originating station. |
| **HXC** | Report the date and time of delivery back to the originating station. |
| **HXD** | Report to the originating station which station you received it from and when, and which station you sent it to (or how you delivered it). |
| **HXE** | The delivering station should get a reply from the addressee and originate it as a new message back. |
| **HXF** | (followed by a number) Hold delivery until the given date. |
| **HXG** | Delivery by mail or toll call is not required; if there'd be a toll or other cost, cancel the message and tell the originating station. The most common everyday code. |


## TEST and ARL Messages

Two toggles under the Signature box handle special cases:

- **TEST (exercise)** — turn this on for drill or exercise traffic. The word **TEST** is added in front of the precedence in the preamble (for example 'NR 207 TEST R …'), which marks the message as not real so nobody mistakes an exercise for an actual emergency.
- **ARL numbered** — turn this on when your text uses ARRL numbered radiograms (standard pre-written message texts, like 'ARL FORTY SIX' for a holiday greeting). The check is then prefixed with **ARL** (for example 'ARL 5'), which warns the receiving operator that the text contains numbered-message codes to translate.
- **Received (not originated)** — turn this on when you're logging a message you copied off the air rather than one you wrote. It's saved to the log marked 'Received' so your log shows which messages you originated and which you handled for someone else.


## The Live Preview

The **Preview** pane on the right shows the finished radiogram — preamble, address, text, and signature — exactly as it will read, and it updates as you type. Use it to check that the preamble looks right and the message reads cleanly before you save or send. It's shown in a fixed-width font so the columns line up the way a written radiogram does.


## The Message Log

Every message you save appears in the **Message log** on the left, newest at the bottom. Each row shows a one-line summary (number, precedence, addressee, check, and status) with the full formatted preamble beneath it, and four buttons:

| Button | What it does |
| --- | --- |
| **Mark sent** | Records that you've passed the message on. The row's status changes to 'Sent'. |
| **Delivered** | Records that the message reached its addressee. The status changes to 'Delivered'. |
| **Save…** | Writes this message to a file you choose (see below). |
| **Delete** | Removes the message from the log. |

The log is remembered between sessions, so your traffic history and the next message number are still there the next time you open the window.


## Saving and Printing a Message

Click **Save…** on any logged message to write it to a plain-text file wherever you choose. The file contains two forms of the message: the **printable form** (the boxed radiogram layout, good for handing to someone or filing) and the **sending form** (the message laid out with the 'BT' breaks between parts and an 'AR' at the end — the exact sequence you voice or send on the air). Open or print the file from any text editor.

> **What "BT" and "AR" mean.** — These are **prosigns** — shorthand signals used when sending traffic. **BT** is the "break" that separates the parts of a radiogram (preamble from address, address from text, text from signature). **AR** means "end of message." They appear in the sending form so you know exactly what to transmit between the parts.


## Troubleshooting

- **"Save to log does nothing."** The **Text** box is empty — type the message before saving. The status line at the bottom says so.
- **"The Station shows '(set your callsign in Settings)'."** The window takes your station of origin from your callsign in **Settings → My Station**. Set it there and reopen the window.
- **"The check looks wrong."** It counts the words in the **Text** only — not the address, the signature, or the preamble. Extra spaces and line breaks don't change the count. If a receiving station's count differs, compare the text word by word rather than editing the number.
- **"How many words should the text be?"** Traditionally about 25. Longer is allowed, but short, plain messages relay most reliably. Spell punctuation out — use the word 'X' for a period and 'QUERY' for a question mark.
- **"The message number jumped."** It steps up by one every time you save, which is normal. To restart numbering (for a new month, say), set the **Number** by hand and click **Save place/number**.
- **"I want the on-air version, not the printed one."** Click **Save…** — the file holds both the printable form and the sending form (with BT/AR), so scroll down in the saved file for the sending version. The right-hand Preview shows the printable form.

The next chapter covers Go-Kit Banks — named, portable sets of channels you carry into the field.


# 67. Go-Kit Banks

*Keep a named set of channels ready for each place you operate — the county net, SKYWARN, Field Day — jump to any of them with one click, share the whole set as a file, and move frequencies to and from an ICS 217A radio-resource worksheet.*

> **In a nutshell** — Open **Go-Kit Banks** from the **TOOLS & SETUP** menu. Click **Add** to make a bank (for example 'County ARES'), then add the frequencies you use for that deployment — each with a name, mode, and an optional repeater tone. Click **Apply** on any channel and the radio jumps to it. Use **Export bank (share)…** to save the whole set as a file you can back up or hand to another operator, and **Import bank…** to load one someone sent you. Applying a channel only tunes the radio — it never transmits.


## What a Go-Kit Bank Is

A **go-kit** is the portable radio kit an operator grabs when they deploy — to a shelter, an emergency operations center, a public-service event, or a camping spot for Field Day. A **go-kit bank** is the list of frequencies that go with a particular deployment: the local repeaters, the simplex calling channels, the net frequencies, and the traffic frequencies you'll need for that job, gathered under one name. Instead of hunting for the right frequency when you arrive somewhere, you open the bank for that deployment and everything is in front of you.

You can keep as many banks as you like — one for each place or role you operate. Pick a bank from the list and its channels appear; click any channel's **Apply** button and the radio tunes straight to it. Because a bank is just data, you can also save it to a file to back it up or share it, so a whole club can run from the same standard set of frequencies.


## How It Differs from Profiles and Memory Channels

IcomRigControl has three ways to recall a frequency, and they do different jobs:

| Feature | What it's for |
| --- | --- |
| **Operating Profiles** | A flat list of individual one-click setups ('20m FT8', '40m SSB'). Best for your everyday favorites, not tied to any deployment. |
| **Memory Channels** (Memory editor) | Writes the radio's own memory banks, with tones and offsets. Best for storing channels permanently in the radio itself; see the Memory Channels chapter for the hardware notes. |
| **Go-Kit Banks** (this window) | Named *groups* of channels for a deployment, that you can carry as a file. Best for 'everything I need for the county net' and for sharing a standard set across a team. |

Go-Kit Banks and Operating Profiles both just retune the live radio — they don't change the radio's stored memory. The difference is that a go-kit bank groups channels under a deployment name and can be exported and shared as a unit, which profiles can't.


## Opening the Window

On the dashboard, open the **TOOLS & SETUP** menu and click **Go-Kit Banks**. A window titled **Go-Kit Banks** opens and stays open beside the dashboard. The list of banks is on the left; the selected bank's channels and controls are on the right.

![The Go-Kit Banks window: on the left, a list of banks with a channel count under each, an 'Add' box, and Delete bank / Import bank buttons; on the right, the selected bank's name and notes with Export buttons, an 'Add a channel' form (Name, Frequency, Mode, PL Hz, Note), and the channel list with Apply and Delete on each row.](images/8110-go-kit-banks_01.png)


## Creating a Bank

In the box at the bottom-left, type a name for the deployment — for example 'County ARES', 'SKYWARN Net', or 'Field Day 2026' — and click **Add**. The new bank appears in the list and is selected, ready for you to add channels. If you leave the name blank it's called 'New Bank'; a duplicate name gets a '(2)' added so each bank is distinct.


## Adding Channels

With a bank selected, fill in the **Add a channel** form on the right and click **Add channel**. Only the frequency is required.

| Field | What to put |
| --- | --- |
| **Name** | A short label, for example '2m Calling' or 'W9XYZ Repeater'. Optional — if you leave it blank, the frequency is used as the name. |
| **Frequency** | The frequency in megahertz, for example `146.520`. You can also type the grouped form `146.520.000`. Required. |
| **Mode** | The operating mode — FM for most VHF/UHF repeater and simplex work, USB/LSB for voice on HF, and so on. |
| **PL Hz** | The repeater's **CTCSS** (Continuous Tone-Coded Squelch System) tone, also called a **PL** tone — the sub-audible tone a repeater needs to hear to open. Optional; type the number like `100.0`. It is shown as a reminder (see the note below). |
| **Note** | Anything you want to remember about the channel — 'county EOC repeater', 'wide-area', 'simplex tactical'. Optional. |

Each channel you add appears in the list below, and the bank is saved right away. There's no limit to how many channels a bank can hold.


## Applying a Channel to the Radio

Click **Apply** on any channel and the radio immediately tunes to that frequency and switches to that mode. This is the whole point of a go-kit bank — when you deploy, open the bank and tap your way to the frequency you need. The status line confirms what you tuned to.

> **Apply tunes — it does not transmit, and does not set the tone.** — Applying a channel changes the radio's **frequency and mode** only. It never keys the transmitter. For an FM repeater, the **PL tone** is shown as a reminder — set it on the radio itself (the radio's own menu, or the Memory editor) for that repeater. Applying a go-kit channel deliberately doesn't write the tone, because that is a memory-channel operation with its own hardware behavior (see the Memory Channels chapter).


## Bank Notes

Each bank has a **Notes** box at the top-right — use it for anything about that deployment: the net schedule ('Tue 1900 local on the 146.94 machine'), what's physically in the go-kit, contacts, or reminders. Type your notes and click **Save notes**. The notes travel with the bank when you export it, so a shared bank can carry its own instructions.


## Exporting a Bank (Sharing and Backup)

A bank can be saved to a file three ways, using the buttons by the bank name:

| Button | What you get |
| --- | --- |
| **Export bank (share)…** | Saves the bank as a small data file (ending in .gokit.json) that holds everything — name, notes, and every channel. This is the file to back up or send to another operator, because it can be **imported** back into IcomRigControl exactly as it was. |
| **Export as text** | A neatly aligned, printable channel list — good for taping inside the go-kit lid or handing out on paper. |
| **Export as CSV** | A spreadsheet file (**CSV** means comma-separated values) — open it in Excel, Numbers, Google Sheets, or LibreOffice to edit or print, or to paste into another program. |

Each button opens a normal Save dialog where you choose the folder and name. The share file is the one to keep for backup; the text and CSV are for reading and printing (they can't be imported back).


## Importing a Bank

Click **Import bank…** (bottom-left) to load a bank someone shared with you, or one you backed up. Pick the .gokit.json file in the dialog; the bank is added to your list (with a '(2)' added to the name if you already have one with the same name) and selected, so you can use it right away. If the file isn't a go-kit bank, the status line says so and nothing changes.

> **A safe way to share frequencies.** — Because a bank is a plain data file, a net manager or EC can build the official county go-kit bank once and send the file to everyone, so the whole team runs from the same frequencies, names, and tones. Importing never overwrites your existing banks — it always adds a new one — so you can import a shared bank and keep your own.


## The ICS 217A Radio-Resource Worksheet

Go-Kit Banks is also where IcomRigControl works with the **ICS 217A**. The **Incident Command System (ICS)** is the standard way agencies organize an emergency response, and the **ICS 217A, the Communications Resource Availability Worksheet**, is its master radio-resource list — a single sheet of every frequency and channel that might be used on an incident, with who may use each one, the tones, and whether each is analog or digital. Think of it as the radio resource guide the Communications Unit builds and hands out, and that the ICS 205 (the actual radio plan for one shift) is drawn from.

The connection to go-kit banks is simple: a 217A worksheet and a go-kit bank are two views of the same thing — a list of frequencies. So IcomRigControl lets you move a list **both ways**: turn a bank you've built into a 217A worksheet to hand to the Communications Unit, or load a 217A worksheet someone gave you into a new bank so you can tune to its channels. You can build the worksheet first and load it into the radio, or build the bank first and print the worksheet — whichever order suits you.

> **Where the 217A lives.** — There is no separate ICS 217A window — it is built into Go-Kit Banks, because the worksheet is just a list of channels. The **export** buttons are beside each bank's other Export buttons; the **Import ICS 217A…** button is on the left, under Import bank.


## Exporting a Bank as an ICS 217A Worksheet

With a bank selected, two buttons in the bank's Export row write it out as an ICS 217A:

| Button | What you get |
| --- | --- |
| **Export as ICS 217A (text)** | A printable worksheet laid out in the standard 217A columns — good for handing to the Communications Unit or filing with the incident paperwork. |
| **ICS 217A (CSV)** | The same worksheet as a spreadsheet file (**CSV**, comma-separated values) you can open in Excel, Numbers, or LibreOffice to finish filling in and print. |

Each channel in the bank becomes one resource row, using the official 217A columns: Channel Configuration, Channel Name/Trunked Radio System Talkgroup, Eligible Users, RX and TX Frequency (with the N or W narrowband/wideband marker), RX and TX Tone/NAC, Mode, and Remarks. The frequency is written in megahertz to four decimal places, the 217A convention. Because a go-kit channel only holds a working frequency, a mode, and an optional tone, the columns a bank doesn't carry — Eligible Users, the transmit split, and so on — come out blank for you to fill in on the sheet. Your callsign (from **Settings → My Station**) is filled in as the preparer, and the bank name is used as the incident name; edit those in the saved file to match the real incident.

> **Analog and digital on the worksheet.** — On a 217A, **Mode** is **A** (analog), **D** (digital), or **M** (mixed). IcomRigControl writes your FM and SSB and CW channels as **A**, and a **D-STAR (DV)** channel as **D** (and marks its configuration as D-STAR so it reads back correctly). That is all these radios do — they are not DMR, P25, or trunked radios.


## Importing an ICS 217A Worksheet (and the Radio-Fit Filter)

Click **Import ICS 217A…** (on the left, under Import bank) to load a worksheet into a new bank. Pick a **CSV** file (the reliable format — export your master 217A from a spreadsheet as CSV) or a fillable **PDF** 217A; the channels land in a new bank named after the file, selected and ready to use. A starter template you can fill in is included with the program at samples/ICS-217A-template.csv.

Here is the important part, and the reason this isn't just a plain import. A real master 217A usually lists far more than your radio can do — the whole county's communications, including **public-safety digital and trunked systems** your Icom simply cannot operate. So IcomRigControl **filters the worksheet to fit the radio you've selected in Settings** and loads only the channels this radio can actually use. Everything it leaves out is listed, with the reason, in an **ICS 217A import report** panel on the left, so you can see exactly what didn't load and why. A resource is left out when either of these is true:

| Left out when… | Why | Example |
| --- | --- | --- |
| The **mode** isn't one your radio can operate | The IC-7300, IC-7300MK2, and IC-705 do FM, SSB, CW, AM, and RTTY (the IC-705 adds D-STAR). They do not do **DMR** (Digital Mobile Radio), **P25** (Project 25, which includes StarCom-type systems), **NXDN**, or **trunked** talkgroups. | A StarCom21 P25 talkgroup, or a DMR channel, is skipped on every model. |
| The **frequency** is outside your radio's tuning range | The IC-7300/MK2 are HF + 6 m only; the IC-705 adds 2 m and 70 cm. A channel the radio can't tune to can't be used. | A 2 m channel is skipped on the IC-7300 (no 2 m hardware) but kept on the IC-705; a 700/800 MHz channel is skipped on both. |

A **D-STAR (DV)** channel is a special case: it is kept only on the IC-705 (the one model that does D-STAR) and skipped with a clear note on the others. A row that is only a trunked talkgroup with no real frequency is skipped too, because there is nothing to tune to. Everything the radio **can** use is loaded, with its tone carried over as a reminder — exactly as if you'd typed the channels in by hand.

> **This is on purpose — it protects you from bad channels.** — The filter means you can keep one big master ICS 217A with all your area's resources in it — amateur, DMR, StarCom, everything — and import the very same file whether you're using the IC-7300 or the IC-705. Each radio takes only what it can actually do; nothing it can't operate ever ends up in a bank where tapping Apply would send the radio somewhere useless. Change the radio model in **Settings** and import the same worksheet again to get that radio's set.

The import never changes the worksheet file and never overwrites your other banks — it always adds a new one, so you can import the same master 217A as often as you like.


## Deleting Banks and Channels

To remove a single channel, click **Delete** on its row. To remove a whole bank, select it and click **Delete bank** (bottom-left). Both take effect immediately and are saved. There's no undo, so export a bank first if you might want it back — and remember that deleting a bank here only removes it from IcomRigControl; any file you exported is untouched.


## Troubleshooting

- **"Add channel does nothing."** Either no bank is selected (add or pick one on the left first), or the **Frequency** box is empty or unreadable — type it as `146.520` (MHz) or `146.520.000`. The status line says which.
- **"Apply tuned the radio but the repeater won't come up."** Applying sets frequency and mode only, not the PL tone. Set the repeater's tone (shown as a reminder on the channel) on the radio, and check you have the right offset/duplex for that repeater.
- **"I imported a file but nothing appeared."** The file wasn't a go-kit bank — only files exported with **Export bank (share)…** (the .gokit.json kind) can be imported. A text or CSV export can't be read back in.
- **"My banks are gone after reinstalling / on another computer."** Banks are stored with the program's settings on that computer. To move them, **Export bank (share)…** each one and **Import bank…** on the other machine — that's also the way to back them up.
- **"The frequency shows a different number than I typed."** The window stores whole hertz and shows the grouped form (146.520.000 MHz). Typing `146.520` means 146.520000 MHz, which is 146,520,000 Hz — the same channel, just shown grouped.
- **"I imported an ICS 217A and some channels are missing."** That's the radio-fit filter doing its job. Open the **ICS 217A import report** on the left — it lists every resource that was left out and why (a mode your radio can't do, like DMR or P25/StarCom, or a frequency outside its range). This is deliberate, so your radio never gets a channel it can't use.
- **"A 2 m or 70 cm channel didn't import."** Those bands exist only on the IC-705. If **Settings** has the IC-7300 or IC-7300MK2 selected, VHF/UHF channels are skipped because that radio has no 2 m/70 cm hardware. Set the model to IC-705 and import again.
- **"My D-STAR channel was skipped."** D-STAR (DV) works only on the IC-705. On the IC-7300/MK2 it is left out, which the import report notes.
- **"Importing my 217A PDF found nothing."** The PDF must be a fillable form (with real form fields), not a scan or a flattened printout. Export the worksheet from your spreadsheet as **CSV** instead — that's the reliable path (template at samples/ICS-217A-template.csv).

The next chapter begins the reference section, starting with the complete Settings reference.


# 68. Settings Reference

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
| Connection Mode | Demo (no hardware), Serial (local USB radio), Network (the radio's own Ethernet or Wi-Fi port — IC-7300MK2 or IC-705), or Remote (connect over the network to a headless server). Takes effect after an app restart. |
| Serial Port | For Serial mode: the radio's port. Pick from the list or type it (COM3 on Windows, /dev/tty.usbserial-… on macOS/Linux). Refresh re-scans. |
| Radio Address (Network mode) | For Network mode: the radio's own IP address, e.g. 192.168.1.50 (shown in the radio's network settings). |
| Control Port | For Network mode: the radio's control port, 50001 unless you changed it on the radio. |
| Network User Name | For Network mode: the radio's Network User1 ID, exactly as set on the radio. |
| Network Password | For Network mode: the radio's Network User1 password, shown masked and kept in the private secrets file. Not your Wi-Fi password. |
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
| Main window layout | **Classic front panel** (the front panel with the Radio Controls drawer) or **Console (big display, meters, dial and knobs)**. Both control the radio the same way; the Console layout chapter shows the second one. The change applies as soon as you click **Save Settings**. A fresh install uses **Classic front panel**. |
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
| Audio Output Device | The sound device wired to the radio (its USB audio, or a soundcard on the mic/data port) — used for all AFSK transmit (beacon, APRS messages, RTTY). In Network mode the list also offers **Radio over the network (Network mode)**, and leaving this on the system default uses it. |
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

Settings are kept in two files in a private settings folder — on Windows **%APPDATA%\IcomRigControl**, on a Mac **~/Library/Application Support/IcomRigControl** (Finder → Go → Go to Folder), on Linux **~/.config/IcomRigControl**: **settings.json** for your preferences, and **secrets.json** for your passwords, API keys and access tokens. They are not in Documents, which OneDrive or iCloud Drive may copy to the cloud. You normally never touch them — the app reads and writes them — but knowing where it is helps for backups (see the Files, Folders & Backups chapter). If settings.json is missing or damaged, the program simply falls back to sensible defaults rather than failing, so a lost settings file costs you your preferences, not the ability to run.


## Troubleshooting

- **"I changed the radio model but nothing happened."** The radio model takes effect after restarting the program — its note says so. Restart IcomRigControl.
- **"My settings reset to defaults."** The settings file may have been deleted or corrupted (the app falls back to defaults in that case). Re-enter them and Save; use the Backup and Restore window to keep a copy if you've invested a lot of configuration.
- **"I can't see the Serial Port in the list."** Plug the radio in, then click Refresh. If it still doesn't appear, the USB driver may not be installed (see the Installation Guide).
- **"The Save button didn't seem to do anything."** Watch the status line under the button — it confirms the save. All sections save at once from that one button.
- **"A password shows as asterisks — did it save?"** Yes; password fields are masked on screen but stored. Re-type it if you're unsure and Save again.
- **"Changing a setting in another window and then saving Settings lost it."** This shouldn't happen — Settings preserves other windows' values. If you ever see it, report it; the program is specifically built to load-then-modify to prevent exactly that.
- **"Where do I set the CW pitch / web port / RTTY reverse?"** In those features' own windows, not here — see the table above.

The next chapter is a consolidated Troubleshooting & FAQ covering the whole program.


# 69. Troubleshooting & FAQ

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


# 70. Glossary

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


# 71. Keyboard & Navigation Reference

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

The next chapter is the Macro Command Card — the whole macro language on one page for quick reference.


# 72. Macro Command Card (Quick Reference)

*The whole macro language on one page, for when you are writing a macro and just need a reminder.*

> **In a nutshell** — This is the pocket version of the Macros & Scripts chapter: every command on one page. Write one command per line; capitals do not matter; lines starting with `#` or `//` are notes. Full explanations and ready-made examples are in the Macros & Scripts chapter.


## The Commands At A Glance

| Command | Example | What it does |
| --- | --- | --- |
| **FREQ** | FREQ 14.074 | Set frequency. Dot = MHz; plain number = Hz. |
| **MODE** | MODE USB | Set mode: LSB, USB, AM, CW, RTTY, FM, CW-R, RTTY-R, DV. |
| **PTT** | PTT ON / PTT OFF | Key / unkey the transmitter. |
| **CW** | CW CQ DE KE4CON K | Send text on the radio's CW keyer (up to 30 characters). |
| **WAIT** | WAIT 2 / WAIT 500ms | Pause. Plain number = seconds; add ms for milliseconds. |
| **FILTER** | FILTER 2 | Pick IF filter 1, 2, or 3. |
| **SPLIT** | SPLIT ON / SPLIT OFF | Split operation on or off. |
| **POWER** | POWER ON / POWER OFF | Radio power (ON only works from standby). |
| **SAY** | SAY Ready to go | Speak the words aloud on the PC. |
| **LOG** | LOG Starting | Write a note in the run log (does not touch the radio). |


## REPEAT In One Line

Put lines between `REPEAT n` and `END` to run them n times; use `REPEAT FOREVER` to loop until you press Stop. REPEAT blocks can be nested, and each REPEAT needs its own END.

```
REPEAT 3
  CW CQ DE KE4CON K
  WAIT 3
END
```


## A Tiny Example

```
# Go to 20 m FT8
FREQ 14.074
MODE USB
LOG Ready
```


## The Three Things To Remember

- **One command per line,** top to bottom.
- **Save checks every line** — if it will not save, the run log says what to fix and on which line.
- **Safety still applies** — Receive-Only and the SWR guard block keying, and a macro always unkeys when it ends.

The next chapter covers where the program keeps its files, and how to back them up.


# 73. Files, Folders & Backups

*Where the program keeps everything, and how to keep it safe.*

> **In a nutshell** — IcomRigControl keeps your **data** — logs, recordings and decoded text — in **Documents → IcomRigControl**, and your **settings** in a separate, private settings folder (on Windows, **%APPDATA%\IcomRigControl**; on a Mac, **~/Library/Application Support/IcomRigControl**; on Linux, **~/.config/IcomRigControl**). The easiest complete backup is the **Backup and Restore** window, which takes both. Your contacts (the log) are the most important thing in it — this program treats its own log as the backup of record, so guarding that folder guards your logging.


## The Two Folders: Your Data and Your Settings

IcomRigControl keeps everything it saves in two folders. Your **data** — logs, recordings and decoded text, the things you open and copy — is in **Documents → IcomRigControl**. Your **settings** are in a private settings folder: on Windows, **%APPDATA%\IcomRigControl** (type that into the File Explorer address bar and press Enter); on a Mac, **~/Library/Application Support/IcomRigControl** (in Finder, choose Go → Go to Folder and type that); on Linux, **~/.config/IcomRigControl** (a hidden folder in your home folder). There are no registry entries. The **Backup and Restore** window shows both folders at the top.

> **Why settings are not in Documents.** — Documents is often copied to the cloud by OneDrive (Windows) or iCloud Drive (Mac), and your settings hold passwords. Keeping them in the private settings folder keeps those passwords on your computer. Older versions kept settings.json in Documents → IcomRigControl; the first time this version starts, it moves the file to the settings folder by itself, checks the copy, deletes the old file, and leaves a short note called settings-moved.txt in its place.

> **How to open it quickly.** — Several windows have an Open folder button that jumps straight to the relevant location — the Band DVR's recordings manager is one. You can also open your Documents folder in your file browser and look for the IcomRigControl folder inside it.


## What's in Each Folder

| Item | What it is |
| --- | --- |
| Logs\ | Your QSO logs (ADIF files) and the CSV activity log. |
| Recordings\ | Continuous Band DVR recordings (WAV). |
| QsoAudio\ | Short per-QSO audio clips attached to logged contacts (WAV). |
| Decoded\ | Saved CW and RTTY decoded-text files (TXT). |

Folders are created as needed — if you've never used the Band DVR, for example, you may not have a Recordings folder yet. That's normal.


## settings.json and secrets.json — Your Configuration

These two files, in the settings folder, hold everything you've configured. **settings.json** has radio model and connection, APRS beacon details, callsign-lookup credentials, LoTW and HRD paths, N1MM/WSJT-X settings, and the preferences owned by other windows (CW pitch, web-remote port, scheduled tasks, and so on). **secrets.json** has only your passwords, API keys and access tokens (QRZ, HamQTH, Club Log, eQSL, Cloudlog, QRZ Logbook, MQTT, and the remote and web-remote tokens). The program reads both at startup and writes both when you save.

> **It contains secrets — handle it accordingly.** — secrets.json holds your passwords and tokens so the program can use them. It stays on your computer, and on a Mac or Linux only your user account can read it. If you copy it for a backup, treat that copy as sensitive — don't post it publicly or email it around. If it's ever lost or corrupted, the program simply starts with defaults; you lose your settings, not the ability to run.


## The Logs Folder — Your Contacts

This is the most valuable folder. Each session creates a timestamped **ADIF** log file (named like qsolog_YYYYMMDD_HHMMSS.adi) containing the contacts from that session, written through as you log so nothing is held only in memory. ADIF is the universal log format, so these files import into any other logging program, LoTW, or an online logbook. The CSV activity log here is a plain, spreadsheet-friendly record as well.

> **This is the backup of record.** — The whole program is built around the idea that this local log always captures every QSO, no matter what any external program (HRD, N1MM, LoTW) is doing. That means these files are your authoritative record. Of everything in the IcomRigControl folder, the Logs folder is the one to be most sure you're backing up.


## Recordings and QSO Audio

The **Recordings** folder holds the continuous Band DVR recordings you made with Record to file, and the **QsoAudio** folder holds the short clips automatically saved for logged contacts (when the DVR was monitoring). Both are standard WAV files any media player opens. They're stored at a reduced sample rate to keep them compact (about 1.3 MB per minute), but recordings still add up over time — the Band DVR's recordings manager lets you review, play, and delete them, and shows the total size.

These are the one part of the folder that can grow large. If disk space is a concern, prune old recordings periodically (or leave continuous recording off and rely on instant replay, which uses no disk).


## Decoded Text

When you click Save in the CW Decode or RTTY Decode window, the decoded text is written here as a timestamped TXT file (for example CW_… or RTTY_…). These are plain text you can open, print, or paste elsewhere — the cross-platform way to keep a copy of what you copied off the air.


## Cloud-Sync Folders (OneDrive / iCloud)

> **Your Documents folder may already be in the cloud.** — On Windows, Documents is often redirected into OneDrive; on a Mac it may be in iCloud Drive. That means your Documents → IcomRigControl folder — logs and recordings — may be syncing to the cloud automatically. This can be a convenient free backup, but be aware that your recordings (which can be large) will upload. Your settings and passwords are not in Documents, so they do not go to the cloud this way. If you'd rather keep recordings off the cloud, check where the folder actually lives (the Open folder buttons show you) and adjust your cloud-sync settings.

There's a related, purely practical point: because the real location can be a cloud-redirected path, if you're ever hunting for a file by hand, use the in-app Open folder buttons rather than assuming a fixed path — they take you to exactly where the files are on your system.


## Backing Up

The simplest complete backup is the **Backup and Restore** window (previous chapters), which puts your data and your settings into one ZIP file. To copy by hand instead, copy both folders — **Documents → IcomRigControl** and the settings folder — to another drive or a USB stick.

1. Close IcomRigControl (so files aren't being written during the copy).
2. Open your Documents folder and find the **IcomRigControl** folder.
3. Copy it to your backup location (external drive, USB stick, or a cloud folder). Then copy the settings folder the same way (on Windows, type %APPDATA%\IcomRigControl in the File Explorer address bar).
4. For logs specifically, you can also back up just the **Logs** folder more often — it's small and it's the thing that matters most.
5. Do this on a schedule that matches how active you are — after a big contest or a busy week, at least.

> **Export to LoTW/other logs is a backup too.** — Uploading your contacts to LoTW, or importing the ADIF files into another logger, effectively creates additional off-machine copies of your log. That doesn't replace a folder backup, but it means your contacts exist in more than one place — exactly the resilience this program is built to encourage.


## Restoring and Moving to a New Computer

1. Install IcomRigControl on the new computer (see the Installation Guide).
2. Run it once and close it, so it creates its folders.
3. Restore your backup ZIP with the Backup and Restore window, or copy your backed-up data into Documents → IcomRigControl and your settings.json and secrets.json into the settings folder, replacing what's there.
4. Start the program — your settings, logs, and recordings are now present.
5. Re-check the Serial Port setting (port names differ between computers) and any absolute paths like the TQSL or HRD paths, which may be different on the new machine.

> **Paths may need a quick re-check.** — Most settings carry over verbatim, but a few point to locations on the specific machine — the radio's serial port, the TQSL executable path, and the HRD database path. After restoring, open Settings and confirm those three match the new computer.


## Troubleshooting

- **"I can't find the IcomRigControl folder."** Use an in-app Open folder button (e.g. in the Band DVR), or search your computer for 'IcomRigControl'. On Windows it may be under OneDrive\Documents; on a Mac under iCloud Drive.
- **"My settings disappeared."** settings.json in the settings folder was likely deleted or corrupted; the app falls back to defaults. Restore it from a backup, or re-enter and Save. If you just updated and see settings-moved.txt in Documents → IcomRigControl, your settings were moved, not lost — the note says where.
- **"My log files aren't where I expected."** They're in the Logs subfolder of the IcomRigControl folder — which may be a cloud-redirected Documents path. Let an Open folder button take you there.
- **"Recordings are filling my disk (and my cloud)."** Prune them in the Band DVR recordings manager, and consider turning off continuous recording. Remember a cloud-synced Documents folder uploads them automatically.
- **"I restored a backup but the radio won't connect / TQSL won't run."** Re-check the machine-specific paths (Serial Port, TQSL path, HRD database path) in Settings on the new computer.
- **"Is it safe to copy settings.json and secrets.json to another machine?"** Yes, but secrets.json contains your passwords and tokens — treat the copy as sensitive and don't share it.

The final chapter lists the open-source components the program is built on, and the credits.


# 74. Licenses & Credits

*The open-source components the program is built on, the services it uses, and the acknowledgments.*

> **In a nutshell** — IcomRigControl is free and open-source, released under the GNU General Public License v3 (GPL-3.0-or-later). It's built on a small set of well-regarded open-source libraries — Avalonia (the cross-platform user interface), the CommunityToolkit MVVM helpers, NAudio (Windows audio), Microsoft.Data.Sqlite with SQLitePCLRaw (for the Ham Radio Deluxe bridge), and Concentus (a pure-C# Opus audio codec for remote audio). It also uses a few free online services (solar data, aprs.fi, ntfy) and works alongside ARRL's TQSL. The authoritative license text for each component ships with it; this chapter credits them.


## About the Program Itself

IcomRigControl is free to use and open-source, written by Jim, KE4CON. Being open-source means the source code is available to read, learn from, and extend — in the author's words, if you want it to do something more, you (or anyone) can add it. The program costs nothing and carries no subscription.

IcomRigControl is released under the GNU General Public License, version 3 (GPL-3.0-or-later). In plain terms, that means you are free to use it, study it, share it, and change it — and if you pass along your own modified version, you must make your changed source code available under the same terms, so the next person has the same freedoms you did. This is the same family of license used by much of the ham-radio software world (for example WSJT-X and fldigi) and by the author's companion program, APRS-Command. The complete, authoritative license text ships with the program in a file named LICENSE.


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
| Pat (la5nta/pat) | The Winlink radio-email engine, by Martin Hebnes Pedersen (LA5NTA). IcomRigControl bundles the Pat program and drives it from the Winlink window. Its full license text ships beside the program, in a 'pat' folder next to IcomRigControl. | MIT |


## A Note on the Licenses

A quick word on how these fit together. IcomRigControl's own code is GPL-3.0-or-later (see "About the Program Itself" above). The components in the table each keep their own, separate license — which is normal and perfectly compatible: a permissive component (MIT, Apache-2.0, BSD-style) can be used inside a GPL program freely. The MIT and Apache-2.0 licenses are permissive open-source licenses that allow the software to be used freely, including in a program given away for free like this one. Concentus is a C# port of the Opus codec and carries Opus's permissive, BSD-style license (with copyright held by the Xiph.Org Foundation, Skype Limited, and the Opus contributors). Pat, the Winlink engine the program bundles, is MIT-licensed by Martin Hebnes Pedersen (LA5NTA); it runs as a separate helper program, and its own license text ships in a folder named "pat" beside IcomRigControl.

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

One protocol the program uses is NOT published by its maker: Icom's network remote protocol, the one RS-BA1 uses to reach a radio's own network port (the IC-7300MK2's Ethernet jack, the IC-705's Wi-Fi). Icom has never released a description of it. What IcomRigControl knows about it comes from two open-source projects that worked it out by careful study, and every detail was checked against both:

- **wfview** — the open-source remote-control program for Icom radios, by Elliott Liggett (W6EL), Phil Taylor (M0VSE) and the wfview contributors (gitlab.com/eliggett/wfview). GPL-3.0, the same license as IcomRigControl. Its source was the main reference for the network connection.
- **kappanhang** — an open-source IC-705 network client by Norbert Varga (HA2NON) and Akos Marton (ES1AKOS) (github.com/nonoo/kappanhang). MIT. It was the second, independent source, and its recorded radio traffic is used in IcomRigControl's own tests.


## Thanks

Thanks to the authors and maintainers of every open-source component above, to the amateur-radio organizations that publish the open standards the program relies on, and to the operators whose feedback shapes it. Above all, IcomRigControl exists in the spirit of amateur radio's long tradition of building, sharing, and helping — a free tool, openly built, for the community that inspired it. 73.

> **This completes the manual.** — You've reached the end of the IcomRigControl User Manual. From here, the best teacher is operating: connect the radio, watch the waterfall, make a contact, and let the features reveal their value in use. Keep this manual handy for the details, and refer to the Installation Guide for setup and the Programming Guide if you want to understand (or extend) how it all works. 73 and good DX.
