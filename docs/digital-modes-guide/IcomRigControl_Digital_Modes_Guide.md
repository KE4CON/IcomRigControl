# IcomRigControl Digital Modes Operating Guide

*How to run every in-app digital mode — CW, RTTY, the PSK family, MT63, Feld-Hell, SSTV, and FT8 via the rig server — step by step, with a worked on-air example for each.*

*Markdown is the living source of truth; the published PDF and Word carry the build date.*


---


# 1. Introduction — The Digital Modes, in a Nutshell

*What this guide covers, who it's for, and the one idea that ties every mode together.*

> **In a nutshell** — IcomRigControl can send and (for most modes) read the popular ham-radio **digital modes** — CW (Morse code), RTTY, PSK31 and its faster relatives, Olivia, Contestia, MFSK, DominoEX, THOR, Throb, MT63, Feld-Hell, SSTV (sending pictures), and FT8 — using nothing but your radio and its USB cable. There is **no extra program to install and no external modem (TNC) to buy**: the app makes the transmit tones itself and decodes the receive tones itself, straight through the radio's built-in USB sound card. Each mode has its own window, opened from the **DECODE & KEYER** group on the main dashboard (FT8 is the one exception — it runs in WSJT-X through the Rig Server). This guide walks you through every one, step by step, with a real on-air example for each.


## What This Guide Is

This is the **Digital Modes Operating Guide** for IcomRigControl — a separate book from the main User Manual, devoted entirely to operating on the air in the digital modes. The User Manual covers the whole program (tuning, the waterfall, logging, remote control, and so on); this guide zooms in on one thing: getting you on the air, making contacts, in each of the digital modes the program supports. If you want to chat keyboard-to-keyboard across the country on a few watts, read Morse code off the screen, check into an emergency traffic net, or let WSJT-X run FT8 through your radio, this is the book.

Digital modes are ways of sending text (and, in one case, a little picture) by turning your words into audio tones, feeding those tones to the radio, and letting the station at the other end turn the tones back into your words. Because the information is just audio, a computer can both create it and read it — which is exactly what IcomRigControl does. You hear these signals as whistles, warbles, chirps, and rushing-water sounds up and down the bands; this guide teaches you to work them.


## The One Big Idea: No Extra Software, No Modem

The single most important thing to understand before anything else is how IcomRigControl does digital modes, because it is different from the traditional setup and it makes your life much simpler.

The traditional way to operate digital modes needs three things: your radio, a separate piece of hardware called a **TNC (Terminal Node Controller)** or a sound-card interface to turn audio into data, and a separate software program (one for RTTY, another for PSK31, another for FT8, and so on). IcomRigControl collapses all of that into one program and one cable.

Your Icom radio — the IC-7300, IC-7300MK2, or IC-705 — has a **built-in sound card** that appears to your computer over the single USB (Universal Serial Bus) cable. That one cable carries both the control commands (tuning, mode, keying) and the audio (what the radio hears, and what you want the radio to transmit). IcomRigControl uses that audio directly: to **transmit**, it generates the mode's tones and plays them out to the radio; to **receive**, it listens to the radio's receive audio and decodes the tones into text. No TNC. No sound-card interface box. No second program for each mode.

> **Why this matters.** — Because every mode is built on the radio's own USB audio, the setup you do once (in the next chapter) is the **same for every mode**. Get the audio flowing in both directions and set your transmit level correctly one time, and CW, RTTY, PSK, MT63, Feld-Hell, and SSTV all just work. Learn the setup once; use it everywhere.


## Who This Guide Is For

This guide assumes you are comfortable turning your radio on and tuning it, but that you may be **brand new to digital modes**. Every step is spelled out, every button is named, and every mode chapter ends with a worked example that walks through a real contact from start to finish. You do not need to know any computer programming, any mathematics, or any of the theory behind how the modes work — though a short, plain-language explanation of each mode is included so you know what you're hearing and why you'd choose it.

The guide is written for IcomRigControl's three supported radios: the **Icom IC-7300**, the **IC-7300MK2**, and the **IC-705**. Everything here works the same across all three, because they all present the same USB sound card and the same control commands. Where a radio-specific detail matters, it is called out.


## Which Window Does What

Each digital mode has its own window, and all of them (except FT8) open from the same place: the **DECODE & KEYER** menu in the menu bar across the top of the main window. Here is the map:

| Button (dashboard) | Mode | Receive? | Transmit? | Guide chapter |
| --- | --- | --- | --- | --- |
| **CW Decode** | CW (Morse code) | Yes | Via the **Keyer** window | CW |
| **Keyer** | CW keyer memories | No | Yes (Morse) | CW |
| **RTTY Decode** | RTTY (radioteletype) | Yes | Yes (keyboard) | RTTY |
| **PSK31 Decode** | PSK31 to PSK250 / QPSK31 to QPSK250 | Yes | Yes (keyboard) | PSK family |
| **Text Modes** | Olivia, Contestia, MFSK, DominoEX, THOR and Throb | Yes | Yes (keyboard) | MT63 (last section) |
| **MT63 Transmit** / **MT63 Receive** | MT63 | Yes | Yes (keyboard) | MT63 |
| **Feld-Hell Transmit** / **Feld-Hell Receive** | Feld-Hell and six relatives | Yes (as a picture) | Yes (keyboard) | Feld-Hell |
| **SSTV Transmit** / **SSTV Receive** | SSTV (pictures) | Yes (auto-detects mode) | Yes (an image) | SSTV |
| **Rig Server** (REMOTE menu) | FT8 / FT4 / other data modes | In WSJT-X | In WSJT-X | FT8 via the rig server |
| **WSPR Transmit** / **WSPR Receive** | WSPR (propagation beacon) | Yes | Yes (beacon) | WSPR |

So: most modes both read and send — **CW, RTTY, PSK, the Text Modes (Olivia, Contestia, MFSK, DominoEX, THOR, Throb) and WSPR** have a decode window with a text display, and **MT63, Feld-Hell, and SSTV** have a separate Transmit window and a Receive window each (Feld-Hell receive shows a picture, SSTV receive paints the image and auto-detects the mode). Only **FT8** is special — it isn't done inside IcomRigControl at all, but in the well-known program WSJT-X, with IcomRigControl acting as the radio WSJT-X talks to. That last arrangement is what the Rig Server chapter explains.

> **Why FT8 is handled differently.** — FT8 is a tightly-timed, automatically-sequenced mode that WSJT-X already does superbly and that nearly every operator in the world runs with WSJT-X. Rather than reinvent it, IcomRigControl lets WSJT-X use your radio *through* IcomRigControl (so your waterfall, meters, and logging keep running). You get the best FT8 software and IcomRigControl's safety and conveniences at the same time.


## How Each Mode Chapter Is Laid Out

Every mode chapter follows the same shape, so once you've read one you know where to find things in the others:

- **What it is / In a nutshell** — a plain-language description of the mode, what it sounds like, and when you'd use it.
- **Opening the window** — exactly which button to click and what you'll see.
- **Receiving** — how to read the mode (for the modes that decode).
- **Transmitting** — how to send the mode.
- **Controls reference** — a table naming every button and box in the window, with a plain-language 'what it means.'
- **An operating example** — a complete, realistic on-air contact, showing exactly what you type and click and what comes back.
- **Honest limitations** — what the mode (and the software) does well and where it struggles, told straight.
- **Troubleshooting** — a symptom-and-fix table for when something doesn't work.


## A Word About Safety Before You Transmit

Every mode in this guide can key your transmitter, so it is worth knowing — before you send a single tone — that IcomRigControl has two master safety controls that protect you and your radio, and that **every** transmit path in the program obeys them. The next chapter (Setup) explains both in full; they are introduced here so you meet them before you transmit.

- **Receive-Only (TX-Inhibit)** — the big red switch on the dashboard. When it's on, *nothing* in the program can key the radio: not PTT, not the CW keyer, not any digital-mode Send button, not even another program connected through the Rig Server. It's the one control that guarantees you're not going to transmit by accident.
- **The SWR (Standing Wave Ratio) guard** — a protective watchdog that cuts transmit if your antenna's SWR climbs too high while you're transmitting, so a bad antenna connection can't damage your radio's finals.

> **Transmit means transmit.** — When you click **Send** (or key up in any mode), you are putting a real signal on the air through your real antenna. Make sure you're on a frequency and band you're licensed and intend to use, your antenna (or a dummy load) is connected, and the frequency is clear before you transmit. The modes in this guide are polite, narrow, and legal when used correctly — but the responsibility to transmit cleanly and courteously is always the operator's.


## How to Use This Guide

If you are new to digital modes, read the next chapter (**Setup**) first and all the way through — it is the one-time station preparation that every mode depends on, and getting it right is the difference between easy success and hours of frustration. After that, jump straight to whichever mode you want to operate; the mode chapters stand on their own.

If you're already set up and just want a refresher on one mode, go straight to its chapter. Each one repeats the handful of setup reminders that matter for that mode (which sideband, how to watch your drive level), so you won't be caught out even if you skip around.

The two reference chapters at the end — a cross-mode **Troubleshooting & FAQ** and a **Glossary** — are there for when something misbehaves or you meet a term you don't know. The glossary spells out every abbreviation used in the book.

> **The golden rule for every digital mode.** — Keep your transmit audio **low**. The number-one cause of a bad digital signal — wide, splattery, hard to decode, and annoying to everyone near you on the band — is too much transmit audio over-driving the radio. In every mode, set your levels so the radio's **ALC (Automatic Level Control)** meter barely twitches. Low and clean beats loud and wide, every time. The Setup chapter shows you exactly how.

With that, let's set up the station. Turn to the next chapter.


# 2. Setup — Do This Once, Then Every Mode Works

*The one-time station preparation every digital mode depends on: sideband, audio both ways, drive level, and the safety switches.*

> **In a nutshell** — Four things, done once: (1) set the radio to **USB** (Upper Sideband); (2) make the **radio's USB audio** your computer's default **recording** device so the decoders can hear it; (3) choose that same radio USB audio as the **Audio Output Device** in IcomRigControl's **Settings** so transmit audio reaches the radio; (4) set your transmit drive **low** — so the radio's **ALC** meter barely moves. Then meet the two safety switches (**Receive-Only** and the **SWR guard**) and you are ready to operate any mode in this guide.


## Why This Chapter Comes First

Every digital mode in IcomRigControl rides on the radio's USB sound card — the audio going *in* to the computer so it can decode, and the audio coming *out* of the computer so the radio can transmit. That plumbing is identical for CW, RTTY, PSK, MT63, and Feld-Hell. Set it up correctly one time and all of them work. Skip it or get it wrong and *every* mode will misbehave in the same confusing way. So this chapter is the foundation — read it all the way through before you try to operate.

The whole setup uses **one USB cable** between the radio and the computer. That single cable carries two different things at once: the **control link** (the commands that tune the radio, change its mode, and key the transmitter) and the **audio** (what the radio is hearing, and what you want it to send). IcomRigControl uses both. You don't need any extra cables, a sound-card interface box, or a separate TNC (Terminal Node Controller).


## Step 1 — Connect the Radio and Confirm Control

1. Plug the radio into the computer with its USB cable and turn the radio on. (If this is the very first time, install the USB driver first — the Installation Guide covers that; the IC-7300/MK2 use a USB-B cable, and the IC-705 uses its own USB connector.)
2. Start IcomRigControl. In **Settings**, set **Connection Mode** to **Serial**, pick the radio's **Serial Port** from the list (click **Refresh** if it isn't shown), and choose the right **Radio Model** (IC-7300, IC-7300MK2, or IC-705).
3. Close Settings. The dashboard should show the radio's real frequency and mode, and the meters should respond. If the dial on screen matches the dial on the radio, control is working.

> **Control first, audio second.** — The control link (tuning and keying) and the audio are separate parts of the same USB connection. It's normal to get control working first and then set up the audio. If the frequency reads correctly on screen but a decoder shows nothing, the control link is fine and it's the **audio** that still needs setting up — that's steps 3 and 4.


## Step 2 — Set the Radio to the Right Sideband (USB)

Almost every HF (High Frequency) digital mode is operated on **USB (Upper Sideband)** — on *every* band, even the bands where voice would normally use Lower Sideband. This is a convention the whole digital world follows, so that everyone's tones come out the same way up and decode the same way. CW is the one exception (it has its own CW mode on the radio), and it's covered in the CW chapter.

1. On the radio (or from IcomRigControl's mode controls), set the mode to **USB**.
2. For the data modes specifically (RTTY, PSK, MT63, Feld-Hell), USB is correct on all bands. Do not switch to LSB on 40/80 meters the way you would for a voice contact — digital stays on USB.
3. Leave CW for its own chapter; for CW you'll use the radio's **CW** mode instead.

> **USB, always — and it matters most for QPSK.** — If a decoder shows pure garbage that never cleans up, the first thing to check is that the radio is on **USB**, not LSB. Most modes (PSK31, RTTY with its Reverse toggle) can be rescued if you're upside-down, but **the QPSK modes only work on the correct sideband** — both stations must be on USB. When in doubt: USB.


## Step 3 — Let the Computer Hear the Radio (Receive Audio In)

For the decoders (CW, RTTY, PSK) to read anything, the computer has to be able to *hear* the radio's received audio. That audio arrives over USB as a **recording** (input) device — on Windows it usually shows up with a name like 'USB Audio CODEC' or the radio's model name. IcomRigControl listens to your computer's **default recording device**, so the job here is to make the radio's USB audio that default.

1. On Windows, open **Settings → System → Sound** (or right-click the speaker icon in the taskbar and choose **Sound settings**).
2. Under **Input** (recording devices), find the radio's USB audio device — it may be called 'USB Audio CODEC', 'Microphone (USB Audio CODEC)', or your radio's name.
3. Set it as the **default** input device. (On macOS use **System Settings → Sound → Input**; on Linux/Raspberry Pi set the ALSA default or pass the device name to the headless options — see the Installation Guide.)
4. In IcomRigControl, open a decode window (for example **PSK31 Decode**) and click **Start**. If the radio is receiving a signal, you should see decoded text or at least activity. If nothing happens, the wrong input device is selected.

> **One audio device, shared.** — The waterfall, the CW/RTTY/PSK decoders, the Band DVR, and the phone/tablet web page all listen to this same radio audio. On Windows they can share it. On a **Raspberry Pi**, the ALSA sound system often hands the microphone to only one program at a time — so on a Pi, run just one audio feature at a time (close the web page or Band DVR before decoding, for example).


## Step 4 — Let the Computer Talk to the Radio (Transmit Audio Out)

To transmit a digital mode, IcomRigControl makes the mode's tones and plays them *out* to the radio's transmit audio input (the radio's ACC or USB MOD input, which over USB is simply the radio's USB audio playback device). You choose which sound device the program plays to with the **Audio Output Device** setting.

1. In IcomRigControl, open **Settings**.
2. Find **Audio Output Device** and choose the radio's USB audio device (the same radio USB audio, now as a *playback*/output device — often 'Speakers (USB Audio CODEC)' or the radio's name).
3. Save and close Settings.
4. Confirm the radio is set to take its transmit audio from USB. On the IC-7300/MK2 this is the menu setting that selects the USB (or ACC) input as the modulation source for data modes; on the IC-705 likewise. (Your radio's manual calls this the 'DATA MOD' or 'MOD Input' setting.)

> **Pick the radio, not your computer speakers.** — If **Audio Output Device** is left on your computer's ordinary speakers, then when you click Send the tones will come out of your **desk speakers** and the radio will transmit silence. The far end hears nothing, and you hear a burst of warble from your PC. Make sure Audio Output Device is the **radio's** USB audio, not the computer's speakers or headphones.


## Step 5 — Set Your Transmit Drive So ALC Barely Moves

This is the single most important adjustment in all of digital-mode operating, and it's where most newcomers go wrong. If your transmit audio is too loud, you over-drive the radio: your signal becomes **wide** (taking up far more of the band than it should), **splattery** (interfering with stations either side of you), and **harder to decode** (distortion wrecks the clean tones the far end needs). A quiet, clean signal is copied perfectly; a loud, distorted one is a menace. More audio is not more signal — it's just more distortion.

The way to set it right is to watch your radio's **ALC (Automatic Level Control)** meter. ALC is the radio's built-in compression that kicks in when the drive is too high; for a clean digital signal you want it **barely moving or not moving at all**.

1. Make sure the frequency is clear and your antenna (or a dummy load) is connected. Switch your radio's meter to show **ALC**.
2. Open the mode window you want to use and send a short test transmission (for PSK31, type a few characters and click Send; for a steady tone, any mode's Send works).
3. Watch the ALC meter as you transmit. Reduce the audio until ALC **barely twitches** — ideally it should stay at or near zero, just flickering at the very bottom of its scale.
4. Adjust the level in two places if needed: the **computer's output volume** for the radio's USB audio device (Windows Sound settings → Output → device properties → volume), and the **radio's own audio-input gain** for the data/USB input (its DATA or USB MOD LEVEL menu setting). Lower either or both until ALC is quiet.
5. Also check the radio's transmit **power** is set where you want it; drive level (ALC) and power output are separate — set the audio for clean ALC, then set power with the radio's RF Power control.

> **The ALC test in one sentence.** — If your ALC meter swings up when you transmit a digital mode, turn the audio down until it doesn't — then you have a clean signal that everyone can decode and nobody will complain about.


## Step 6 — Meet the Two Safety Switches

IcomRigControl has two master safety controls that protect you and your radio. Every transmit path in the program obeys both of them — the CW keyer, every Send button, PTT, and even another program connected through the Rig Server. It's worth knowing both before you transmit.


### Receive-Only (TX-Inhibit)

The **Receive-Only** toggle — also called **TX-Inhibit** — is the big red switch on the dashboard, and it is the single most important safety control in the program. When it is **on**, the whole program is locked out of transmitting: no mode's Send button, no keyer, no PTT, nothing, can key the radio. Un-keying and stopping are always still allowed (so turning it on while you happen to be transmitting drops you safely back to receive).

- Turn it **on** whenever you want to be certain you won't transmit — while you're learning a decoder, monitoring a net, or letting another program own the transmitter.
- A big red banner across the dashboard shows when it's on, so you can never be in doubt.
- It stays as you left it between sessions — if you quit with it on, it comes back on, by deliberate safety design. If a Send button 'does nothing,' check this switch first.


### The SWR Guard

The **SWR (Standing Wave Ratio) guard** watches your antenna match while you transmit. SWR is a measure of how well your antenna is accepting power; a high SWR means power is being reflected back toward the radio, which can damage its final amplifier over time. If the SWR climbs past the threshold you've set while you're transmitting, the guard **cuts transmit and engages Receive-Only** to protect the radio's finals. You clear the inhibit once you've fixed the antenna problem (a loose connector, the wrong band, an antenna that isn't tuned for that frequency).

> **You can leave Receive-Only on deliberately.** — Receive-Only is also how you let another program own transmit while IcomRigControl just watches and logs. Turn it on, and IcomRigControl will decode and log happily but never key — handy when you want a different program (or the Rig Server path) to do the transmitting.


## Where the Mode Windows Live

All of the digital-mode windows open from the menu bar across the top of the main window. The decode and keyer modes live together in one menu:

- In the **DECODE & KEYER** menu: **CW Decode**, **Keyer**, **RTTY Decode**, **PSK31 Decode**, **Text Modes (Olivia, MFSK, THOR…)**, **MT63 Transmit**, **MT63 Receive**, **Feld-Hell Transmit**, **Feld-Hell Receive**, **SSTV Transmit**, **SSTV Receive**, **WSPR Transmit**, and **WSPR Receive**. (The CW Trainer windows and the Voice Keyer live here too.)
- In the **REMOTE** menu: **Rig Server** and **Companion Programs** — the FT8 path (covered in its own chapter).

Every mode window is **non-modal**, which means the main dashboard — the meters, the transmit indicator, the PTT controls, and the red TX-Inhibit banner — stays visible beside it. You can keep a mode window open and still watch your radio's status on the dashboard the whole time.

![The DECODE & KEYER menu open in the menu bar — CW Decode, Keyer, RTTY Decode, PSK31 Decode, the MT63 / Feld-Hell / SSTV Transmit and Receive windows, and WSPR Transmit and Receive — with the REMOTE menu holding the Rig Server and Companion Programs.](images/02-decode-keyer-group.png)

![The dashboard meter switched to ALC during a test transmission, showing ALC barely moving — the target for a clean digital signal. (The red Receive-Only / TX-Inhibit banner is also visible across the dashboard when that switch is on.)](images/02-alc-meter.png)


## A One-Time Setup Checklist

| Done? | Setup step | How you'll know it's right |
| --- | --- | --- |
| ☐ | Radio connected, control working | The on-screen dial matches the radio; meters respond. |
| ☐ | Radio on **USB** (data modes) | Mode shows USB; decoders aren't upside-down. |
| ☐ | Radio USB audio is the default **input** device | A decoder shows activity when a signal is present. |
| ☐ | **Audio Output Device** = radio USB audio | A test Send makes the radio transmit (not your PC speakers). |
| ☐ | Transmit drive set low | **ALC barely moves** on a test transmission. |
| ☐ | You know where **Receive-Only** is | You can see the red banner toggle on and off. |


## Troubleshooting the Setup

- **"A decoder shows nothing at all."** The computer isn't hearing the radio. Check the radio's USB audio is your default **recording** device (step 3), and that you clicked **Start** in the decode window. On a Pi, close other audio features and try again.
- **"When I click Send, my PC speakers warble and the radio transmits silence."** The **Audio Output Device** is pointed at your computer speakers, not the radio. Fix it in Settings (step 4).
- **"The radio keys but the far end says my signal is wide/distorted."** Your drive is too high. Turn the audio down until **ALC barely moves** (step 5).
- **"The radio won't transmit at all when I click Send."** Check the red **Receive-Only** banner isn't on, and that the SWR guard hasn't tripped (step 6).
- **"Everything is upside-down / pure garble on USB."** Confirm USB (step 2). For RTTY, try the **Reverse** toggle. For QPSK, you *must* be on USB — there's no reverse rescue.
- **"Control works but there's no radio audio device in the list."** The USB driver may not be installed, or the radio's USB audio is disabled in its menu. See the Installation Guide for the driver, and enable the radio's USB audio/CODEC output.

With the station set up, pick a mode and turn to its chapter. We'll start with CW.


# 3. CW — Reading and Sending Morse Code

*Read Morse on the screen, tune onto a signal with Zero Beat and CW Auto, and answer with the keyer memories.*

> **In a nutshell** — CW (Continuous Wave) is Morse code. Open **CW Decode** in the DECODE & KEYER menu, tune in a Morse signal, and click **Start** — the letters scroll across the screen. Set **Pitch (Hz)** to the tone you like to hear (around 600 is typical); the **WPM** readout shows the sending speed. Click **Zero Beat** to have the radio nudge the signal exactly onto your pitch, or **CW Auto** to do that *and* narrow the filter. To send, open the **Keyer** window and click a memory — the radio sends it as clean Morse over the control link.


## What CW Is and What It Sounds Like

CW stands for **Continuous Wave**, which is the technical name for Morse code sent by switching a steady carrier on and off — the dits and dahs you hear as short and long beeps. It is the oldest ham mode and still one of the most capable: a CW signal is extremely narrow and gets through when almost nothing else will, which is why CW operators work the world on a few watts. On the air it sounds like a clear, steady tone beeping out letters.

IcomRigControl reads CW from the **received audio** — it listens to the tone the radio produces (the same tone you hear) and turns the dits and dahs into text on the screen. (The radio does not send its own decoded text over the control link, so decoding from audio is the only way, and it's how every software CW reader works.) It also measures the sending speed and helps you tune precisely onto the signal. For **sending**, CW is different from the other digital modes: instead of playing audio tones, IcomRigControl tells the radio's own built-in keyer to send the Morse — cleaner than audio ever could be — using the **Keyer** window.


## An Honest Word on Software CW Readers

> **A good ear still beats the software.** — Software CW readers copy **clean, machine-sent CW** (from a keyer or a computer) very well. They **degrade on poor sending** — an uneven 'fist', bad spacing — and on **QSB** (signal fading) and **QRM** (interference from other signals). Expect excellent copy on strong, well-sent signals and imperfect copy on weak or sloppy ones. Treat the decoded text as a helpful aid, not gospel; your ears, with practice, still outperform it on difficult signals. This is inherent to the problem of reading Morse, not a limitation unique to IcomRigControl.


## Opening the CW Decode Window

On the dashboard, in the **DECODE & KEYER** group, click **CW Decode**. A window titled **CW Decode** opens. Across the top are its controls — **Start**, **Stop**, **Clear**, **Save…**, a **Pitch (Hz)** box, the **WPM** readout, **Zero Beat**, **CW Auto** (with a **Filter** box), a **Reverse** toggle, and a tuning hint. Below is the scrolling decoded-text area, with a status line at the bottom. It's a non-modal window, so the dashboard stays visible beside it.

![The CW Decode window: the Start/Stop/Clear/Save controls, the Pitch (Hz) box and WPM readout, the Zero Beat and CW Auto buttons with the Filter box, the Reverse toggle, and the scrolling decoded text area.](images/03-cw-decode-window.png)


## Reading Morse on the Screen

1. Put the radio in a **CW** mode and tune in a CW signal — you should hear the Morse tone.
2. Click **Start**. The program begins listening and decoded letters start appearing in the text area.
3. Click **Stop** to pause decoding, **Clear** to empty the text area for a fresh contact, and **Save…** to write the decoded text to a file you can keep or print.

> **Decode uses the radio's audio.** — For decode to work, the program needs the radio's received audio — the setup from the previous chapter. On Windows it shares with the other audio features; on a Raspberry Pi the audio device may be exclusive, so run one audio feature at a time there.


## Setting the Pitch and Reading the Speed

The **Pitch (Hz)** box is the tone you prefer to hear a CW signal at — most operators use something around **600 Hz**. It matters for two reasons: it's the tone the decoder expects to find, and it's the target that the Zero Beat function tunes a signal onto. Set it to the CW pitch (sometimes called 'CW tone' or 'sidetone') you've set on your radio, so the decoder and the radio agree on where a correctly-tuned signal should sit.

As it decodes, the window shows the sending speed in **WPM (Words Per Minute)** — for example '22 WPM'. It tracks the speed of whatever you're copying and adapts as it changes. It's handy for knowing whether a station is sending faster than you can comfortably copy by ear, and for matching your own sending speed to theirs.

> **Match the pitch to your radio.** — Whatever CW pitch your radio is set to (often 600 Hz by default), enter the same number in the **Pitch (Hz)** box. Then a signal you've tuned to sound 'right' to your ear is also where the decoder and Zero Beat expect it — everything lines up.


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

The **Reverse** toggle handles CW-Reverse operation (listening on the opposite sideband of the CW signal). It flips the direction Zero Beat tunes, so that zero-beating works correctly whether you're in normal CW or CW-Reverse. If Zero Beat ever seems to tune you the *wrong* way — moving the signal away from your pitch instead of onto it — toggle **Reverse** and it will correct. Once it's right for your radio's CW setup, leave it.


## Sending CW with the Keyer Window

To *send* CW, you use the **Keyer** window rather than the CW Decode window. Click **Keyer** in the DECODE & KEYER menu. A window titled **Keyer Memories** opens. It has a row of CW message memories (labeled **M1**, **M2**, and so on), each with a text box you can edit and a **Send** button, plus a **Save Messages** button to keep your edits and a **Stop CW** button to abort a sending message. (The window also has voice-memory buttons **T1–T8**, which play recordings stored in the radio — not part of CW, and covered in the User Manual.)

When you click a memory's **Send**, IcomRigControl hands the text to the radio's **own built-in keyer** (over the control link), and the radio sends it as clean, perfectly-timed Morse. This is cleaner than generating audio tones, and it's why CW transmit is done this way. Each CW message is capped at **30 characters**, and the radio must be in a **CW** mode for the keyer to send.

1. Open the **Keyer** window and make sure the radio is in a **CW** mode.
2. Click in a memory's text box (say **M1**) and type the Morse you want to send — for example a call, a signal report, or your name. Keep it under 30 characters per memory.
3. Click **Save Messages** to keep your edits for next time.
4. Click that memory's **Send** to transmit it. Watch the dashboard's transmit indicator light up as the radio keys and sends.
5. Click **Stop CW** if you need to stop a message partway through.

![The Keyer Memories window: the CW message memories M1–M8 with their text boxes and Send buttons, the Save Messages and Stop CW buttons, and the voice-memory T1–T8 buttons.](images/03-keyer-window.png)

> **Sending obeys Receive-Only.** — If the red **Receive-Only** banner is on, the keyer's Send does nothing — nothing can key the radio while TX-Inhibit is engaged. Turn it off once you're ready to transmit. The SWR guard still protects you while sending, too.


## The CW Decode Controls Reference

| Control | What it means |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio and decoding Morse into the text area. |
| **Stop** | Pauses decoding and releases the audio input. |
| **Clear** | Empties the decoded-text area (use it to start a fresh contact). |
| **Save…** | Writes the decoded text to a timestamped file in Documents\IcomRigControl\Decoded, ready to open and print. |
| **Pitch (Hz)** | The CW tone you listen at (around 600 is typical). It's both the tone the decoder expects and the target Zero Beat tunes onto. Match it to your radio's CW pitch. |
| **WPM** | Live read-out of the sending speed in Words Per Minute; it adapts as the speed changes. |
| **Zero Beat** | Measures the received tone and retunes the radio to put the signal exactly on your Pitch. Does not change the filter. |
| **CW Auto** | Zero-beats the signal *and* switches the radio to the filter number in the Filter box, in one click. |
| **Filter** | Which of the radio's filters (1, 2, or 3) CW Auto selects. Default 2. Saved for next time. |
| **Reverse** | Flips the direction Zero Beat tunes, for CW-Reverse operation. Toggle it if Zero Beat ever tunes the wrong way. |
| **Tuning hint** | Shows how far off you are and which way to nudge, for tuning by hand. |


## Operating Example — Answering a CQ

You're on 20 meters CW around 14.030 MHz and you hear a station calling **CQ** (a general call, 'anyone please answer'). Here's the whole contact, step by step, from the station in Illinois using the call **KE4CON**.

1. You hear the beeping of a CQ. Open **CW Decode**, set **Pitch (Hz)** to 600 to match your radio, and click **Start**. The decode area begins to fill in.
2. The screen shows: `CQ CQ CQ DE W1ABC W1ABC K` — a station with the call W1ABC is calling CQ and inviting a reply ('K' means 'go ahead').
3. You're close but the tone sounds a touch high. Click **CW Auto** (with **Filter** set to 2). The radio nudges the signal exactly onto your 600 Hz pitch and narrows the filter to cut the station just below. The copy cleans up.
4. Open the **Keyer** window. In memory **M1** type your reply: `W1ABC DE KE4CON KE4CON K` — under 30 characters, so it fits. Click **Save Messages**, confirm **Receive-Only** is off, then click **M1**'s **Send**. The radio sends your call in clean Morse.
5. W1ABC comes back. The decode shows: `KE4CON DE W1ABC UR RST 599 599 NAME DON QTH MA K` — you're 599 (perfect copy), his name is Don, he's in Massachusetts.
6. You send your exchange from the keyer. In memory **M2** you've stored: `R TU RST 589 NAME JIM QTH IL` and in **M3**: `73 EE DE KE4CON K`. Click **M2**'s Send (your report: 589, name Jim, in Illinois), wait for his acknowledgment, then **M3** to sign off ('73' is 'best wishes', 'EE' is a friendly 'dit-dit' goodbye).
7. Click **Save…** in the CW Decode window to keep a record of the contact's decoded text, then **Clear** and listen for the next one.

> **Read by ear, confirm by screen.** — The best way to use CW decode is alongside your own copying: read by ear and glance at the screen to catch a callsign you missed or confirm a number. That pairing — ears plus screen — gives you the best of both, and it steadily improves your own copying because you can check yourself against the decode on the signals it handles well.


## Honest Limitations

- **Clean CW copies best.** Strong, well-sent, machine-keyed CW decodes beautifully; weak, fading, noisy, or sloppily-sent CW decodes poorly. Your ears win on difficult signals.
- **The decoder reads one signal.** Zero-beat and filter onto the station you want; a pile-up of overlapping CW confuses any reader.
- **Sending is from memories, capped at 30 characters each.** The keyer sends stored memory messages via the radio's own keyer, not free-flowing live typing. Split a longer message across memories, or send it in parts.
- **The Reverse direction is radio-specific.** Which way is 'normal' depends on your radio's CW setup; set the Reverse toggle once to match and leave it.


## Troubleshooting

- **"Nothing is decoding."** Click **Start**; confirm the radio is in a CW mode, you can hear the Morse, and the program has the radio's audio (on a Pi, run only one audio feature at a time).
- **"The text is garbage."** The signal may be weak, fading, in noise, or poorly sent. Try Zero Beat/CW Auto to center and filter it, and check the **Pitch** matches your radio's CW tone.
- **"Zero Beat tunes the wrong way."** Flip the **Reverse** toggle to match your radio's CW sideband.
- **"CW Auto didn't narrow the filter."** Set the **Filter** box to a valid filter number (1, 2, or 3) your radio supports, then try again. Zero Beat alone never changes the filter — that's CW Auto's job.
- **"The keyer won't send."** Make sure the radio is in a **CW** mode, the message is under 30 characters, and the red **Receive-Only** banner is off.
- **"The WPM looks wrong."** It adapts to what's being sent; on garbled or very weak copy the estimate wanders. It settles on clean, steady signals.
- **"Decode works on Windows but not on my Pi."** ALSA often gives the audio device to one program at a time; close other audio features (web page, Band DVR, RTTY) and try again.

Next up: RTTY — radioteletype, which both reads and sends from the keyboard.


# 4. RTTY — Radioteletype

*Decode radioteletype, flip it right-side-up with Reverse, lock its speed with Auto, and transmit from the keyboard.*

> **In a nutshell** — RTTY (Radioteletype) is a text mode that sounds like a two-note 'diddle.' Open **RTTY Decode** in the DECODE & KEYER menu, set the radio to RTTY (or USB), and click **Start** — the text scrolls on screen. If it's garbage, click **Reverse** to flip it right-side-up; click **Auto** to measure and match the signal's shift and speed automatically. To send, type in the box and click **Send**, or turn on **Live TX** to stay keyed and type as you go. Default settings are 45.45 baud and a 170 Hz shift — standard HF RTTY.


## What RTTY Is and What It Sounds Like

RTTY stands for **Radioteletype** — the oldest keyboard-to-keyboard text mode, dating back to mechanical teleprinters. It sends text by switching between two audio tones: a **mark** tone and a **space** tone. Each letter is a pattern of mark-and-space, so on the air RTTY sounds like a rapid, rhythmic two-note warble — operators call the idle pattern the 'diddle.' Standard HF (High Frequency) RTTY uses a **170 Hz shift** (the two tones are 170 Hz apart: 2125 Hz mark, 2295 Hz space) at **45.45 baud** (about 60 words per minute). RTTY is rugged and decodes far more reliably than CW because it follows a rigid machine standard — there's no 'fist' to misread.

IcomRigControl reads RTTY from the radio's **received audio** and sends it by generating the two-tone audio itself, so you need no TNC and no second program — just the station setup from the Setup chapter (radio on **USB**, or the radio's own RTTY mode, with the USB audio flowing both ways).


## Opening the RTTY Decode Window

On the dashboard, in the **DECODE & KEYER** group, click **RTTY Decode**. A window titled **RTTY Decode** opens. Across the top are **Start**, **Stop**, **Clear**, **Save…**, a **Reverse** toggle, an **Auto** button, and a live profile label that reads something like **'45.45 baud · 170 Hz shift.'** Below is the scrolling decoded-text area, then a type-to-transmit box labeled **'Type to transmit (RTTY)'** with a **Send** button and a **Live TX** toggle, and a status line. It's a non-modal window, so the dashboard stays beside it.

![The RTTY Decode window: Start/Stop/Clear/Save controls, the Reverse and Auto buttons, the profile label, the scrolling decoded text, and the transmit box with Send and Live TX.](images/04-rtty-decode-window.png)


## Receiving — Reading RTTY

1. Set the radio to **RTTY** (or to **USB** with the RTTY tones in the passband). Tune so the two-note warble sits in the audio.
2. Click **Start**. Decoded text scrolls into the text area, and the status line reads 'Decoding RTTY.'
3. If the text is garbage, click **Reverse** (see below) to flip it, and/or click **Auto** to lock the shift and speed.
4. Click **Clear** to empty the text for a new contact, **Save…** to keep the decoded text in a file, and **Stop** when you're done.


## The Reverse Toggle (For Upside-Down Signals)

RTTY has two tones, mark and space, and if your radio is set up so they come out swapped — the wrong way up — the text decodes as pure garbage even though the signal is perfectly readable. The **Reverse** toggle swaps mark and space in the decoder to put it right-side-up again. It's the single most common RTTY fix: if **Start** gives you nonsense, click **Reverse** and watch the text snap into real words. Your setting is remembered for next time.

> **Garble? Reverse first.** — Upside-down (reversed) tuning is the number-one reason RTTY won't decode. Before you blame the signal, click **Reverse** once and see if the text cleans up. Mark/space reversal and tuning are the two real-world RTTY gotchas, and Reverse handles the first instantly.


## Auto — Measure the Shift and Speed

Most HF RTTY is 45.45 baud with a 170 Hz shift, and that's what the window starts on. But some stations use other shifts (200, 425, or 850 Hz) or speeds (50, 56.92, 75, 100 baud), and if yours don't match, nothing decodes. **Auto** solves that: it listens to a few seconds of the received audio, **measures the actual shift and speed**, and switches the decoder to match — no guessing.

1. Click **Start** first and tune in the signal so it's being received.
2. Click **Auto**. The status line reads 'Auto: listening for a few seconds to measure shift and speed…' while decoding keeps running on the old settings.
3. After a moment it switches the decoder to the measured shift and speed, and the profile label updates (for example to '75 baud · 850 Hz shift'). The text should now decode.

> **How Auto measures.** — An FSK (Frequency-Shift Keying) signal's energy sits at exactly two tones no matter the speed, so Auto finds those two tones to get the **shift**, then times how the tones switch to get the **baud**. It handles the standard 170 Hz / 45.45 baud and the common non-standard combinations. You only need Auto when a station isn't on the standard settings — for ordinary RTTY, the defaults are already right.


## Transmitting — Send and Live TX

There are two ways to transmit RTTY, and you choose based on how you like to operate.


### Send — one over at a time

Type your text in the **'Type to transmit (RTTY)'** box and click **Send**. IcomRigControl keys the radio, transmits your typed text as RTTY audio, unkeys automatically, and echoes what you sent into the window prefixed with '>>'. This is the simplest way: compose your whole over, then send it as one transmission.


### Live TX — stay keyed and type as you go

Turn on the **Live TX** toggle and IcomRigControl keys the radio and *holds it keyed*, sending the standard RTTY idle ('diddle') between your keystrokes and transmitting each character the moment you type it — just like a classic teletype terminal. The status line reads 'Live RTTY TX ON — the radio is keyed; type to send. Toggle off to stop.' Turn **Live TX** off to unkey and return to receive.

> **Both transmit paths obey the safety switches.** — If **Receive-Only** (TX-Inhibit) is on, **Send** does nothing and turning on **Live TX** immediately turns itself back off with the status 'Can't transmit — TX is inhibited.' Nothing can key the radio while the red banner is showing. The SWR guard protects you while transmitting, too.


## The RTTY Controls Reference

| Control | What it means |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio and decoding RTTY. |
| **Stop** | Stops decoding and releases the audio input. |
| **Clear** | Empties the decoded-text area for a fresh contact. |
| **Save…** | Writes the decoded text to a timestamped file in Documents\IcomRigControl\Decoded, ready to open and print. |
| **Reverse** | Swaps mark and space to flip an upside-down signal right-side-up. The first fix to try when text is garbage. Saved for next time. |
| **Auto** | Listens for a few seconds and matches the decoder to the signal's actual shift and speed. Click Start first. |
| **Profile label** | Shows the current shift and speed (e.g. '45.45 baud · 170 Hz shift'); updates after Auto. |
| **Type to transmit** box | Where you type what you want to send. |
| **Send** | Transmits the typed text as one over, then unkeys. Echoes it with '>>'. Obeys Receive-Only. |
| **Live TX** | Holds the radio keyed and sends characters as you type them, with idle 'diddle' between. Toggle off to unkey. Obeys Receive-Only. |


## Contest Aids That Pair with RTTY

RTTY is one of the most popular contest modes, and IcomRigControl has a set of operating aids built specifically to make RTTY contesting fast and error-free. They don't live in the RTTY Decode window — they're in the **QSO Logger's Contest Mode** — but they're designed to work hand-in-hand with RTTY, to the point that the function-key macros tell you to paste their output straight into the RTTY transmit box. To turn them on, open the **QSO Logger** from the **LOGGING** menu, click the **Contest Mode** toggle, and pick your contest from the dropdown. Three aids then appear.

| Aid | What it does |
| --- | --- |
| **Live dupe / new-multiplier banner** | As you type a callsign and exchange, a colored line updates instantly: red **'DUPE — <call> already worked on <band>'** warns you that you've already worked that station on this band (don't log it again); gold **'★ NEW — new multiplier!'** tells you this contact is a new multiplier (worth extra score); green **'✓ new station'** means a plain new contact. It uses the exact same scoring logic that totals your score, so it can't disagree with your final count. |
| **Super-check-partial suggestions** | As you type part of a callsign, a row of callsign **suggestion buttons** appears — likely full callsigns drawn from stations you've already worked plus an optional master callsign list. Click one to drop it straight into the callsign box, so you don't have to type a call you've already seen. ('Super check partial' is the contester's name for 'show me the calls that match what I've typed so far.') |
| **Function-key macros (F1–F8)** | An expandable **'Function-key macros (F1-F8)'** panel of eight editable message templates. Each can contain placeholders — **[MYCALL] [CALL] [RST] [SERIAL] [NR] [EXCH] [NAME]** — that fill themselves in from the current contact. Click a key (F1…F8) to expand its macro against the live QSO and copy the finished text to the clipboard; then paste it into the RTTY transmit box and click **Send**. **Save macros** stores your edits for next time. |
| **Import / Download MASTER.SCP** | Loads a standard master callsign list (MASTER.SCP) so the suggestion buttons can offer well-known contest calls you haven't personally worked yet. **Import MASTER.SCP…** loads a file you already have; **Download MASTER.SCP** fetches the latest. Optional — the suggestions also work from your own log without it. |

> **The contesting rhythm with RTTY.** — Keep the **QSO Logger** (in Contest Mode) and the **RTTY Decode** window open side by side. Read the incoming call in the RTTY window; type it into the logger and let the **dupe/multiplier banner** tell you instantly whether it's worth working; use the **suggestion buttons** so you never mistype a familiar call; click an **F-key macro** to build your exchange, paste it into the RTTY transmit box, and **Send**. You get a fast, low-error contest flow without a separate contest program — though you can also drive a dedicated contest logger through the Rig Server if you prefer.


## Operating Example — A Contest Exchange

It's the ARRL RTTY Roundup and you're working the contest from Illinois as **KE4CON**. In a contest you pass a short, fixed **exchange**: a signal report (always 599 in RTTY contests) and, for a U.S. station, your state. Here's a complete contact.

1. You tune across 20 meters and hear the RTTY warble of a station calling. Open **RTTY Decode** and click **Start**. The text comes up as garbage.
2. Click **Reverse**. The text snaps into real words: `CQ RU CQ RU DE K5XYZ K5XYZ K` — K5XYZ is calling CQ for the Roundup ('RU').
3. (If the station were on an odd speed, you'd click **Auto** here and let it match. In the Roundup almost everyone is on standard 45.45 / 170, so Reverse alone fixed it.)
4. Confirm **Receive-Only** is off. In the **'Type to transmit (RTTY)'** box, type your call to answer: `K5XYZ DE KE4CON KE4CON K` and click **Send**. The window echoes `>> K5XYZ DE KE4CON KE4CON K`.
5. K5XYZ replies with the exchange: `KE4CON 599 TX TX K` — you're 599, he's in Texas.
6. You send your exchange back. Type: `R 599 IL IL KE4CON K` and click **Send** ('R' = received; 599; your state Illinois; your call).
7. K5XYZ confirms: `QSL TU K5XYZ CQ RU` — he's logged you and is already calling CQ again. The contact is complete; log it in the QSO Logger (or your contest logger via the Rig Server).
8. Click **Clear** and tune to the next station.

> **Live TX for a ragchew, Send for a contest.** — For a relaxed conversation (a 'ragchew'), turn on **Live TX** and type naturally — the far end sees your words appear as you type. For contesting, **Send** is cleaner: compose the exact exchange, send it as one tidy burst, and keep the rate up.


## Honest Limitations

- **Tuning and reversal are the two gotchas.** Most RTTY problems are an upside-down signal (fix with **Reverse**) or being slightly off-tune. RTTY itself is a rigid standard and decodes very reliably once those are right.
- **Auto is for non-standard signals.** You only need it when a station is off the common 45.45 / 170 settings; for ordinary RTTY the defaults already match.
- **Weak and crowded conditions still bite.** Like any reader, RTTY copy degrades on very weak signals, deep fading, and interference from overlapping signals.
- **Send is per-over; Live TX is character-by-character.** Choose the one that suits your operating; both honor the safety switches.


## Troubleshooting

- **"Only garbage decodes."** Click **Reverse** first — upside-down tuning is the usual cause. Then check you're tuned so the two tones sit correctly in the passband.
- **"Reverse didn't help."** The station may be on a non-standard shift or speed. Click **Auto** (after **Start**) to measure and match it.
- **"Nothing decodes at all."** Confirm you clicked **Start**, the radio is on RTTY/USB, and the computer is hearing the radio's audio (the Setup chapter). On a Pi, run one audio feature at a time.
- **"Send does nothing / Live TX won't stay on."** The red **Receive-Only** banner is on (or the SWR guard tripped). Clear it when it's safe to transmit.
- **"Other stations say my RTTY is wide or distorted."** Your transmit drive is too high. Lower the computer output and/or the radio's audio-input gain until **ALC barely moves** (Setup chapter).
- **"The profile label still shows the old speed after Auto."** Make sure the signal was actually being received when you clicked Auto; it needs a few seconds of real tones to measure. Try again with the signal tuned in.
- **"The contest banner, suggestions, and F-keys aren't showing."** Those aids are in the **QSO Logger**, not the RTTY window — open the QSO Logger and turn on the **Contest Mode** toggle, then pick your contest.

Next: the PSK family — PSK31 and its faster and error-correcting relatives.


# 5. The PSK Family — PSK31 to PSK250, and QPSK31 to QPSK250

*The warbly keyboard-to-keyboard chat mode and its faster and error-correcting relatives.*

> **In a nutshell** — PSK31 is the popular keyboard-to-keyboard chat mode you hear as a warbly two-tone whistle on the HF bands. Open **PSK31 Decode** in the DECODE & KEYER menu, set the radio to **USB**, set the **Center (Hz)** near where the signal sits, pick the **Mode** (PSK31, 63, 125 or 250, or QPSK at the same four speeds), and click **Start** — the text scrolls on screen. Watch the green **tuning hint** and nudge onto the signal. Type in the box and click **Send** to transmit. It needs no extra software and no modem — it decodes and generates the audio itself.


## What PSK31 Is and What It Sounds Like

PSK31 stands for **Phase-Shift Keying, 31 baud** — it sends about 31 characters' worth of data a second by shifting the *phase* of a single steady audio tone. On the air it's a distinctive warbly, musical two-tone whistle. It is very narrow — only about 31 Hz wide — so it gets through when voice can't, which is why it's a favorite for low-power (QRP) operating and marginal conditions. It's a relaxed, conversational mode: two operators type back and forth keyboard-to-keyboard.

IcomRigControl reads PSK off the radio's **received audio** and transmits it by generating the audio itself — no external modem, no second program. As always for the data modes, the radio is on **USB** on every band, and the USB audio flows both ways per the Setup chapter.


## The Eight Modes in the Picker

The window has a **Mode** picker with eight choices — **PSK31**, **PSK63**, **PSK125** and **PSK250**, and **QPSK31**, **QPSK63**, **QPSK125** and **QPSK250** — because the same basic idea comes in a few flavors. Both stations must be on the same one.

| Mode | Speed | When to use it |
| --- | --- | --- |
| **PSK31** | ~31 baud | The standard, most common choice. Narrow, forgiving, works in poor conditions. When in doubt, use this. |
| **PSK63** | 2× PSK31 | Twice the speed (and about twice the width). Good when the band is quiet and signals are strong. |
| **PSK125** | 4× PSK31 | Four times the speed, four times the width. For strong signals with room on the band. |
| **PSK250** | 8× PSK31 | Eight times the speed, about 250 Hz wide. For strong signals with plenty of room. |
| **QPSK31** | ~31 baud + error correction | Same speed and width as PSK31, but adds error correction so it copies better in noise. Sideband-sensitive — see below. |
| **QPSK63 / 125 / 250** | 2×, 4×, 8× + error correction | The same error correction at the speed and width of PSK63, PSK125 and PSK250. Sideband-sensitive too. |

PSK63, PSK125 and PSK250 are simply PSK31 run two, four and eight times faster. Faster is nice when the band is quiet and signals are strong, but each step up needs a cleaner, stronger signal and takes up more room on the band.

> **The QPSK modes only work on the correct sideband.** — **QPSK31** (Quadrature Phase-Shift Keying) is PSK31 with built-in **error correction** — extra information the decoder uses to fix mistakes noise would otherwise cause, so it often copies better when the band is rough. The catch: QPSK is **sideband-sensitive**. Plain PSK31 reads the same right-side-up or upside-down, but QPSK only decodes on the correct sideband, so **both stations must be on USB and both on the same QPSK mode**. You can't read a QPSK station with plain PSK31 or the other way around. When in doubt, leave the Mode on **PSK31** — that's what most stations use.


## Opening the PSK31 Decode Window

On the dashboard, in the **DECODE & KEYER** group, click **PSK31 Decode**. A non-modal window titled **PSK31 Decode** opens — the main dashboard (meters, transmit indicator, PTT, and the red TX-Inhibit banner if it's on) stays visible beside it. Across the top are **Start**, **Stop**, **Clear**, **Save…**, the **Mode** picker, a **Center** box (in **Hz**), and a green **tuning hint**. Below is the scrolling decoded-text area, then a **'Type to transmit'** box with a **Send** button, and a status line.

![The PSK31 Decode window: the Start/Stop/Clear/Save controls, the Mode picker and Center (Hz) box, the green tuning hint, the scrolling decoded text, and the transmit box with Send.](images/05-psk-decode-window.png)


## Receiving — Reading PSK

1. Put the radio in **USB** (Upper Sideband). PSK is almost always operated on USB on every band, even where voice would use Lower Sideband.
2. Tune to a PSK activity frequency. Common calling frequencies are 14.070 MHz (20 meters), 7.040 MHz (40 meters), 3.580 MHz (80 meters), and 21.070 MHz (15 meters).
3. Pick the **Mode** to match the station you want to read. Most stations are on PSK31; leave it there if you're not sure. Use a QPSK mode only when the other station is on the same one.
4. Look at the **Center** box. This is the audio tone, in Hz, the decoder listens on. The default is 1000 Hz, a typical PSK pitch. Set it roughly where the signal you want sits in the receiver's audio.
5. Click **Start**. Decoded text scrolls into the text area.
6. Watch the green **tuning hint** and nudge the radio's tuning (or the Center value) until it reads 'On frequency ✓' and the text cleans up.

> **Set Mode and Center before Start.** — The **Mode** and **Center** are both locked while you're receiving, and both are saved as your defaults for next time. Set them the way you want, then click **Start**.


## The Tuning Hint and AFC

The green **tuning hint** next to the Center box is your friend. It reads **'On frequency ✓'** when you're lined up, or **'Signal is N Hz above/below center'** when you're a little off — so you always know which way to nudge. The decoder also has a built-in **AFC (Automatic Frequency Control)** that follows a signal near the Center tone, so once you're close it holds the lock for you: within about **7 Hz** for PSK31 and **3 Hz** for QPSK31, and farther for the faster modes. When there is only noise, the hint reads **'No signal heard'** and nothing prints.

> **The AFC is not a substitute for tuning.** — The AFC only pulls in about 7 Hz on PSK31 and about 3 Hz on QPSK31. Beyond that, retune the radio to bring the signal closer to Center — the mode is so narrow that a tiny dial move is all it takes. Use the waterfall display (in the main program) to *see* where signals are and land on the one you want.


## Many PSK Signals: The Whole Band at Once

The PSK31 Decode window follows one signal. **Many PSK Signals** shows every PSK signal the radio lets through, one line each, so you can see who is on, who is calling CQ (an open call to any station), and who is worth answering. It only listens. To answer, you open the station in the PSK31 Decode window.

![The Many PSK Signals window. Each line shows the tone, a green CQ mark if the station is calling CQ, the end of what it has sent, and when it was last heard. The chosen station's full text is below.](images/05-many-psk-signals-window.png)

1. Put the radio in **USB** (Upper Sideband) and choose its **widest filter** (usually FIL1). A narrow filter hides the other stations.
2. Tune to the PSK31 part of the band, for example **14.070 MHz** on 20 meters.
3. In the **DECODE & KEYER** menu, click **Many PSK Signals**.
4. Leave **Mode** at **PSK31**, or pick **PSK63**. The list reads one speed at a time, and the Mode is locked while listening.
5. Click **Start**. Lines appear as signals are found, usually a few seconds after a station begins. The status line at the bottom says how many are being heard.
6. Click a line to see everything that station has sent in the box below the list.
7. To follow or answer it, click **Open in PSK window**. The PSK31 Decode window opens on that tone and starts reading.

| Control | What it does |
| --- | --- |
| **Start** / **Stop** | Begins and ends listening. Stop leaves the list on the screen. |
| **Clear** | Empties the list. Stations still sending come back by themselves. |
| **Save…** | Writes every station's text to a file in your **Documents\IcomRigControl\Decoded** folder. |
| **Mode** | PSK31 or PSK63. Set it before Start. |
| **Only stations calling CQ** | Shows only stations that have sent CQ in the last minute. |
| **Open in PSK window** | Opens the chosen station in the PSK31 Decode window, where you can answer it. |

A station that stops sending is dimmed, and its line shows how long ago it was heard. The line goes away after three minutes. If the station comes back on the same tone before then, it keeps its line.

> **What the list can miss.** — It lists up to 40 signals, between tones of 200 and 3000 Hz. A weak signal right beside a strong one may not get a line, and two PSK63 stations closer than about 60 Hz overlap, so only one may be read. Very weak signals that the PSK31 Decode window can still copy may be missing too. This window has been tested on a computer with made-up signals. It has **not yet been tried on the air**.


## Transmitting — Send

1. Make sure the radio is on **USB** and set to the frequency and audio level you want (keep the drive low — the Setup chapter).
2. Type your text in the **'Type to transmit'** box at the bottom of the window.
3. Click **Send**. IcomRigControl keys the radio, plays your text as PSK audio in the **Mode** you picked, and unkeys automatically. The sent text is echoed into the window prefixed with '>>' so you can see what went out.

> **Match the mode, mind the switches.** — Make sure the station you're working is on the **same Mode** — a PSK63 transmission won't be read by someone set to PSK31. And as always, transmit honors the master **TX-Inhibit** switch and the **SWR guard**: if transmit is inhibited, Send does nothing and the status line tells you so.


## The PSK Controls Reference

| Control | What it means |
| --- | --- |
| **Start** | Begins listening on the radio's receive audio and decoding. Disabled while already receiving. |
| **Stop** | Stops decoding and releases the audio input. |
| **Clear** | Empties the decoded-text area. |
| **Save…** | Writes the decoded text to a timestamped file in Documents\IcomRigControl\Decoded, ready to open and print. |
| **Mode** | PSK31, 63, 125 or 250, or QPSK31, 63, 125 or 250. Faster modes are wider and need a cleaner signal; the QPSK modes add error correction but both stations must use the same one and be on USB. Set before Start; saved as your default. |
| **Center (Hz)** | The audio tone the decoder centers on (default 1000). Set before Start; saved as your default. |
| **Tuning hint** | Live read-out: 'On frequency ✓' or 'Signal is N Hz above/below center,' or 'No signal heard.' |
| **Type to transmit** box | Where you type what to send. |
| **Send** | Transmits the typed text in the chosen Mode as one over, then unkeys. Echoes it with '>>'. Obeys Receive-Only. |


## Operating Example — A PSK31 QSO on 14.070

A classic: a relaxed PSK31 conversation on the 20-meter calling frequency, worked from Illinois as **KE4CON**. ('QSO' is ham shorthand for a two-way contact.)

1. Set the radio to **USB** and tune to **14.070 MHz**. Open **PSK31 Decode**, leave **Mode** on **PSK31** and **Center** at 1000 Hz, and click **Start**. You see the warble and the text area begins filling with a station's chatter.
2. The tuning hint reads 'Signal is 12 Hz above center.' You nudge the dial up slightly until it reads **'On frequency ✓'** and the text cleans up to: `CQ CQ DE N0DEF N0DEF PSE K` — N0DEF is calling CQ ('PSE K' = please go ahead).
3. Confirm **Receive-Only** is off. In the transmit box type your answer: `N0DEF DE KE4CON KE4CON KN` and click **Send**. The window echoes `>> N0DEF DE KE4CON KE4CON KN`.
4. N0DEF comes back: `KE4CON DE N0DEF GM UR RST 589 589 NAME SUE SUE QTH OMAHA NE BK` — good morning, you're 589, her name is Sue in Omaha, Nebraska ('BK' = back to you).
5. You type your over: `N0DEF DE KE4CON GM SUE TNX RPRT UR RST 599 HR NAME JIM JIM QTH ILLINOIS RIG IC-7300 PWR 25W HW? BK` and click **Send** (good morning Sue, thanks for the report, you're 599, your name Jim in Illinois, running an IC-7300 at 25 watts, 'how copy?').
6. After a couple of overs you both wrap up: `N0DEF DE KE4CON TNX QSO SUE 73 73 SK` and click **Send** ('thanks for the contact, best wishes, end of contact'). Click **Save…** to keep the text, then **Clear** for the next one.

> **When you'd reach for the faster or QPSK modes.** — If the band is wide open and N0DEF were running **PSK63**, you'd set your Mode to PSK63 to keep up. If conditions were noisy and you both agreed to try **QPSK31**, you'd each switch to QPSK31 (both on USB) and enjoy its error correction. For an everyday QSO, PSK31 is the right default.


## Honest Limitations

- **Tune close.** The AFC pulls in only a few Hz on PSK31 and QPSK31; it is not a substitute for tuning. Use the waterfall to find signals.
- **One signal at a time in this window.** The PSK31 Decode window reads the single signal nearest the Center tone. To see all of them, use **Many PSK Signals** (earlier in this chapter), which covers PSK31 and PSK63.
- **Clean signals copy best.** Like any software reader, it copies strong, clean PSK very well and degrades on very weak signals, heavy interference (QRM), or over-driven 'splattery' transmitters — the same conditions that make it hard for your ear.
- **Send is whole-buffer.** Clicking Send transmits the text you've typed as one over; it is not yet a live character-by-character 'type while transmitting' terminal (a planned refinement, as it was for RTTY).


## Troubleshooting

- **"Nothing decodes, or only garbage."** Confirm the radio is on **USB**. Check the tuning hint — if it never says 'On frequency,' nudge the dial or change the **Center** value to match where the signal actually is. Make sure the radio's receive audio is reaching the computer (the Setup chapter).
- **"Many PSK Signals stays empty."** Check that the radio is on **USB** with its widest filter and tuned to the PSK part of the band, and that **Only stations calling CQ** is off. If the status line says it could not start, close other windows that use the radio's sound: some Linux computers let only one use it at a time.
- **"The first few letters are missing."** The decoder waits until it is sure it hears a signal, about a second, before it prints. Starting mid-over, or a weak or off-tune signal, costs a few letters; real operators lead in with 'CQ' or their call, which absorbs it.
- **"QPSK won't decode at all."** QPSK is sideband-sensitive: confirm **both** stations are on **USB** and both on the same QPSK mode. It can't be read with plain PSK31.
- **"Transmit does nothing / status says inhibited."** The red **TX-Inhibit** banner is on, or the SWR guard tripped. Clear the inhibit once it's safe to transmit.
- **"Other stations report my signal is wide or distorted."** Your transmit drive is too high. Reduce the computer's output level and/or the radio's audio-input gain until **ALC barely moves**. PSK's narrowness depends on a clean, low-drive signal.

Next: MT63 — the rugged, wideband mode built for emergency traffic nets.


# 6. MT63 — Rugged Traffic-Net Mode

*The wide, tough keyboard mode that keeps copying through noise and fading — a favorite for emergency traffic nets. Sending and receiving, both built in.*

> **In a nutshell** — MT63 is a rugged keyboard-to-keyboard HF text mode that sounds like a wide, rushing waterfall. It spreads your message across 64 tones at once with heavy error correction, so it keeps copying through noise, fading, and interference that would wipe out narrower modes — which is why emergency (EMCOMM) traffic nets love it. IcomRigControl can **send** MT63 with no extra software and no modem. Open **MT63 Transmit** in the DECODE & KEYER menu, set the radio to **USB**, pick the **Bandwidth** and **Interleave** the net is using, type a line, and click **Send**. To read incoming MT63, open **MT63 Receive** and set it to the same Bandwidth and Interleave the sender is using.


## What MT63 Is and What It Sounds Like

MT63 carries data on **63 to 64 tones** side by side — that's where the name comes from. On the air it sounds not like a single tone but like a wide band of rushing, whooshing noise, almost like a waterfall. Spreading the message over many tones, plus a layer of **FEC (Forward Error Correction)** — extra information woven in so the far end can rebuild characters that noise damaged — plus **time interleaving** (smearing each character out over time so a short burst of noise only nicks it instead of erasing it) is what makes MT63 so tough.

The price for that toughness is that MT63 is **wide** and **slow to start** compared with PSK31: it takes up more room on the band and has a short built-in delay before text appears. That trade is exactly why nets like it for passing written messages (formal traffic) under bad conditions — when the message absolutely has to get through, ruggedness beats speed.

> **Two windows: Transmit and Receive.** — IcomRigControl both sends and reads MT63, in two separate windows. This chapter covers transmitting first, then receiving (the **MT63 Receive** window) at the end. The one rule for receiving: it must be set to the **same Bandwidth and Interleave as the sender** — there is no auto-detect, so a mismatch means nothing decodes.


## What You Must Match With the Other Station

MT63 has no single universal setting — both stations must agree on two things, or nothing decodes:

| Setting | Choices | What it means |
| --- | --- | --- |
| **Bandwidth** | 500, 1000, or 2000 Hz | How wide the signal is. **1000 Hz** is the common general-purpose HF setting and a frequent EMCOMM choice. 500 Hz is narrower and slower (good when the band is crowded); 2000 Hz is wider and faster (good when there's room and you want speed). |
| **Interleave** | Short or Long | How far in time each character is smeared for burst protection. **Short** (32 symbols) has less delay; **Long** (64 symbols) rides through rougher conditions but adds more delay before text comes out. Many nets specify '1000 Long' or '2000 Long' for difficult paths. |

A common shorthand you'll hear on the air is **'MT63-1000L'** (1000 Hz bandwidth, Long interleave) or **'MT63-2000S'** (2000 Hz, Short). Set the two pickers to match whatever the net control station announces. The default in the window is **1000 Hz / Short**.


## Opening the MT63 Transmit Window

In the menu bar, open the **DECODE & KEYER** menu and choose **MT63 Transmit**. A non-modal window titled **MT63 Transmit** opens, so the main dashboard — meters, the transmit indicator, the PTT controls, and the red TX-Inhibit banner if it's on — stays visible beside it. The window has a **Bandwidth** picker (500 / 1000 / 2000 **Hz**), an **Interleave** picker (Short / Long), a **Clear** button, a sent-text log, a **'Type to transmit (MT63)'** box with a **Send** button, and a status line. There is no decode area, because this window only transmits.

![The MT63 Transmit window: the Bandwidth and Interleave pickers, the sent-text log, and the type-to-transmit box with Send.](images/06-mt63-transmit-window.png)


## Transmitting

1. Put the radio in **USB** (Upper Sideband). MT63 is operated on USB on every band. Tune so the net's MT63 signal sits in your receiver's passband (its low edge near about 1500 Hz audio is typical).
2. Set the **Bandwidth** picker (500 / 1000 / 2000 Hz) and the **Interleave** picker (Short / Long) to match the net. They're locked while a transmission is in progress and are saved as your defaults for next time.
3. Type your text in the box at the bottom of the window.
4. Click **Send**. IcomRigControl keys the radio, sends a short lead-in so the far end's decoder can lock, plays your text as MT63 audio, sends a short tail to flush it, and unkeys automatically. The status line reads 'Transmitting MT63-1000 Short…' (with your settings), and the sent text is echoed into the log prefixed with '>>' so you have a record of what went out.

> **Mind the drive, and mind the width.** — MT63 has a high peak-to-average level, so keep the computer's output and the radio's audio-input gain low enough that **ALC barely moves** — over-driving it makes it splatter and defeats its ruggedness. And it's **wide**: a 2000 Hz MT63 signal is as wide as an SSB voice signal, so make sure the frequency is clear before you send, especially at 2000 Hz. As always, Send obeys the **TX-Inhibit** switch and the **SWR guard**.


## The MT63 Controls Reference

| Control | What it means |
| --- | --- |
| **Bandwidth** | 500, 1000, or 2000 Hz. Must match the other station. Locked while sending. Saved as your default. |
| **Interleave** | Short (32 symbols, less delay) or Long (64 symbols, more robust). Must match the other station. Locked while sending. Saved as your default. |
| **Clear** | Empties the sent-text log. |
| **Type to transmit** box | Where you type the text to send. |
| **Send** | Keys the radio, sends a lead-in, transmits your text as MT63, flushes, and unkeys. Echoes the text with '>>'. Obeys Receive-Only and the SWR guard. |
| **Status line** | Plain-language state — shows 'Transmitting MT63-<bandwidth> <interleave>…' while sending, or why transmit was refused. |


## Operating Example — Checking Into an EMCOMM Traffic Net

There's a weekly emergency-communications (EMCOMM) net on 40 meters that runs MT63 to practice passing written traffic under realistic conditions. You're checking in from Illinois as **KE4CON**.

1. The net control station (NCS) is already running. You've been listening (on another decoder or by ear) and the NCS announces on voice and in text: **'This net is MT63-1000 Long. Please check in.'**
2. Open **MT63 Transmit**, set **Bandwidth** to **1000** and **Interleave** to **Long** to match exactly — a mismatch in either and the NCS can't read you.
3. Set the radio to **USB** and confirm your drive is low (ALC barely moving). Confirm **Receive-Only** is off.
4. When the NCS calls for check-ins, type your check-in line in the box: `KE4CON KE4CON CHECKING IN FROM SPRINGFIELD IL NO TRAFFIC NCS DE KE4CON` and click **Send**.
5. The status line reads 'Transmitting MT63-1000 Long…' and the log shows `>> KE4CON KE4CON CHECKING IN FROM SPRINGFIELD IL NO TRAFFIC NCS DE KE4CON`. The radio keys, sends the rushing MT63 whoosh, and unkeys.
6. The NCS acknowledges you (on their end) and moves on. When you have formal traffic to pass later, you'd type the message the same way and Send it — MT63's error correction is what keeps a precise message intact over a noisy path.
7. Click **Clear** when you want to tidy the log.

> **Why nets pick '1000 Long.'** — For a general HF net, **1000 Hz** is a sensible width (not so wide it hogs the band, not so narrow it's slow) and **Long** interleave rides through the fading and static crashes common on 40 and 80 meters. That's why 'MT63-1000L' is such a common announcement. For a strong, clear local path you might hear '2000 Short' instead, for speed.


## Honest Limitations

- **Receive locks once and holds.** MT63 Receive acquires the signal's timing once and then holds it; if conditions change badly it can lose copy, so click Stop then Start to re-lock. Its Bandwidth and Interleave must match the sender — there is no auto-detect.
- **Send is whole-buffer.** Clicking Send transmits the text you've typed as one over; it is not yet a live 'type while transmitting' terminal.
- **Mind the drive level.** MT63's high peak-to-average level makes it unforgiving of over-drive — keep ALC barely moving.
- **It's wide — pick your spot.** A 2000 Hz MT63 signal is as wide as an SSB voice signal. Make sure the frequency is clear, especially at 2000 Hz.


## Troubleshooting

- **"The other station can't decode me."** Confirm you're both on the **same Bandwidth and Interleave** and both on **USB**. A mismatch in either setting means nothing decodes.
- **"Send does nothing / status says inhibited."** The red **TX-Inhibit** banner is on, or the SWR guard tripped. Clear the inhibit once it's safe to transmit.
- **"My signal is reported as wide or distorted."** Transmit drive is too high. Lower the computer's output level and/or the radio's audio-input gain until **ALC barely moves**.
- **"There's a delay before my text appears at the far end."** Normal for MT63, especially on **Long** interleave — the interleaving deliberately spreads characters over time. Use Short interleave if the band is good and you want less delay.
- **"MT63 Receive shows nothing or garbled text."** Confirm the **Bandwidth and Interleave match the sender exactly** (there is no auto-detect), that you're on **USB**, and that the signal is tuned into the passband. If it locked and then drifted, click Stop then Start to re-lock.


## Receiving MT63

IcomRigControl can now **read** MT63 straight off the air as well as send it — no extra software and no modem, using the same radio USB audio the transmit side uses. Open **MT63 Receive** in the **DECODE & KEYER** menu. It is a non-modal window, so the dashboard — meters, the waterfall you tune with, and the red TX-Inhibit banner if it's on — stays visible beside it. Receiving never keys the radio, so it is always safe to leave running.

The big difference from every other reader is that MT63 carries **no 'push to start' marker**. The receiver has to find the signal on its own — where its grid of tones sits in time, and how many hertz off your tuning is — before it can decode anything. So there is nothing to click at the exact right moment: set the two pickers, tune close, click **Start**, and leave it. And exactly as on transmit, the **Bandwidth** and **Interleave** must match the sending station or you copy nothing — there is no auto-detect.

1. Put the radio in **USB** (Upper Sideband). MT63 is operated on USB on the HF bands.
2. Set **Bandwidth** (500 / 1000 / 2000 Hz) and **Interleave** (Short / Long) to match the station you're listening to — commonly **MT63-1000 Long** for EMCOMM nets. If either is wrong you copy nothing, so check this first. Both are locked once you click Start.
3. Use the **waterfall** on the dashboard to tune the MT63 signal into the audio passband. It looks like a solid rectangular block of tones; sit it squarely in your filter. You don't have to be perfect — the program corrects a few hertz of mistuning itself — but closer is better.
4. Click **Start**. The indicator reads **Listening…** while it hunts for the signal.
5. When it locks, the indicator changes to **● LOCKED — copying** and decoded text scrolls in. Expect a short delay before text appears, especially on Long interleave — that's the interleaving, not a fault. The tuning hint tells you how far off you were ('On frequency ✓', or e.g. 'Signal is 2 Hz above center').
6. Click **Save…** at any time to keep the text, and **Stop** when you're done.

| Control | What it means |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio and hunting for an MT63 signal to lock onto. |
| **Stop** | Stops listening. Any text already decoded stays in the window so you can still save it. |
| **Clear** | Empties the decoded-text area. |
| **Save…** | Writes the decoded text to a timestamped .txt file in Documents\IcomRigControl\Decoded, ready to open and print. |
| **Bandwidth** | 500, 1000, or 2000 Hz. Must match the sending station — set it before Start (locked while receiving). |
| **Interleave** | Short (32) or Long (64). Must match the sending station — set it before Start (locked while receiving). |
| **LOCKED indicator** | Reads **Listening…** while still hunting, and **● LOCKED — copying** once it has locked and is decoding. |
| **Tuning hint** | Once locked, shows how far off your tuning is. The program corrects small offsets itself; this just tells you how close you are. |
| **Status line** | Plain-language state — which mode it's decoding, when it stopped, and where a saved file went. |

> **It locks once, and both settings must match.** — Two things trip people up. First, **Bandwidth and Interleave must match the sender exactly** — there's no auto-detect, so a mismatch in either means garbage or nothing. Second, this first version **locks once and holds**: it doesn't continuously re-track a drifting signal. If conditions change a lot and it stops copying, click **Stop** then **Start** to re-lock. And tune reasonably close — it corrects only a few hertz on its own (about ±2.5 Hz at 1000 Hz, less at 500, more at 2000).

![The MT63 Receive window: the Start / Stop / Clear / Save… buttons and the Bandwidth and Interleave pickers, the scrolling decoded-text area, and the LOCKED indicator with its tuning hint.](images/06-mt63-receive-window.png)


## The Text Modes Window: Olivia, Contestia, MFSK, DominoEX, THOR and Throb

**Olivia** and **Contestia** do the same job as MT63, getting text through bad conditions, in a much narrower signal. They send one tone at a time, very slowly, with heavy error correction, and can print text from a signal you can barely hear. Contestia is twice as fast as Olivia, a little less tough, and prints only capitals.

**MFSK** (Multiple Frequency Shift Keying) works the same way with lighter error correction. It is faster, copes well with fading on long paths, and needs a somewhat stronger signal. **MFSK16** is the usual setting.

**DominoEX** and **THOR** send 18 tones, and what counts is the step from one tone to the next, so tuning is easy. DominoEX has no error correction and shows its text sooner. THOR adds error correction, at about half the speed. **DominoEX 11** and **THOR 16** are good places to start.

**Throb** is slower still and very narrow, about 70 Hz. Each character is one or two tones that swell and fade together. It has no error correction, prints only capitals, and has to be tuned within 16 Hz. **Throb2** is the usual starting point here.

Open **Text Modes (Olivia, MFSK, THOR…)** in the **DECODE & KEYER** menu. One window receives and sends. Pick the kind of mode, then its setting. An Olivia or Contestia name gives the number of tones and the width: **8/500** means 8 tones in 500 Hz. Both stations must pick exactly the same one; **Olivia 8/500** is the place to start.

![The Text Modes window: the Start, Stop, Clear and Save… buttons, the two Mode pickers (the kind of mode and its setting), the Center box and the Weak signals button across the top; the large scrolling text area; and the type box with Send, Stop Sending and Calibrate Drive… along the bottom.](images/06-olivia-window.png)

1. Put the radio in **USB** and pick the **Mode**. Leave **Center** at 1500.
2. Click **Start** and tune the signal to the middle of the audio. When the line at the lower right says **Copying ✓**, text follows a few seconds later.
3. To answer, type in the box, check the time shown under it, and click **Send**. Turn the power down first: the transmitter stays on for the whole message.
4. Click **Stop Sending** if you need to end it early.

> **Not yet tried on the air.** — All six modes were checked against the fldigi program on a computer, in both directions. A contact over the radio is still to come. The User Manual's chapter on Text Modes has every control and a troubleshooting list.

Next: Feld-Hell — the mode that paints your text as a picture.


# 7. Feld-Hell — Text Painted as a Picture

*The charming 1920s mode that draws your letters dot by dot, the way an old fax machine paints a page. Sending and receiving, both built in.*

> **In a nutshell** — Feld-Hell (also written 'Feld Hell' or 'Hellschreiber') doesn't send letters as data — it *paints* them, dot by dot, the way an old fax machine draws a page. The receiving station's screen shows your letters as little dot pictures that the human eye reads straight off the screen. Because a person reads the picture, it stays readable in noise that defeats 'smarter' modes. IcomRigControl can **send** Feld-Hell with no extra software and no modem. Open **Feld-Hell Transmit** in the DECODE & KEYER menu, set the radio to **USB**, type a line, and click **Send**. There are no speeds to match — just send. To read incoming Feld-Hell, open **Feld-Hell Receive** and watch the letters paint across a scrolling strip.


## What Feld-Hell Is and What It Sounds Like

Feld-Hell was invented by **Rudolf Hell** in the 1920s–30s (the name 'Hell' is the inventor's surname, not the English word). It is a wonderfully old-fashioned text mode that does not send letters as data at all — it draws them. A character is painted on a small grid, **7 dots wide by 7 dots tall**, and sent one vertical column at a time, left to right, by switching a single audio tone on and off (on = a dot, off = a gap). Switching a tone simply on and off like this is called **OOK (On-Off Keying)**. On the air it sounds like a rapid, rhythmic chirping or buzzing — the sound of the dots being keyed.

The whole thing runs at a steady **245 dots per second**, which works out to about **2.5 characters per second** — deliberately slow and sturdy. Feld-Hell is about as narrow as a CW (Morse) signal, so it's a polite, narrow mode that fits in a small slice of band. Its charm is its toughness through the human eye: there's nothing to decode *wrong*, because a person reads the painted letters directly — faint or broken dots are still legible the way faded handwriting still reads.

> **Two windows: Transmit and Receive.** — IcomRigControl both sends and shows Feld-Hell. This chapter covers sending first, then the **Feld-Hell Receive** window at the end. Receiving paints the incoming dots onto a scrolling strip you read with your own eyes — there is no decoded-text box and nothing to Save, because Feld-Hell is a picture, not data.


## When You'd Reach for Feld-Hell

Feld-Hell occupies a different niche from every other mode in this guide, and it helps to know when it shines. Because a human eye reads the painted letters rather than a machine decoding exact symbols, Feld-Hell degrades *gracefully*: as the signal weakens, the dots get fainter and the letters a little ragged, but they stay readable long after a 'cleverer' mode would have collapsed into gibberish. There's no decoder to fool, so there's no sudden cliff where copy drops to zero — it just fades, like old handwriting.

That gives Feld-Hell three real strengths. First, it's **forgiving of tuning and settings** — pick the kind, which is nearly always plain Feld-Hell, and get roughly the right frequency and pitch. Second, it's **narrow and polite**, about as wide as a CW signal, so it fits into a tight spot without bothering the neighbors. Third, it's **fun and historic** — a living link to the 1920s that still works beautifully on the modern bands. The trade-off is speed: at about 2.5 characters per second it's slow, so it's a mode for a relaxed, savored contact rather than for passing volumes of traffic. If you want a charming, rugged, low-key QSO, Feld-Hell is a lovely choice.

> **A mode with a following.** — Feld-Hell has a small, enthusiastic community (there's even a long-running Feld-Hell club). Activity clusters around a few known frequencies and the occasional on-air gathering, so the best way to make a Feld-Hell contact is to show up on one of those frequencies — see the operating example below — rather than to expect random callers across the band.


## The Seven Kinds of Hell

Both windows have a **Kind** picker. The other six paint the same letters at another speed or in another way.

| Kind | Letters a second | How a dot is sent | When to use it |
| --- | --- | --- | --- |
| Feld-Hell | 2.5 | One tone, on and off | The usual one. Use this when unsure. |
| Slow Hell | 0.3 | One tone, on and off | Eight times slower and very narrow, for very weak signals. A short call takes a minute or more. |
| Hell X5 | 12.5 | One tone, on and off | Five times faster and wider. Strong signals only. |
| Hell X9 | 22.5 | One tone, on and off | Nine times faster, over 2 kHz wide. Strong signals only. |
| FSK Hell 245 | 2.5 | Two tones, 122.5 Hz apart | Steady signal, so it holds up better in noise and fading than Feld-Hell. |
| FSK Hell 105 | 2.5 | Two tones, 55 Hz apart | The same with a narrower signal. |
| Hell 80 | 5 | Two tones, 300 Hz apart | Twice as fast as Feld-Hell. |

> **Both stations must use the same kind.** — Both stations must use the same **Kind**; with a different one the strip shows only grey or slanted marks. In the two-tone kinds a dot is the lower tone and a gap is the upper one, so the radio must be on **USB**; on LSB the letters come out white on black.


## Opening the Feld-Hell Transmit Window

In the menu bar, open the **DECODE & KEYER** menu and choose **Feld-Hell Transmit**. A non-modal window titled **Feld-Hell Transmit** opens, so the main dashboard — meters, the transmit indicator, the PTT controls, and the red TX-Inhibit banner if it's on — stays visible beside it. The window is simple: a **Kind** picker, a **Tone** box (in **Hz**), a **Clear** button, a sent-text log, a **'Type to transmit (Feld-Hell)'** box with **Send** and **Stop Sending** buttons, and a status line. There's no decode area, because this window only transmits.

![The Feld-Hell Transmit window: the Kind picker, the Tone (Hz) box, the sent-text log, and the type-to-transmit box with Send and Stop Sending.](images/07-feldhell-transmit-window.png)


## Transmitting

1. Put the radio in **USB** (Upper Sideband). Feld-Hell is operated on USB on every band. Tune so your signal lands in a clear spot — it's narrow, so it fits where CW does.
2. Check the **Tone** box. This is the audio pitch, in Hz, the dots are keyed on. The default **1500 Hz** is the usual Feld-Hell tone. The value is saved as your default.
3. Type your text in the box at the bottom of the window.
4. Click **Send**. IcomRigControl keys the radio, paints your text as Feld-Hell tones, and unkeys automatically. The status line shows the kind and about how many seconds it will take, and the sent text is echoed into the log prefixed with '>>' so you have a record of what went out.


## The Tone Setting and Why Tuning Is Forgiving

The **Tone** box sets the audio pitch (default 1500 Hz) that your dots are keyed on. Here's the nice part: because a *human* reads the painted picture rather than a machine decoding exact tones, the other station only needs to be **roughly** on the same pitch — there's no precise tuning to get wrong, and as long as you both use the same Kind there is nothing else to match. You just set a sensible tone (1500 is fine), tell your contact roughly where you are, and send. This forgiving nature is part of what makes Feld-Hell so pleasant and robust.

> **Little to match — that's the appeal.** — Unlike MT63 (bandwidth + interleave) or RTTY (shift + baud) or PSK (mode), in Hell the two stations agree only on the **Kind**, and roughly on the frequency and pitch. There's no decoder to get wrong — only a picture and a pair of eyes.


## The Feld-Hell Controls Reference

| Control | What it means |
| --- | --- |
| **Kind** | Which of the seven kinds of Hell to send. Remembered. |
| **Tone (Hz)** | The audio pitch the dots are keyed on. Default 1500 Hz. Locked while sending. Saved as your default. |
| **Clear** | Empties the sent-text log. |
| **Type to transmit** box | Where you type the text to paint and send. |
| **Send** | Keys the radio, paints your text as Feld-Hell tones, and unkeys. Echoes the text with '>>'. Obeys Receive-Only and the SWR guard. |
| **Stop Sending** | Stops part way and returns the radio to receive. Your text stays in the box. |
| **Status line** | Plain-language state — 'Transmitting Feld-Hell…' while sending, or why transmit was refused. |


## Operating Example — Calling CQ on a Feld-Hell Frequency

Feld-Hell has a small, friendly following, and operators gather around known 'watering-hole' frequencies — on 20 meters that's often near **14.063 MHz**. You're calling CQ from Illinois as **KE4CON** to see who's about.

1. Set the radio to **USB**, tune to a clear spot near **14.063 MHz**, and confirm your drive is low (ALC barely moving) and **Receive-Only** is off.
2. Open **Feld-Hell Transmit** and leave the **Tone** at **1500 Hz**.
3. In the type box, enter your call: `CQ CQ CQ DE KE4CON KE4CON KE4CON FELD HELL K` and click **Send**.
4. The status reads 'Transmitting Feld-Hell, about N seconds…' and the log shows `>> CQ CQ CQ DE KE4CON KE4CON KE4CON FELD HELL K`. The radio keys and chirps out your dots; at any station watching this frequency, your call paints across their screen as neat dotted letters.
5. A station answering would paint their call back to you: you'd see `KE4CON DE K9HELL …` paint across your own **Feld-Hell Receive** window. You'd then exchange names, a signal report ('your print is solid' / 'print is faint but readable'), and QTH — all typed and Sent the same way.
6. To sign off you'd type `K9HELL DE KE4CON TNX FB QSO 73 SK` and click **Send**. Click **Clear** to tidy the log afterward.

> **Report the 'print,' not just the signal.** — Because Feld-Hell is read by eye, operators often describe how your text *looks* on their screen — 'solid print,' 'faint but readable,' 'doubling a little' — as well as (or instead of) a conventional RST report. If someone says your dots are smeared or doubled, that's almost always over-drive: turn your audio down.


## Honest Limitations

- **Receive is a picture you read by eye.** Feld-Hell Receive paints the incoming dots onto a scrolling strip — there is no decoded-text box and no Save, because Feld-Hell is a picture, not data. It shows one signal at a time (tune the one you want onto the Center pitch).
- **Send is whole-buffer.** Clicking Send transmits the text you've typed as one over; it is not yet a live 'type while transmitting' terminal.
- **It's slow.** Feld-Hell sends about 2.5 characters per second — deliberately. Keep overs short and to the point; Feld-Hell is for savoring a contact, not for rapid traffic.
- **Keep the drive low.** Feld-Hell's clean, narrow signal depends on low, undistorted drive; over-driving it smears the dots and makes the text hard to read at the far end.


## Troubleshooting

- **"The other station says my text is hard to read."** Lower your transmit audio drive until **ALC barely moves**. Smeared or doubled dots are almost always over-drive.
- **"Send does nothing / status says inhibited."** The red **TX-Inhibit** banner is on, or the SWR guard tripped. Clear the inhibit once it's safe to transmit.
- **"The other station can't find my signal."** Feld-Hell is narrow — make sure you told them the exact frequency. Unlike voice, there's no wide signal to stumble onto.
- **"My PC speakers chirp but the radio transmits nothing."** The **Audio Output Device** is pointed at your computer speakers, not the radio — fix it in Settings (the Setup chapter).


## Receiving Feld-Hell

IcomRigControl can **read** Feld-Hell as well as send it, straight through the radio's USB audio with no extra software. Open **Feld-Hell Receive** in the **DECODE & KEYER** menu. It is a non-modal window, so the dashboard — meters, the waterfall, and the tuning controls — stays beside it, and receiving never keys the radio, so it's safe to leave running.

Remember that Feld-Hell is a **picture** mode: the program doesn't turn the signal into letters, it paints the dots and **you read them with your eyes**. So the receive window has no decoded-text box and **no Save button** — there's nothing in letter form to save. What it shows is a grey strip, like a scrolling ticker tape, with the incoming text painted on it as a dot picture. A clean signal paints crisp dark letters; a weak one paints fainter, grainier ones.

1. Put the radio in **USB** (Upper Sideband). Feld-Hell is operated on USB on every band.
2. Set the **Center (Hz)** box to the tone you expect — **1500 Hz** is the usual value. You don't have to be exact, because a human reads the picture; close is good enough.
3. Use the **waterfall** on the dashboard to tune the signal in. Feld-Hell is narrow, about as wide as a CW note; aim to put its tone at the Center pitch you set.
4. Click **Start**. The strip begins scrolling. When a clear tone is being heard the hint reads **Signal present**.
5. Read the letters off the strip as they scroll by, newest on the right. If they sit high or low, that's normal — the strip is drawn twice-tall so a full line is always readable in one of the two bands.
6. Click **Clear** to wipe the strip for a fresh line, or **Stop** when you're done.

| Control | What it means |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio and painting the strip. |
| **Stop** | Stops listening. Whatever is already on the strip stays visible. |
| **Clear** | Wipes the strip clean so you can start a fresh line. |
| **Kind** | Which of the seven kinds of Hell to read. It must match the sender. Locked while receiving, and remembered. |
| **Center (Hz)** | The audio pitch the Feld-Hell tone sits on — 300 to 3000 Hz, 1500 Hz by default. Tune the radio so the signal lands here. Saved as your default, and locked while receiving. |
| **Signal present / No signal** | A hint that a clear tone is being heard. It is not a 'lock' — Feld-Hell has nothing to lock onto — just a sign that something is coming in. |
| The strip (light panel) | The scrolling dot-picture of the incoming text. Newest dots arrive on the right and scroll left, like a ticker tape. Hell X5 and Hell X9 fill a line in two to four seconds, too fast to read as it scrolls. For those two the strip becomes a page of five lines that fills from the top like writing, and moves up a line when it is full. Read the letters by eye. |
| **Status line** | Plain-language state — listening, stopped, or any problem starting up. |

> **You read it by eye — and there's no Save.** — Feld-Hell deliberately has no decoded-text box and no **Save** on receive, because the program never turns the picture into letters — that's your job, and it's the whole point of a 'fuzzy' mode: your brain reads letters even when noise has smudged some dots. If you want to keep what you saw, use your operating system's screenshot feature (on Windows, **Windows key + Shift + S**). One signal at a time: the strip paints whatever tone sits on the Center frequency, so if several signals are close, tune the one you want onto Center.

![The Feld-Hell Receive window: the Start / Stop / Clear buttons, the Kind picker, the Center (Hz) box, the 'Signal present' hint, and the light strip where the dot-raster text scrolls by.](images/07-feldhell-receive-window.png)

Next comes the one mode in this guide that sends a picture instead of text: SSTV.


# 8. SSTV — Sending and Receiving a Picture

*Slow-Scan Television: turn a photo into sound, send it over the air, and watch it paint onto the other operator's screen. Sending and receiving, both built in.*

> **In a nutshell** — SSTV (Slow-Scan Television) sends a still picture over the air as a stream of audio tones. On the air it sounds like a rising-and-falling warble with a steady 'tick' at the start of each line. IcomRigControl can **send** an SSTV picture with no extra software and no modem. Open **SSTV Transmit** in the DECODE & KEYER menu, set the radio to **USB**, pick a **Mode** (Scottie S1 or Martin M1 if you are not sure), click **Choose Image…** to pick a photo, check the preview, and click **Send Image**. A picture takes from about half a minute to almost seven minutes to send, depending on the mode, so do not touch the dial while it transmits. To read incoming pictures, open **SSTV Receive**, which detects the mode automatically and paints each picture as it arrives.


## What SSTV Is and What It Sounds Like

SSTV stands for **Slow-Scan Television** — a way of sending a single still picture (not moving video) over a normal voice-width radio channel by turning the picture into sound. The picture is scanned one line at a time, left to right and top to bottom, and the brightness and color of each dot is sent as an audio tone: a low tone for dark, a high tone for bright, with separate passes for the red, green, and blue parts of the image. The receiving station turns those tones back into dots and paints the picture onto its screen, line by line, as the sound arrives. Because it is slow — a whole frame takes from 36 seconds to several minutes — it is called *slow-scan*, as opposed to the fast-scan full-motion television you watch at home.

On the air, SSTV is unmistakable once you've heard it: a continuously rising and falling warble (that's the picture brightness sweeping across each line) punctuated by a short, regular **tick** at the very start of every line (that's the line-sync pulse that keeps the two stations lined up). At the very beginning of a transmission you'll hear a brief two-tone 'header' — this is the **VIS (Vertical Interval Signaling)** code, a little digital label that tells the receiving program *which SSTV mode* is coming, so modern SSTV software can switch to the right mode automatically. IcomRigControl sends that header for you, so the station receiving your picture doesn't have to guess the mode.

> **Two windows: Transmit and Receive.** — IcomRigControl both sends and receives SSTV, in two separate windows. This chapter covers sending first, then the **SSTV Receive** window at the end. Receiving is even easier than sending: it reads the VIS header at the start of each picture and sets the mode for you automatically, so there's nothing to match — you just tune the signal in.


## When You'd Reach for SSTV

SSTV is the one mode in this guide that sends a *picture* instead of text, and that's exactly when you'd reach for it: to show something rather than describe it. Operators send a photo of their station ('here's my shack'), a QSL-style card with their callsign and location, a picture of the view out the window, a weather scene, an event banner, or just something fun. It's a sociable, show-and-tell mode with a devoted following, and there are gatherings and on-air nets built entirely around swapping images. The International Space Station even transmits SSTV images down to earth during special events, and hams around the world receive them.

SSTV is also a genuinely useful emergency-communications tool: a picture can carry information that would be slow or error-prone to pass by voice — a map, a handwritten list, a damage photo, a form. For both the fun and the serious uses, the appeal is the same: a single picture, sent over a few watts of radio, painting itself onto a screen hundreds or thousands of miles away. The trade-off is time and bandwidth: a picture takes much longer to send than a line of text and occupies a full voice-width channel, so SSTV is for a deliberate, savored exchange, not for rapid traffic.


## The Picture Types (Modes)

SSTV isn't a single format — there are dozens of named modes, differing in how big the picture is, how the color is sent, and how long a frame takes. IcomRigControl sends and receives 18 of them. On HF (High Frequency, the shortwave bands where most SSTV happens) you will meet **Scottie S1** and **Martin M1** most, so start there. The Martin, Scottie, Pasokon and Wraase modes send every line three times, once each for the red, green, and blue parts of the picture, a scheme called **RGB (Red, Green, Blue)**. The Robot and PD modes send the brightness in full detail and the color more coarsely, which saves time and is hard to see. The golden rule is simple: **both stations must use the same mode.** Because IcomRigControl sends the VIS header, a modern receiving program will switch to your mode by itself; you only need to tell a human contact which mode you're about to send so they're ready.

| Mode | Picture size | Color | Time to send | Best for |
| --- | --- | --- | --- | --- |
| **Martin M1** | 320 × 256 | Full (RGB) | 1 min 54 s | A very common color mode on the HF (High Frequency) bands. A good default when you are calling. |
| **Martin M2** | 320 × 256 | Full (RGB) | 58 s | Martin M1 at twice the speed, with softer detail. |
| **Scottie S1** | 320 × 256 | Full (RGB) | 1 min 50 s | The other very common HF color mode; equally good quality. |
| **Scottie S2** | 320 × 256 | Full (RGB) | 1 min 11 s | A faster Scottie, with softer detail. |
| **Scottie DX** | 320 × 256 | Full (RGB) | 4 min 29 s | Very slow, for weak signals: it gives the clearest small picture through noise. |
| **Robot 36** | 320 × 240 | Lighter color | 36 s | The fastest. Handy when the band is busy; softer color. |
| **Robot 72** | 320 × 240 | Lighter color | 1 min 12 s | Like Robot 36, but every line has its own color. |
| **PD50** | 320 × 256 | Lighter color | 50 s | A quick small picture. |
| **PD90** | 320 × 256 | Lighter color | 1 min 30 s | A small picture with more detail than PD50. |
| **PD120** | 640 × 496 | Lighter color | 2 min 6 s | A big picture in about the time of a small one. |
| **PD160** | 512 × 400 | Lighter color | 2 min 41 s | A middle size, with finer detail. |
| **PD180** | 640 × 496 | Lighter color | 3 min 7 s | A big picture, sharper than PD120. |
| **PD240** | 640 × 496 | Lighter color | 4 min 8 s | A big picture, sharper still. |
| **PD290** | 800 × 616 | Lighter color | 4 min 49 s | The biggest picture. |
| **Pasokon P3** | 640 × 496 | Full (RGB) | 3 min 23 s | A big picture with full color in every dot. |
| **Pasokon P5** | 640 × 496 | Full (RGB) | 5 min 5 s | The same, slower and sharper. |
| **Pasokon P7** | 640 × 496 | Full (RGB) | 6 min 46 s | The slowest and sharpest of all. |
| **Wraase SC2-180** | 320 × 256 | Full (RGB) | 3 min 2 s | A small picture of very high quality. |

> **What the picture sizes mean.** — The sizes (320 × 256, 320 × 240) are the picture's width and height in dots. IcomRigControl automatically fits your chosen photo to the right size for the mode, so you never have to resize anything yourself. A bigger picture is not always a better one: PD120 squeezes four times the dots of Martin M1 into about the same time, so each dot has less sound behind it and suffers more from noise.


## Opening the SSTV Transmit Window

In the menu bar, open the **DECODE & KEYER** menu and choose **SSTV Transmit**. A non-modal window titled **SSTV Transmit** opens, so the main dashboard — meters, the transmit indicator, the PTT controls, and the red Receive-Only banner if it's on — stays visible beside it. The window is laid out top to bottom: a **Mode** dropdown with a **Choose Image…** button and a **Calibrate Drive…** button along the top, a large **preview area** in the middle (showing exactly the picture that will be sent), **Send Image** and **Stop Sending** buttons at the bottom right, and a green **status line** underneath. There's no decode area, because this window only transmits.

![The SSTV Transmit window: the Mode dropdown, Choose Image… and Calibrate Drive… buttons, the central image preview, the Send Image and Stop Sending buttons, and the status line.](images/08-sstv-transmit-window.png)


## Choosing a Mode

Click the **Mode** dropdown at the top left and pick a mode — the dropdown shows each mode's name, picture size and sending time, for example **'Martin M1 (320×256, 1 min 54 s)'**. If you've already chosen an image, the preview re-fits to the new mode's shape automatically when you switch. Your choice is saved as your default for next time. If you don't know what your contact wants, **Martin M1** is the safe, high-quality default; switch to **Robot 36** when you want a quick picture through on a busy or fading band.


## Choosing an Image

1. Click **Choose Image…**. Your computer's normal file-picker opens.
2. Browse to any ordinary picture file (a JPEG or PNG photo, for example) and open it.
3. The preview area fills with your picture, **fit to the mode's frame and letterboxed on a black background** if its shape doesn't exactly match. The status line reads 'Loaded <filename> — ready to send as <mode>.'
4. Look at the preview carefully: **what you see is exactly what will transmit.** If the framing isn't what you want, crop or rotate the picture in any photo app first, then choose it again.

> **The preview is the truth.** — IcomRigControl shows you the real, letterboxed, mode-fitted image — not a rough approximation — so the preview is precisely what the far station will see painted onto their screen. A picture with text on it (your callsign, a greeting) works beautifully in SSTV; just make the text large and bold, because fine detail softens over the air.


## Setting Your Transmit Drive First

SSTV is an audio mode like all the others in this guide, which means the single most important thing you can do for a good-looking picture is keep your transmit audio **low and clean**. If you over-drive the radio, the picture arrives at the far end smeared, streaked, or torn — the SSTV equivalent of a distorted voice. The Setup chapter explains how to set your drive so the radio's **ALC (Automatic Level Control)** meter barely moves; do that once and it applies to SSTV too.

For convenience there is also a **Calibrate Drive…** button right in the SSTV window. It opens the auto-drive helper, which keys the radio with a short test tone and automatically trims your transmit audio until the ALC reads clean. Because it transmits a test tone, do it into a **dummy load** (a device that absorbs your signal so you don't put a test tone on the air), or at least on a clear frequency you're allowed to use. You only need to do this once; the calibrated level is saved and applied to every send.

> **Low drive matters even more for a long picture.** — An SSTV frame is a steady tone for its whole length, up to almost seven minutes in the slowest mode. That works the transmitter hard, so turn the power down as your radio's manual advises for steady (100 % duty) modes. A clean, low-drive signal for that whole time is polite to the band and gives the sharpest picture at the far end. If your ALC meter swings up while the picture is sending, stop, turn your audio down, and send again — a wide SSTV signal splatters across a lot of the band for a long time.


## Sending the Picture

1. Put the radio in **USB (Upper Sideband)**. SSTV is operated on USB on every band.
2. Tune to a clear frequency — on 20 meters, the SSTV calling frequency is **14.230 MHz** (see the example below). Listen first and make sure no one is mid-picture.
3. Pick your **Mode** and your image, and confirm the preview looks right.
4. Confirm **Receive-Only** is off and your drive is set (ALC barely moves).
5. Click **Send Image**. IcomRigControl keys the radio, sends the VIS header and then the picture as audio, and unkeys automatically. The status line says which mode is going out and how long it takes, and the Send button is disabled until it finishes.
6. To end early, click **Stop Sending**; the radio goes back to receive within about a second.
7. **Leave everything alone until it's done.** Don't tune, don't change mode, don't click away. When it finishes, the status reads 'Image sent.' and you're back to receive.

> **Don't touch the dial while it sends.** — An SSTV picture is sent as one continuous transmission. Moving the tuning dial, switching mode, or keying anything else partway through will tear the picture at the far end. Start it, then let it run.


## The SSTV Controls Reference

| Control | What it means |
| --- | --- |
| **Mode** dropdown | Which SSTV mode to send. The far station must use the same mode (the VIS header lets modern software match it automatically). Shows each mode's name, picture size and sending time. Saved as your default; locked while sending. |
| **Choose Image…** | Opens a file-picker to select the picture to send. The preview then shows the picture fit to the mode's frame, letterboxed on black — exactly what will transmit. |
| **Calibrate Drive…** | Opens the auto-drive / ALC helper, which keys the radio with a test tone and trims your transmit audio to a clean level. Use a dummy load. Done once; saved and applied to every send. |
| **Preview area** | Shows the exact picture that will be sent (fit and letterboxed). 'No image chosen' until you pick one. The truth about what the far end will see. |
| **Send Image** | Keys the radio, sends the VIS header and the picture as audio, and unkeys. Disabled while sending. Obeys Receive-Only and the SWR guard. |
| **Stop Sending** | Ends a picture part way and returns the radio to receive. The other station keeps the top part. |
| **Status line** (green) | Plain-language state — the default reminder, 'Loaded <file>…', 'Transmitting…' with the mode and time, 'Image sent.', or why a send was refused. |


## Operating Example — Sending a Picture on the SSTV Calling Frequency

SSTV operators gather around a few well-known 'watering-hole' frequencies, and on 20 meters the classic SSTV calling frequency is **14.230 MHz**, USB. You want to send a picture of your station — a photo with your callsign **KE4CON** across the bottom — and see who's about. You've already chosen Martin M1 and loaded the photo, and your drive is set clean.

1. Set the radio to **USB** and tune to **14.230 MHz**. **Listen first** — SSTV stations take turns, and sending over someone mid-picture ruins their image. Wait for a clear gap.
2. In the SSTV Transmit window, confirm the **Mode** reads **Martin M1 (320×256, 1 min 54 s)** and your photo is in the preview with your callsign readable.
3. Confirm **Receive-Only** is off. Click **Send Image**.
4. The status reads 'Transmitting Martin M1 (1 min 55 s)… do not touch the dial.' You hear the brief VIS header, then the warble-and-tick of the picture going out. The radio is keyed for about two minutes.
5. **Wait it out without touching anything.** At the far end, any station tuned to 14.230 watches your photo paint down their screen, line by line, with your callsign appearing across the bottom. When it finishes, the status reads 'Image sent.'
6. A station that caught your picture might call you by voice or send a picture back. If they send one, you'd watch it paint into your own **SSTV Receive** window (covered at the end of this chapter). You'd then swap a signal report and perhaps another picture, taking turns so you never transmit over each other.
7. When you're done, there's nothing to clean up — just stop sending and tune on.

> **Put your callsign in the picture.** — SSTV operators conventionally overlay their callsign on the image itself, large and legible, so anyone who catches the picture knows instantly who sent it — and so you satisfy station-identification rules with the picture itself. Big, bold, high-contrast text survives the trip; thin, small text softens and can become unreadable.


## Honest Limitations

- **Receive auto-detects the mode.** SSTV Receive reads the VIS header and picks the mode for you — there's no mode to set. It has to hear that header, so a picture you tune in half way through is not drawn.
- **18 modes, not every mode ever made.** Rare and old ones, such as Wraase SC2-120, Martin M3 and M4, and the black-and-white Robot modes, aren't offered.
- **Not yet tried over the air.** On a computer, another SSTV program (slowrx) recognized and showed our pictures in all 18 modes, and our receiver was tested with noise, mistuning and a mismatched sound card.
- **Both stations must use the same mode.** The VIS header lets modern receiving software match your mode automatically, but a contact using a program without auto-mode-detect must set the mode by hand — so tell them which one you're sending.
- **It's slow and wide.** A picture occupies a full voice-width channel for minutes at a time. Listen first, keep the drive low, and don't tune or key anything else while it sends.
- **Detail is limited.** The pictures are small (320 to 800 dots wide) and softened by the trip over the air. Big, bold images and large text work; fine print and tiny detail don't survive.


## Troubleshooting

- **"The other station's picture arrived torn, slanted, or in the wrong colors."** They were on a different mode, or their software didn't catch the VIS header. Tell them exactly which mode you sent (for example 'Martin M1') so they can set it by hand.
- **"My picture arrives smeared, streaked, or with torn lines."** Your transmit drive is too high. Lower your audio until **ALC barely moves** (the Setup chapter, or the **Calibrate Drive…** button), then send again.
- **"The picture tore partway down."** Something moved mid-transmission — the dial, the mode, or another key-up. Send it again and don't touch anything until the status reads 'Image sent.'
- **"Send Image does nothing / status says inhibited."** The red **Receive-Only (TX-Inhibit)** banner is on, or the SWR guard tripped. Clear the inhibit once it's safe to transmit.
- **"My PC speakers warble but the radio transmits nothing."** The **Audio Output Device** is pointed at your computer speakers, not the radio — fix it in Settings (the Setup chapter).
- **"The picture looks wrong in the preview."** The preview is exactly what will send. Crop or rotate the picture in a photo app first, then click **Choose Image…** again, or switch **Mode** to re-fit it.


## Receiving SSTV

IcomRigControl can **receive** SSTV pictures as well as send them, with no extra software and no external hardware. Open **SSTV Receive** in the **DECODE & KEYER** menu. It is a non-modal window, so the dashboard — meters, the waterfall you tune with, and the red TX-Inhibit banner if it's on — stays visible beside it. Receiving never transmits, so it's always safe to leave running.

The key difference from transmitting is that you **do not pick a mode**. Every SSTV transmission starts with a short VIS code (Vertical Interval Signaling) that announces which mode is coming; the receive window reads it and switches itself to it, then paints the picture on screen **line by line, top to bottom**, as the audio arrives. You just tune the signal in and click Start.

1. Put the radio in **USB** (Upper Sideband). On 20 meters, tune to the SSTV calling frequency **14.230 MHz** (14.233 MHz is also common). You should hear the warbling, fluttering tones of SSTV.
2. Use the **waterfall** on the dashboard to center the signal — SSTV fills the audio passband, so aim for it sitting squarely in the filter, not off to one edge. If you are off by up to about 100 Hz, the program notices and puts the colors right by itself.
3. Click **Start**. The status line says it is listening. Nothing appears until a transmission actually begins — pictures start with the VIS header, so if one is already halfway through, wait for the next.
4. When a transmission begins, the **Mode** readout shows what was detected and the picture starts filling from the top. The **Progress** readout climbs toward 100%.
5. When the picture is complete, the status line says so. Click **Save Image…** to keep it as a PNG. The window keeps listening for the next picture automatically.
6. Click **Stop** when you're done.

| Control | What it means |
| --- | --- |
| **Start** | Begins listening to the radio's receive audio. The program hunts for an SSTV VIS header and, once it hears one, locks to that mode and starts drawing. |
| **Stop** | Stops listening. Any picture already on screen stays visible so you can still save it. |
| **Mode** | Shows the mode detected from the signal — '—' until a picture starts, then its name, for example 'Martin M1'. You do not set this; it's read from the signal's VIS header. |
| **Progress** | How much of the current picture has arrived, as a line count and percentage, for example '128 / 256 lines (50%)'. |
| Picture area | The large panel where the received picture builds, scan line by scan line, from the top down. |
| **Save Image…** | Saves the picture currently on screen as a PNG to Documents\IcomRigControl\SSTV. Enabled once a picture has started arriving. |
| **Status line** | Plain-language state — listening, which mode it locked, when an image is complete, and where a saved file went. |

> **The mode is detected, not chosen.** — Unlike transmitting, you never pick a mode when receiving — the program reads the VIS header at the start of each transmission and sets itself to it. If a signal uses a mode that isn't in the list, nothing is drawn. It follows **one signal at a time** (tune the one you want in cleanly if several are close). A difference in speed between the two stations' sound cards, which makes pictures lean, is corrected by itself. On a noisy signal the picture gets softer rather than speckled. Saved files land in Documents\IcomRigControl\SSTV (on Windows this may be redirected into OneDrive — search for the file name in the status line if you can't find it).

![The SSTV Receive window: the Start / Stop buttons, the green Mode readout, the blue Progress readout, the picture area filling in from the top, and the Save Image… button.](images/08-sstv-receive-window.png)

That completes the picture mode. The last mode chapter is different again: FT8 and the other weak-signal data modes, run in WSJT-X with IcomRigControl as the radio.


# 9. FT8 and Other Data Modes — Through the Rig Server

*Let WSJT-X (and N1MM+, JTDX, fldigi) use this radio through IcomRigControl — the way to run FT8, FT4, and more.*

> **In a nutshell** — FT8 (and FT4, JS8, and other data modes) aren't operated inside IcomRigControl — they run in **WSJT-X**, with IcomRigControl acting as the radio WSJT-X controls. Open the **Rig Server** window (REMOTE menu), click **Start**, then in WSJT-X choose the radio type **'Hamlib NET rigctl'** and enter the address the window shows (by default `127.0.0.1` and port `4532`). WSJT-X now tunes and keys your radio *through* IcomRigControl, while IcomRigControl keeps running its waterfall, meters, and logging. Nothing extra to install; your transmit-safety switches still apply.


## Why FT8 Is Run This Way

FT8 is the hugely popular weak-signal data mode that lets you work the world on tiny signals with short, automatically-sequenced exchanges. It is a tightly-timed mode (every transmission starts on an exact 15-second boundary) with its own carefully-tuned decoder, and essentially everyone runs it with the free program **WSJT-X** (or its cousin JTDX). Rather than reinvent all of that, IcomRigControl takes the smarter path: it lets WSJT-X do FT8 — the best tool for the job — while making your radio available to WSJT-X *through* IcomRigControl.

The benefit is that you get the finest FT8 software **and** IcomRigControl's conveniences at the same time: your waterfall keeps scrolling, your meters keep reading, your logging keeps working, and — importantly — IcomRigControl's transmit-safety switches still protect you, because WSJT-X's commands pass through IcomRigControl's own radio code. This same path also serves FT4, JS8Call, WSPR, and any other program that speaks the Hamlib network language.


## What the Rig Server Is

Your radio has only one control cable, and only one program can hold it at a time. The **Rig Server** solves that by making **IcomRigControl the one program that owns the radio**, and then letting every other program talk to the radio *through* IcomRigControl over the network. It does this by speaking the same standard control language a dedicated **Hamlib 'rigctld'** server speaks — the exact language WSJT-X, N1MM+, JTDX, fldigi, and many loggers already know. To those programs, IcomRigControl simply looks like a radio they can connect to, the same way they'd connect to Ham Radio Deluxe.

> **Two different 'network' features.** — Don't confuse the **Rig Server** (this chapter — a standard Hamlib rigctl server that *any* ham program can use) with IcomRigControl's own remote-control link (which connects a *second copy of IcomRigControl* over the network). WSJT-X and N1MM+ use the **Rig Server**; that's the one you want for FT8.


## Opening and Starting the Rig Server

On the main dashboard, in the **REMOTE** group, click **Rig Server**. A window titled **'Rig Server (Hamlib / rigctl)'** opens. Its controls:

| Control | What it means | What to do |
| --- | --- | --- |
| **Port** box | The network port other programs connect to. The ham standard is **4532** (the usual rigctld port), already filled in. | Leave it at 4532 unless something else on your computer uses that port. Changeable only while stopped. |
| **Allow other computers on my network** toggle | OFF = only programs on *this same computer* can connect (the safe default). ON = any computer on your network can connect. | Leave it **OFF** unless a program on another computer needs this radio, and only turn it ON on a trusted network. |
| **Start** button | Turns the server on. | Click it. The address list fills in and the status line turns green. |
| **Stop** button | Turns the server off. | Click it when finished, or just close the window. |
| **Connected programs** count | How many programs are connected right now. | Informational — it ticks up when WSJT-X connects. |
| **Address list** | The exact address(es) to type into the other program. | Copy the one you need into the other program's rig settings. |
| **Status line** | Plain-language state (running, stopped, or an error). | Read it if something doesn't connect. |

![The 'Rig Server (Hamlib / rigctl)' window: the Port box (4532), the 'Allow other computers on my network' toggle, Start/Stop, the connected-programs count, the address list to copy, and the status line.](images/09-rig-server-window.png)

> **Keep this window open while you operate FT8.** — Closing the Rig Server window **stops the server**, and WSJT-X will lose the radio. Start it, leave it open beside WSJT-X, and stop it (or close it) when you're done.


## Pointing WSJT-X at IcomRigControl

1. Start IcomRigControl, connect to your radio as usual, and confirm the dial reads correctly.
2. Open the **Rig Server** window and click **Start**. Note the address it shows — by default **`127.0.0.1`** and port **`4532`**.
3. In **WSJT-X**, open **File → Settings** and click the **Radio** tab.
4. In the **Rig** dropdown, choose **'Hamlib NET rigctl'**.
5. In the **Network Server** box, type the address and port from step 2, joined by a colon — for example **`127.0.0.1:4532`**. (Use your real values; if you changed the port, use that port.)
6. Set **PTT Method** to **CAT** (so WSJT-X keys the transmitter through IcomRigControl).
7. Click **Test CAT**. The button should turn green and WSJT-X should read your radio's frequency. Click **Test PTT** to confirm it can key and unkey (it transmits briefly — make sure your antenna or a dummy load is connected).
8. Click **OK**. WSJT-X now controls the radio through IcomRigControl.

![WSJT-X's Settings → Radio tab set for IcomRigControl: Rig = 'Hamlib NET rigctl', Network Server = 127.0.0.1:4532, PTT Method = CAT, with Test CAT showing green.](images/09-wsjtx-radio-settings.png)


## Pointing N1MM+, JTDX, and fldigi

- **N1MM Logger+:** open **Config → Configure Ports, Mode Control, Audio, Other**, go to the **Hardware** tab, add a radio, choose the **Hamlib / rigctld** option for the radio type, and enter the same `127.0.0.1:4532` address.
- **JTDX:** identical to WSJT-X (same settings screen) — choose **'Hamlib NET rigctl'** and enter the address.
- **fldigi:** in **Configure → Rig Control → Hamlib**, point it at the rigctld host and port.
- **Log4OM and most other loggers:** choose their **Hamlib / rigctld (network)** option and enter the host and port.

In every case the idea is the same: pick the program's **'Hamlib network' / 'rigctld'** radio option, and give it the address from the Rig Server window.


## The Companion Programs Window

Rather than opening and setting up each program by hand, the dashboard has a **Companion Programs** button (REMOTE menu) that gathers it in one place. It finds WSJT-X, N1MM+, and Ham Radio Deluxe on your computer, launches them, and — for WSJT-X — writes its config to point at IcomRigControl automatically. At the top it shows the exact **rig address** to enter (for example `127.0.0.1:4532`) and a reminder to start the Rig Server first. Below is one card per program with a **Program file** box (auto-filled, or paste the path if not found), a **Re-detect** button, a **Launch** button, and — on the WSJT-X card — a **'Point WSJT-X at IcomRigControl'** button.

![The Companion Programs window: the rig address to enter at the top, and one card per program (WSJT-X, N1MM+, HRD) with its Program file box, Re-detect and Launch buttons, and — on the WSJT-X card — the 'Point WSJT-X at IcomRigControl' button.](images/09-companion-programs-window.png)

> **The one manual step for WSJT-X.** — The 'Point WSJT-X at IcomRigControl' button sets the radio type and the network address (and makes a dated backup of your WSJT-X.ini first, changing only those two lines). It deliberately does **not** change WSJT-X's **PTT Method**, which is stored in a format unsafe to edit from outside WSJT-X. So the first time, open WSJT-X **Settings → Radio** and set **PTT Method** to **CAT**, then **Test CAT** and **Test PTT**. You do this only once. Also: **close WSJT-X before clicking the button** — WSJT-X rewrites its settings on exit, which would undo the change.


## The Rig Server Controls Reference

The full control list is in the table above under 'Opening and starting the Rig Server.' In short: **Port** (default 4532), **Allow other computers** (default off), **Start**/**Stop**, the live **connected-programs** count, the **address list** to copy, and the **status line**. On a headless Raspberry Pi there's no window — you start the rig server from the command line instead:

```
IcomRigControl.UI --headless-server --port /dev/ttyUSB0 --rigctldport 4532
```

- Replace `/dev/ttyUSB0` with your radio's actual serial device.
- Add `--rigctldlan` to let other computers on the network connect (usually what you want on a headless box — and only on a trusted network).
- Add `--model IC705` (or `IC7300MK2`) if the radio isn't the default IC-7300.
- You can run the rig server and the phone/tablet web page together by adding both `--rigctldport` and `--webport` — they share the one radio connection.


## Operating Example — An FT8 QSO on 20 Meters

You want to work FT8 on 20 meters from Illinois as **KE4CON**. FT8 is almost entirely automatic once it's running — you click a station and WSJT-X sequences the whole contact for you. Here's the flow.

1. In IcomRigControl: connect to the radio, open **Rig Server**, click **Start**. Note `127.0.0.1:4532`. Set the radio to **USB** (WSJT-X will handle the data-mode specifics) and keep your transmit drive low.
2. In WSJT-X: on the **Radio** tab, 'Hamlib NET rigctl' at `127.0.0.1:4532`, **PTT Method = CAT**, **Test CAT** green. Set the band to **20m** — WSJT-X tunes IcomRigControl's radio to **14.074 MHz**, the FT8 calling frequency, and you'll see the waterfall light up in both programs.
3. WSJT-X decodes a window full of stations every 15 seconds. You see `CQ W7XYZ DN17` — W7XYZ in grid DN17 is calling CQ.
4. Double-click that line. WSJT-X takes over and runs the standard FT8 sequence automatically, keying your radio through the Rig Server on each 15-second slot: it sends `W7XYZ KE4CON EN50` (your call and grid) → W7XYZ replies `KE4CON W7XYZ -12` (your signal report, −12 dB) → WSJT-X sends `W7XYZ KE4CON R-07` (roger, and your report of him) → W7XYZ sends `KE4CON W7XYZ RR73` (received, and 73) → WSJT-X sends `W7XYZ KE4CON 73`.
5. That's a complete FT8 QSO — a minute or so of automatic back-and-forth. WSJT-X logs it; because you decided to stick with HRD as your logger, the contact flows to Ham Radio Deluxe through its own logging path, and IcomRigControl's own log/UDP integrations capture it too.
6. Watch IcomRigControl's dashboard the whole time: the transmit indicator flashes on each of your 15-second overs, the meters read, and if you'd left **Receive-Only** on, WSJT-X's keying would simply be refused — a safe way to decode-only.

> **The FT8 sequence in one line.** — A normal FT8 contact runs: **CQ → (your call + grid) → (signal report) → (R + report) → RR73 → 73.** Each step is one 15-second transmission, and WSJT-X does them for you once you double-click a station. Your only jobs are to get the radio pointed at the right band and keep your drive clean.


## Security and Transmit Safety

The Hamlib rigctl language has **no password** — it was designed for a trusted local setup. That's why the Rig Server defaults to **this computer only** (`127.0.0.1`), where nothing outside your PC can reach it. If you turn on **Allow other computers on my network**, anyone who can reach that port can retune your radio and key your transmitter, so enable it only on a network you control.

Crucially, **all your transmit safety still applies**, because the other program's commands go through IcomRigControl's own radio code:

- If **Receive-Only / TX-Inhibit** is on (the big red banner), a connected program's attempt to key the transmitter is **refused** — IcomRigControl will not key.
- If the **SWR guard** trips, transmit is cut off the same way it would be for a local transmission.
- So you can safely leave TX-Inhibit on to let WSJT-X control tuning while you keep transmit locked out — ideal for watching FT8 traffic without being able to transmit.

> **See also: Winlink (radio email).** — Winlink — email and ICS/Winlink forms over the radio — is driven the same way: IcomRigControl runs the open-source **Pat** engine, and Pat takes the radio's frequency and keying through this same **Rig Server**, so Receive-Only and the SWR guard still apply. Operate it from the dashboard's **REMOTE → Winlink** window, or point Pat at IcomRigControl from the **Companion Programs** window. It's covered in full in the main User Manual chapter "Winlink (Radio Email and Forms)".

> **If you own Ham Radio Deluxe.** — The lower half of the Rig Server window is the experimental **Ham Radio Deluxe link**. It lets HRD's digital modes program, **DM780**, take its radio from IcomRigControl instead of from HRD Rig Control. It has not yet been tried with DM780 itself. The steps are in the Rig Server chapter of the User Manual.


## Troubleshooting

- **"WSJT-X's Test CAT fails or times out."** Confirm the Rig Server window shows **Running**; check the address and port match exactly (`127.0.0.1:4532` by default). If WSJT-X is on a *different* computer, you must turn on **Allow other computers on my network** and use the network address shown, not `127.0.0.1`.
- **"Test PTT does nothing / the radio won't key."** Transmit is blocked on purpose — check whether **Receive-Only / TX-Inhibit** is on (red banner), and turn it off if you want to transmit. Also confirm WSJT-X's **PTT Method** is set to **CAT**.
- **"'Port already in use' or the server won't start."** Another program is already using port 4532. Stop it, or change the **Port** box to a free port (and use that port in the other program).
- **"The frequency in WSJT-X lags the real dial."** Normal refresh timing — it catches up within about a second.
- **"Companion Programs says WSJT-X was 'not found.'"** Paste the full path to `wsjtx.exe` in the Program file box (for example `C:\Program Files\WSJT-X\bin\wsjtx.exe`), click **Re-detect**, then use the buttons.
- **"'Point WSJT-X at IcomRigControl' says it couldn't change the file."** WSJT-X is open (close it — it overwrites its settings on exit), or it hasn't been run yet (run WSJT-X once so it writes its settings, then retry). Your original is always backed up first.

One mode remains, and it is unlike any other in this guide — WSPR, which does not make contacts at all but beacons a tiny signal for the whole world to hear and map.


# 10. WSPR — Beacon Your Signal Worldwide

*The tiny weak-signal beacon mode. Send a whisper of a signal, then let listening stations all over the world report on a map exactly where it landed and how strong it was. Transmit and receive, both built in.*

> **In a nutshell** — WSPR (pronounced 'whisper', short for Weak Signal Propagation Reporter) sends a tiny, very slow beacon that says only three things: your callsign, your rough location, and how much power you used. Stations all over the world listen for these beacons and upload what they hear to a public website, so within minutes you can see on a map exactly where your signal reached and how strong it was there. IcomRigControl can both **send** and **receive** WSPR with no extra software and no modem. Open **WSPR Transmit** (to beacon) or **WSPR Receive** (to listen) in the DECODE & KEYER menu, set the radio to **USB**, and go. It is the single best way to answer the question, 'is the band open, and to where?'


## What WSPR Is and What It's For

WSPR is a **weak-signal propagation beacon** mode designed by Nobel-prize-winning physicist **Joe Taylor, K1JT** (the same person behind FT8). A WSPR transmission carries a fixed, tiny message — just your **callsign**, the first four characters of your **Maidenhead grid square** (your rough location), and the **power** you transmitted, in dBm. That's all. It is sent extraordinarily slowly over about **two minutes**, in a signal only about **6 Hz wide** — narrower than a human whisper is quiet, which is exactly the point. Because it is so slow and so narrow, a WSPR beacon can be decoded far below the noise floor, when a signal is completely inaudible to the ear.

The magic is what happens next. Thousands of stations around the world run WSPR receivers day and night, and every beacon they decode is uploaded to a public database and map at **wsprnet.org**. So a few minutes after you send a beacon, you can open that map and see little markers showing every station that heard you, where they are, and how strong your signal was at each one. You are not making a contact — you are measuring the ionosphere, live, with your own callsign as the test signal.

> **Jargon, in plain words** — **Maidenhead grid square** is a short code for your location on Earth — two letters, two numbers for the rough square (for example EN52), optionally two more letters for a finer square. WSPR uses just the first four characters. **dBm** is a way of stating power on a logarithmic scale where 30 dBm = 1 watt, 33 dBm = 2 watts, 37 dBm = 5 watts; the dropdown shows the watts beside each value so you don't have to do the math.


## Why WSPR Is Different — a Propagation Beacon, Not a QSO

Every other mode in this guide is a conversation: you call CQ, someone answers, you exchange reports. WSPR is **not** a conversation. You do not call anyone and nobody answers on the air. Instead, you send a beacon and then go look at a website to see who heard it. This changes how you think about it completely — WSPR is a **measurement tool**, not a contact mode. Operators leave a WSPR beacon running for hours or overnight, often at very low power, specifically to study how far their station reaches on a given band at a given time of day, or to prove an antenna is working.

This also means WSPR has an unusual culture around power: because the whole point is to see how far a *weak* signal travels, running high power defeats the purpose and is considered poor form. Many WSPR operators run **a few watts or even milliwatts** and delight in being heard across oceans on a fraction of a watt. WSPR is where 'how little power can reach how far' becomes a sport.

> **The honest question WSPR answers.** — Before a contest, a POTA activation, or a Winlink session, a quick WSPR beacon (or just a few minutes of WSPR *receiving*) tells you, with real data rather than a guess, whether the band is open and which direction it favors right now. That is worth more than any propagation prediction.


## The Two WSPR Windows

IcomRigControl gives WSPR two separate windows, both in the **DECODE & KEYER** menu, sitting next to each other:

- **WSPR Transmit** — sends your beacon (callsign + grid + power) at the next even minute, then unkeys.
- **WSPR Receive** — listens on a WSPR frequency and decodes the beacons it hears into a table of spots (who, where, how strong), with a Map button for each.

They are independent. You can just listen (to see who you're hearing), just beacon (to let others report you), or — because both are non-modal windows — open the receive window to watch the band while your beacon goes out. Both leave the main dashboard, meters, and the red TX-Inhibit banner visible beside them.


## Before You Start: an Accurate Clock

WSPR is the one mode in this guide that is **fussy about time**. Every WSPR transmission must begin exactly at the start of an **even-numbered UTC minute** (00, 02, 04, …), and every receiver in the world is listening in those same two-minute windows. If your computer's clock is off by more than a second or two, your beacon starts in the wrong place and nobody decodes it — and your own receiver misses incoming beacons the same way.

1. Make sure your computer is set to get its time automatically from the internet (on Windows: Settings → Time & language → Date & time → 'Set time automatically' on). This keeps you within a fraction of a second, which is plenty.
2. If you are operating in the field with no internet, use the main program's clock check (the ⟳ button by the dashboard clock) to see how far your PC clock has drifted, and correct it if it is more than a second off.
3. Leave **Start on even minute** turned on in the WSPR Transmit window (it is on by default). The program will wait for the next even minute for you — you do not have to watch the clock yourself.

> **This is the number-one reason WSPR 'doesn't work.'** — If you send beacons and wsprnet.org never shows you, or you receive nothing while others clearly are, check your clock first. An inaccurate PC clock is far and away the most common WSPR problem, and it is invisible until you look for it.


## Transmitting a WSPR Beacon

1. Put the radio in **USB** (Upper Sideband). WSPR is operated on USB on every band. Tune to the band's WSPR dial frequency from the table below (for example 14.095600 MHz on 20 meters).
2. Open **WSPR Transmit** in the DECODE & KEYER menu.
3. Check **Callsign**. If you have set your callsign in Settings it is filled in for you; otherwise type your plain callsign (for example KE4CON). Use a plain call with no '/P' or '/QRP' — see Honest Limitations.
4. Check **Grid (4)** — the first four characters of your Maidenhead grid (for example EN52). This is filled from Settings if you've entered your grid there.
5. Set **Power** from the dropdown. Pick the value that matches what your radio will actually transmit. Each entry shows the watts beside the dBm so you can match it to your rig's power setting. For WSPR, lower is better — see 'Choosing power' below.
6. Leave **Tone (Hz)** at the default **1500 Hz** unless you have a reason to move your beacon within the WSPR window. Leave **Start on even minute** on.
7. Read the **Beacon message** preview — this is the exact message that will be sent (your call, grid, and power). Confirm it looks right.
8. Click **Transmit**. The program builds the message and waits for the next even UTC minute (the status line shows it waiting), then keys the radio and sends the ~2-minute beacon, then unkeys automatically. To stop a beacon that is still waiting for its window, click **Cancel**.

> **Set your drive low first.** — Like every sound-card mode, WSPR needs clean, low drive — the ALC meter should barely move. Use **Calibrate Drive…** in the window to set it once. An over-driven WSPR signal splatters across the narrow WSPR window and is bad manners in a sub-band specifically reserved for whisper-quiet signals.


## The WSPR Transmit Controls Reference

| Control | What it means |
| --- | --- |
| **Callsign** | Your plain callsign (for example KE4CON). Filled from Settings if set. Plain calls only — no '/P', '/QRP', or other suffix (see Honest Limitations). |
| **Grid (4)** | The first four characters of your Maidenhead grid (for example EN52). Filled from Settings if set. |
| **Power** | A dropdown of common power levels, each shown in dBm with the watts beside it. Choose the one matching what the radio actually transmits. |
| **Tone (Hz)** | The audio pitch of the lowest WSPR tone inside USB. Leave at 1500 Hz unless moving your beacon within the window. Saved as your default. |
| **Start on even minute** | On by default. Leave it on: WSPR transmissions must begin at the top of an even UTC minute, and the program waits for it for you. |
| **Beacon message** | A read-only preview of the exact message that will be sent — your call, grid, and power. Confirm before transmitting. |
| **Transmit** | Builds the message, waits for the next even minute, keys the radio, sends the ~2-minute beacon, and unkeys. Obeys Receive-Only and the SWR guard. |
| **Cancel** | Stops a beacon that is waiting for its even-minute window, or in progress. |
| **Calibrate Drive…** | Opens the shared drive/ALC calibration window so your transmit audio is clean and low. |
| **Status line** | Plain-language state — 'waiting for the even minute', 'transmitting', or why transmit was refused. |


## Choosing Power — Less Is More

WSPR rewards low power. The dropdown offers standard beacon levels; a few common ones:

| Power setting | In watts |
| --- | --- |
| 23 dBm | 200 milliwatts (0.2 W) |
| 30 dBm | 1 watt |
| 33 dBm | 2 watts |
| 37 dBm | 5 watts |
| 40 dBm | 10 watts |
| 43 dBm | 20 watts |

Set your radio's actual transmit power to match the value you choose here, so the report other stations see is honest. For a first beacon, **5 watts (37 dBm)** is a sensible, easy level. Once you see yourself being decoded across the country or an ocean, try turning both your radio and this setting down to 1 watt, or even a few hundred milliwatts, and watch how far a true whisper still travels — that is the WSPR game.

> **Report the power you actually sent.** — The power value is sent inside the beacon and shown on the map. Setting it to 1 watt here while your radio transmits 50 watts isn't a weak-signal triumph — it's a bad data point in a worldwide scientific database. Match the number to reality.


## WSPR Dial Frequencies

WSPR has a tiny, agreed slice of each band. Set the radio to **USB** at these dial frequencies (the standard WSPR frequencies); your beacon then lands inside the narrow WSPR window above the dial:

| Band | USB dial frequency |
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

> **Where to start.** — 20 meters (14.095600 MHz) in the daytime and 40 meters (7.038600 MHz) in the evening are the busiest WSPR bands and the best place to see activity quickly — both for beaconing and for receiving.


## Receiving WSPR

Receiving is how you see who *you* are hearing — and it's the half that needs no transmit at all, so it's completely safe to run any time. The program listens on the WSPR frequency, decodes every beacon in the two-minute window, and lists each as a spot.

1. Set the radio to **USB** at the band's WSPR dial frequency (same frequencies as the table above).
2. Open **WSPR Receive** in the DECODE & KEYER menu (next to WSPR Transmit).
3. Leave **Audio tone (Hz)** at **1500 Hz** — the same pitch the transmit side uses.
4. Click **Start**. The app begins capturing the radio's receive audio and, at the end of each even-minute window, decodes any beacons it heard and adds them to the list, newest at the top.
5. Each decoded station appears as a row: the **UTC** time, the **Call**, the **Grid**, the reported **Power**, the **SNR** (how far above the noise it was), and the audio **Freq** where it was found. Where the grid can be placed on a map, a **Map** button opens that location in your browser.
6. Click **Stop** to stop listening, or **Clear** to empty the list (Clear does not stop receiving — new spots keep arriving).


## The WSPR Receive Controls and Spot Columns

| Item | What it means |
| --- | --- |
| **Start** | Begins listening. Captures the radio's receive audio and decodes each even-minute window. |
| **Stop** | Stops listening. Grayed out until you have started. |
| **Clear** | Empties the spot list. Does not stop receiving. |
| **Open wsprnet.org** | Opens the worldwide WSPR spot map and database in your browser. |
| **Audio tone (Hz)** | The audio pitch of the lowest WSPR tone inside USB. Leave at 1500 Hz. |
| **UTC** | The time (hours:minutes, UTC) the spot was decoded. |
| **Call** | The transmitting station's callsign, shown in green. |
| **Grid** | The station's 4-character Maidenhead grid square. |
| **Power** | The power the station reported transmitting, in dBm. |
| **SNR** | Signal-to-Noise Ratio — how far the signal stood above the noise (WSPR routinely decodes well below 0 dB). |
| **Freq** | The audio frequency, in hertz, where the app found the signal inside the WSPR window. |
| **Map** | Shown when the grid could be placed — opens that location in your browser. |


## Reading the Results on wsprnet.org

The app's receive list shows what **you** heard. To see who heard **you** after beaconing — the whole point of transmitting — click **Open wsprnet.org** (in either window's reach via your browser) and use the site's map and database. There you can search for your callsign and see every station that decoded your beacon in the last hours, plotted on a world map with the distance and signal strength for each. Give it a few minutes after your beacon goes out: receiving stations upload on their own schedule, usually within a minute or two of the window closing.

> **Your receive spots help everyone.** — If you'd like the stations you hear to see that you decoded them, wsprnet.org accepts uploaded spots from receivers. IcomRigControl decodes and shows spots locally in this release; uploading your own receive spots to the network is done through the wsprnet.org site. Either way, running a receiver is a friendly contribution to a worldwide propagation map.


## Operating Example — a 20-Meter Beacon from Illinois

You want to know how far your station reaches on 20 meters this afternoon. You're KE4CON in Illinois (this example uses grid EN52), and you'll send a single low-power beacon and then check the map.

1. Set the radio to **USB** and tune to **14.095600 MHz**. Confirm **Receive-Only** is off and your drive is calibrated low (ALC barely moving).
2. Open **WSPR Transmit**. Callsign reads **KE4CON**, Grid reads **EN52** (both from Settings), Tone is **1500 Hz**, and **Start on even minute** is on.
3. Set **Power** to **37 dBm (5 watts)** and set the radio's power to 5 watts to match.
4. Read the **Beacon message** preview — it shows your call, grid, and power — then click **Transmit**. The status line reads 'waiting for the even minute…', then at the next even UTC minute the radio keys and sends the ~2-minute beacon, then unkeys.
5. Meanwhile, open **WSPR Receive** and click **Start** to see who you're hearing on the same frequency — stations begin appearing as the window closes.
6. After a few minutes, click **Open wsprnet.org**, search for **KE4CON**, and look at the map: each marker is a station that decoded your 5-watt whisper, with the distance and SNR. That's your real, measured 20-meter footprint this afternoon.
7. Turn **Power** down to **30 dBm (1 watt)**, match the radio, and beacon again — watch how much of that footprint a single watt still reaches.


## Honest Limitations

- **Plain callsigns only.** This release beacons and decodes standard callsigns. WSPR's special 'type-2 / type-3' compound messages (for calls with a prefix or suffix like 'W1/KE4CON' or 'KE4CON/P') use a hashed format that is not supported here — use your plain base callsign.
- **It needs an accurate clock.** WSPR lives and dies by even-minute timing. Keep your PC clock synced (see 'Before you start'); this is the most common reason a beacon or receiver seems not to work.
- **It's a beacon, not a QSO.** WSPR does not make contacts. You send a beacon and read the results on a website; there's no on-air exchange. That is by design.
- **Receive decodes locally; uploading spots is via the website.** The receive window shows the beacons you hear. Contributing those spots to the worldwide map is done through wsprnet.org.
- **Real on-air confirmation still pending.** The WSPR encoder and decoder are built to the published WSPR specification and verified against reference examples, but a real over-the-air, wsprnet-confirmed exchange is the final proof — expected during on-air testing.


## Troubleshooting

- **"I beacon but wsprnet.org never shows me."** Check your PC clock first — it must be within a second or two of real UTC. Then confirm you're on the exact WSPR dial frequency in USB, that your audio is reaching the radio (not the PC speakers), and that your drive isn't so low the signal never leaves.
- **"I receive nothing, but others are clearly active."** Same first suspect: the clock. Then confirm USB on the right dial frequency, that the Audio tone is 1500 Hz, and that the radio's receive audio is actually reaching the program (Audio Input Device in Settings).
- **"Transmit does nothing / status says inhibited."** The red **TX-Inhibit** (Receive-Only) banner is on, or the SWR guard tripped. Clear it once it's safe to transmit.
- **"My beacon starts late / at the wrong time."** Leave **Start on even minute** on and fix the PC clock. Don't click Transmit expecting it to go immediately — it waits for the next even minute on purpose.
- **"My callsign won't go in."** Use your plain base callsign with no slash or suffix; compound/portable calls aren't supported in this release.
- **"The map shows me weaker/stronger than expected."** Make sure the **Power** value matches the watts your radio actually transmitted — a mismatched power value is the usual cause of a surprising report.

That completes the mode chapters. The last two chapters are cross-mode references: a combined Troubleshooting & FAQ, and a Glossary.


# 11. Troubleshooting & FAQ (All Modes)

*The cross-mode problems — no audio, wrong sideband, over-drive, transmit refused — and how to fix each.*

> **In a nutshell** — Nearly every digital-mode problem is one of five things: (1) the computer can't hear the radio (wrong input device), (2) the computer isn't sending to the radio (wrong **Audio Output Device**), (3) you're on the wrong sideband (should be **USB**), (4) your transmit drive is too high (**ALC** should barely move), or (5) transmit is locked by **Receive-Only** or the **SWR guard**. This chapter walks through each. When a single mode's chapter has a more specific fix, use that; this is the shared, cross-mode troubleshooting.


## The Five Things to Check First

Before diving into any one symptom, run this quick mental checklist — it catches the overwhelming majority of digital-mode trouble:

| # | Check | The fix if it's wrong |
| --- | --- | --- |
| 1 | Can the computer hear the radio? | Make the radio's USB audio your default **recording** device. |
| 2 | Is the program sending to the radio? | Set **Audio Output Device** (Settings) to the radio's USB audio. |
| 3 | Is the radio on **USB**? | Switch to USB (all data modes, every band). |
| 4 | Is the transmit drive low? | Turn audio down until **ALC barely moves**. |
| 5 | Is transmit allowed? | Clear the red **Receive-Only** banner; check the SWR guard hasn't tripped. |


## No Audio Coming In (Decoders Show Nothing)

If a decode window (CW, RTTY, or PSK) shows nothing at all even though you can hear a signal, the computer isn't receiving the radio's audio.

- Make sure you clicked **Start** in the decode window (it's easy to forget).
- Confirm the radio's USB audio is your computer's **default recording/input device** (Windows Sound settings → Input; macOS System Settings → Sound → Input).
- Check the radio is actually outputting USB audio — some radios have a menu switch for the USB CODEC/audio output.
- On a **Raspberry Pi**, the ALSA sound system usually gives the input to one program at a time. Close the phone/tablet web page, Band DVR, or any other decode window, and try again — run one audio feature at a time.
- Confirm the USB driver is installed (the Installation Guide covers it); without it, no audio device appears.


## No Audio Going Out (Radio Won't Transmit the Tones)

If you click **Send** and the radio keys but transmits silence (or your desk speakers warble), the tones are going to the wrong place.

- In **Settings → Audio Output Device**, choose the **radio's** USB audio as the output — not your computer's speakers or headphones. This is the single most common transmit-audio mistake.
- Confirm the radio is set to take its transmit (modulation) audio from the **USB/ACC** input, not the microphone — check the radio's DATA/USB MOD input menu setting.
- If the radio doesn't key at all, that's a different problem — see 'Transmit does nothing' below.


## Wrong Sideband / Everything Is Garbage

Pure, unrelenting garbage that never resolves into words usually means the signal is upside-down or on the wrong sideband.

- Confirm the radio is on **USB (Upper Sideband)** — for data modes, on *every* band, even 40 and 80 meters where voice uses LSB.
- For **RTTY**, click the **Reverse** toggle — swapped mark/space is the number-one RTTY garble cause.
- For **RTTY** on an odd station, click **Auto** (after Start) to measure and match the shift and speed.
- For the **QPSK** modes, remember they're **sideband-sensitive**: both stations must be on **USB** and on the same QPSK mode; there's no reverse rescue. If unsure, drop back to plain **PSK31**.
- For **PSK**, watch the **tuning hint** and nudge until it reads 'On frequency ✓.'


## Over-Driven — Reports of a Wide, Distorted Signal

If other stations say your signal is wide, splattery, distorted, or (for Feld-Hell) that your dots are smeared or doubled, your transmit audio is too loud and is over-driving the radio.

- Switch the radio's meter to **ALC** and transmit a test. Reduce the audio until **ALC barely moves** — ideally it stays near zero.
- Turn down the **computer's output volume** for the radio's USB audio device, and/or the **radio's own audio-input gain** (its DATA/USB MOD LEVEL menu).
- Remember: drive level (ALC) and output power are separate. Set the audio for clean ALC first, then set power with the radio's RF Power control.
- This matters most for **MT63** (high peak-to-average level), the **PSK** family (their narrowness depends on a clean signal), and **SSTV** (a long transmission of minutes where over-drive smears the whole picture).


## Transmit Does Nothing (TX-Inhibit / SWR)

If a **Send** button, **Live TX**, or the keyer simply doesn't key the radio and the status line says something about being inhibited:

- Check the dashboard for the big red **Receive-Only (TX-Inhibit)** banner. When it's on, nothing can key the radio by design. Turn it off when you're ready to transmit.
- Check whether the **SWR guard** tripped — a high antenna SWR while transmitting cuts transmit and engages Receive-Only to protect the radio. Fix the antenna problem (loose connector, wrong band, untuned antenna), then clear the inhibit.
- Remember Receive-Only stays on between sessions by design — if you quit with it on, it comes back on.


## Wrong Audio Device Picked

Two different audio devices are in play, and mixing them up causes the two most common failures:

- The **input/recording** device (the radio's USB audio) is what the **decoders listen to** — set it as your computer's default recording device. Wrong here = nothing decodes.
- The **Audio Output Device** (in IcomRigControl Settings) is where **transmit tones are played** — set it to the radio's USB audio. Wrong here = the radio transmits silence while your PC speakers warble.
- If your computer has several sound devices (built-in audio, a headset, the radio), name them carefully so you don't confuse them. The radio often shows as 'USB Audio CODEC' or the radio's model name.


## It Worked, Then Stopped

If a mode was decoding or transmitting fine and then quit:

- **On a Pi:** another audio feature probably grabbed the device. Close the others and restart the one you want — one audio feature at a time on ALSA.
- **The USB cable or device dropped:** unplugging/replugging the radio, or the radio sleeping, can make the USB audio device disappear and reappear with a different default. Re-check your input/output device selection.
- **Windows changed the default device:** plugging in a headset or another USB audio gadget can steal the 'default' role. Re-set the radio's audio as default.
- **The radio changed sideband or mode:** a front-panel bump to LSB or a different mode will break decoding. Confirm USB.


## Frequently Asked Questions

| Question | Answer |
| --- | --- |
| Do I need a TNC or a sound-card interface box? | No. IcomRigControl uses the radio's built-in USB sound card directly — no external modem or interface. One USB cable does everything. |
| Do I need any other software? | No, except for **FT8/FT4**, which run in WSJT-X through the Rig Server. CW, RTTY, PSK, Olivia, Contestia, MFSK, DominoEX, THOR, Throb, MT63, Feld-Hell, and SSTV are all built in. |
| Which modes can I receive, and which only transmit? | **Receive + transmit:** CW, RTTY, PSK (31 to 250, QPSK31 to 250), Olivia, Contestia, MFSK, DominoEX, THOR, Throb, MT63, Feld-Hell, SSTV, and WSPR — each has a receive window (Feld-Hell and SSTV receive show a picture). The only mode you can't do in-app is **FT8**, which runs in WSJT-X through the Rig Server. |
| Can I send a picture? | Yes — **SSTV (Slow-Scan Television)** sends a still picture as audio. Open **SSTV Transmit**, pick a mode (Scottie S1 or Martin M1 if you are not sure), choose an image, and click **Send Image**. Both stations must use the same mode. You can also **receive** pictures: open **SSTV Receive**, which detects the incoming mode automatically and paints the picture as it arrives. |
| My SSTV picture arrived torn or in the wrong colors — why? | The far station was on a different SSTV mode, or their software didn't catch the mode-label header. Tell them exactly which mode you sent. If the picture is smeared or streaked, your transmit drive was too high — lower it until **ALC barely moves**. |
| What sideband should I use? | **USB** for all data modes on every band. CW uses the radio's own CW mode. |
| Why is my signal 'wide'? | Too much transmit drive. Turn the audio down until **ALC barely moves**. |
| Can I keep logging while I run FT8 in WSJT-X? | Yes — that's the whole point of the Rig Server. IcomRigControl keeps its waterfall, meters, and logging running while WSJT-X uses the radio. |
| Does the TX-Inhibit switch stop WSJT-X too? | Yes. Every transmit path — local Send buttons, the keyer, and programs connected through the Rig Server — obeys Receive-Only and the SWR guard. |
| Can I print the decoded text? | Use **Save…** in the CW/RTTY/PSK windows to write a timestamped file to Documents\IcomRigControl\Decoded, then open and print it in any text editor. |
| My WSPR beacon never shows on wsprnet.org — why? | Almost always the PC clock. WSPR must start exactly on an even UTC minute, so keep your computer's time synced to the internet. Then confirm USB on the exact WSPR dial frequency and that your audio is reaching the radio. See the WSPR chapter. |

If a problem isn't here, check the specific mode's chapter — each ends with its own symptom-and-fix table — and the Glossary that follows for any unfamiliar term.


# 12. Glossary

*Every abbreviation and term used in this guide, spelled out in plain language.*

> **In a nutshell** — This chapter defines every abbreviation and bit of jargon used in the guide. If a term in another chapter wasn't clear, look it up here. Terms are grouped by topic — the modes and signal terms, the audio and tuning terms, the on-air shorthand, and the safety/control terms.


## Modes and Signals

| Term | Plain-language meaning |
| --- | --- |
| **CW (Continuous Wave)** | Morse code — dits and dahs sent by switching a steady carrier on and off. Very narrow; gets through on low power. |
| **RTTY (Radioteletype)** | A text mode that switches between two tones (mark and space). Standard HF RTTY is 45.45 baud with a 170 Hz shift. |
| **FSK (Frequency-Shift Keying)** | Sending data by switching between two (or more) tone frequencies. RTTY is an FSK mode. |
| **PSK (Phase-Shift Keying)** | Sending data by shifting the phase of a steady tone. PSK31 is the popular narrow chat version. |
| **PSK31 / PSK63 / PSK125 / PSK250** | Phase-shift keying at about 31, 63, 125, and 250 baud — the same mode at one, two, four, and eight times the speed (and width). |
| **QPSK (Quadrature PSK) / QPSK31 to QPSK250** | PSK with built-in error correction, at the same four speeds. Copies better in noise, but is sideband-sensitive — both stations must be on USB and on the same QPSK mode. |
| **DominoEX / THOR** | Text modes that send 18 tones, where the step from one tone to the next carries the text, so tuning is easy. THOR adds error correction and runs at half the speed. A higher number is faster. |
| **MFSK** | Multiple Frequency Shift Keying: a text mode that sends one of 8, 16 or 32 tones at a time with error correction. The number in the name, such as MFSK16, goes up with speed and width. |
| **Olivia / Contestia** | Slow, very rugged text modes that send one tone at a time with heavy error correction. Named by tones and width, such as 8/500. Contestia is twice as fast and prints only capitals. |
| **MT63** | A rugged text mode spread across 63–64 tones with heavy error correction; keeps copying through noise and fading. Comes in 500/1000/2000 Hz widths. |
| **Feld-Hell / Hellschreiber** | A 1920s mode that paints letters as dot pictures (7×7 grid) rather than sending data; read by the human eye off the screen. Its relatives are Slow Hell, Hell X5 and X9, FSK Hell 245 and 105, and Hell 80. |
| **SSTV (Slow-Scan Television)** | Sending a still picture over a normal voice-width channel as audio tones, one scan line at a time. IcomRigControl both transmits and receives it (receive auto-detects the mode and paints the picture as it arrives). |
| **Martin, Scottie, Robot, PD, Pasokon, Wraase** | The families of SSTV picture types (modes) IcomRigControl sends and receives, 18 in all. Martin M1 and Scottie S1 are the common HF ones (about 2 minutes a picture); Robot 36 is the fastest (36 seconds); the PD modes and Pasokon send bigger pictures. |
| **Throb** | A very slow, very narrow text mode. Each character is one or two tones that swell and fade together. ThrobX is a later version with more punctuation. |
| **VIS (Vertical Interval Signaling)** | The short two-tone header at the start of an SSTV transmission that labels which mode is coming, so the receiving program can switch to it automatically. |
| **RGB (Red, Green, Blue)** | A color picture sent as three passes — one per primary color — which the receiver recombines into full color. The Martin, Scottie, Pasokon and Wraase SSTV modes are RGB. |
| **FT8 / FT4** | Modern weak-signal data modes with short, automatically-sequenced exchanges, run in WSJT-X. Work the world on tiny signals. |
| **WSPR (Weak Signal Propagation Reporter)** | Pronounced 'whisper'. A very slow, very narrow beacon mode that sends only a callsign, grid, and power, so listening stations worldwide can map where a signal reached. A propagation measurement tool, not a QSO mode. |
| **dBm** | A power scale used by WSPR: 30 dBm = 1 watt, 33 dBm = 2 W, 37 dBm = 5 W, 40 dBm = 10 W. The WSPR power dropdown shows the watts beside each value. |
| **OOK (On-Off Keying)** | Switching a single tone simply on and off. CW and Feld-Hell use OOK. |
| **FEC (Forward Error Correction)** | Extra information woven into a signal so the far end can rebuild characters that noise damaged. Used by MT63, the QPSK modes and others. |
| **Interleave** | Smearing each character out over time so a short burst of noise only nicks it instead of erasing it. MT63 offers Short (32) and Long (64) interleave. |
| **Varicode** | The variable-length code PSK31 uses to turn letters into phase shifts — common letters get short codes, rare ones get long codes. |
| **Baudot / ITA2** | The 5-bit code RTTY uses for letters, figures, and shifts between them. |
| **Baud** | The signaling-speed unit — roughly how many symbols per second a mode sends. Higher baud = faster but wider and more fragile. |


## Audio and Tuning Terms

| Term | Plain-language meaning |
| --- | --- |
| **USB (Upper Sideband)** | The sideband used for almost all HF digital modes, on every band. (Also the computer connector — context tells which.) |
| **LSB (Lower Sideband)** | The other voice sideband (used for voice below 10 MHz). Not used for data modes — they stay on USB. |
| **USB (Universal Serial Bus)** | The computer cable/port that connects the radio to the computer, carrying both control and audio. |
| **AFSK (Audio Frequency-Shift Keying)** | Making FSK by generating audio tones and feeding them to the radio — how IcomRigControl transmits RTTY and the other audio modes. |
| **AFC (Automatic Frequency Control)** | A decoder's ability to fine-track a drifting signal automatically. PSK's AFC pulls in about 6 Hz. |
| **ALC (Automatic Level Control)** | The radio's built-in compression that kicks in when transmit drive is too high. For clean digital, keep ALC barely moving. |
| **Shift** | For RTTY/FSK, the frequency gap between the mark and space tones — 170 Hz is the HF standard. |
| **Mark / Space** | The two tones of an FSK/RTTY signal. If they're swapped, the text decodes upside-down (fix with Reverse). |
| **Pitch / Tone / Center** | The audio frequency a mode is centered on. CW pitch is often 600 Hz; PSK default Center is 1000 Hz; Feld-Hell default Tone is 1500 Hz. |
| **Zero beat** | Tuning so a received tone exactly matches your target pitch — i.e., you're precisely on the signal's frequency. |
| **Waterfall** | A scrolling display that shows signal strength across a slice of band over time, so you can see where signals are and land on one. |
| **WPM (Words Per Minute)** | A measure of CW sending speed shown by the CW decoder. |
| **Drive / drive level** | How much transmit audio you feed the radio. Too much over-drives it (wide, distorted); keep it low. |


## Operating Shorthand You'll Hear on the Air

| Term | Plain-language meaning |
| --- | --- |
| **QSO** | A two-way contact (a conversation) between two stations. |
| **CQ** | A general call — 'anyone please answer.' |
| **DE** | 'From' — as in `W1ABC DE KE4CON` (to W1ABC, from KE4CON). |
| **RST / report** | A signal report: Readability, Strength, Tone. '599' or '59' is a perfect report. RTTY contests always send 599. |
| **73 / 88** | 'Best wishes' (73) and 'love and kisses' (88) — friendly sign-offs. |
| **K / KN** | 'Go ahead' (K, anyone) and 'go ahead, you only' (KN) at the end of a transmission. |
| **BK** | 'Back to you' — a quick hand-off mid-conversation. |
| **SK** | 'End of contact' — the last transmission of a QSO. |
| **QTH** | Your location. |
| **QSB / QRM / QRP** | Signal fading (QSB), interference from other signals (QRM), low transmit power (QRP). |
| **EMCOMM** | Emergency communications — passing messages when normal systems are down. MT63 is popular for EMCOMM traffic nets. |
| **NCS / net / traffic** | Net Control Station (NCS) runs a scheduled on-air meeting (a net); 'traffic' is formal written messages passed on it. |
| **Ragchew** | A relaxed, informal conversation (as opposed to a quick contest exchange). |
| **Grid / grid square** | A short code for your location (e.g. EN50) used in FT8 and VHF work. |
| **Dupe (duplicate)** | A station you've already worked on this band — logging it again usually scores nothing. The QSO Logger's contest banner warns you in red. |
| **Multiplier (mult)** | Something that multiplies your contest score (a new state, country, or zone, depending on the contest). A 'new multiplier' is worth chasing — the contest banner flags it in gold. |
| **Super-check-partial (SCP)** | A contest aid that, from the partial callsign you've typed, suggests the likely full callsigns to click — drawn from calls you've worked plus an optional master list. |
| **MASTER.SCP** | A standard master list of active contest callsigns that feeds the super-check-partial suggestions with well-known calls you haven't personally worked yet. |


## The Safety and Control Terms

| Term | Plain-language meaning |
| --- | --- |
| **PTT (Push-To-Talk)** | Keying the transmitter so it goes on the air. IcomRigControl keys over the control link — no extra wiring needed. |
| **Receive-Only / TX-Inhibit** | The master safety switch (big red banner). When on, nothing in the program — or connected through the Rig Server — can key the radio. |
| **SWR (Standing Wave Ratio)** | How well the antenna accepts power. High SWR means power is reflected back, which can damage the radio. The SWR guard cuts transmit if it climbs too high while transmitting. |
| **SWR guard** | IcomRigControl's watchdog that cuts transmit and engages Receive-Only if SWR gets dangerous while you're transmitting. |
| **CI-V** | Icom's control language over the USB link — how IcomRigControl tunes, changes mode, and keys the radio. |
| **CAT (Computer Aided Transceiver)** | The general term for computer control of a radio. In WSJT-X, set PTT Method to CAT so it keys through IcomRigControl. |
| **Hamlib / rigctld / 'Hamlib NET rigctl'** | The standard network radio-control language the Rig Server speaks, so WSJT-X, N1MM+, JTDX, and fldigi can use IcomRigControl as their radio. |
| **TNC (Terminal Node Controller)** | The traditional external modem box for digital modes — which IcomRigControl does not need, because it makes and reads the audio itself. |
| **Non-modal window** | A window you can leave open while still using the main dashboard beside it. All the mode windows are non-modal. |

That's the whole guide. Set the station up once (chapter 2), pick a mode, and make some contacts — and keep that transmit drive low. 73 de KE4CON.
