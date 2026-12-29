# IcomRigControl Installation Guide

*Install the app, connect your Icom radio, and set up every integration — step by step, in plain language.*

*Markdown is the living source of truth; the published PDF and Word carry the build date.*


---


# 1. Before You Start

*What IcomRigControl is, what you need to run it, and the one safety rule.*

> **In a nutshell** — Install the app, plug your radio into the computer with one USB cable, change a handful of settings on the radio itself, tell the app which radio and which port to use, and press Save. That is the whole job. Each of those steps is spelled out, click by click, in the chapters that follow. If you only do the least possible, do this: **install, connect the USB cable, set the radio's CI-V settings, pick the radio and port in the app, restart the app.**


## What IcomRigControl Is

IcomRigControl is a desktop program that controls an Icom radio from your computer. It shows and changes your frequency and mode, reads your meters, draws a spectrum **waterfall** (a live picture of the band), logs your contacts, and — when you set it up on purpose — keys the transmitter, sends a beacon, decodes CW and RTTY, and lets you operate the radio from another room, from a phone, or from across the internet.

It runs on Windows, macOS, Linux, and the Raspberry Pi. It is free. Your contact log is kept on your own computer, so it keeps working even if every other program you use is turned off.

> **Jargon, in plain words.** — **CI-V** (Computer-to-transceiver, version 5) is Icom's name for the language the radio and the computer speak to each other over the USB cable. You do not need to understand it — but you will set two or three CI-V options on the radio, and this guide tells you exactly which.


## The Three Radios It Supports

IcomRigControl supports exactly three radios, and only these three. This is on purpose: these are the radios that can be properly tested against real hardware, so the app's control of them is trustworthy. If you own one of these, you are in the right place.

| Radio | Its CI-V address | Notes |
| --- | --- | --- |
| Icom IC-7300 | `0x94` (the factory default) | The most common of the three. |
| Icom IC-7300MK2 | `0xB6` (the factory default) | Differs from the IC-7300 essentially only in this address. Not yet tested on a real IC-7300MK2: the author's radio has not arrived, so this model is untested until it does. |
| Icom IC-705 | `0xA4` (the factory default) | The portable model; connects the same way. |

> **What is a CI-V address?** — Every Icom radio answers to a number, like a name tag, so the computer knows it is talking to the right rig. The three radios above ship with different numbers. You will confirm this number in two places — on the radio's menu and in the app — and they must match. The app already knows the right default for each model, so in most cases you just pick your model and you are done.

> **Other Icom radios are not supported.** — IcomRigControl will not properly control an IC-7610, IC-9700, IC-718, IC-706, or any other model. Do not try to use it with them — it has only been built and tested for the three radios above.


## What You Need

Gather these before you begin. Every item is explained in detail later; this is the shopping list.

- **One of the three supported radios** — an IC-7300, IC-7300MK2, or IC-705.
- **One USB cable.** For the IC-7300 and IC-7300MK2 this is a standard **USB-A-to-USB-B** cable (the flat rectangular end goes into the computer; the squarer end goes into the radio). For the IC-705 it is a **USB-A-to-micro-USB** cable (the small micro-USB plug goes into the radio). The exact cable and where it plugs in are covered in the 'Connecting Your Radio Over USB' chapter.
- **A computer** running Windows, macOS, Linux, or a Raspberry Pi (see the table below).
- **About 300 MB of free disk space** for the program, plus room for your logs and any audio recordings.
- **Internet access is optional** — you need it only for online callsign lookup, uploading to Logbook of the World, and the like. The radio control itself works with no internet at all.


## Which Computers It Runs On

IcomRigControl is a 64-bit desktop application built on Microsoft's .NET 10 runtime. Here is exactly what it runs on.

| Platform | Minimum version | Runs on |
| --- | --- | --- |
| Windows | Windows 10 or Windows 11 (64-bit) | 64-bit PCs and laptops |
| macOS | macOS 12 (Monterey) or later | Apple Silicon (M1-M4) and Intel Macs |
| Linux | Ubuntu 22.04+, Debian 12+, Fedora, or RHEL 8+ (64-bit) | x64 or ARM64, with a desktop |
| Raspberry Pi | Raspberry Pi OS 64-bit (Bookworm) | Pi 4 or Pi 5 recommended; 8 GB for the full waterfall display |

> **Running on a Raspberry Pi?** — The Pi can run the full app with the waterfall (a Pi 5 with 8 GB is best), or it can run 'headless' — no screen, just a quiet server at the radio that your laptop or phone connects to over the network. Both are covered later. Use the **64-bit** Raspberry Pi OS; the 32-bit version will not run the app.


## The One Safety Rule

IcomRigControl can key your transmitter. That is a real radio putting a real signal on the air, so treat it with the same care you would the microphone's PTT (push-to-talk) button.

> **You are the licensed operator.** — When you enable transmitting, you are responsible for legal amateur-radio operation — your callsign, your identification every ten minutes, your frequency privileges, and your local rules are yours to get right. The app helps (it has a 10-minute ID reminder and an SWR safety cut-out), but the responsibility is yours.

Two things keep you safe while you learn. First, **the app does not transmit on its own** — it only listens and controls until you deliberately press a transmit control. Second, there is a master **Receive-Only** switch on the main screen. When it is on, a red banner reads **TRANSMIT INHIBITED — RECEIVE ONLY**, and nothing — not PTT, not a beacon, not the keyer, not the remote — can key the radio. Turn it on while you set everything up.

![The main dashboard with the red 'TRANSMIT INHIBITED — RECEIVE ONLY' banner across the top, and the Receive-Only toggle button that controls it](images/01-in-a-nutshell_01.png)


## How to Use This Guide

You can read this guide straight through, or jump to the chapter you need. The order is deliberate: install the app, connect the radio's cable, set the radio's own menu, connect in the app, and then — only if you want them — set up remote operation and the other-program integrations.

Along the way you will see four kinds of colored boxes:

> **IMPORTANT** — Something you must not skip — usually about safety or about a setting that has to match on both sides.

> **NOTE** — A helpful clarification, or a plain-words explanation of a technical term.

> **TIP** — A shortcut, or a faster way once you are comfortable.

> **WARNING** — An action that can put a signal on the air, or otherwise have a real-world consequence.

Dashed boxes marked **SCREENSHOT** show where a picture of the screen will appear in the finished guide; each one describes exactly what it shows, so you can follow along even before the pictures are added.


# 2. Installing IcomRigControl

*Getting the program onto your computer — Windows, macOS, Linux, or a Raspberry Pi.*

> **In a nutshell** — Go to the official releases page, download the file for your computer, and run it. On Windows that is a Setup program; on macOS a disk image you drag into Applications; on Linux and the Raspberry Pi a package you install with one command. Current builds are code-signed on both Windows and macOS (the Mac builds are also notarized by Apple), so they usually just install and open normally. If you ever see a one-time security caution, that is nothing to worry about — this chapter tells you the exact clicks to get past it.


## Where to Download

Always download IcomRigControl from its official releases page. Do not get it from anywhere else.

```
https://github.com/KE4CON/IcomRigControl/releases
```

On that page, open the most recent release and look under **Assets** for the list of downloads. Each file is named for the computer it is for. Pick the one that matches yours from the table below, then follow the matching section.

| Your computer | Download this file |
| --- | --- |
| Windows 10 / 11 (64-bit) | `IcomRigControl-windows-x64-Setup.exe` |
| Mac with Apple Silicon (M1-M4) | `IcomRigControl-...-macos-arm64.dmg` |
| Mac with an Intel processor | `IcomRigControl-...-macos-x64.dmg` |
| Windows / Mac / Linux PC or laptop (Intel or AMD) | the `...-x64` file for your system |
| Raspberry Pi or other ARM computer | `icomrigcontrol_..._arm64.deb` |
| Debian / Ubuntu / Raspberry Pi OS | the `.deb` file |
| Fedora / RHEL / openSUSE | the `.rpm` file |

> **Not sure whether your Mac is Apple Silicon or Intel?** — Click the Apple menu at the top-left of the screen and choose **About This Mac**. If it says **Chip: Apple M1** (or M2, M3, M4), download the **arm64** file. If it says **Processor: Intel**, download the **x64** file.


## Signed vs. Unsigned: What You'll See

Before you install, it helps to understand the one security message your computer might show — so read this first. 'Code signing' is a digital seal that tells your computer who made a program and proves it has not been altered. When a program is **signed**, Windows and macOS trust it and open it normally, showing the author's name. When a program is **unsigned**, they show a one-time caution the first time you run it — not because anything is wrong, but because they cannot confirm the author automatically.

> **Right now, both Windows and macOS builds are signed.** — Windows code signing and macOS signing plus Apple notarization are both set up and the fees are paid, so downloads install and open normally, showing the author. Because IcomRigControl is **free** software, there is no guarantee those yearly fees will always be paid — so a future build could ship **unsigned**. If that ever happens, nothing is wrong with the program; you simply use the one-time steps in the 'unsigned' column below to open it. Linux and the Raspberry Pi never show this kind of message either way.

Here is exactly what to expect, and what to do, in both cases. Either way it is the identical program.

| Your computer | If the copy is signed (the usual case now) | If the copy is unsigned — and what to do |
| --- | --- | --- |
| Windows | Installs normally; a User Account Control box may show a verified publisher — click Yes. | A 'Windows protected your PC' box appears. Click **More info**, then **Run anyway**. Safe — it only means this copy is not signed. |
| macOS | Opens with a normal double-click; you may get a one-time 'downloaded from the Internet — open?' — click Open. | macOS says it 'cannot be opened because Apple cannot check it.' **Right-click** (or Control-click) the app → **Open** → **Open**. |
| Linux / Raspberry Pi | No warning — Linux does not gate apps this way. | No warning either; install and run normally. |


## Installer or Portable — Which to Pick

Most downloads come in two forms, and you only need one:

- **The installer** (the Setup program, the `.dmg`, or the `.deb`/`.rpm` package) is the simplest choice. It puts the program in the normal place, adds a menu shortcut, and can be uninstalled cleanly later. Pick this unless you have a reason not to.
- **The portable archive** (a `.zip`) does not install anything — you unpack it to a folder and run the program in place. Handy for a USB stick or for trying it without touching the rest of your system.


## Windows


### Installer (recommended)

1. Download **`IcomRigControl-windows-x64-Setup.exe`** from the releases page.
2. Double-click it to run.
3. You may see one of two things — both are fine. If the build is **signed** (the usual case), a **User Account Control** box may appear showing a verified publisher; click **Yes**. If instead you see **"Windows protected your PC,"** this copy is unsigned — click **More info**, then **Run anyway** (this is safe; see 'Signed vs. Unsigned' above).
4. The setup window opens. Click **Next** through the Welcome and License pages, leave the install folder at its default (`C:\Program Files\IcomRigControl`), and click **Install**.
5. When it finishes, click **Finish**. You now have an **IcomRigControl** shortcut on your Desktop and in the Start menu.

![Side by side: the signed User Account Control prompt showing the verified publisher, and the unsigned 'Windows protected your PC' prompt with the More info / Run anyway buttons](images/02-installing_01.png)

To remove it later: **Settings → Apps → IcomRigControl → Uninstall**, or use the Uninstall shortcut in the Start-menu folder.


### Portable (no installation)

1. Download the Windows `.zip`, right-click it, choose **Extract All**, and pick a folder.
2. Open the extracted folder and double-click **`IcomRigControl.UI.exe`**. If a 'Windows protected your PC' prompt appears, click **More info → Run anyway**.


## macOS


### Installer (.dmg, recommended)

1. Download the disk image for your Mac — the **arm64** `.dmg` for Apple Silicon, or the **x64** `.dmg` for an Intel Mac.
2. Double-click the `.dmg` to open it. A window appears showing the **IcomRigControl** app and a shortcut to your **Applications** folder.
3. Drag **IcomRigControl** onto the **Applications** folder.
4. Open **Applications** and start IcomRigControl. Because the macOS builds are **signed and notarized**, it opens normally — you may get a one-time 'downloaded from the Internet — are you sure you want to open it?' message; click **Open**.

> **If you ever have an unsigned Mac build.** — Signed, notarized builds (the current norm) open with a normal double-click. Only if a future build is **unsigned** (see 'Signed vs. Unsigned' above) will macOS say it 'cannot be opened because Apple cannot check it' — then **right-click** (or Control-click) the app, choose **Open**, and click **Open** again. macOS remembers your choice and opens it normally afterward.


### Portable (.zip)

Unzip the archive. Then open **Terminal**, type `xattr -cr ` (with a trailing space), drag the unzipped folder into the Terminal window so its path fills in, and press **Return** — this clears the download-quarantine flag. Then run the `IcomRigControl.UI` program inside that folder.


## Linux

First pick the download that matches your computer's processor:

- **amd64 / x64** — a standard PC or laptop with an Intel or AMD processor.
- **arm64 / aarch64** — a Raspberry Pi or other ARM-based computer.

> **About the version number in these commands.** — The commands below show an example version like `1.0.0`. Type the exact name of the file you actually downloaded — your version number may differ. In a terminal you can type the first few letters of the file name and press **Tab** to complete the rest for you.


### Debian, Ubuntu, Mint, or Raspberry Pi OS  (.deb)

Open a terminal in the folder where the file downloaded, then run the command for your computer.

**On a PC or laptop** (amd64):

```
sudo dpkg -i icomrigcontrol_1.0.0_amd64.deb
```

**On a Raspberry Pi or ARM computer** (arm64):

```
sudo dpkg -i icomrigcontrol_1.0.0_arm64.deb
```


### Fedora, RHEL, or openSUSE  (.rpm)

**On a PC or laptop** (x86_64):

```
sudo rpm -i icomrigcontrol-1.0.0-1.x86_64.rpm
```

**On a Raspberry Pi or ARM computer** (aarch64):

```
sudo rpm -i icomrigcontrol-1.0.0-1.aarch64.rpm
```

An installed package puts the program at **`/opt/icomrigcontrol/`**, adds an **`icomrigcontrol`** command you can run from a terminal, and creates an entry in your application menu.

> **Using a USB radio on Linux or macOS?** — Your user account must be allowed to open serial ports. On Linux, run `sudo usermod -aG dialout $USER`, then log out and back in. This is covered fully in the 'Connecting Your Radio Over USB' chapter.


## Raspberry Pi

1. Install the **64-bit** Raspberry Pi OS (the tested version is 'Bookworm'). The 32-bit OS will not run IcomRigControl.
2. Download the **arm64** `.deb` and install it: `sudo dpkg -i icomrigcontrol_1.0.0_arm64.deb`.
3. Launch it from the application menu, or by running **`icomrigcontrol`** in a terminal.

> **Headless (no-screen) Pi.** — You can also run the Pi with no monitor as a server sitting at the radio, controlled from your laptop or phone over the network. That uses the same `icomrigcontrol` command with extra options and is covered in the 'Operating Over the Network (Remote Operation)' chapter.


## Building from Source (Optional)

If you would rather build the program yourself — for example to run the very latest changes before a release is posted — install the **.NET 10 SDK** from Microsoft, then run:

```
git clone https://github.com/KE4CON/IcomRigControl.git
cd IcomRigControl
dotnet run --project IcomRigControl.UI/IcomRigControl.UI.csproj
```

The first build downloads the required packages and takes a few minutes; after that it starts quickly.

With IcomRigControl installed, the next chapter connects your radio to the computer with the USB cable.


# 3. Connecting Your Radio Over USB

*The exact cable, the exact jack, and how each computer sees the radio once it's plugged in.*

> **In a nutshell** — Plug one USB cable from the radio's USB port into the computer. The radio then shows up on the computer as a **serial port** (a name like `COM3` on Windows, or `/dev/tty.usbserial-XXXX` on a Mac). Find that name and write it down — you will type it into the app in a later chapter. The same cable also gives the computer the radio's **audio**, which is what makes the waterfall's audio features, CW/RTTY decode, and remote audio possible.


## The One Cable You Need

You control the radio with a single USB cable between the radio and the computer. Which cable depends on your radio:

| Radio | Cable | Plain description |
| --- | --- | --- |
| IC-7300 / IC-7300MK2 | USB-A to USB-B | The flat rectangular plug (USB-A) goes into the computer; the squarish plug (USB-B, the kind on the back of a printer) goes into the radio. |
| IC-705 | USB-A to micro-USB | The flat rectangular plug (USB-A) goes into the computer; the small micro-USB plug goes into the radio's [USB] port. |

> **If your computer only has USB-C sockets.** — Many newer laptops and all recent Macs have only the small oval USB-C sockets. That is fine — use a **USB-C to USB-B** cable for the IC-7300/MK2, or a **USB-C to micro-USB** cable for the IC-705, or a simple USB-A-to-USB-C adapter with the cable you already have. The radio does not care which shape is on the computer end.

> **Use a good, short cable — and a ferrite helps.** — A short, good-quality USB cable makes for a more reliable connection and less radio-frequency noise. A clip-on **ferrite choke** near the radio end can quiet down 'RF getting into the USB' problems that show up as dropped control or stuttering audio when you transmit. This is optional, but worth it on a busy station.


## Where It Plugs In — IC-7300 and IC-7300MK2

On the **back** of the IC-7300 (and IC-7300MK2), find the small squarish socket labeled **[USB]**. It is a USB type-B connector, the same shape as the socket on the back of a typical printer. Push the USB-B end of your cable firmly into it, and the other end into a USB socket on your computer.

![The rear panel of the IC-7300 / IC-7300MK2 (the [USB] socket is in the same place on both): the square [USB] type-B socket with the USB-B cable plugged in.](images/ic7300-usb-rear.jpg)

> **This is not the microphone jack or the ACC jack.** — Use the rear **[USB]** socket only. Do not use the front microphone connector or the round **[ACC]** accessory socket for computer control — those are for other things. The single rear USB port carries both the control link and the audio you need.


## Where It Plugs In — IC-705

On the **side** of the IC-705, behind the rubber cover, find the small **micro-USB** socket labeled **[USB]** (it sits among the DC-power, microphone, and headphone jacks). Plug the micro-USB end of your cable in there, and the other end into your computer. The micro-USB plug only goes in one way — the wider side of the little plug faces down; do not force it.

![The left side of the IC-705 with the rubber port cover open: the micro-USB [USB] socket with a micro-USB cable plugged in.](images/ic705-usb-side.jpg)

> **The IC-705 also charges over this port.** — The micro-USB port can also power and charge the radio. For steady control and operating, run the IC-705 from its own DC power or a well-charged battery — do not rely on the computer's USB port alone to keep it running while you operate.

> **If your IC-705 has been modified to USB-C.** — Every IC-705 leaves the factory with a **micro-USB** port. Some owners fit an aftermarket board that replaces it with a **USB-C** socket. If yours has been modified that way, simply use a **USB-A-to-USB-C** (or USB-C-to-USB-C) cable instead — everything else in this guide is exactly the same.


## What the Radio Becomes: a COM Port Plus a Sound Card

This is worth understanding because it explains why one cable does so much. When you plug in the radio, the computer sees **two** new devices at once:

- **A serial port** (also called a COM port or a 'CAT' port). This is the control channel — the app sends CI-V commands and reads the frequency, mode, and meters through it. This is the port name you will type into the app.
- **A USB audio device** (a sound card named for the radio). This carries the received audio into the computer and your transmit audio back out. IcomRigControl uses it for the audio-based features: CW and RTTY decode, the APRS beacon, the Band DVR, remote audio, and 'Listen' on the phone remote.

You configure the **serial port** in this chapter and the next. The **audio device** is picked later, only for the features that need it — most people can ignore it at first.


## Installing the USB Driver (Windows)

The IC-7300, IC-7300MK2, and IC-705 all use a common **Silicon Labs CP210x** USB chip to create the serial port. Windows 10 and 11 usually install the driver automatically the first time you plug the radio in — wait a minute after connecting and you may be done.

1. Plug the radio in (with the radio powered on) and wait about a minute for Windows to finish 'Setting up a device.'
2. Open **Device Manager** (press the **Windows key**, type `Device Manager`, and press **Enter**).
3. Expand **Ports (COM & LPT)**. If you see **Silicon Labs CP210x USB to UART Bridge (COM#)**, the driver is installed and you are done — note the `COM#` number.
4. If instead the radio appears under **Other devices** with a yellow warning triangle, the driver is missing. Download the **Silicon Labs CP210x VCP driver** (Icom links to it on the radio's download page), run it, then unplug and replug the radio.

![Windows Device Manager with 'Ports (COM & LPT)' expanded, showing 'Silicon Labs CP210x USB to UART Bridge (COM3)' highlighted](images/03-usb-connection_01.png)

> **macOS and Linux usually need no driver.** — Recent versions of macOS and Linux already include the CP210x driver, so the serial port appears on its own when you plug the radio in. If it does not on an older macOS, install Silicon Labs' macOS VCP driver.


## Finding the Port on Windows

You need the port's name — `COM3`, `COM5`, and so on. From the Device Manager step above, read the number in parentheses after **Silicon Labs CP210x USB to UART Bridge**. That whole name in parentheses, for example **`COM3`**, is your port.

> **Which COM number is the radio?** — If several COM ports are listed, unplug the radio, watch which entry disappears, then plug it back in and watch which one returns — that is the radio. IcomRigControl's own port picker (next chapter) also lists the available ports for you, so you can simply pick from the list.


## Finding the Port on macOS

1. Open **Terminal** (press **Command-Space**, type `Terminal`, press **Return**).
2. Type this and press **Return**:
3. Look for a line like `/dev/tty.usbserial-0001` or `/dev/tty.SLAB_USBtoUART`. That whole path is your port name.

```
ls /dev/tty.*
```

> **Too many lines?** — Run `ls /dev/tty.*` once with the radio unplugged and once plugged in, and compare — the line that appears only when the radio is connected is the one you want. Note it exactly, including the `/dev/tty.` at the front.


## Finding the Port on Linux and Raspberry Pi

1. Open a terminal.
2. Plug in the radio, then run:
3. The newest line usually names the radio's port, typically `/dev/ttyUSB0`. You can also just list them with `ls /dev/ttyUSB*`.

```
dmesg | tail -20
```

> **One extra step on Linux — permission to use the port.** — By default your user is not allowed to open serial ports, so the app would fail to connect. Fix it once: run the command below, then **log out and log back in** (or reboot) for it to take effect. On the Raspberry Pi this is often already done, but running it does no harm.

```
sudo usermod -aG dialout $USER
```


## Write Down Your Port Name

Before moving on, write down the exact port name for your computer. You will type it into IcomRigControl in the 'First Launch' chapter. Concrete examples of what a real port name looks like:

| Computer | A real example | Where you found it |
| --- | --- | --- |
| Windows | `COM3` | Device Manager → Ports (COM & LPT) |
| macOS | `/dev/tty.usbserial-0001` | Terminal: `ls /dev/tty.*` |
| Linux / Raspberry Pi | `/dev/ttyUSB0` | Terminal: `ls /dev/ttyUSB*` |

> **Don't type these examples literally.** — `COM3` and `/dev/ttyUSB0` are only examples. Use the real name your own computer showed you. If yours is `COM5` or `/dev/ttyUSB1`, use that.


## Troubleshooting

- **"Nothing new appeared when I plugged in the radio."** Make sure the radio is powered **on**, try a different USB cable (some cheap cables are charge-only, with no data wires), and try a different USB socket on the computer. On Windows, check Device Manager for a yellow warning triangle, which means the driver is missing (see the Windows driver section).
- **"Windows shows the device under 'Other devices' with a warning triangle."** The CP210x driver is not installed. Download and run the Silicon Labs CP210x VCP driver, then unplug and replug the radio.
- **"I see a COM port but which one is the radio?"** Unplug the radio and watch which entry disappears; plug it back in and it reappears. That is the radio's port.
- **"On Linux the app says permission denied when it connects."** You are not in the `dialout` group yet. Run `sudo usermod -aG dialout $USER`, then log out and back in.
- **"Control works but drops out when I transmit."** This is usually radio-frequency energy getting into the USB cable. Use a shorter, better-shielded cable, add a clip-on ferrite near the radio end, and check your antenna system's SWR.
- **"I don't see a sound card for the radio."** The audio device is only needed for the audio features. It appears under your system's sound settings named for the radio's USB codec; you will select it later, only if you use those features.

With the cable connected and the port name written down, the next chapter sets the matching options **on the radio itself** so it will answer the computer.


# 4. Setting Up Your Radio's CI-V Menu

*The handful of settings to change on the radio itself so it answers the computer.*

> **In a nutshell** — On the radio, go to **Menu → SET → Connectors → CI-V** and confirm five things: the **CI-V USB Baud Rate** is `115200` (or `Auto`), the **CI-V Address** matches your model, **CI-V USB Echo Back** is `OFF`, **CI-V Transceive** is `ON`, and — for the IC-7300/MK2 — the **CI-V USB Port** is set to **Unlink from [REMOTE]**. Save and back out. That is the whole radio side.


## Why This Chapter Matters

The USB cable is only half the connection. The radio also has to be told to listen and answer over that cable, at a speed and under a name the computer expects. These live in the radio's **CI-V** settings. There are only a few, you set them once, and this chapter walks through every one — what it is, what to set it to, and why.

> **You will not break anything.** — These are just menu settings. If you change the wrong one, you can change it back. Nothing here transmits or affects your radio's receive performance — they only govern how the radio talks to the computer.


## Opening the CI-V Menu (IC-7300 and IC-7300MK2)

1. Press the **MENU** button on the radio's front panel.
2. Touch **SET** on the screen.
3. Scroll down and touch **Connectors**.
4. Touch **CI-V**. You are now looking at the list of CI-V settings you will adjust below.

![The IC-7300 touchscreen showing the CI-V settings list under Menu → SET → Connectors → CI-V, with the items named in the steps visible](images/04-radio-civ-menu_01.png)

> **How to change a value on the IC-7300 screen.** — Touch the setting's name, then turn the main dial (or touch the up/down arrows) to change its value. Touching **EXIT** backs out one level and keeps your change. There is no separate 'Save' button — the setting is kept as soon as you change it.


## The Settings to Check, One by One

Go through these in order. For most people the factory defaults are already correct; the point is to confirm each one so nothing is a surprise later.


### CI-V USB Baud Rate

This is the speed of the control link over USB. Set it to **`115200`**, which is the speed IcomRigControl uses. If you prefer, you may leave it at **`Auto`** — the radio then matches whatever the computer uses — but a fixed `115200` is the most predictable.

> **In plain words.** — Baud rate is how fast the two sides talk. Both ends must agree, or they hear gibberish. Setting the radio to `115200` makes it agree with the app; `Auto` lets the radio figure it out.


### CI-V Address

This is the radio's 'name tag' — the number the computer uses to address it. Confirm it matches the factory default for your model, because that is what IcomRigControl expects when you pick that model in the app:

| Your radio | CI-V Address should read |
| --- | --- |
| IC-7300 | `94h` |
| IC-7300MK2 | `B6h` |
| IC-705 | `A4h` |

> **If you ever changed this, change it back.** — If your CI-V Address shows anything other than the value above for your model, set it back to that value — unless you know exactly why you changed it. The address in the radio and the model you pick in the app must agree, or the app cannot reach the radio.


### CI-V USB Echo Back

Set this to **`OFF`** (the factory default). When it is ON, the radio repeats every command back to the computer, which is unnecessary here. IcomRigControl is built to ignore those echoes if they occur, so ON will still work — but `OFF` is the clean choice.


### CI-V Transceive

Set this to **`ON`** (the factory default). With Transceive ON, the radio automatically tells the computer whenever you turn the dial or change mode on the front panel, so the app's display follows what you do at the radio at once. (With it OFF the app still checks once a second, so it catches up, just not instantly.) Turn it OFF only if you have a specific reason.


### CI-V USB Port (IC-7300 / IC-7300MK2 only)

Set this to **`Unlink from [REMOTE]`** (the default). This keeps the USB control port independent of the round [REMOTE] jack on the back, which is what you want when controlling over USB.


## A Quick Table You Can Copy

Here is the whole radio side on one line each. Set these and you are done.

| Setting | Set it to | Why |
| --- | --- | --- |
| CI-V USB Baud Rate | `115200` (or `Auto`) | Matches the app's speed |
| CI-V Address | `94h` / `B6h` / `A4h` for your model | Must match the app's model |
| CI-V USB Echo Back | `OFF` | No echoes needed |
| CI-V Transceive | `ON` | Front-panel changes update the app |
| CI-V USB Port (7300/MK2) | `Unlink from [REMOTE]` | Use the USB port for control |


## IC-705 Differences

The IC-705 has the same CI-V settings, reached almost the same way. Press **MENU**, touch **SET**, then **Connectors**, then **CI-V**, and set the same values as the table above — with the CI-V Address confirmed as **`A4h`**. The wording on screen is essentially identical; the IC-705 simply has a smaller touchscreen and adds features (like GPS and D-STAR) that IcomRigControl does not use.

> **Bluetooth on the IC-705.** — The IC-705 can also do CI-V over Bluetooth, but IcomRigControl connects over the USB cable, which carries both control and audio. Use the USB cable; you do not need to set up Bluetooth.


## A Note on Transmit Audio

IcomRigControl keys the transmitter over the CI-V link itself, so you do **not** need to set up any 'USB SEND' or RTS/DTR keying for push-to-talk to work — that is handled for you.

The only time the radio needs extra setup is for features that send **audio** to the radio to transmit — the APRS beacon, RTTY transmit, and remote-audio transmit. For those, the radio must be told to take its transmit audio from the USB port (typically by operating in a **USB / DATA** mode and setting the modulation input to **USB**). This is an operating detail rather than an install step, and the User Manual covers it for each of those features. If you are only controlling the radio and listening, you can ignore it entirely for now.

> **Keep Receive-Only on until you're ready.** — While you are still setting things up, leave the app's **Receive-Only** switch on (the red 'TRANSMIT INHIBITED' banner). That way nothing can key the radio by accident before you have deliberately set up transmitting.


## The Remote Power-On Setting (Optional)

IcomRigControl can power the radio on and off over the link (the **Power On** and **Power Off** buttons on the dashboard). Powering **off** always works. Powering back **on** only works if the radio was left in a low-power standby where its control brain stays awake — and that is governed by one radio setting.

1. If you want remote power-on to be possible, find the radio's **Power OFF Setting** for remote control (in the radio's SET menu) and set it to allow **Standby** (often shown as **Standby/Shutdown**) rather than **Shutdown only**.
2. With that set, a remote **Power Off** puts the radio in standby (not fully off), so a later **Power On** can wake it.

> **The honest limits of remote power-on.** — Remote power-on can wake a radio from standby, but it cannot power on a radio that is fully unplugged, hard-switched off, or whose USB connection has dropped. This is the same limitation Icom's own remote software has — it is not specific to IcomRigControl. If remote power is important to you, leave the radio in standby (not fully off) when you step away.


## Troubleshooting

- **"I set everything but the app still won't connect."** Double-check the **CI-V Address** matches your model, and that the **CI-V USB Baud Rate** is `115200` (or `Auto`). Then confirm you picked the right **port** in the app (previous chapter) and the right **model** (next chapter).
- **"The app connects but the frequency doesn't update when I turn the dial."** Turn **CI-V Transceive** to `ON`.
- **"I can't find the CI-V menu."** On the IC-7300/MK2 it is **Menu → SET → Connectors → CI-V**. If your radio's firmware is older, the wording may differ slightly, but it is always under **SET → Connectors**.
- **"Remote Power On does nothing."** The radio must have been in **standby** (not fully off), and the **Power OFF Setting** must allow Standby. A fully powered-off or unplugged radio cannot be woken.

The radio is now ready to answer. The next chapter opens the app, points it at your radio, and confirms the connection.


# 5. First Launch — Connecting in the App

*Open IcomRigControl, point it at your radio, and confirm it's really talking.*

> **In a nutshell** — Open the app, click **Settings**. Under **Radio Connection**, set **Radio Model** to your radio, set **Connection Mode** to **Serial**, click **Refresh** and pick your **Serial Port** from the list, then click **Save Settings** and restart the app. When it reopens it connects automatically and shows your radio's real frequency.


## Starting the App for the First Time

Start IcomRigControl the normal way — the Desktop or Start-menu shortcut on Windows, the app in your Applications folder on macOS, or the application-menu entry on Linux and the Raspberry Pi. The main window opens as a transceiver-style front panel: a large frequency readout and tuning dial, a spectrum waterfall taking up most of the window, meters, transmit controls, and a collapsible panel of radio controls. Across the very top is a **menu bar** — **LOGGING**, **NET LOGGING**, **DECODE & KEYER**, **DX & PROPAGATION**, **REMOTE**, and **TOOLS & SETUP** — and every other feature opens from one of those menus.

![The IcomRigControl main dashboard as it first opens in Demo mode. The numbered callouts identify the menu bar, the radio-model badge, the frequency readout, the tuning dial, the spectrum waterfall, and the meter strip; a key lists them beneath the figure.](images/05-first-launch_01.png)


## Trying It in Demo Mode

Out of the box, IcomRigControl starts in **Demo** mode. Demo needs no radio and no cable — it makes up a frequency, meters, and a moving waterfall so you can click around safely and learn where things are. Nothing in Demo mode touches a real radio or puts anything on the air.

> **Demo is a great first stop.** — Before you connect real hardware, spend a minute in Demo mode. Click the feature buttons, open a window or two, and get a feel for the layout. When you are ready for the real radio, follow the rest of this chapter.


## Opening Settings

1. In the menu bar, open the **TOOLS & SETUP** menu and choose **Settings**.
2. The **Settings** window opens. The very first section at the top is **Radio Connection** — that is the only section you need for now.

![The Settings window open, scrolled to the top, with the 'Radio Connection' section and its Radio Model, Connection Mode, and Serial Port controls visible](images/05-first-launch_02.png)


## The Radio Connection Settings

This section has three controls that matter for connecting, in this order: **Radio Model**, **Connection Mode**, and **Serial Port**. Set them top to bottom.


## Picking Your Radio Model

Click the **Radio Model** dropdown and choose the entry for your radio. The three choices read exactly like this in the list:

| Choose this entry | For this radio |
| --- | --- |
| `IC7300` | Icom IC-7300 |
| `IC7300MK2` | Icom IC-7300MK2 |
| `IC705` | Icom IC-705 |

The helper line under the dropdown reminds you which CI-V address each model uses — **IC-7300 (CI-V 0x94), IC-7300MK2 (0xB6), or IC-705 (0xA4)** — and notes that the change 'takes effect after an app restart.' Picking the right model here is what makes the address in the app match the address you confirmed on the radio in the previous chapter.

> **Why the names have no hyphen.** — The list shows `IC7300` rather than `IC-7300`. That is just the internal spelling; it is the same radio. Match it to yours: `IC7300` for a 7300, `IC7300MK2` for the MK2, `IC705` for the 705.


## Choosing Serial Mode and Your Port

Next, set **Connection Mode**. Click its dropdown and choose **`Serial`** — that means 'a radio connected to this computer by USB cable.' (The other choices are **`Demo`**, the no-hardware simulator you just tried; **`Network`**, for reaching an IC-7300MK2 or IC-705 through its own Ethernet or Wi-Fi port, explained in the User Manual's *Operating Over the Network* chapter; and **`Remote`**, for connecting to a radio over the network through another computer, which has its own chapter. Start with Serial: it is the tested way in.)

Now set the **Serial Port (Serial mode)** box to the port you wrote down in the USB chapter:

1. Click the **Refresh** button next to the Serial Port box. This asks the computer for the list of ports available right now.
2. Click in the **Serial Port** box and pick your radio's port from the list that drops down — for example `COM3` on Windows, or `/dev/tty.usbserial-0001` on a Mac.
3. If your port is not in the list, you can type it in directly. The box even hints at the format: 'Pick a port, or type COM3 / /dev/tty.usbserial-XXXX.'

> **Not sure which port is the radio?** — Click **Refresh** with the radio unplugged, note the list, then plug the radio in and click **Refresh** again — the port that just appeared is your radio. Pick that one.


## Saving and Restarting

1. Scroll to the bottom of the Settings window and click **Save Settings**.
2. **Close and reopen IcomRigControl.** The radio model and connection mode only take effect after a restart, so this step is required, not optional.

> **A restart is required after changing the model or mode.** — IcomRigControl builds its connection to the radio when it starts up. So after you switch to Serial mode (or change the radio model), you must fully close the app and open it again for the change to take hold. Just clicking Save is not enough on its own.


## Confirming the Connection

When the app reopens, it connects to the radio automatically — there is no separate 'Connect' button to press. Here is how to know it worked:

- **The frequency readout shows your radio's real frequency.** Tune the radio's dial by hand; the number on screen should follow along (this is the CI-V Transceive setting doing its job).
- **The mode matches** what the radio is set to (USB, LSB, CW, FM, and so on).
- **The meters move** when a signal comes in.
- **The status shows Connected.** If something is wrong, it shows **Connection failed** instead — see Troubleshooting below.

![The dashboard connected to a real radio: the frequency readout showing an on-air frequency, the mode indicator, and a moving S-meter](images/05-first-launch_03.png)

> **A quick two-way test.** — Type a nearby frequency into the frequency box and click **Set Freq**. The radio should jump to it. If the radio follows both your dial (radio → app) and your Set Freq (app → radio), control is working in both directions and you are fully connected.


## Changing How the App Looks (Optional)

This step is entirely optional and never required to use the radio. IcomRigControl ships with a theme you can change at any time. Open **Settings** and find the **Appearance** section at the top. There you can choose a **Theme Style** (eleven are offered — from a modern flat dashboard to a hardware-panel look, a high-contrast scheme, and a dim red-on-black **Night** mode for operating in the dark), switch between **Light** and **Dark** mode, and pick an **Accent Color**. A fresh install looks like 'Soft raised, Light, Amber.'

If you want your own page color in Light mode, turn on **'Use my own background color (Light mode)'** and pick a shade from the color wheel. Click **Save Settings** and the whole app re-skins immediately; your choice is remembered next time you open it.

> **Two looks that are intentional, not faults.** — The **Retro terminal** style deliberately draws faint CRT scan-lines across the whole screen (including the frequency readout and meters), and **Night** stays dim red on black and ignores the mode and accent choices — that is on purpose, to protect your night vision. The User Manual's Appearance section explains every option.


## Troubleshooting

- **"It says Connection failed."** Work back through the chain: is the right **port** selected (try Refresh and pick again)? Is the **radio model** right? On the radio, is the **CI-V Address** correct for the model and the **CI-V USB Baud Rate** `115200` or `Auto`? Is the radio powered **on**?
- **"The port isn't in the Refresh list."** The computer isn't seeing the radio's serial port. Go back to the USB chapter — check the cable, that the radio is on, and (Windows) that the CP210x driver is installed with no yellow warning in Device Manager.
- **"It connects but the frequency never changes when I turn the dial."** Turn **CI-V Transceive** to `ON` on the radio.
- **"It connected once but not after I moved the cable."** Windows can assign a different COM number on a different USB socket. Re-open Settings, click **Refresh**, pick the new port, Save, and restart. Using the same USB socket each time keeps the number stable.
- **"On Linux it fails with a permission error."** Add yourself to the `dialout` group (`sudo usermod -aG dialout $USER`), then log out and back in.

Your radio is connected. If you only wanted local control, you are finished — the User Manual covers operating every feature. The remaining chapters set up the extras: operating over the network, from a phone, and alongside your other logging programs.


# 6. Operating Over the Network (Remote Operation)

*Put the radio in one place (even a Raspberry Pi at the antenna) and control it from another computer.*

> **In a nutshell** — On the computer that is physically connected to the radio, run IcomRigControl as a **server** (a small background program, no screen needed — great on a Raspberry Pi). On your operating computer, open IcomRigControl, go to **Settings → Radio Connection**, set **Connection Mode** to **Remote**, type the server's address, port, and a shared secret **token**, click **Save Settings**, and restart. You are now controlling the radio across the network.


## What This Is For

Network mode lets the radio live in one place and you operate it from another. The classic setup: a small, silent **Raspberry Pi** sits at the antenna with the radio plugged into it, and you operate from a laptop in the house — or anywhere you can reach that Pi over your network or a Virtual Private Network (VPN). It is the same idea as Icom's own RS-BA1 remote software, built in.

> **You need the radio connected somewhere first.** — Network mode does not replace the USB connection — it relays it. The **server** computer still connects to the radio by USB exactly as in the 'Connecting Your Radio Over USB' and 'Setting Up Your Radio's CI-V Menu' chapters. Network mode just carries that connection to a second computer.


## The Two Pieces: a Server and a Client

Two copies of IcomRigControl work together:

- **The server** runs on the computer that is physically wired to the radio. It opens the radio's serial port and relays the control link out over the network.
- **The client** is the IcomRigControl you operate from. Instead of opening a serial port, it connects to the server over the network and behaves just like a locally-connected radio.

> **Both sides must agree on a port and a token.** — The network **port number** and the secret **token** you set on the server must be typed identically on the client, or the two will not connect. Pick them once and use the same values on both sides.


## Step 1 — Set Up the Server (the Computer at the Radio)

If the computer at the radio has a screen, the simplest server is just a second copy of IcomRigControl — but the dedicated, lightweight way (and the only way with no screen) is the **headless server**, below. The headless server is a command you run in a terminal; it opens the radio's serial port and relays it, with no window.


## The Headless Raspberry Pi Server

On the Pi (or any computer) at the radio, open a terminal and run IcomRigControl with the **`--headless-server`** option plus the radio's serial port, a network port, and a token. If you installed the Linux package, the command is `icomrigcontrol`; if you are running from a build, it is the `IcomRigControl.UI` program.

The exact form of the command (copied from the program's own help) is:

```
IcomRigControl.UI --headless-server --port <comport> --tcpport <port> --token <authtoken> [--model IC7300|IC7300MK2|IC705]
```

A real example on a Raspberry Pi, with the radio on `/dev/ttyUSB0`, using network port `7300` and the secret word `mysecret123`:

```
icomrigcontrol --headless-server --port /dev/ttyUSB0 --tcpport 7300 --token mysecret123 --model IC7300
```

Here is what each part means. Substitute your own values — do not type the angle brackets.

| Part of the command | What to put | Notes |
| --- | --- | --- |
| `--headless-server` | (nothing — just include it) | Runs with no window, as a server. |
| `--port` | the radio's serial port | `/dev/ttyUSB0` on a Pi; `COM3` on Windows. Same name you found in the USB chapter. **Required.** |
| `--tcpport` | a network port number | Any free port, e.g. `7300`. The client must use the same number. **Required.** |
| `--token` | a secret word you choose | Must match the client's token. **Required** — a blank token is refused. |
| `--model` | `IC7300`, `IC7300MK2`, or `IC705` | Your radio. Optional; defaults to `IC7300`. |

> **What you'll see.** — When the server starts correctly it prints a short line saying it is listening and waiting for a client. Leave the terminal running — the server stops if you close it. (To keep it running after you log out of the Pi, start it under a service manager such as `systemd` or `screen`/`tmux`; that is an optional refinement, not required to try it.)

> **The token is a real password — don't put it in a shared file.** — The token is what stops a stranger on your network from keying your transmitter. Choose something not easy to guess, and never commit it to a shared or public file. Over the open internet, run this inside a VPN rather than exposing the port directly.


## Step 2 — Connect the Client (Your Operating Computer)

On the computer you operate from, open IcomRigControl and go to **Settings** (the **Radio Connection** section). Set it up to reach the server:

1. Set **Connection Mode** to **`Remote`**.
2. In **Remote Host (Remote mode)**, type the server computer's address — its network name or its IP address, for example `192.168.1.50`. (The box hints `44.xx.xx.xx or hostname`; the `44.x` hint is for AMPRNet/44Net users — a normal home IP like `192.168.1.50` is fine.)
3. In **Remote Port**, type the same number you gave the server's `--tcpport` — for example `7300`.
4. In **Remote Auth Token**, type the exact same secret you gave the server's `--token` — for example `mysecret123`. (It shows as dots for privacy.)
5. Click **Save Settings**, then **close and reopen IcomRigControl** so it connects in Remote mode.

![The Settings window Radio Connection section in Remote mode, with Connection Mode = Remote, Remote Host, Remote Port 7300, and a masked Remote Auth Token filled in](images/06-remote-network_01.png)

> **Use a concrete address, not a placeholder.** — Type the server's real address — for example `192.168.1.50` or `raspberrypi.local`. Do not type the word 'hostname' literally. To find a Raspberry Pi's address, run `hostname -I` on the Pi.


## Confirming the Link

When the client reopens, it connects to the server automatically — the same auto-connect as a local radio, just over the network. You know it worked when the client's **frequency readout shows the radio's real frequency**, the meters move, and typing a frequency and clicking **Set Freq** moves the actual radio at the far end. If the token or port is wrong, the client shows **Connection failed**.


## Important: Web Mode vs. Raw Relay

The headless server has two jobs it can do, and it is worth knowing they do not share the serial port at the same time:

- **Raw CI-V relay** (`--tcpport` + `--token`) — what this chapter set up: it relays the control link to the IcomRigControl **client** app.
- **Web UI** (`--webport`) — covered in the next chapter: it serves a web page to a **phone or tablet browser**.

> **One serial port, one mode at a time.** — Because both modes need to own the radio's single serial port, one headless server runs **either** the raw relay (`--tcpport`) **or** the web UI (`--webport`), not both on the same run. Pick the one you need. Running both at once would require a CI-V multiplexer, which is a future refinement.


## Troubleshooting

- **"The client says Connection failed."** Check that the server is still running, that the **Remote Port** matches the server's `--tcpport`, and that the **Remote Auth Token** matches the server's `--token` exactly (they are case-sensitive). Confirm you can reach the server computer at all (try `ping 192.168.1.50`).
- **"The server exits immediately with a usage message."** It is missing a required option. Raw-relay mode needs **all** of `--port`, `--tcpport`, and `--token`. Re-run with all three.
- **"It worked locally but not from outside the house."** Home routers block incoming connections by default. Do not forward the port to the open internet — instead connect both computers to the same VPN and use the server's VPN address. This keeps your transmitter behind a password *and* encryption.
- **"The Pi can't open the serial port."** Add the Pi user to the `dialout` group (`sudo usermod -aG dialout $USER`, then log out and back in), and confirm the `--port` name with `ls /dev/ttyUSB*`.
- **"I want the phone web page instead."** That is `--webport`, not `--tcpport` — see the next chapter.

With network control working, the next chapter turns the same server into a page you can open on a phone or tablet — no app to install.


# 7. The Phone / Tablet Web Remote

*Operate the radio from any phone or tablet browser — nothing to install on the phone.*

> **In a nutshell** — On the computer at the radio, open the **REMOTE** menu and choose **Phone / Tablet**, set an **Access token**, turn on **Use HTTPS**, and click **Start**. On your phone's browser (same Wi-Fi), open one of the addresses it lists, accept the certificate warning, enter the token, and you have the radio's frequency, waterfall, Listen, and Hold-to-Talk on your phone — with no app to install.


## What This Is

The web remote turns IcomRigControl into a tiny web server that serves a control page to any phone or tablet **browser** on your network. You tune, watch the **waterfall** (the live picture of the band), **Listen** to the received audio, and **Hold to Talk** — all from the phone, with nothing installed on it. This goes beyond Icom's RS-BA1, which needs its own software on the client device.


## On a Desktop: Start the Web Remote

1. On the computer connected to the radio, open the **REMOTE** menu in the menu bar and choose **Phone / Tablet**. A window titled **Phone / Tablet Remote** opens.
2. In the **Port:** box, leave the default **`8080`** unless that port is in use.
3. In **Access token:**, type a secret word, or click **New token** to have one made for you. A token is required: the box hints `required`, and Start will not run with it empty.
4. Turn on the **Use HTTPS (needed to Talk from a phone)** toggle if you want to use the microphone from the phone (almost always yes).
5. Click **Start**. The window then lists one or more addresses under **Open one of these on your phone/tablet:**.

![The 'Phone / Tablet Remote' window after Start: Port 8080, an access token filled in, Use HTTPS toggled on, and a list of https:// addresses to open on a phone](images/07-web-remote_01.png)

> **Keep this window open.** — The window itself is the server. As its own note says, 'Keep this window open while operating remotely — closing it stops the server.' Minimize it if you like, but do not close it while using the phone.


## The Port and Access Token

Two settings control access:

| Setting | What it does | Recommendation |
| --- | --- | --- |
| Port | The network port the page is served on. | Leave at `8080` unless it clashes. |
| Access token | A secret the phone must enter before it can see or control anything. | **Required.** Type one, or click **New token**. |

> **No token, no web remote — by design.** — The web remote will not start without an access token. If the box is empty, the status line says 'Set an access token first (or click New token).' This stops anyone who merely finds the address on your network from seeing or operating your radio, or transmitting on your license.


## Opening It on Your Phone

You don't have to work out any addresses yourself — when you click **Start**, the **Phone / Tablet Remote** window lists the exact web address(es) to open, already filled in with your computer's real network address and the port, under **Open one of these on your phone/tablet:**. You just read one off that list and type it into your phone. An address looks like this:

| Part of the address | What it is | Example |
| --- | --- | --- |
| `http://` or `https://` | Plain or secure — `https://` if you turned on **Use HTTPS**. | `https://` |
| the computer's IP address | Your computer's address on your home network (the window fills this in). | `192.168.1.50` |
| `:` then the port | The port number from the window (default 8080). | `:8080` |

Put together, that example address is **`https://192.168.1.50:8080`** — but use the one your own window shows, not this example, because your computer's IP address is almost certainly different.

1. Make sure the phone is on the **same Wi-Fi** as the computer running the server.
2. Look at the **Phone / Tablet Remote** window on the computer and read one of the addresses it lists under **Open one of these on your phone/tablet:**.
3. Type that exact address into your phone's browser — all of it, including the `https://` (or `http://`) at the front and the `:8080` at the end.
4. If you turned on HTTPS, the browser shows a one-time certificate warning (the certificate is self-signed). Tap **Advanced**, then **proceed / continue** — this is expected and safe on your own network.
5. When prompted, enter the **access token** you set. The control page loads: frequency, mode, meters, the waterfall, and the Listen and Talk buttons.

> **Why the certificate warning?** — To use the phone's microphone, browsers require a secure (HTTPS) connection. IcomRigControl makes its own certificate on the spot rather than buying one, so the browser cannot vouch for who issued it and shows a warning. The connection is still encrypted. Accept it once per device.


### If You Need to Find the Address Yourself

The window lists the address for you, so you normally don't need this. But if the list is empty, or you want to double-check your computer's network (IP) address, here is how to read it off each kind of computer. You want the **IPv4 address** on your local network — it usually starts with `192.168.` or `10.`.

| Computer | How to find its IP address |
| --- | --- |
| Windows | Press the **Windows key**, type `cmd`, press **Enter**, type `ipconfig`, and press **Enter**. Read the **IPv4 Address** line (e.g. `192.168.1.50`). |
| macOS | **Apple menu → System Settings → Wi-Fi → Details…** and read the **IP Address**. (Or in Terminal: `ipconfig getifaddr en0`.) |
| Linux / Raspberry Pi | In a terminal run `hostname -I` and use the first address it prints. |

Then build the address as shown above: the scheme (`http://` or `https://`), that IP address, a colon, and the port — for example `https://192.168.1.50:8080`. Type the whole thing into the phone's browser.

> **Give the computer a steady address.** — A home network can hand your computer a different IP address after a reboot, which would change the web-remote address. If you use the phone remote often, set a **static IP** or a **DHCP reservation** for the computer on your router — then the address never changes and you can bookmark it on your phone.


## Listening and Talking (the HTTPS Requirement)

- **Tap-to-tune:** tap on the waterfall to jump the radio to that frequency.
- **Listen:** tap the **Listen** button to hear the received audio through the phone (the first tap is required by the phone's autoplay rules).
- **Hold to Talk:** press and hold to transmit your voice from the phone's microphone; release to stop. This needs **HTTPS** and a **token** — over a plain `http://` link the browser blocks the microphone, and the page will tell you so. Control, waterfall, and Listen still work over plain HTTP; only the microphone needs HTTPS.

> **Hold to Talk puts you on the air.** — The Hold-to-Talk button keys the transmitter for real. It still respects the master **Receive-Only** switch — if Receive-Only is on at the radio, the phone cannot transmit. Identify and operate legally just as you would at the radio.


## On a Headless Raspberry Pi

If the computer at the radio has no screen, start the web remote from the terminal with the headless server's **`--webport`** option instead of the desktop window:

```
icomrigcontrol --headless-server --port /dev/ttyUSB0 --webport 8080 --webtoken mysecret123
```

Add **`--webhttps`** to serve over HTTPS (so Talk works from a phone):

```
icomrigcontrol --headless-server --port /dev/ttyUSB0 --webport 8080 --webtoken mysecret123 --webhttps
```

| Option | Meaning |
| --- | --- |
| `--webport` | The port to serve the phone page on (e.g. `8080`). Its presence selects web mode. |
| `--webtoken` | The access token the phone must enter. Required — without it the server prints an error (with a suggested random token) and does not start. |
| `--webhttps` | Serve over self-signed HTTPS, so Hold-to-Talk (the mic) works on a phone. |

> **Web mode takes over the serial port.** — As noted in the previous chapter, a headless server does the web UI (`--webport`) **or** the raw relay (`--tcpport`), not both at once, because each needs the radio's single serial port. If you want the IcomRigControl desktop client instead of a phone browser, use `--tcpport` (previous chapter).


## A Word on Security

The token is in the web address behind the scenes, so treat these links as sensitive. Plain **HTTP** is unencrypted — the window warns: 'Use it only on a network you trust or over a VPN. The access token is always required.' **HTTPS** encrypts the link but uses a self-signed certificate (your browser trusts it only after you accept the warning). Over the open internet, use a **VPN** rather than exposing the port to the world.


## Troubleshooting

- **"The phone can't open the address."** Confirm the phone is on the same Wi-Fi, that the server window is still open (or the headless server still running), and that you typed the exact address it listed, including the `:8080` port. Some networks block device-to-device traffic ('client isolation' / guest Wi-Fi) — use your main network.
- **"Hold to Talk is greyed out or says the mic is blocked."** You are on a plain `http://` link. Turn on **Use HTTPS** (or add `--webhttps`), reopen the `https://` address, and accept the certificate warning.
- **"Start does nothing and says to set an access token."** The token box is empty. Type a token or click **New token**, then click **Start**. On the Raspberry Pi, add `--webtoken <token>` to the command.
- **"The browser keeps warning about the certificate."** That is normal for a self-signed certificate; accept it once per device. It does not mean the link is insecure — it is still encrypted.
- **"The address list is empty / shows <this computer's IP>."** The server couldn't detect a LAN address. Find the computer's IP yourself (`ipconfig` on Windows, `hostname -I` on the Pi) and open `https://<that-ip>:8080`.

The next chapter covers hearing the radio and talking back with the dedicated **Remote Audio** link, which pairs with network (Remote) mode for full desktop-to-desktop remote operation.


# 8. Remote Audio — Listen and Talk

*Hear the radio and speak back over the network, paired with Remote (network) mode.*

> **In a nutshell** — On the server at the radio, add **`--audioport 7301`** to the headless command. On the client, click **Remote Audio**, enter the **Server host** and the same **Audio UDP port**, pick your **Microphone**, and click **Connect**. You now hear the radio live; hold the **Transmit** toggle to speak back.


## What This Adds

The network (Remote) mode in the earlier chapter carries **control** — frequency, mode, meters, PTT. Remote Audio adds the **sound**: a live, low-latency stream of the received audio to your operating computer, and your microphone back to the radio's transmit input. Together they give you full remote operation, the same category of capability as Icom's RS-BA1. The audio travels as compressed Opus over UDP and works on Windows, macOS, Linux, and the Raspberry Pi.

> **Remote Audio rides alongside Remote control.** — Remote Audio pairs with the **raw CI-V relay** server (the `--tcpport` server from the 'Operating Over the Network' chapter). You run both on the same headless server at once: `--tcpport` for control and `--audioport` for sound. (This is different from the phone web remote, which carries its own audio inside the browser page.)


## Turn It On at the Server

On the computer at the radio, add the **`--audioport`** option to the same headless command that runs the control relay. For example, control on `7300` and audio on `7301`:

```
icomrigcontrol --headless-server --port /dev/ttyUSB0 --tcpport 7300 --token mysecret123 --audioport 7301
```

If the radio's receive audio and transmit audio are on specific sound devices (common on a Pi), name them with `--audiocapture` (the radio's RX audio into the Pi) and `--audioout` (your transmit audio out to the radio):

```
icomrigcontrol --headless-server --port /dev/ttyUSB0 --tcpport 7300 --token mysecret123 --audioport 7301 --audiocapture plughw:1,0 --audioout plughw:1,0
```

| Option | Meaning | Default |
| --- | --- | --- |
| `--audioport` | UDP port for the audio stream. Enables Remote Audio. | (off unless given) |
| `--audiocapture` | The sound device that carries the radio's received audio. | `default` |
| `--audioout` | The sound device wired to the radio's transmit audio input. | `default` |

> **What are those plughw names?** — On Linux/Pi, sound devices have ALSA names like `plughw:1,0` (card 1, device 0). List them with `arecord -l` (capture) and `aplay -l` (playback). The radio's USB audio is usually card 1 once a USB radio is attached. On Windows and Mac you can usually leave these off and use the system default.


## Connect the Client's Remote Audio Window

On your operating computer (the one already set to **Remote** mode from the network chapter), open the **REMOTE** menu in the menu bar and choose **Remote Audio**. A window titled **Remote Audio** opens.

1. In **Server host**, enter the same address as your Remote host — the computer at the radio (e.g. `192.168.1.50`). It is pre-filled from your remote settings.
2. In **Audio UDP port**, enter the same number you gave the server's `--audioport` — for example **`7301`** (the default).
3. In **Microphone (for transmit)**, pick the microphone you will talk into (for transmitting). You can leave it for now if you only want to listen.
4. Click **Connect**. The status reads **Connected … Listening.** and you should hear the radio.

![The Remote Audio window with Server host, Audio UDP port 7301, a Microphone selected, the Connect button, and a 'Connected … Listening.' status](images/08-remote-audio_01.png)


## Listening

As soon as you connect, the received audio plays on your computer — the window's own note says 'RX audio always plays.' There is nothing else to switch on to listen. A short delay (latency) is normal; it is the price of sending audio across a network.


## Transmitting (Push to Talk)

To talk back, use the **Transmit** toggle in the Remote Audio window. While it is engaged, your microphone streams to the radio and the radio is keyed; the status reads **TRANSMITTING — mic streaming to the radio.** Release it to go back to receive.

> **This keys the real transmitter.** — The Transmit toggle keys the radio for real, and it honors the master **Receive-Only** switch — if Receive-Only is on at the radio, transmit is blocked. The link always releases PTT when you disconnect or close the window, so the radio is never left keyed.


## Picking the Right Audio Devices

There are two ends to get right:

- **At the server (radio end):** `--audiocapture` must be the device that actually carries the radio's **received** audio (its USB audio codec, or a soundcard wired to the radio's audio-out), and `--audioout` must be the device wired to the radio's **transmit audio input**. For most IC-7300/IC-705 USB setups these are the same USB audio device.
- **At the client (your end):** the **Microphone (for transmit)** box is simply the mic you talk into on your operating computer. Receive audio plays through your computer's normal default output.

> **The radio must be set to take USB transmit audio.** — For your voice to actually modulate the transmitter, the radio must be configured to take its transmit audio from USB (typically a USB/DATA mode with the modulation input set to USB). That is a radio-operating setting covered in the User Manual; without it you will key the transmitter but send no audio.


## Troubleshooting

- **"Connected, but I hear nothing."** Check that the server was started **with** `--audioport`, that the client's **Audio UDP port** matches it, and that `--audiocapture` at the server points at the device carrying the radio's receive audio. Confirm your computer's speaker volume and output device.
- **"Audio is choppy or badly delayed."** Network congestion or Wi-Fi is the usual cause. Use a wired connection where you can, and keep both ends on a solid link. Some latency is unavoidable over a network; real-hardware latency tuning is ongoing.
- **"Transmit does nothing / no audio goes out."** Confirm Receive-Only is **off** at the radio, that the radio is set to take **USB transmit audio** (USB/DATA mode, modulation input USB), and that `--audioout` points at the device wired to the radio's transmit input.
- **"The Pi says the audio device is busy."** On a Pi, several features (Remote Audio, CW/RTTY decode, the Band DVR, the web remote) each open the radio's single audio device, and ALSA may refuse a second opener. Run one audio feature at a time until a shared capture path is added.
- **"Connect failed."** Make sure the **Server host** is reachable and the headless server (with `--audioport`) is running. Over the internet, use a VPN rather than exposing the UDP port.

That completes remote operation. The next chapters set up the logging-program integrations — starting with Ham Radio Deluxe.


# 9. Logging to Ham Radio Deluxe (HRD)

*Let IcomRigControl read your HRD Logbook (for awards and DX alerts) and add contacts to it.*

> **In a nutshell** — Find your **Ham Radio Deluxe (HRD) Logbook** database file (a `.hrdsql` file on current HRD), then in IcomRigControl open **Settings → Ham Radio Deluxe**, paste that path into **HRD Logbook database path**, and turn the **HRD Bridge** toggle to **ON**. IcomRigControl will read your HRD log (to know which countries and bands you've worked) and add new contacts to it as a bonus. Reading works with current HRD (v6.10) and older versions alike; adding contacts needs HRD 6.9 or later.


## What the HRD Bridge Does

Ham Radio Deluxe (HRD) is a popular logging suite. The bridge connects IcomRigControl to HRD's **Logbook** database two ways:

- **Reads** your worked history — which callsigns, bands, grid squares, and US states you've logged. IcomRigControl uses this to light up the **Awards** window and to flag a DX cluster spot as a **'new one!'** (a country or band you still need).
- **Writes** each contact you make in IcomRigControl into HRD's logbook too, as a convenience so both logs stay in step.


## Your Own Log Is Always the Real Record

> **HRD is a bonus, never a dependency.** — IcomRigControl keeps its own permanent log of every contact, on your computer, no matter what. The HRD bridge is a one-way, best-effort **addition** on top of that. If HRD is closed, missing, or its database can't be opened, your contacts are still safely logged in IcomRigControl — nothing is ever lost because an external program wasn't available. This is deliberate (it mirrors emergency-communications 'always have a backup' discipline).


## Step 1 — Find Your HRD Logbook Database File

IcomRigControl needs the full path to HRD Logbook's database **file**. On current HRD (the v6.9/6.10 Logbook) this is a file ending in **`.hrdsql`** — HRD's own SQLite database. You get the path from inside Ham Radio Deluxe itself, because only you know where your logbook lives.

1. Open **HRD Logbook**.
2. Open its database configuration (**Tools → Configure → Databases**), where the logbook's active database file is shown.
3. Note the **full path to the `.hrdsql` file** it is using. A typical location is under your Documents folder, for example `C:\Users\<you>\Documents\Ham Radio Deluxe\HRD Logbook\<YourCall>.hrdsql` (it may be inside OneDrive if your Documents are synced there).
4. Copy that full path; you'll paste it into IcomRigControl next.

> **Works with current and older HRD.** — HRD's v6.9/6.10 rewrite renamed things inside the database, but IcomRigControl finds the right contacts table automatically, so the bridge reads current HRD (v6.10) as well as older versions. Adding new contacts to HRD needs HRD 6.9 or later. You just point it at the `.hrdsql` file — nothing else to configure.

> **If HRD uses a server database instead of a file.** — IcomRigControl's bridge reads a **local database file** (the `.hrdsql` SQLite file). If your HRD Logbook is instead configured to use a networked MySQL/MariaDB server, this file-path bridge does not apply — and you can simply skip HRD here and rely on IcomRigControl's own log plus ADIF export / Logbook of the World (next chapters).


## Step 2 — Turn On the Bridge in IcomRigControl

1. In IcomRigControl, open **Settings** and scroll to the **Ham Radio Deluxe** section.
2. Click into **HRD Logbook database path** and paste the full file path you copied. (The box shows an example path as a hint.)
3. Click the **HRD Bridge** toggle so it reads **HRD Bridge: ON**.
4. Scroll down and click **Save Settings**.

![The Settings window Ham Radio Deluxe section: the 'HRD Logbook database path' box filled with a real path and the toggle reading 'HRD Bridge: ON'](images/09-hrd-logbook_01.png)

> **What the toggle says.** — The toggle plainly reads **HRD Bridge: ON** or **HRD Bridge: OFF** so you always know its state at a glance.


## What You'll See Once It's Working

- Open the **Awards** window (the **LOGGING** menu → **Awards**): your DXCC-entity count, grid squares, and US states now reflect your HRD history plus this session's contacts.
- In the **DX Cluster** window, spots for a country you haven't worked are flagged with a gold ★ and counted as 'new' — drawn from your HRD log.
- New contacts you log in IcomRigControl are added into HRD's logbook as well, and the **Integrations** line in the main window says so (**K1ABC added to HRD**). Before the first one after each start, your HRD logbook is copied to **Documents\IcomRigControl\HrdBackups**.


## Troubleshooting

- **"Awards and 'new one' flags look empty."** Confirm the **HRD Logbook database path** points to the real `.hrdsql` file (not its folder), that the **HRD Bridge** toggle is **ON**, and that you clicked **Save Settings**. If HRD is open and locking the file, try again with HRD closed.
- **"It can't open the database."** Double-check the path is exact and the file exists. If your HRD uses a MySQL/MariaDB server instead of a local file, the file bridge doesn't apply (see the note above).
- **"A contact didn't appear in HRD."** The **Integrations** line in the main window says why, for example that HRD was busy with its logbook. Confirm the bridge is ON. Your contact is still safely in IcomRigControl's own log; to bring it over, use **Export ADIF** in the QSO Logger and import that file in HRD.
- **"I switched logging programs."** Just turn **HRD Bridge: OFF** and Save. IcomRigControl keeps logging to its own file as always.

The next chapter connects IcomRigControl to N1MM Logger+ and WSJT-X over the network.


# 10. Sharing Contacts with N1MM Logger+ and WSJT-X

*Two one-way UDP links: pull contacts logged elsewhere into IcomRigControl, and push your rig's frequency out.*

> **In a nutshell** — To have contacts you log in **N1MM Logger+** or **WSJT-X** also land in IcomRigControl, open **Settings → N1MM / WSJT-X Integration**, turn **N1MM Receive** to **ON**, and note the **Listen Port** (default `12070`). Then in N1MM (or WSJT-X) point its contact broadcast at this computer's address and that **same** port number. The two ports must match — that is the whole trick.


## What Connects to What

User Datagram Protocol (UDP) is a simple one-way way for programs to send small messages to each other over a network. IcomRigControl uses two independent UDP links with N1MM Logger+ and WSJT-X, and they go in opposite directions:

| Flow | Direction | Carries | IcomRigControl setting |
| --- | --- | --- | --- |
| Flow 1 (main) | N1MM / WSJT-X → IcomRigControl | Each contact you log, so it's copied into IcomRigControl | **N1MM Receive** + **Listen Port** |
| Flow 2 (optional) | IcomRigControl → N1MM / WSJT-X | Your rig's live frequency / mode / transmit state | **N1MM Send** + **Destination (IP:Port)** |

Most people only need **Flow 1** (so contacts logged in a contest program or in WSJT-X are also kept in IcomRigControl's own log). Flow 2 is optional and only useful if another program can display your rig's state.

> **Can N1MM or WSJT-X change my frequency and mode through IcomRigControl?** — **No — this UDP link cannot control IcomRigControl.** It is one-way logging and status only: Flow 1 copies logged contacts *into* IcomRigControl's log (it never retunes the radio), and Flow 2 only *broadcasts* your rig's state outward for another program to display. Nothing N1MM or WSJT-X sends here changes IcomRigControl's frequency or mode. The way those programs change bands is by controlling the **radio directly** over a CAT (computer-aided transceiver) connection — not through IcomRigControl. If you set that up so the programs share the one radio with IcomRigControl, then when WSJT-X or N1MM changes the band, the **radio** changes and IcomRigControl simply **follows along and shows the new frequency and mode** (because it reads the radio). That is IcomRigControl reflecting the radio, not being controlled by the other program. **Chapter 13, 'Running Two Programs on One Radio,' shows exactly how to set up this shared-radio arrangement so everything works together.**


## The Golden Rule: the Port Numbers Must Match

> **Both programs must use the same port number.** — A UDP link works only when the **sender** and the **listener** use the same port number and the right address. If IcomRigControl listens on `12070`, the other program must broadcast to `12070`. If the numbers differ, nothing arrives and nothing breaks visibly — it just silently does nothing. Whenever a flow 'isn't working,' check the port numbers match first.


## Flow 1 — Receive Contacts from N1MM / WSJT-X

1. In IcomRigControl, open **Settings** and scroll to **N1MM / WSJT-X Integration**.
2. Click the **N1MM Receive** toggle so it reads **N1MM Receive: ON**.
3. Look at the **Listen Port** box. The default is **`12070`**. You can leave it, or change it — just remember the number; you will enter the same one in the other program.
4. Click **Save Settings**.

![The Settings window N1MM / WSJT-X Integration section with 'N1MM Receive: ON' and the Listen Port showing 12070](images/10-n1mm-wsjtx_01.png)

IcomRigControl is now listening on that port for 'contact' messages. Next, tell N1MM or WSJT-X to send them there.


## Setting the Matching Port in N1MM Logger+

In N1MM Logger+, contact broadcasting is set under its ports configuration. The exact wording shifts between versions, but the steps are:

1. In N1MM, open the **Config** menu → **Configure Ports, Mode Control, Audio, Other…**.
2. Go to the **Broadcast Data** tab.
3. Make sure **Contacts** (sometimes labeled 'contact') is checked.
4. In the address box for broadcasts, enter **this computer's address and the matching port** — if IcomRigControl is on the same computer, that is `127.0.0.1:12070`; if it is on another computer, use that computer's IP, e.g. `192.168.1.50:12070`.
5. Click **OK**. N1MM now sends each logged contact to IcomRigControl.

> **N1MM's own default is 12060.** — N1MM Logger+ broadcasts to port `12060` by default. You have two easy choices: either set IcomRigControl's **Listen Port** to `12060` to match N1MM's default, or leave IcomRigControl on `12070` and point N1MM at `12070`. Either works — just make the two equal.


## Setting the Matching Port in WSJT-X

WSJT-X can broadcast its logged contacts in the same N1MM-style format. In WSJT-X:

1. Open **File → Settings** and go to the **Reporting** tab.
2. Find the **secondary / N1MM Logger+ broadcast** option (worded like 'Enable logged contact broadcast' or 'N1MM Logger+ Server'), and turn it on.
3. Set the **server name** to this computer's address (`127.0.0.1` if same computer, or its LAN IP) and the **port** to the **same number** as IcomRigControl's **Listen Port** (e.g. `12070`).
4. Click **OK**. Each QSO you complete in WSJT-X is now also sent to IcomRigControl.

> **WSJT-X has two UDP outputs — use the N1MM one.** — WSJT-X's main 'UDP Server' (default port 2237) speaks its own protocol, which IcomRigControl does not read. The one you want is the **N1MM-style** contact broadcast on the Reporting tab — that sends the 'contact' message IcomRigControl understands.


## Flow 2 — Send Your Rig's Frequency Out (Optional)

IcomRigControl can also broadcast its own live frequency, mode, and transmit state so another program can follow the rig. This is optional — WSJT-X, for instance, gets the radio through its own CAT link and does not need it.

1. In the same **N1MM / WSJT-X Integration** settings, enter a target in **Destination (IP:Port)** — for the same computer that is `127.0.0.1:12060` (the box hints exactly this).
2. Click the **N1MM Send** toggle so it reads **N1MM Send: ON**.
3. Click **Save Settings**. In the receiving program, point its radio-data/receive port at the same number.


## A Note on Addresses and Safety

> **Stay on 127.0.0.1 unless you mean to cross the network.** — If both programs run on the **same computer**, always use `127.0.0.1` (that means 'this computer') — it is simplest and never leaves the machine. Only use a real LAN IP like `192.168.1.50` when the two programs are deliberately on different computers on your own trusted network. IcomRigControl is built to send this traffic only to `127.0.0.1` or an address you explicitly type — never anywhere else.


## Troubleshooting

- **"Contacts logged in N1MM/WSJT-X don't show up in IcomRigControl."** The ports don't match. Confirm **N1MM Receive** is **ON**, note IcomRigControl's **Listen Port**, and make the other program broadcast to **that exact port** at the right address (`127.0.0.1` if same machine).
- **"They're on different computers and it still doesn't work."** Use the receiving computer's real LAN IP (not `127.0.0.1`) in the sender, and make sure a firewall isn't blocking that UDP port.
- **"I set N1MM to 12060 but IcomRigControl listens on 12070."** That mismatch is the problem — set them to the same number (either change IcomRigControl's Listen Port to 12060, or point N1MM at 12070).
- **"WSJT-X sends to port 2237 but nothing arrives."** 2237 is WSJT-X's own protocol, which IcomRigControl doesn't read. Use the **N1MM-style** broadcast on WSJT-X's Reporting tab instead.
- **"Will a missed UDP message lose my contact?"** No. These links are extras. Every contact is always written to IcomRigControl's own log independently; UDP sharing only copies it to or from other programs.

Next: uploading your contacts to ARRL's Logbook of the World.


# 11. Uploading to Logbook of the World (LoTW)

*Point IcomRigControl at ARRL's TQSL program so it can sign and upload your contacts.*

> **In a nutshell** — Install **TQSL** from ARRL and set up your callsign certificate and station location inside it (once). Then in IcomRigControl open **Settings → Logbook of the World**, and put the full path to the **TQSL program** in the **TQSL executable path** box. IcomRigControl then uses TQSL to sign and upload your contacts to Logbook of the World (LoTW).


## What This Does

Logbook of the World (LoTW) is ARRL's free system for confirming contacts electronically, used for awards like DXCC and Worked All States. Uploading to LoTW requires that each contact be digitally **signed** with your personal certificate. ARRL provides a free program called **TQSL** (Trusted QSL) that does the signing. IcomRigControl does not reinvent any of that — it simply **hands your contacts to TQSL**, which signs and uploads them.

> **IcomRigControl never handles your LoTW certificate itself.** — Signing and your private certificate stay entirely inside ARRL's own TQSL program, exactly as ARRL intends. IcomRigControl only tells TQSL which contacts to send. That is why you set TQSL up first, and why IcomRigControl just needs to know where the TQSL program lives.


## Step 1 — Install and Set Up TQSL (Done in TQSL, Once)

Before IcomRigControl can use it, TQSL must be installed and set up with your identity. You do this in TQSL and on the LoTW website, following ARRL's instructions:

1. Download and install **TQSL** from ARRL's LoTW site (`lotw.arrl.org`).
2. In TQSL, request a **Callsign Certificate** for your callsign and complete ARRL's verification, then load the certificate they send back.
3. In TQSL, create a **Station Location** (your grid, state, county, etc.).
4. Confirm you can sign and upload a test contact from within TQSL itself. Once TQSL works on its own, IcomRigControl can drive it.

> **This is a one-time ARRL setup.** — Getting a LoTW certificate involves ARRL verifying your identity, which can take a little time. This is ARRL's process, not IcomRigControl's — but it only has to be done once, and afterward uploading is instant.


## Step 2 — Find the TQSL Program's Path

IcomRigControl needs the full path to the TQSL **program file**. The usual locations are:

| Your computer | Typical TQSL program path |
| --- | --- |
| Windows | `C:\Program Files (x86)\TrustedQSL\tqsl.exe` |
| macOS | `/Applications/TrustedQSL/tqsl.app/Contents/MacOS/tqsl` |
| Linux | `/usr/bin/tqsl` (or wherever your package installed it) |

> **If it isn't in the usual place.** — On Windows you can confirm the path by right-clicking the TQSL Start-menu shortcut → **Open file location** → right-click the program → **Properties**, and reading the **Target**. Use the real path you find, not the example above.


## Step 3 — Tell IcomRigControl Where TQSL Is

1. In IcomRigControl, open **Settings** and scroll to **Logbook of the World**.
2. Click into the **TQSL executable path** box (its label notes 'requires TQSL already installed via ARRL').
3. Type or paste the full path to the TQSL program — for example `C:\Program Files (x86)\TrustedQSL\tqsl.exe`. The box shows this exact example as a hint.
4. Click **Save Settings**.

![The Settings window Logbook of the World section with the full TQSL executable path filled into the box](images/11-lotw-tqsl_01.png)


## How Signing and Uploading Work

Once the path is set, when you upload from IcomRigControl it writes your contacts to a standard log file, hands that file to TQSL to **sign** (producing a signed `.tq8` file), and TQSL sends it to LoTW. You can also fetch your confirmations back. All of the cryptographic signing is TQSL's doing; IcomRigControl just starts it with the right file.

> **Your own log is still the master.** — As with every integration, LoTW upload is a one-way bonus. Your contacts live in IcomRigControl's own log first; uploading to LoTW never changes or risks that local record.


## Troubleshooting

- **"Nothing happens / it can't find TQSL."** The **TQSL executable path** is wrong or TQSL isn't installed. Re-check the exact path to the program file (not its folder), and confirm TQSL opens on its own.
- **"TQSL opens but the upload is rejected."** Your TQSL setup isn't complete — the callsign certificate or station location is missing or expired. Fix it inside TQSL (sign a test contact there), then try again from IcomRigControl.
- **"My contacts aren't confirmed yet."** Confirmation depends on the other station also uploading their log to LoTW; that is outside IcomRigControl and TQSL. Fetching confirmations later will show matches as they arrive.
- **"I'm on macOS/Linux and the path looks different."** Use the real program path for your system (see the table above); the box accepts any valid path.

The next chapter sets up automatic callsign look-ups (name, grid, and more) from QRZ, HamQTH, or Callook.


# 12. Callsign Lookup (QRZ, HamQTH, Callook)

*Automatically fill in a station's name, grid, and location when you log them.*

> **In a nutshell** — In **Settings → Callsign Lookup**, pick a **Lookup Source**. **Callook** needs no account (US callsigns). **HamQTH** is free worldwide — make a free account and enter your username and password. **QRZ.com** is worldwide but needs a paid subscription. Enter the matching username/password for whichever you pick, then **Save Settings**.


## What This Does

When you enter a callsign in the logger, IcomRigControl can look it up in an online directory and fill in the operator's details for you. Specifically, a successful lookup fills the **Name** and **Grid Square** boxes in the QSO logger — so you don't have to type them by hand. You choose which online directory it uses. The lookup is purely a convenience: if it's off, unavailable, or the call isn't found, you simply type the details yourself and logging is completely unaffected.

> **Lookup is optional — and separate from logging.** — You never have to set this up. The logger works perfectly without it; lookup only saves you a little typing. It also never blocks a contact — even if a lookup fails or the service is down, you type the name and grid yourself and log the QSO exactly as normal. Nothing about your contact record depends on the lookup working.


## The Three Sources at a Glance

| Source | Cost | Coverage | Account needed? |
| --- | --- | --- | --- |
| Callook | Free | US callsigns only | No — nothing to set up |
| HamQTH | Free | Worldwide | Yes — free registration |
| QRZ.com | Paid | Worldwide | Yes — paid XML subscription |


## Callook — Free, No Account (US Only)

**Callook** (callook.info) looks up US callsigns and needs no account, no username, and no password. If you operate mostly in the US and want zero setup, choose Callook and you are done — there is nothing else to enter.


## HamQTH — Free, Worldwide

1. Go to `hamqth.com` and create a **free** account (the Settings label notes 'free, requires registration').
2. In IcomRigControl Settings, set **Lookup Source** to **HamQTH**.
3. Enter your HamQTH login in **HamQTH.com Username** and **HamQTH.com Password**.
4. Click **Save Settings**.


## QRZ.com — Paid, Worldwide

QRZ.com offers the most complete worldwide data, but automatic look-ups through its data feed require a **paid XML subscription** (the Settings label says so: 'requires paid subscription'). A free QRZ web account is not enough for this.

1. Make sure you have a QRZ.com account **with the paid XML / data subscription**.
2. In IcomRigControl Settings, set **Lookup Source** to **QRZ**.
3. Enter your QRZ login in **QRZ.com Username** and **QRZ.com Password**.
4. Click **Save Settings**.


## Choosing Your Source in Settings

1. Open **Settings** and scroll to **Callsign Lookup**.
2. Click the **Lookup Source** dropdown and choose **Callook**, **QRZ**, or **HamQTH**.
3. Fill in the username and password boxes for the source you picked (Callook needs none). Passwords show as dots.
4. Click **Save Settings**.

![The Settings window Callsign Lookup section with the Lookup Source dropdown and the QRZ/HamQTH username and (masked) password boxes](images/12-callsign-lookup_01.png)

> **Your passwords stay on your computer.** — These credentials are saved only in IcomRigControl's own settings file on your computer, which is kept out of any shared/source-controlled location. They are used solely to sign in to the lookup service you chose.


## Using It in the Logger

Once a source is set in Settings, using it during a contact takes one click:

1. Open the **QSO Logger** window and type the station's call into the **Callsign** box.
2. Click the **Lookup** button next to it.
3. Watch the small status line beside the button. On success it reads **Found via <source>** (for example 'Found via HamQTH'), and the **Name** and **Grid Square** boxes fill in automatically.
4. Check or correct the filled-in details, finish the rest of the contact, and log it as usual.

![The QSO Logger window with a callsign typed in, the 'Lookup' button beside it, the 'Found via …' status text, and the Name and Grid Square boxes filled in](images/12-callsign-lookup_02.png)

> **It only fills what's empty-or-better — and only when you ask.** — The lookup runs when you click **Lookup**, not automatically as you type, so it never surprises you or makes a web request on every keystroke. It fills the **Name** and **Grid Square** fields from the result; anything the service doesn't return is simply left as you had it.


## What the Status Line Tells You

The short status text next to the **Lookup** button always tells you exactly what happened, so you are never left guessing:

| Status message | What it means / what to do |
| --- | --- |
| **Looking up…** | The request is in progress — wait a moment. |
| **Found via <source>** | Success. The Name and Grid Square boxes have been filled from that source. |
| **Not found or lookup unavailable.** | The call wasn't in that directory, or the service couldn't be reached. Type the details yourself — logging is fine. |
| **No lookup source configured (see Settings).** | You haven't picked a Lookup Source yet. Set one in Settings → Callsign Lookup (above). |
| **Enter a callsign first.** | The Callsign box was empty. Type a call, then click Lookup. |


## Troubleshooting

- **"Lookups aren't filling anything in."** Confirm you picked the right **Lookup Source** and entered the matching username/password, then **Save Settings**. Check your internet connection. The status line beside the **Lookup** button will say which of these it is.
- **"The status says 'No lookup source configured.'"** You haven't chosen a source yet. Open **Settings → Callsign Lookup**, pick Callook, HamQTH, or QRZ, fill in any username/password, and **Save Settings**.
- **"QRZ isn't returning data."** QRZ automatic look-ups need the **paid XML subscription**, not just a free web account. Verify your subscription, and that the username/password are correct.
- **"A non-US call isn't found."** Callook is **US-only**. For worldwide look-ups, switch to HamQTH (free) or QRZ (paid).
- **"A lookup failed — did it mess up my log?"** No. Look-ups never interrupt logging; if one fails you just enter the details by hand, and the contact logs normally.

The next chapter covers running IcomRigControl alongside another program that also uses the radio.


# 13. Running Two Programs on One Radio

*Share the radio with another program (like APRS or a logger) without the two fighting over it.*

> **In a nutshell** — Two programs sharing one radio face two issues: **who transmits** and **who owns the USB serial port**. For transmit, use IcomRigControl's master **Receive-Only** switch so only the other program keys the radio. For the serial port, the easy path is IcomRigControl's **built-in Rig Server**: it holds the radio and lets other programs use it over the network (they pick 'Hamlib NET rigctl', no virtual ports needed). Only programs that can use nothing but a serial COM port need the older external splitter (on Windows, the free `com0com` + `hub4com`).


## The Two Problems to Solve

Say you want IcomRigControl running at the same time as another program — for example a VHF APRS client, a digital-mode program, or a second logger — both using the one radio. Two things can collide:

- **Transmit:** two programs must never both key the radio at once.
- **The serial port:** the radio presents a **single** USB control (serial) port, and normally only one program can open it at a time.

IcomRigControl solves the first directly. The second is solved with a small external helper, because splitting one serial port among programs is an operating-system job, not something any single radio program should pretend to own.


## Problem 1 — Who Is Allowed to Transmit

IcomRigControl has a master **Receive-Only** switch (also called TX-Inhibit) on the main dashboard. When it is on, a red banner reads **TRANSMIT INHIBITED — RECEIVE ONLY**, and **no** part of IcomRigControl can key the radio — not PTT, not a beacon, not the keyer, not the remote, not the phone. Un-keying and stopping are always allowed; only new transmissions are blocked.


## Using Receive-Only to Hand Transmit to the Other Program

1. Decide which program will do the transmitting (for example, let the APRS program transmit while IcomRigControl is your scope/monitor/logger).
2. In IcomRigControl, turn **Receive-Only** on — the red **TRANSMIT INHIBITED — RECEIVE ONLY** banner appears.
3. Now only the other program can key the radio; IcomRigControl will watch, tune, and log but never transmit, so the two can't cross-key.
4. When you want IcomRigControl to transmit again, turn Receive-Only off (and make sure the other program isn't also about to transmit).

![The dashboard with Receive-Only on: the red 'TRANSMIT INHIBITED — RECEIVE ONLY' banner across the top and the toggle that controls it](images/13-coexistence_01.png)

> **Why this is the clean solution.** — The Receive-Only switch is completely self-contained — it knows nothing about the other program. That's the point: it's a coupling-free way to guarantee IcomRigControl stays off the air, no matter what the other program is doing. The setting is remembered between sessions.


## Problem 2 — Sharing the One Serial Port

The radio's USB connection provides a single serial (CI-V) control port. By default, whichever program opens it first has it, and the second program gets an 'in use' error. There are two ways to share it, and IcomRigControl supports the easier one directly:

- **Let IcomRigControl be the shared radio (recommended).** Its built-in **Rig Server** holds the real port and serves the radio to other programs over the network — nothing to install, no virtual ports to create.
- **Split the one port with an external tool.** For a program that can talk to nothing but a serial COM port (not a network rig), a CAT-sharing layer like `com0com` + `hub4com` splits the hardware port into virtual ones.


## The Easy Way — IcomRigControl's Built-In Rig Server

IcomRigControl includes a **Rig Server** that speaks the standard **Hamlib NET rigctl** protocol. Turn it on and IcomRigControl holds the radio's real serial port itself, then lets other programs control the radio by connecting to it over the network — so WSJT-X, N1MM+, JTDX, fldigi, Log4OM, Pat (Winlink), and anything else that supports 'Hamlib NET rigctl' can all use the radio through IcomRigControl, with no virtual COM ports to set up.

1. Open the **Rig Server** window from the **REMOTE** menu.
2. Click **Start**. It listens on `127.0.0.1` (this same computer) at port **4532** by default. Turn on **Allow other computers on my network** only if the other program runs on a different PC, and use the network address it then shows.
3. In the other program, choose **'Hamlib NET rigctl'** as the radio type and enter the address **`127.0.0.1:4532`** (or the LAN address shown). For example, in WSJT-X that is Settings → Radio → Rig = 'Hamlib NET rigctl', Network Server = `127.0.0.1:4532`.
4. That program now controls the radio through IcomRigControl. Both can run at once; IcomRigControl owns the one serial port and shares it.

> **A safety bonus the splitter can't give you.** — Because every command still routes through IcomRigControl, your master **Receive-Only** switch and the **SWR guard** apply to those other programs too. With an external port splitter the other program talks straight to the radio, so those protections don't cover it. That makes the Rig Server the safer as well as the simpler choice.

> **Let the Companion Programs window set it up for you.** — The **Companion Programs** window (REMOTE menu) can detect WSJT-X, N1MM+, HRD, fldigi, Pat, and others, launch them, and — for WSJT-X — point it at the Rig Server for you with its **'Point WSJT-X at IcomRigControl'** button. It's the fastest way to wire this up.

> **When the Rig Server does NOT fit.** — A program that can use only a serial COM port and offers no network 'Hamlib NET rigctl' option can't connect to the Rig Server — notably **HRD's own rig control**, **HRD DM780**, and **fldigi's built-in CAT**. Those still need the serial-splitter method below. For DM780 there is also an experimental **HRD link** in the same window, not yet tried with DM780 (see the Rig Server chapter of the User Manual). (HRD Logbook and fldigi can often log or decode alongside IcomRigControl without touching CAT at all; it's only their rig-control that needs a serial port.)


## The Serial-Only Fallback — com0com + hub4com (Windows)

If a program can use nothing but a serial COM port (see the caveat just above), split the radio's one real port with two free tools that come together in a single download:

- **com0com** — a free, open-source virtual serial-port driver that creates linked pairs of fake COM ports (for example COM10 ↔ COM11). A program opening COM10 is really talking to whatever is on COM11.
- **hub4com** — the companion 'CI-V hub' program, **included in the same com0com download**. It opens the radio's **real** COM port once and relays that single connection out to several virtual ports, so each program gets its own port while hub4com owns the hardware.

> **Where to get these — both free.** — **com0com and hub4com** are one free, open-source (GPL) download from the official project page: `https://sourceforge.net/projects/com0com/` — com0com is the virtual-port driver, and hub4com (the splitter/hub) is included with it. IcomRigControl's **built-in Rig Server** (above) is its own version of this same idea, so prefer it whenever the other program supports 'Hamlib NET rigctl', and use com0com + hub4com only for programs that need a real serial COM port.

The general arrangement:

1. Install com0com and create one or more virtual port pairs.
2. Run **hub4com** pointed at the radio's **real** COM port (the `COM3`-type port from the USB chapter), with the virtual ports as its outputs.
3. In IcomRigControl's **Settings → Serial Port**, choose the **virtual** port hub4com assigned to it (not the real hardware port).
4. Point the other program at its **own** virtual port from hub4com.
5. Both programs now talk to the radio through hub4com, which owns the one real port.

> **Give IcomRigControl the virtual port, not the real one.** — When a CAT-sharing hub is in use, IcomRigControl must be set to the **virtual** COM port the hub provides — never the radio's real hardware port, because the hub already holds that. Point each program at its own virtual port.

> **macOS and Linux.** — The same idea exists on macOS and Linux using virtual tty pairs and a shared CAT server (for example a rig-control daemon that several clients connect to). The principle is identical: one helper owns the real port and hands each program its own virtual port.


## The IC-7300MK2's Two Ports

The **IC-7300MK2** is a special case: it presents **two** USB serial ports instead of one. That means you can give one program the first port and the other program the second port directly, with no com0com or hub needed. The original IC-7300 and the IC-705 have a single port, so they still need the sharing recipe above when two programs must share them.


## Running Three Programs at Once

A common wish is to run **IcomRigControl, Ham Radio Deluxe (HRD), and a digital/contest program (WSJT-X or N1MM) all together** on the one radio — HRD as your logbook, WSJT-X for FT8, and IcomRigControl for the scope, waterfall, and monitoring. This works, using the same method above; three programs is just more demanding than two, so there are three things to manage and one shortcut worth knowing.

> **In a nutshell (recommended three-program setup).** — On Windows: run **hub4com** to split the radio's one COM port into virtual ports; let **HRD** own the radio's CAT; set **WSJT-X** to use 'Ham Radio Deluxe' as its radio (so it rides on HRD instead of being a third CAT client); and run **IcomRigControl in Receive-Only** for the scope/waterfall and monitoring. That runs all three happily together. Even simpler where it fits: point **WSJT-X at IcomRigControl's built-in Rig Server** (REMOTE menu) instead — then WSJT-X needs no COM port and you only have HRD's serial CAT to split.


### 1. Control (CAT): split the one port

hub4com isn't limited to two outputs — it fans the radio's single real COM port out to several virtual ports, so each program can have its own. The IC-7300MK2's two native ports help but are not enough for three programs on their own; you would still use hub4com to split further. Simplest of all: point WSJT-X or N1MM at IcomRigControl's **built-in Rig Server** (REMOTE menu, 'Hamlib NET rigctl' at `127.0.0.1:4532`) — then those programs need no COM port at all, and only a serial-only program like HRD's rig control is left to split.

> **The shortcut: let WSJT-X ride on HRD.** — WSJT-X can be set (Settings → Radio → Rig) to use **'Ham Radio Deluxe'** as its radio. Then HRD owns the CAT port and WSJT-X controls the rig *through* HRD — so you have only **two** real CAT clients to split (HRD and IcomRigControl), not three. Fewer programs polling the one CI-V bus means fewer glitches. (N1MM has similar rig-interfacing options.)


### 2. Transmit: only one program keys the radio

This is the safety rule, and it matters more with three programs that can all transmit. Pick your transmitter for the session — usually WSJT-X for FT8 — and put **IcomRigControl in Receive-Only** so it watches, logs, and shows the scope but can never key up. IcomRigControl simply follows the radio as WSJT-X changes bands. Never let two programs transmit at once.


### 3. Audio: Windows shares it, the Pi usually doesn't

HRD needs no audio. WSJT-X and IcomRigControl both want the radio's USB sound device. On **Windows**, shared-mode audio lets both capture the received audio at the same time, so that is fine. On a **Raspberry Pi / Linux**, the audio device is usually exclusive (ALSA hands it to one program), so you generally cannot have WSJT-X and IcomRigControl's audio features both open there at once — run the audio-using features in one program at a time on the Pi.

> **Build up to it.** — Three programs sharing one radio is an advanced setup. Get **two** working first (say HRD + IcomRigControl), confirm it is stable, then add the third. Match the baud rate end to end (the radio, hub4com, and every program all at `115200`), and if control gets flaky, slow the programs' polling rates or use the WSJT-X-through-HRD shortcut to cut a CAT client.


## Troubleshooting

- **"The second program says the COM port is already in use."** Two programs are both trying to open the one real port. Set up a CAT-sharing hub (above) and give each program its own virtual port.
- **"With three programs, control is glitchy or times out."** Too much traffic on the one CI-V bus from several programs polling at once. Set WSJT-X to rig = 'Ham Radio Deluxe' (so it rides on HRD, one fewer CAT client), slow the poll rates, and confirm the baud rate matches end to end.
- **"Both programs tried to transmit and the radio got confused."** Use IcomRigControl's **Receive-Only** switch so only one program ever keys the radio.
- **"IcomRigControl connects through the hub but control is laggy or drops."** CI-V hubs add a little overhead and some are more robust than others; make sure only one hub owns the real port, and that the baud rates line up end to end (the radio and the hub both at `115200`).
- **"I have the MK2 — do I still need com0com?"** No — use its two native ports, one per program.

The final chapter covers general troubleshooting, where your files live, and keeping everything running.


# 14. Troubleshooting, Files, and Keeping It Running

*A quick problem-to-fix table, where your files live, how to back them up, and keeping a Pi server running.*

> **In a nutshell** — Most problems are one of three things: the radio's **CI-V menu** settings, the **port/model** picked in the app, or a **port number that doesn't match** between two programs. Your logs and recordings live under **Documents → IcomRigControl**; your settings live in a private settings folder (Windows `%APPDATA%\IcomRigControl`, Mac `~/Library/Application Support/IcomRigControl`, Linux `~/.config/IcomRigControl`). The Backup & Restore window saves both. Keep the file that holds passwords (`secrets.json`) private.


## Quick Troubleshooting Table

Find your symptom; the fix points to the chapter with the full steps.

| Symptom | Most likely fix |
| --- | --- |
| App shows 'Connection failed' on a local radio | Check the **Serial Port** and **Radio Model** in Settings, and that the radio's **CI-V Address** matches the model and **CI-V USB Baud Rate** is 115200/Auto (chapters 4–5). |
| The radio's port isn't in the list | The computer isn't seeing the radio — cable, power, or (Windows) the CP210x driver (chapter 3). |
| Frequency doesn't follow the dial | Turn **CI-V Transceive** ON on the radio (chapter 4). |
| Remote client can't connect | **Remote Port** and **Remote Auth Token** must match the server's `--tcpport` and `--token` (chapter 6). |
| Phone can't open the web page | Same Wi-Fi, server window open, exact address incl. `:8080` (chapter 7). |
| Phone 'Hold to Talk' is blocked | Turn on **Use HTTPS** and set a **token**; reopen the https:// address (chapter 7). |
| No remote audio | Server started with `--audioport`; client **Audio UDP port** matches it (chapter 8). |
| Contacts from N1MM/WSJT-X don't arrive | The **Listen Port** and the other program's broadcast port must be the same number (chapter 10). |
| Awards / 'new one' flags are empty | HRD bridge path + toggle, or the source log isn't readable (chapter 9). |
| LoTW upload does nothing | Wrong **TQSL executable path**, or TQSL isn't set up with your certificate (chapter 11). |
| Second program says 'COM port in use' | Set up CAT sharing; give each program its own virtual port (chapter 13). |
| Control drops out only when transmitting | Radio-frequency interference on the USB cable — shorter cable + a ferrite choke (chapter 3). |


## Where Your Files Live

IcomRigControl keeps your data under one folder in your **Documents**: a folder named **IcomRigControl**. Your settings are kept apart, in a private settings folder: on Windows type `%APPDATA%\IcomRigControl` into the File Explorer address bar and press Enter; on a Mac it is `~/Library/Application Support/IcomRigControl` (in Finder, choose Go → Go to Folder and type that); on Linux it is `~/.config/IcomRigControl`. It holds `settings.json` (your preferences) and `secrets.json` (your passwords and tokens). Inside the Documents folder:

| What | Where (inside Documents\IcomRigControl) |
| --- | --- |
| Your contact log | the log files IcomRigControl writes here |
| Editable contest rules | `contests.json` (+ `contests.README.txt` explaining it) |
| Band DVR recordings | `Recordings\` |
| Per-contact audio clips | `QsoAudio\` |
| Saved CW / RTTY / PSK / MT63 decoded text | `Decoded\` |
| Saved SSTV pictures | `SSTV\` |
| Voice-keyer recordings | `VoiceKeyer\` |
| Satellite orbit data (TLEs), the DXCC country file, and speech-recognition models | `tle\`, `cty.dat`, `models\` |

The table above is a representative list, not an exhaustive one — the app creates folders as you use features (for example a backup you make yourself). The safe rule is simple: **the whole `IcomRigControl` folder, plus the settings folder, is what to keep** — or let the Backup & Restore window collect both for you.

> **Your Documents may be in the cloud.** — On many Windows PCs, **Documents** is redirected into **OneDrive**, and on a Mac it may be in **iCloud Drive**. That is fine — but it means your logs and recordings may be syncing to the cloud. Your settings and passwords are not in Documents, so they stay on this computer. Older versions kept `settings.json` in Documents; this version moves it to the settings folder the first time it starts and leaves a note, `settings-moved.txt`, in its place.


## Backing Up (and the One File with Secrets)

- **The one-click way: use the built-in Backup & Restore window** (the **TOOLS & SETUP** menu → **Backup & Restore**). It writes a single ZIP file containing the categories you tick — settings, logs, reference data, decoded text, and (optionally) audio — and restores from one later. It warns you that a settings backup can include your saved passwords, so keep that ZIP private.
- **Or by hand: copy the whole `Documents\IcomRigControl` folder and the settings folder** to another drive or backup. Together they hold your log, recordings, and settings.
- **`secrets.json` contains secrets** — your QRZ/HamQTH passwords, the remote **auth token**, and the web-remote token. Treat it like a password file: don't post it, don't put it in a shared or public folder, and don't commit it to any code repository.
- **Your contact log is the master record.** Everything else (HRD, LoTW, N1MM) is a bonus copy. As long as you have this folder backed up, your log is safe even if every other program is gone.


## Keeping a Headless Pi Server Running

The headless server (chapters 6–8) runs in a terminal and stops when that terminal closes or you log out. To keep it running unattended on a Raspberry Pi, run it under something that survives your logout:

- **`screen` or `tmux`** — start the server inside a detachable terminal session, then detach; it keeps running. The simplest first step.
- **A `systemd` service** — the robust choice: it starts the server automatically at boot and restarts it if it stops. Create a small service unit that runs the same `icomrigcontrol --headless-server …` command. This is the recommended setup for a permanent remote station.

> **Give the Pi a fixed address.** — So your client and phone always find it, give the Pi a static IP or a DHCP reservation on your router. Then the **Remote Host** / web address never changes.


## Updating IcomRigControl

To update, download the newest release from the releases page and install it over the top (on Windows, run the new Setup; on macOS, replace the app; on Linux/Pi, install the new package). Your **Documents\IcomRigControl** folder — settings, log, recordings — is kept across updates, because it lives separately from the program.

```
https://github.com/KE4CON/IcomRigControl/releases
```


## Getting More Help

This guide covers installing and connecting. For how to **operate** each feature — the scope and waterfall, the logger, the keyer, CW/RTTY decode, the Band DVR, APRS, the Awards and Propagation windows, and more — see the **User Manual**, which walks through every window in detail. If something here didn't work, re-check the matching chapter's own Troubleshooting section; most issues come down to a mismatched setting between the radio, the app, and any program you're pairing with.

> **The three things to check first, always.** — 1) The radio's **CI-V** settings (address matches the model; baud 115200/Auto; Transceive ON). 2) The **port and model** picked in the app. 3) For any two programs sharing data, the **port numbers match**. The large majority of setup problems are one of these three.
