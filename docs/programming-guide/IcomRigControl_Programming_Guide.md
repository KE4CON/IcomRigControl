# IcomRigControl Programming Guide

*How and why the code works — a developer and maintainer's code book, grounded in the real source.*

*Markdown is the living source of truth; the published PDF and Word carry the build date.*


---


# 1. Orientation & Architecture

*What IcomRigControl is, the one principle that shapes every design choice, and the four layers the whole code base is built from.*

> **What this is / What it's for** — This chapter is the map for everything that follows. It explains what IcomRigControl does, the single principle that drives its design, and the four-layer architecture every later chapter slots into. Read it first; every other chapter assumes you know which layer it lives in and why.

> **In one sentence** — IcomRigControl is a cross-platform C# desktop application that controls three Icom radios over their CI-V serial protocol, and it is organized into four strictly separated layers so that the hard, testable parts (the protocol and the radio model) never depend on the screen.


## What This Program Is

IcomRigControl is a desktop application for amateur-radio operators that controls three Icom transceivers — the **IC-7300**, the **IC-7300MK2**, and the **IC-705** — over a serial control link, and layers a full operating ecosystem on top: a spectrum waterfall, a QSO (contact) log, a wide family of digital modes (CW, RTTY, the PSK family, Olivia, Contestia, MFSK, DominoEX, THOR, Throb, MT63, Feld-Hell, SSTV, and WSPR), HF APRS, satellite tracking with Doppler correction, Winlink radio email, remote operation over a network, a browser-based phone/tablet client, a data-driven mirror of the radio's own SET menu, and bridges that let other ham software and home automation use the radio. It runs on Windows, macOS, Linux, and the Raspberry Pi from one code base.

> **Jargon, in plain words** — **CI-V** (Computer Interface V) is Icom's decades-old serial control protocol — short binary messages that tell the radio to change frequency, read a meter, key the transmitter, and so on. **QSO** is ham shorthand for a two-way contact with another station. **Transceiver** means a radio that both transmits and receives; in this book, capital-T **Transceiver** also names the C# class that models one.

The program is written in **C# on .NET 10**, with an **Avalonia 12** user interface. It is a real, shipping application with a large automated test suite (over 1,600 tests at the time this guide was written). This book is not a tour of the screens — that is the User Manual's job. This book explains the code: what each part does, why it was built the way it was, and how it actually works, quoting the real source.


## The Backup-of-Record Principle

Before any architecture, one principle shapes the whole program, and you cannot understand the design choices without it. IcomRigControl's own QSO log is the **resilient backup of record** for every contact. Every QSO logged anywhere in the operator's setup must land in IcomRigControl's own persistent local log — independent of whether any external program (Ham Radio Deluxe, N1MM, the national LoTW upload service) is running, reachable, or healthy.

This is an emergency-communications (EMCOMM) discipline applied to software: always have a backup plan. In practice it dictates a hard rule you will meet again in the logging and integration chapters — **every external integration is a one-way, best-effort addition on top of the local log, never a dependency the local log needs to function, and never a gate that could cause a contact to go unrecorded if an outside program is down.**

> **Why it matters** — When you read later that a network-calling service 'must never throw back to the Transceiver's event dispatch,' or that the HRD database bridge is 'purely a bonus layer,' this is why. The local log's reliability is the product's core promise, so nothing optional is allowed to endanger it.


## The Four Layers

The code base is five projects: `IcomRigControl.CivEngine`, `IcomRigControl.RigModel`, `IcomRigControl.Services`, `IcomRigControl.UI`, and `IcomRigControl.Tests`. The first four are the four architecture layers, stacked so that each layer depends only on the ones below it. The test project sits to the side and references whatever it needs to exercise.

| Layer | Project | What lives here | May depend on |
| --- | --- | --- | --- |
| 1 | CivEngine | Raw CI-V framing, serial I/O, BCD encode/decode, and the AX.25 / APRS / AFSK packet-audio protocol. No UI, no concept of a radio model. | nothing (foundation) |
| 2 | RigModel | The Transceiver class — clean C# properties and events for frequency, mode, meters, PTT — plus the Phase 9 network layer. Consumes CivEngine only. | CivEngine |
| 3 | Services | Loggers, callsign lookup, LoTW/HRD/N1MM bridges, audio players and capture, APRS beacon, settings, schedulers. Consume RigModel only. | RigModel, CivEngine |
| 4 | UI | Avalonia views and view-models. Consume Services and RigModel. Never touches CivEngine directly. | Services, RigModel |

> **Jargon, in plain words** — **BCD** (Binary-Coded Decimal) is a way of packing decimal digits into bytes so that the hex you read matches the number — `0x14 0x07` reads as digits '14 07'. Icom uses it for frequencies and tones. **AFSK / AX.25 / APRS** are the layers of the packet-radio stack used to send position and text over audio; they get their own chapter. **PTT** (Push-To-Talk) is the signal that keys the transmitter.

The dependency arrow points one way, always downward. The UI can call a Service or read a Transceiver property; a Service can drive the Transceiver; the Transceiver speaks to CivEngine. Nothing points back up: CivEngine has never heard of the Transceiver, and the Transceiver has never heard of a window. That one-directional dependency is what makes the lower layers testable without a screen or a radio attached — and it is the subject of the next rule.


## The One Rule: Never Mix Concerns Across Layers

The layering is not a filing convention; it is enforced by discipline, and most of the project's coding rules are corollaries of it. Three concrete forms you will see repeatedly:

- **No CI-V logic in view-models.** A view-model never builds a `FE FE … FD` frame; it calls a Transceiver method. If you find raw command bytes in the UI project, that is a bug in the making.
- **No UI code in CivEngine or RigModel.** These layers raise events and expose properties; they never reach for a dispatcher to touch a control. (The Transceiver does marshal its *own* events onto the UI thread — covered in its chapter — but it does so without referencing any UI type.)
- **All serial access goes through an interface.** Every byte to or from the radio passes through `ICivTransport`, so a test can substitute a fake transport and exercise the entire stack with no hardware present. This single seam is why the test suite can be as large as it is.

> **Maintainer's rule** — When you add a feature, decide which layer it belongs to before you write a line, and put each concern in its own layer. A protocol detail belongs in CivEngine, a radio behavior in RigModel, an integration or background task in Services, and only the screen in UI. The moment two layers' concerns share a class, the test seam that keeps this project honest starts to close.


## The Three Radios

IcomRigControl deliberately supports exactly three radios, and this is a firm scope boundary, not a temporary limitation. The rationale is the project's honesty discipline: only claim support for hardware that can be properly tested. The author owns an IC-7300 and an IC-705; the IC-7300MK2 differs from the IC-7300 essentially only in its CI-V address, and its code path can be exercised on the real IC-7300 by temporarily setting that radio's own address to the MK2's.

| Radio | CI-V address | Notes |
| --- | --- | --- |
| IC-7300 | 0x94 | HF / 6 m. The primary test radio. |
| IC-7300MK2 | 0xB6 | Differs from the IC-7300 only by address over CI-V; every other change is analog/RF, invisible to the control link. |
| IC-705 | 0xA4 | HF / VHF / UHF, portable. Adds FM repeater and (out of scope here) GPS/D-STAR capability. |

The controller — the computer running IcomRigControl — uses address **0xE0** by default. All three radios share the same CI-V command and sub-command set for the features this program uses (frequency, mode, PTT, meters, scope, memory), so the abstraction cost of supporting all three is small and every supported radio is verifiable. The radio model is chosen in Settings and carried as a `RadioModel` enum value; nothing in the code hardcodes a single address.

> **Why it matters** — The 'depth on three, not breadth on many' decision explains why you will not find an IC-7610 or IC-7100 in the code, and should not add one: shipping untested CI-V for hardware the author cannot verify would mislead those owners — the opposite of this project's backup-of-record honesty. If broad multi-radio control is ever wanted, the right path is delegating to an external tool like Hamlib, not hand-coding untested per-radio CI-V.


## The Technology Stack

A maintainer should know what the pieces are and why each was chosen:

| Choice | What it is | Why |
| --- | --- | --- |
| C# / .NET 10 | The language and runtime (an LTS — long-term-support — release). | One managed code base targets Windows, macOS, Linux, and ARM64 (the Pi). Stays on .NET 10 until the next LTS; see the version-decision note in CLAUDE.md. |
| Avalonia 12 | A cross-platform .NET UI framework. | Renders the same XAML UI on every desktop platform, including the Raspberry Pi. The project stays on 12.x; known rendering quirks have documented workarounds (the UI chapter covers them). |
| CommunityToolkit.Mvvm | An MVVM helper library. | Source-generates the boilerplate for observable properties and commands, keeping view-models small. |
| xUnit | The test framework. | Runs the 1,600-plus-test suite. Platform-specific pieces are skipped on the wrong OS rather than failed (the testing chapter explains). |

Two dependencies are worth flagging now because they were chosen for cross-platform reach specifically: **Concentus**, a pure-managed Opus audio codec (no native library, so it runs on the Pi), used by remote audio; and **PdfPig**, a pure-managed PDF reader used to import ICS-205 plans. Both appear in their feature chapters. The rule for adding any package is to list it in `CLAUDE.md` first — the project keeps a single authoritative NuGet list there.


## How to Read This Book

The first fifteen chapters are ordered from the bottom of the stack upward, so each builds on the last. Chapters 2–4 are the CivEngine foundation (framing, BCD, the transport seam). Chapter 5 is the Transceiver, the heart of the RigModel layer. Chapters 6–7 cover the packet-audio and digital-mode DSP. Chapters 8–11 are the network, audio, remote-audio, and web-remote subsystems. Chapters 12–14 are the Services that make it an operating ecosystem — logging, integrations, and transmit safety. Chapter 15 is the UI layer. Chapters 16–21 then cover the larger subsystems added as the program grew, each building on those foundations: the Radio Menu's data-driven CI-V catalog (16), the rest of the sound-card digital modes (17), satellite tracking and Doppler (18), the Winlink helper-process integration (19), serving other software as a rig server and home-automation bridge (20), and station automation — scheduler, alerts, and macros (21). Chapter 22 is the testing strategy, and 23 covers build, packaging, and code signing.

Every chapter follows the same shape. It opens with a *What this is* and an *In one sentence* box, then works through its subject answering three questions in turn — **what** it does, **why** it was built this way, and **how** it works — grounding every claim in the real source with exact excerpts. Terms are defined inline in *Jargon, in plain words* boxes the first time they appear in a chapter. Each chapter closes with *Why it matters* design takeaways and a single *Maintainer's rule* — the one thing a future maintainer must not break.

> **Design takeaways** — IcomRigControl is small in surface but disciplined in structure. The backup-of-record principle decides what is allowed to fail; the four-layer architecture decides where every piece of code lives; the one-way dependency and the `ICivTransport` seam make the whole stack testable without hardware; and the three-radio scope keeps every claim honest. Hold those four ideas in mind and the rest of the book is detail.

> **Maintainer's rule** — Before writing any new code, answer two questions out loud: which layer does this belong to, and can it endanger the local log? Put it in the right layer, and make sure the answer to the second question is 'no.' Those two habits protect everything this book describes.


# 2. CI-V Framing & the Frame Builder

*How a C# method call becomes the exact string of bytes an Icom radio understands — and the one place every one of those bytes is defined.*

> **What this is / What it's for** — This chapter is the bottom of the stack: the code that turns an intent like 'set the frequency' into the precise bytes Icom's CI-V protocol requires. It covers the frame format, the single `Build()` method that assembles every frame, and `CivCommands`, the file where every command byte and address is named exactly once.

> **In one sentence** — Every message to the radio is a short byte frame of the form `FE FE <radio> <controller> <command> [sub] [data…] FD`, and one small private method — `Build()` — assembles all of them from named constants, so no feature ever writes a raw command byte by hand.


## What a CI-V Frame Looks Like

A CI-V message is a short frame of bytes with a fixed shape. It begins with two **preamble** bytes (`0xFE 0xFE`) that mark the start of a frame, then the **destination address** (the radio), then the **source address** (the controller — the PC), then a **command** byte, then an optional **sub-command** byte, then zero or more **data** bytes, and finally a single **end-of-message** byte (`0xFD`).

```
FE FE   94   E0   08   00   05   FD
│  │    │    │    │    │    │    └─ end of message (0xFD)
│  │    │    │    │    │    └────── data: memory channel 5 (BCD)
│  │    │    │    │    └─────────── sub-command (00)
│  │    │    │    └──────────────── command (08 = select memory)
│  │    │    └───────────────────── source: controller (0xE0)
│  │    └────────────────────────── destination: IC-7300 (0x94)
└──┴─────────────────────────────── preamble (0xFE 0xFE)
```

That real example is a 'select memory channel 5' frame for an IC-7300. Reply frames from the radio have the same shape with the two addresses swapped — the radio becomes the source and the controller the destination.

> **Jargon, in plain words** — A **frame** is one complete message — everything from the opening `FE FE` to the closing `FD`. A **sub-command** narrows a command: command `0x15` means 'read a meter,' and the sub-command says which meter (S-meter, power, SWR…). **BCD** packs decimal digits so the hex matches the number; channel 5 is the single byte `0x05`, channel 42 is `0x42`. BCD gets its own chapter next.


## The Build() Method

Every frame in the program is assembled by one small private method in `CivFrameBuilder`. It is deliberately the only place that knows the frame's shape:

```
private byte[] Build(byte command, byte? subCommand = null, byte[]? data = null)
{
    var frame = new List<byte>
    {
        CivCommands.Preamble,      // 0xFE
        CivCommands.Preamble,      // 0xFE
        _radioAddress,             // destination
        _controllerAddress,        // source
        command
    };
    if (subCommand.HasValue) frame.Add(subCommand.Value);
    if (data != null)        frame.AddRange(data);
    frame.Add(CivCommands.EndOfMessage);   // 0xFD
    return frame.ToArray();
}
```

Every public builder method is a one-liner over `Build()`. Setting the frequency encodes the value as BCD and hands it over as the data payload; keying the transmitter is command `0x1C` sub-command `0x00` with a single on/off data byte:

```
public byte[] SetFrequency(long frequencyHz) =>
    Build(CivCommands.SetFrequency, data: BcdCodec.EncodeFrequency(frequencyHz));

public byte[] SetPtt(bool transmit) =>
    Build(CivCommands.PttTunerStatus, CivCommands.PttRx,
          new[] { transmit ? CivCommands.PttTx : CivCommands.PttRx });
```

> **Why it's built this way** — Because the frame shape lives in exactly one method, every builder is both trivial to write and impossible to get structurally wrong — the preamble, address order, and terminator are never retyped. A builder method's whole job is to name a command and supply its data; the envelope is automatic. That is also why the builders are pure functions returning `byte[]` with no I/O: they are instantly unit-testable (feed in a value, assert the exact bytes), which the frame-builder tests do extensively.


## CivCommands: No Magic Numbers

Notice that `Build()` and the builders above never write a bare hex literal — they reference names like `CivCommands.Preamble`, `CivCommands.SetFrequency`, `CivCommands.PttTx`. `CivCommands` is a single static class that defines every protocol constant the program uses, exactly once:

```
public const byte Preamble       = 0xFE;
public const byte EndOfMessage   = 0xFD;
public const byte Pass           = 0xFB;
public const byte Fail           = 0xFA;
public const byte Addr7300       = 0x94;
public const byte Addr7300Mk2    = 0xB6;
public const byte Addr705        = 0xA4;
public const byte AddrController = 0xE0;
// … command bytes …
public const byte SetFrequency   = 0x05;
public const byte SetMode        = 0x06;
public const byte SelectMemory   = 0x08;
public const byte SplitControl   = 0x0F;
public const byte SetReadFunction = 0x16;
public const byte ToneFrequency  = 0x1B;
public const byte PttTunerStatus = 0x1C;
```

This is the project's 'no magic numbers' rule made concrete: all CI-V command bytes are named constants in `CivCommands.cs`. When a new feature needs a command, its byte is added here with a descriptive name, and the builder references that name. The payoff is readability (a frame reads as `SetReadFunction, FuncRepeaterTone` rather than `0x16, 0x42`) and a single place to check a value against the radio's reference manual.

> **Why it matters** — A protocol is a long list of numbers that each mean something precise. Centralizing them turns 'what does 0x1B do?' from a code-wide search into one glance at one file, and it makes the next discipline — verifying each byte against Icom's own reference, never guessing — tractable, because every byte to verify is in one place.


## Addresses

The builder is constructed with the radio's address and, optionally, the controller's:

```
public CivFrameBuilder(byte radioAddress, byte controllerAddress = CivCommands.AddrController)
```

The radio address is whichever of `0x94` (IC-7300), `0xB6` (IC-7300MK2), or `0xA4` (IC-705) matches the configured radio; the controller defaults to `0xE0`. Nothing downstream hardcodes an address — the chosen `RadioModel` maps to its address and the builder is constructed with it, which is what lets the same code drive any of the three radios. The MK2 is especially cheap to support precisely because it differs from the IC-7300 only in this one constructor argument.


## Reading vs. Writing

Builders come in two flavors. A **write** frame carries data the radio should act on — `SetFrequency(14_074_000)` sends a new frequency. A **read** frame carries no data and asks the radio to reply — `ReadFrequency()` is simply command `0x03` with no payload, and the radio answers with a frame carrying the current frequency in BCD. The builder's job ends at producing the request bytes; interpreting the reply is the Transceiver's job (its chapter covers the read-and-decode loop).


## Pass and Fail Replies

When the controller sends a write frame, the radio acknowledges with a one-byte status in the data position: `0xFB` means **Pass** (accepted) and `0xFA` means **Fail** (rejected). Both are named in `CivCommands` (`Pass` and `Fail`). This matters for a subtle reason you will meet in the tone-and-split write: the radio rejects certain commands in states where they do not apply (for example setting the unselected VFO while a special mode is active), replying `0xFA`. Knowing that a Fail is a normal, expected answer — not a transport error — shapes how higher layers decide what to send and when.


## Why a Builder at All

It would be possible to scatter byte-array literals through the code wherever a frame is needed. The builder exists so that does not happen. It concentrates three things that are easy to get wrong — the frame envelope, the command constants, and the data encoding — into one tested, named, hardware-agnostic place, and hands the rest of the program a vocabulary of intentions (`SetFrequency`, `SetPtt`, `ReadSMeter`) instead of a soup of hex. The next two chapters drill into the two remaining pieces: how data is encoded (BCD), and how the finished frame reaches the radio (the transport seam).

> **Design takeaways** — One frame shape, one assembly method, one constants file. The builders are pure `value → byte[]` functions, so the entire protocol surface is unit-testable with no radio attached. Reads ask and writes act; the radio answers writes with Pass (0xFB) or Fail (0xFA), and a Fail can be a legitimate 'not now,' not a fault.

> **Maintainer's rule** — Never write a raw CI-V byte outside `CivCommands`, and never assemble a frame outside `Build()`. Add the command's byte as a named constant, add a one-line builder method over `Build()`, and add a test asserting its exact bytes. If you are typing `0xFE` anywhere but `CivCommands.cs`, stop.


# 3. BCD & the "Never Guess a Value" Discipline

*How numbers are packed into CI-V bytes, and the rule that every one of those byte layouts is read from the radio's own manual — never assumed.*

> **What this is / What it's for** — CI-V carries numbers — frequencies, tones, channel numbers — as binary-coded decimal. This chapter explains that encoding through the real `BcdCodec` class, and uses it to tell the single most important discipline in the whole project: never guess a technical value; read it from the definitive source and verify it a second way.

> **In one sentence** — `BcdCodec` converts between C# numbers and the packed-decimal bytes Icom expects, and every byte layout it implements was extracted from Icom's official CI-V reference and pinned by round-trip tests — because a byte layout you assumed instead of checked is a bug you cannot see.


## What BCD Is and Why Icom Uses It

**Binary-Coded Decimal (BCD)** stores each decimal digit in four bits (a nibble), so one byte holds two digits and the hexadecimal you read matches the number you meant. The byte `0x42` in BCD is the digits '4' and '2' — decimal 42 — not decimal 66 as a plain binary byte would be. Icom chose BCD for CI-V because it maps cleanly onto the radio's digit-by-digit display and because it is unambiguous to read off a protocol trace: what you see in the bytes is what shows on the dial.

> **Jargon, in plain words** — A **nibble** is half a byte — four bits — holding one decimal digit (0–9) in BCD. **Little-endian** here means the least-significant pair of digits comes first in the byte string, so the bytes read 'backwards' compared with how you write the number. **CTCSS** (Continuous Tone-Coded Squelch System), also called a PL tone, is a sub-audible tone a radio sends to open a repeater.


## Encoding a Frequency

A frequency in hertz becomes five BCD bytes, least-significant digit pair first. The whole encoder is this loop:

```
public static byte[] EncodeFrequency(long frequencyHz)
{
    var result = new byte[5];
    long remaining = frequencyHz;
    for (int i = 0; i < 5; i++)
    {
        int lo = (int)(remaining % 10); remaining /= 10;
        int hi = (int)(remaining % 10); remaining /= 10;
        result[i] = (byte)((hi << 4) | lo);
    }
    return result;
}
```

Each pass peels off two decimal digits, packs them into a byte (high nibble = the tens of that pair, low nibble = the ones), and moves up. Worked for **7,200,000 Hz** (7.2 MHz), the result is `00 00 20 07 00`: `result[0]` holds the lowest two digits (both 0), `result[2]` holds `20`, `result[3]` holds `07`, and the rest are zero. That exact byte string appears in the Transceiver's memory tests as the frequency payload of a real read reply, which is how we know the encoder and the radio agree.


## Decoding It Back

The reverse walks the bytes low-to-high, multiplying each nibble by its place value:

```
public static long DecodeFrequency(ReadOnlySpan<byte> bcd)
{
    long freq = 0;
    long multiplier = 1;
    for (int i = 0; i < 5; i++)
    {
        freq += (bcd[i] & 0x0F) * multiplier;
        multiplier *= 10;
        freq += ((bcd[i] >> 4) & 0x0F) * multiplier;
        multiplier *= 10;
    }
    return freq;
}
```

Encode and decode are exact inverses, which is the property the tests lean on: encode a frequency, decode the bytes, assert you got the same number. When the radio sends a frequency, `DecodeFrequency` turns its reply bytes back into a `long` the Transceiver can expose as a property.


## The CTCSS Tone Format

Repeater tones use a different, smaller layout — three bytes — and it is a good illustration of why the layout cannot be guessed, because it is not the obvious one. A PL tone like 88.5 Hz does not pack as you might first assume; Icom's reference specifies: byte 0 is two fixed zero digits, byte 1 holds the 100 Hz and 10 Hz digits, and byte 2 holds the 1 Hz and 0.1 Hz digits. So 88.5 Hz is `00 08 85`, and 156.7 Hz is `00 15 67`. The encoder follows that layout exactly:

```
public static byte[] EncodeCtcssTone(double toneHz)
{
    int tenths = (int)Math.Round(toneHz * 10.0, MidpointRounding.AwayFromZero);
    if (tenths < 0) tenths = 0;
    int hundreds = (tenths / 1000) % 10; // 100 Hz digit
    int tens     = (tenths / 100) % 10;  // 10 Hz digit
    int ones     = (tenths / 10) % 10;   // 1 Hz digit
    int dtenths  = tenths % 10;          // 0.1 Hz digit
    return new byte[]
    {
        0x00,
        (byte)((hundreds << 4) | tens),
        (byte)((ones << 4) | dtenths),
    };
}
```

The tone is first turned into tenths of a hertz (88.5 → 885) so the arithmetic is integer and exact, then the four decimal digits are placed into the two live bytes in the order the manual dictates. The matching `DecodeCtcssTone` reads them back the same way.


## The Never-Guess Rule, Worked

This tone encoder is the project's never-guess discipline made visible. The standing rule, recorded in `CLAUDE.md`, is blunt: never guess or assume a technical value — calculate it, measure it, or pull it from a definitive source, then verify the result independently. A byte layout is exactly such a value.

When the tone-and-split write was added, the byte positions above were not written from memory of 'how Icom tones usually encode.' The real IC-705 CI-V reference was fetched, its command tables extracted from the PDF, and the repeater-tone format (command `1B 00`, three bytes, the digit roles above) was read straight off the page — and the commit message says so. The same pass confirmed that the radio genuinely supports what the code was about to send, so the feature could be built knowing the protocol allowed it rather than hoping.

> **Why it matters** — A wrong byte layout does not announce itself. The code compiles, the frame sends, the radio may even half-respond — and the value is silently wrong. The only defense is to treat every coordinate, pinout, command byte, and encoding as something you read from the source and then check a second way, not something you pattern-match from experience. `CLAUDE.md` records a sister project where an assumed-instead-of-read coordinate formula drew wires that looked connected but were not, and passed an automated check that had a blind spot for exactly that error. Same failure mode, different domain.


## The Same Rule, a Fresh Value: Band Edges

The discipline is not only about CI-V bytes. When the dashboard gained one-click band buttons and a radio-aware band list, the band edges behind them were treated as exactly the kind of value that must come from a source, not from memory. `BandPlan` (in the RigModel layer) lists each amateur band with its real low and high edges and a sensible center, following the US (ARRL) allocations — and where a band is channelized rather than continuous, the center is a real usable channel rather than a naive midpoint: 60 m tunes to its middle channel, 5.3570 MHz, not the arithmetic middle of the sub-band.

`BandPlan` is also where radio capability lives: the IC-7300 and IC-7300MK2 expose HF through 6 m, while the IC-705 additionally exposes 2 m and 70 cm, and each model advertises its full tuning coverage. That coverage is what makes the companion `FrequencyEntry` parser safe — it is forgiving about units (a number with a decimal point means megahertz; a bare integer is tried as hertz, then kilohertz, then megahertz) but it only accepts a reading that lands inside the selected radio's coverage, so a VHF frequency typed on an HF-only radio is rejected rather than tuned to a wrong interpretation. Both are pure, fully unit-tested helpers, so the band table and the parser are pinned by tests the same way the BCD encoders are.


## Testing Both Directions

Because the encoders are pure functions, the tests nail them down cheaply and completely. For tones, a theory asserts the exact bytes for a spread of known values, and a second theory round-trips them:

```
[Theory]
[InlineData(88.5, 0x00, 0x08, 0x85)]
[InlineData(100.0, 0x00, 0x10, 0x00)]
[InlineData(156.7, 0x00, 0x15, 0x67)]
[InlineData(67.0, 0x00, 0x06, 0x70)]
[InlineData(254.1, 0x00, 0x25, 0x41)]
public void EncodeCtcssTone_MatchesIcomBcd(double hz, byte b0, byte b1, byte b2)
{
    var bytes = BcdCodec.EncodeCtcssTone(hz);
    Assert.Equal(new byte[] { b0, b1, b2 }, bytes);
}
```

The exact-bytes theory is the one that catches a layout mistake, because its expected values are the ones copied from Icom's reference; the round-trip theory catches an asymmetry between encode and decode. Together they turn 'I believe this is the right format' into 'this is the format, and here is the check.' That is the whole discipline in miniature: a value read from the source, then verified a second, independent way.

> **Design takeaways** — BCD keeps the bytes legible — hex matches digits. Frequencies are five bytes least-significant-first; CTCSS tones are three bytes in a fixed digit order that must be read from the manual, not guessed. Encoders are pure functions, so both directions are pinned by tiny tests, and the exact-bytes tests double as a record of the verified layout.

> **Maintainer's rule** — Before you write any byte layout into `BcdCodec` — or any command byte, coordinate, or protocol constant anywhere — extract it from the definitive source (the radio's CI-V reference, a datasheet, the real file), then add an exact-value test whose expected bytes come from that source. 'It looked right' and 'the build passed' are not verification. 'Checked against the manual, and here is the test' is.


# 4. The Transport Seam

*The one small interface that stands between the whole program and the physical radio — and is the reason the entire stack can be tested with no hardware attached.*

> **What this is / What it's for** — Every byte to or from the radio passes through one tiny interface, `ICivTransport`. This chapter explains that interface, the four things that implement it (real serial, network, demo, and test fake), and the two details of the real serial version that matter most: how it serializes concurrent writers and how it delivers received bytes.

> **In one sentence** — `ICivTransport` abstracts 'the connection to the radio' down to open, close, write, and a data-received event, so nothing above it depends on `System.IO.Ports` — and a fake transport can stand in for the radio in every test.


## What the Transport Is

The frame builder from Chapter 2 produces `byte[]` frames but never sends them anywhere — it has no I/O. Something has to actually carry those bytes down a wire to the radio and carry the radio's reply back. That something is the **transport**. It is the single point of contact between the program and the physical world, and it is deliberately tiny: four methods and one event.

> **Jargon, in plain words** — A **transport** is the layer that moves bytes over a physical or network link, without understanding what they mean. A **seam** (a testing term) is a place where you can substitute one implementation for another without changing the code around it. `ICivTransport` is both: the transport, and the seam the tests exploit.


## The Interface

The whole contract lives in `IcomRigControl.CivEngine/ICivTransport.cs`:

```
public interface ICivTransport : IAsyncDisposable
{
    bool IsOpen { get; }

    event EventHandler<byte[]>? DataReceived;

    Task OpenAsync(CancellationToken ct = default);
    Task CloseAsync();
    Task WriteAsync(byte[] data, CancellationToken ct = default);
}
```

That is the entire surface. You open the connection, you write frames to it, you subscribe to `DataReceived` to get bytes back, and you close (or dispose) it when done. Notice what is absent: there is no 'read a frame' method, no notion of a command or a reply, nothing about CI-V at all. The transport moves raw bytes; understanding them is the layer above's job. The interface's own XML summary states the purpose plainly — it exists 'so CivEngine and RigModel never depend on `System.IO.Ports` directly' and is 'what allows unit testing without real hardware attached.'


## Why It Is an Interface

A radio connection could have been a concrete class that opens a serial port directly. Making it an interface buys two things the project depends on heavily. First, **independence from the physical layer**: the radio might be reached over USB serial today and over a TCP network link tomorrow (Phase 9's remote mode), and neither CivEngine nor the Transceiver needs to know which — they hold an `ICivTransport` and call `WriteAsync`. Second, and more important, **testability**: because the seam is an interface, a test supplies a fake transport that records what was written and plays back canned replies, and the entire stack above — frame building, the Transceiver's read loop, the Services — runs exactly as it would against a real radio, at full speed, with nothing plugged in.

> **Why it matters** — This one seam is why the project can carry hundreds of tests. Every test of the Transceiver, the loggers, the APRS beacon, and the network relay runs against a fake transport. Without the interface, testing any of that would require a radio on the bench and a human watching it. The seam converts 'manually verify on hardware' into 'assert the exact bytes in a unit test.'


## The Four Implementations

Four classes implement `ICivTransport`, each for a different context:

| Implementation | Project | Role |
| --- | --- | --- |
| SerialCivTransport | CivEngine | The real thing: a USB/serial CI-V connection via System.IO.Ports. |
| TcpCivTransport | RigModel | The Phase 9 network client — the radio reached over a TCP link instead of a local cable (its own chapter covers the protocol). |
| DemoCivTransport | UI/Demo | A canned-data stand-in used to demonstrate and screenshot the app with no radio. |
| FakeCivTransport | Tests | The test double: records written frames and lets a test inject incoming bytes. |

That the network client is just another transport is the quiet payoff of the design: remote operation did not require reworking the command layer, only a new implementation of this one interface. Everything above `ICivTransport` is identical whether the radio is on the desk or across the internet.


## The Serial Transport

`SerialCivTransport` wraps `System.IO.Ports.SerialPort`. Opening configures the port to CI-V's defaults and starts a background read loop:

```
_port = new SerialPort(_portName, _baudRate)
{
    DataBits = 8,
    Parity = Parity.None,
    StopBits = StopBits.One,
    Handshake = Handshake.None,
    ReadTimeout = 500,
    WriteTimeout = 500
};
_port.Open();

_readCts = new CancellationTokenSource();
_readTask = Task.Run(() => ReadLoopAsync(_readCts.Token), CancellationToken.None);
```

The default baud rate is 115200, and the framing is 8-N-1 (eight data bits, no parity, one stop bit) with no hardware handshake — the Icom CI-V defaults. The background `ReadLoopAsync` runs for the life of the connection, reading bytes as they arrive and raising them to subscribers; `CloseAsync` cancels that loop, closes and disposes the port, and tears down the cancellation source cleanly.


## The Write Gate

One detail in `SerialCivTransport` is worth its own section because it is a real concurrency hazard, caught and commented in the code. Several parts of the program write to the radio independently and asynchronously — the meter poll loop, the spectrum-scope sweep loop, and user commands from the UI all call `WriteAsync` on their own schedules. `SerialPort.Write` is not safe for concurrent callers, so two frames written at once would interleave their bytes into a corrupt CI-V frame. A semaphore serializes them:

```
// SerialPort.Write is not safe for concurrent writers. The meter poll loop,
// the scope sweep loop, and UI commands all write independently, so their
// frames must be serialized or the bytes interleave into corrupt CI-V frames.
private readonly SemaphoreSlim _writeGate = new(1, 1);

public async Task WriteAsync(byte[] data, CancellationToken ct = default)
{
    if (_port is not { IsOpen: true })
        throw new InvalidOperationException("Transport is not open.");

    await _writeGate.WaitAsync(ct);
    try
    {
        _port.Write(data, 0, data.Length);
    }
    finally
    {
        _writeGate.Release();
    }
}
```

The `SemaphoreSlim(1, 1)` admits exactly one writer at a time; everyone else awaits their turn. The `try/finally` guarantees the gate is released even if the write throws, so one failed write can never deadlock every future one. This is the sort of bug that is invisible until the radio is busy — meters polling while the scope sweeps while the operator tunes — and then produces mysterious, intermittent corruption. Naming it in a comment at the gate keeps the next maintainer from 'simplifying' the semaphore away.

> **Jargon, in plain words** — A **semaphore** is a gate that admits a fixed number of users at once; `(1, 1)` means one — a mutual-exclusion lock, held across an `await`. Serializing means the writes happen one after another, never overlapping, so each CI-V frame reaches the port whole.


## The Receive Model

The transport does not return replies from `WriteAsync`; instead it pushes received bytes to anyone listening on `DataReceived`. This event-based model fits CI-V's reality: the radio also sends unsolicited frames (it echoes commands on the shared bus, and it streams scope waveform data continuously), so a request/response return value would not capture everything that arrives. The Transceiver subscribes to `DataReceived`, accumulates bytes, splits them into complete `FE FE … FD` frames, and dispatches each — which is the subject of the next chapter.

> **Design takeaways** — The transport is a four-method interface that moves raw bytes and nothing more. Keeping it that small is what lets serial, network, demo, and fake all satisfy it, and lets every layer above be tested against the fake. The serial implementation adds exactly two responsibilities of its own — a write gate so independent writers cannot corrupt a frame, and a background read loop that raises bytes as an event.

> **Maintainer's rule** — Never let a layer above reach around the transport to touch `System.IO.Ports`, a socket, or any real device directly, and never add protocol meaning to the transport — it moves bytes, it does not know what they are. Keep `ICivTransport` tiny; every method you add is a method all four implementations (including the test fake) must honor, and the test fake is the whole point.


# 5. Reading the Radio: the Transceiver

*The one class the rest of the program talks to — turning CI-V frames into clean C# properties and events, polling the meters, and guaranteeing it will never key a radio it has been told to keep quiet.*

> **What this is / What it's for** — `Transceiver` is the top of the RigModel layer and the single class Services and the UI are allowed to talk to. This chapter shows how it presents the radio as ordinary C# — properties like `FrequencyHz` and events like `MeterUpdated` — while underneath it builds frames, polls meters on a background loop, correlates replies to requests over an event-based transport, and enforces the central 'won't transmit' guarantee.

> **In one sentence** — The Transceiver is the façade over CI-V: it owns the transport, the frame builder, and the frame parser, and it converts 'the radio' into properties you read, methods you call, and events you subscribe to — with a hard guard that refuses to key the radio whenever transmit is inhibited.


## The Facade

Everything below the Transceiver — frames, BCD, the transport — exists to serve this class, and everything above it (Services, UI) goes through it. Its own summary says so: 'This is the only class that Services and UI should ever talk to directly.' It owns the three CivEngine pieces and wires itself to the transport's receive event in its constructor:

```
public Transceiver(ICivTransport transport, RadioModel model)
{
    _transport = transport;
    _radioAddress = model switch
    {
        RadioModel.IC7300MK2 => CivCommands.Addr7300Mk2,
        RadioModel.IC705 => CivCommands.Addr705,
        _ => CivCommands.Addr7300
    };
    _builder = new CivFrameBuilder(_radioAddress);
    _parser = new CivFrameParser();

    _transport.DataReceived += OnDataReceived;
}
```

This is the exact place the three-radio design pays off: the `RadioModel` enum maps to one of the three CI-V addresses, that address configures the builder, and nothing else in the class — or anywhere above it — mentions a specific radio again. Swap the enum value and the same code drives a different radio.

> **Jargon, in plain words** — A **facade** is a single simple class that hides a more complicated subsystem behind it. A **property** is a value you read or set as if it were a field (`tx.FrequencyHz`). An **event** is something a class raises that others subscribe to, so they are notified when it happens (`tx.MeterUpdated += …`).


## Properties and Events

The radio's state is exposed as properties with private setters — readable by anyone, writable only from inside the Transceiver, which keeps them a faithful mirror of the radio rather than something a caller can desync. Change notifications go out as events. The main ones:

| Reads as a property | Announces via an event |
| --- | --- |
| FrequencyHz, Mode, PttActive | FrequencyChanged, ModeChanged, PttChanged |
| SMeterDbm / SMeterS, RfPowerPercent, SwrRatio, AlcLevel, SupplyVoltage, CurrentDraw | MeterUpdated (a single MeterSnapshot carrying all meters at once) |
| IsScopeRunning, CurrentSpanHz, LastWaveform | WaveformUpdated (the latest decoded sweep) |
| IsConnected, TransmitInhibited | — (polled / set directly) |

A consumer can either read a property on demand (the headless web server polls `FrequencyHz`) or subscribe to an event and react (the dashboard redraws meters on every `MeterUpdated`). Bundling all meters into one `MeterSnapshot` per poll, rather than firing six separate events, gives subscribers a single coherent picture of the radio at one instant.


## Writing: the Optimistic Update

A write method follows one shape: build the frame, send it, update the mirrored property, raise the change event. Setting the frequency is the template:

```
public async Task SetFrequencyAsync(long hz, CancellationToken ct = default)
{
    var frame = _builder.SetFrequency(hz);
    await _transport.WriteAsync(frame, ct);
    FrequencyHz = hz;
    FrequencyChanged?.Invoke(this, hz);
}
```

This is an *optimistic* update: the property is set to the value just sent, on the assumption the radio accepted it, rather than waiting to read it back. That keeps the UI instant and the code simple. If the radio's own front panel changes the frequency instead, the periodic `RefreshFrequencyAndModeAsync` read brings the property back in line — so the optimistic value is a prediction that a later read confirms or corrects, never a permanent source of truth.


## The Transmit-Inhibit Guard

The most safety-critical property is `TransmitInhibited`. When it is true, the Transceiver refuses to key the radio through any path — PTT, the CW keyer, voice memory, and therefore the APRS beacon and remote-audio transmit, which all key through these methods. Un-keying and stop commands are always allowed. The guard is a single early return at the top of every keying method:

```
public async Task SetPttAsync(bool transmit, CancellationToken ct = default)
{
    // Receive-only guard: refuse to KEY (always allow un-key, for safety).
    if (transmit && TransmitInhibited) return;

    var frame = _builder.SetPtt(transmit);
    await _transport.WriteAsync(frame, ct);
    PttActive = transmit;
    PttChanged?.Invoke(this, transmit);
}
```

`SendCwMessageAsync` and `SendVoiceMemoryAsync` carry the same `if (TransmitInhibited) return;` guard; the stop/abort and un-key paths deliberately do not, so the radio can always be silenced. Because every transmit path in the whole program is ultimately one of these Transceiver methods, this one property is a provable, central 'this program will not transmit' guarantee — the mechanism that lets IcomRigControl share a radio with another program (such as APRS-Command) by cleanly handing over who owns the air.

> **Why it matters** — Transmit safety cannot be spread across the UI and every feature that keys the radio — each of those would be a place to forget the check. Routing all keying through the Transceiver and guarding it there makes the guarantee auditable: to prove the program can be silenced, you inspect these few methods, not the whole code base. Any new transmit feature MUST key through a guarded Transceiver method, never build its own PTT frame.


## Reading: Correlating a Reply to a Request

Reading is harder than writing because the transport is event-based: replies arrive later, on the receive event, not as a return value from the read. To offer a clean `await`-able read, the Transceiver parks a `TaskCompletionSource` for the reply it expects, sends the read, and waits with a timeout:

```
_pendingFreqResponse = new TaskCompletionSource<long>();
await _transport.WriteAsync(_builder.ReadFrequency(), ct);
var (freqOk, capturedFreq) = await WaitWithTimeout(_pendingFreqResponse.Task, 500, ct);
_pendingFreqResponse = null;

if (!freqOk)
{
    return null;   // no reply in 500 ms -> treat the channel as empty
}
```

When the matching reply frame arrives, the receive path calls `_pendingFreqResponse?.TrySetResult(...)`, completing the awaited task. `WaitWithTimeout` races the reply against a `Task.Delay`, so a channel that never answers yields `null` after 500 ms rather than hanging. This is how `ReadMemoryChannelAsync` decides an empty memory channel from a programmed one — silence is the answer — and how `ReadAllMemoriesAsync` walks channels 1–99, keeping only those that respond.

> **Jargon, in plain words** — A **TaskCompletionSource** is a promise you hold one end of: code can `await` its `.Task`, and some other code completes it later with `TrySetResult`. It is the standard way to turn an event-driven callback ('a reply arrived') into something you can `await` in a straight line.


## The Polling Loop and Resilience

Meters are not pushed by the radio; they must be asked for. `StartPolling(interval)` launches a background loop that, each tick, requests all six meters and raises one `MeterSnapshot`:

```
private async Task PollOnceAsync(CancellationToken ct)
{
    await _transport.WriteAsync(_builder.ReadSMeter(), ct);
    await _transport.WriteAsync(_builder.ReadPower(), ct);
    await _transport.WriteAsync(_builder.ReadSwr(), ct);
    await _transport.WriteAsync(_builder.ReadAlc(), ct);
    await _transport.WriteAsync(_builder.ReadVoltage(), ct);
    await _transport.WriteAsync(_builder.ReadCurrent(), ct);
    // … build MeterSnapshot from the latest decoded values, then:
    MeterUpdated?.Invoke(this, snapshot);
}
```

The loop that drives it is deliberately unkillable by a transient fault. A failed poll — a momentary USB hiccup, a malformed reply — is swallowed so the loop keeps running:

```
catch (OperationCanceledException)
{
    break;
}
catch
{
    // Swallow transient poll errors (per CLAUDE.md: log, don't crash the loop).
}
```

This is the backup-of-record principle from Chapter 1 reaching into the meter loop: a service polling the radio must never throw back in a way that kills reception. Only cancellation breaks the loop; everything else is tolerated and retried on the next tick. The spectrum-scope loop (`ScopeLoopAsync`) follows the identical pattern.


## Receiving: ApplyFrame and the Echo Bug

Incoming bytes flow from the transport's `DataReceived` event into `OnDataReceived`, which feeds them to the parser to split into complete frames, then hands each to `ApplyFrame`. `ApplyFrame` is a switch on the command byte that decodes the payload, updates the right property, raises the right event, and completes any pending read. Two defensive details in it earned their comments the hard way.

First, **echo suppression**. On the IC-7300's CI-V bus — including over USB — every byte the controller sends is echoed back. An echoed request (say, our own `ReadFrequency`) comes back carrying the controller's address in its From field and no data. Acting on it is wrong, and for an echoed `ReadFrequency` it was once fatal:

```
// Genuine radio replies always come From the radio.
if (frame.From == CivCommands.AddrController)
    return;
```

The comment records the incident: an echoed `ReadFrequency` with empty data used to crash `BcdCodec.DecodeFrequency` with an index-out-of-range that escaped the read loop and killed all further reception. Second, and belt-and-suspenders to the same end, the frequency case guards the payload length before decoding (`if (frame.Data.Length >= 5)`), and the mode and PTT cases check for a non-empty payload, so a short or malformed reply can never crash the receive path.

> **Why it matters** — A crash on the receive thread does not just drop one reply — it kills the loop that receives everything, silently, and the radio appears to go dead. The two guards here encode a rule the whole receive path lives by: a frame from the wire is untrusted input; validate its origin and its length before you act on it, because the cost of not doing so is total, quiet loss of reception.


## Threading

The polling and scope loops run on background threads (`Task.Run`), and the receive path runs on the transport's read thread. The Transceiver therefore raises its events on whatever background thread did the work, and — importantly — it never references any UI type to do so. That is the layer rule in Chapter 1 made physical: RigModel cannot reach for a dispatcher because it does not depend on the UI framework. Marshaling an event onto the UI thread before touching a control is the view-model's job, covered in the UI chapter. Keeping that concern out of the Transceiver is exactly what lets the class be tested with no UI present.


## Clean Shutdown

`DisposeAsync` stops the loops, then *awaits* them so shutdown does not leave fire-and-forget tasks running against a transport that is about to be disposed, unsubscribes from the receive event, and disposes the transport. A cancellation exception while awaiting the stopped loops is expected and swallowed. The result is a radio model that starts cleanly, tolerates faults while running, and tears down without leaks.

> **Design takeaways** — The Transceiver is the façade: the one class above CivEngine that Services and UI use. Writes are optimistic and event-announced; reads are correlated to requests with a TaskCompletionSource and a timeout; meters come from a resilient background poll that only cancellation can stop; incoming frames are validated for origin and length before use. All keying funnels through guarded methods so `TransmitInhibited` is a provable silence guarantee, and no UI type is ever referenced, so the whole class tests against a fake transport.

> **Maintainer's rule** — Every new transmit path keys through a guarded Transceiver method — never build a PTT or keyer frame elsewhere. Every background loop catches its own transient errors and breaks only on cancellation. Every handler of a frame from the wire checks the frame's origin and payload length before acting. Break any of these and you lose, respectively, the transmit guarantee, the meter loop, or the entire receive path.


# 6. The AFSK / AX.25 / APRS Pipeline

*How a position report becomes a string of audio tones the radio transmits — and how the same chain run backwards turns received audio into a decoded packet, proven by a round-trip test with no radio in sight.*

> **What this is / What it's for** — Neither the IC-7300 nor the MK2 has a built-in packet modem, so IcomRigControl builds APRS entirely in software: it turns a packet into audio tones to transmit, and turns received audio back into a packet. This chapter walks the full stack in both directions, and shows the single test that proves the whole thing works without a radio: modulate a packet to audio, demodulate it back, and assert you got the same packet.

> **In one sentence** — APRS is a stack — APRS text inside an AX.25 frame, protected by a checksum, wrapped in HDLC flags, bit-stuffed, NRZI-encoded, and finally turned into mark/space audio tones — and IcomRigControl implements every layer in CivEngine, with a modulate→demodulate round-trip test as the proof.


## The Layered Stack

APRS does not ride on the radio directly; it rides on a stack of protocols, each wrapping the one above. From the top down:

| Layer | What it is | Class |
| --- | --- | --- |
| APRS | The application text — a position, a message, a status. | AprsParser / AprsPositionFormatter |
| AX.25 | A UI (Unnumbered Information) frame with addresses, control, and PID. | Ax25FrameBuilder / Ax25Decoder |
| FCS | A 2-byte checksum appended to the frame. | Ax25Fcs |
| HDLC | Frame boundaries (flags), plus bit-stuffing. | in AfskModulator / HdlcDeframer |
| AFSK | The physical layer: bits become mark/space audio tones. | AfskModulator / AfskDemodulator |

Transmitting walks the stack top to bottom; receiving walks it bottom to top. The two directions are deliberate mirrors — every class on the send side has a counterpart on the receive side — which is what makes the round-trip test at the end of this chapter possible.

> **Jargon, in plain words** — **APRS** (Automatic Packet Reporting System) sends short position/message bursts over the air. **AX.25** is amateur radio's packet-link protocol. **AFSK** (Audio Frequency-Shift Keying) sends bits as two audio tones — a 'mark' tone and a 'space' tone. **HDLC** framing marks where a packet starts and ends with a flag byte (`01111110`). **NRZI** encodes bits as 'change the tone' / 'keep the tone' rather than as the tones themselves.


## The AFSK Profile (and the HF Tone Choice)

An `AfskProfile` is just the two tone frequencies and the baud rate. Two are defined, and the choice of HF tones is a researched decision, not a textbook default:

```
public static readonly AfskProfile Vhf1200Baud =
    new(MarkFrequencyHz: 1200, SpaceFrequencyHz: 2200, BaudRate: 1200);
public static readonly AfskProfile Hf300Baud =
    new(MarkFrequencyHz: 1800, SpaceFrequencyHz: 1600, BaudRate: 300);
```

The HF profile uses 1600/1800 Hz at 300 baud — the tones real HF APRS software (such as DireWolf) actually uses — not the historical, literal Bell 103 telephone-modem frequencies. The class comment records why: true Bell 103 tones would not be decodable by the real HF APRS stations listening on the air. This is the never-guess discipline again, applied to a physical-layer constant: the value was chosen to match what is on the air, confirmed against real software, not copied from a standard that no longer describes practice. (The `Vhf1200Baud` profile exists but is not used in v1 — IcomRigControl's APRS is HF-only by design; VHF/UHF APRS is handled by the companion program APRS-Command.)


## Building the AX.25 Frame

`Ax25FrameBuilder` assembles a UI frame: a destination address, a source address, a control byte (`0x03` = UI), a PID byte (`0xF0` = no layer-3 protocol), and the raw APRS info bytes. The fiddly part is address encoding, which follows AX.25's exact bit layout:

```
// callsign: 6 chars, uppercased, each byte left-shifted 1 bit
for (int i = 0; i < 6; i++)
    result[i] = (byte)(padded[i] << 1);

// SSID byte: C/R bit, two reserved 1s, the SSID, and the
// HDLC address-extension bit (set only on the last address).
byte ssidByte = (byte)(0b1110_0000 | (ssid << 1));
if (isLastAddress) ssidByte |= 0x01;
```

Each callsign character is shifted left one bit because AX.25 reserves the low bit of every address byte for the address-extension flag, which is 1 only on the final address in the chain — that trailing 1 is how a receiver knows the address fields have ended and the control byte begins. Getting the shift or the extension bit wrong produces a frame no decoder will accept, so these bytes are pinned by tests (the APRS 1.0.1 spec's worked example `!4903.50N/07201.75W-` is matched exactly in the position-formatter tests).


## The Frame Check Sequence

Before the frame goes on the air it gets a 2-byte checksum — the Frame Check Sequence — so a receiver can reject anything corrupted in transit. AX.25 uses CRC-16/X-25, and the implementation is small enough to read whole:

```
public static ushort Compute(ReadOnlySpan<byte> data)
{
    ushort crc = 0xFFFF;
    foreach (byte b in data)
    {
        crc ^= b;
        for (int i = 0; i < 8; i++)
            crc = (ushort)((crc & 1) != 0 ? (crc >> 1) ^ 0x8408 : crc >> 1);
    }
    return (ushort)(crc ^ 0xFFFF);
}
```

The polynomial `0x8408` is the reflected form of the X.25 standard's `0x1021`; the CRC starts at `0xFFFF` and is XOR-ed with `0xFFFF` at the end. On air the two FCS bytes go low byte first, inside the HDLC flags. On receive, `Ax25Fcs.Check` recomputes the CRC over everything but the last two bytes and compares — the gate that keeps noise and corruption out of the decoded stream.


## Modulating: Stuff, NRZI, Tones

`AfskModulator` turns frame bytes into audio in three steps. First, **bit-stuffing** inserts a 0 after any five consecutive 1 bits, so the data can never accidentally contain the flag pattern (six 1s) that marks frame boundaries:

```
foreach (bool bit in bits)
{
    result.Add(bit);
    if (bit)
    {
        consecutiveOnes++;
        if (consecutiveOnes == 5)
        {
            result.Add(false); // stuffed bit
            consecutiveOnes = 0;
        }
    }
    else consecutiveOnes = 0;
}
```

Second, **NRZI encoding** turns the bit stream into a level sequence: a 1 keeps the current level, a 0 flips it. Third, each resulting level becomes one bit-period of the mark or space tone. The receive side must undo these in reverse, which is exactly what it does.


## Demodulating: Goertzel per Bit

`AfskDemodulator` is the mirror. For each bit period it measures how much energy sits at the mark tone versus the space tone using the **Goertzel algorithm** — an efficient way to compute the strength of one specific frequency in a block of samples — and picks the stronger:

```
double mark  = Goertzel(audio, s, samplesPerBit, profile.MarkFrequencyHz,  sampleRateHz);
double space = Goertzel(audio, s, samplesPerBit, profile.SpaceFrequencyHz, sampleRateHz);
levels[i] = mark >= space; // true = mark tone
```

That recovers the level sequence; NRZI decoding then turns it back into bits (a level equal to the previous one is a 1, a changed level is a 0, starting from the modulator's known initial level). The demodulator slices bit periods from a fixed start sample — exact for the round-trip test and clean signals — and the comment is honest that off-air timing drift would want transition-tracking bit sync, which `AprsReceiver` approximates by sweeping the start phase across a bit period until a packet locks.

> **Jargon, in plain words** — The **Goertzel algorithm** answers 'how strong is this one frequency in this chunk of audio?' far more cheaply than a full Fourier transform — ideal when you only care about two tones. **Bit-sync** is finding where each bit actually begins in a stream whose start you do not know; sweeping the start phase is the brute-force way to find it.


## Deframing: Flags, Destuff, FCS

`HdlcDeframer` turns the recovered bit stream into validated frames. It finds the HDLC flag pattern (`01111110`), takes the bits between two flags, removes the stuffed 0s, packs them into bytes least-significant-bit first, and keeps only frames whose FCS checks out — returning each frame with its two FCS bytes stripped:

```
var bytes = BitsToBytes(Destuff(region));
if (bytes.Length >= 3 && Ax25Fcs.Check(bytes))
    frames.Add(bytes[..^2]); // strip the 2 FCS bytes
```

Because bit-stuffing guarantees the flag pattern can never occur inside data, every flag match is a real frame boundary, so scanning for flags is a safe way to segment the stream. From here `Ax25Decoder` reads the address chain and info field, and `AprsParser` interprets the info — an uncompressed position (latitude, longitude, symbol, comment), a text message, or a status.


## The Round-Trip Test

The whole stack is mirror-symmetric for one reason: it lets a single test prove the entire pipeline with no hardware. The test modulates a known packet all the way down to audio samples, feeds those samples straight back into the demodulator and deframer, and asserts the decoded packet equals the original — at both 44.1 kHz and 48 kHz sample rates. If any layer's encode and decode disagree by even a bit, the round-trip fails.

> **Why it matters** — A packet-audio stack is impossible to eyeball: the bytes are stuffed, NRZI-ed, and smeared into tones. The round-trip test replaces 'transmit it and hope a distant station decodes it' with a deterministic, offline assertion. It is the same philosophy as the BCD exact-bytes test in Chapter 3 — make the thing you cannot see by eye into a thing a test can check — scaled up to an entire signal chain.


## The Missing-FCS Bug

The FCS and HDLC flags are not optional decoration, and the project learned this concretely. An earlier version of the transmit beacon built an AX.25 frame but sent it without the FCS and without the surrounding HDLC flags. It modulated to plausible-sounding audio — but no real APRS decoder would accept it, because a frame with no valid FCS is, by the protocol's rules, not a frame. The fix added the FCS and flags to the transmit path, and the class comment on `Ax25Fcs` preserves the lesson: 'without a valid FCS no real APRS decoder accepts the frame — which is why the original beacon (no FCS, no flags) would not decode.'

> **Design takeaways** — APRS is a stack, and IcomRigControl implements every layer in software because the radios have no modem. Each transmit layer has a mirror receive layer, so the pipeline proves itself with an offline modulate→demodulate round-trip. Physical-layer constants (the HF tones) are chosen to match what is actually on the air, not a textbook; the FCS and HDLC framing are load-bearing, not cosmetic.

> **Maintainer's rule** — Never change one side of the stack without the other, and never let a round-trip test regress — it is the only cheap proof the chain still works end to end. If you add a transmit path, it carries the full framing (bit-stuffing, NRZI, FCS, flags); a frame that merely sounds right but lacks a valid FCS is not a frame, and nothing on the air will decode it.


# 7. Decoding Modes: CW & RTTY

*Reading Morse and radioteletype from the radio's receive audio — because the radio won't hand you the decode — split into a DSP front end and a pure-logic back end so the hard part can be tested without a sound card.*

> **What this is / What it's for** — IcomRigControl decodes CW (Morse) and RTTY (radioteletype) from the radio's receive audio. This chapter explains why it must decode from audio rather than ask the radio, the two-stage design shared by both modes (a DSP front end that finds tones, a pure-logic back end that turns timing or bits into text), and how that split makes the logic exhaustively testable.

> **In one sentence** — Both decoders are a Goertzel-based tone front end feeding a pure, audio-free logic back end — Morse timing for CW, async start/stop framing for RTTY — so the tricky part (classifying dits and dahs, or framing characters) is plain data-in/text-out code a unit test can nail down exactly.


## Why Decode From Audio at All

A natural first question: why not just ask the radio for its decoded text over CI-V? Because it does not offer one — this was verified against the command set. The radio streams receive *audio* over the USB sound card, but it does not stream a Morse or RTTY decode over the control link. So the only path to on-screen text is to decode the audio ourselves. That single fact shapes both subsystems: they are DSP (digital signal processing) over the capture stream, not CI-V reads.

> **Jargon, in plain words** — **CW** (continuous wave) is Morse code — a single tone keyed on and off. **RTTY** (radioteletype) sends text as two tones (FSK) in a fixed 5-bit code. **DSP** is doing math on the audio samples. The **Goertzel algorithm** (from Chapter 6) measures the strength of one specific frequency cheaply — the shared workhorse of both decoders.


## The Two-Stage Shape

Both modes use the same architecture, and it is the key design idea of this chapter: a stateful DSP front end that converts audio into something discrete, and a pure, audio-free back end that converts that into text.

| Mode | Front end (DSP, stateful) | Back end (pure logic) |
| --- | --- | --- |
| CW | CwToneDetector — audio → keyed tone on/off segments | MorseDecoder — segments → characters |
| RTTY | (Goertzel inside) RttyDecoder — audio → framed 5-bit codes | BaudotCode — codes → characters |

The payoff is that the back end never touches audio. `MorseDecoder` is fed a sequence of on/off durations in seconds, not samples; `BaudotCode` is fed 5-bit codes, not tones. Audio-free logic is logic a test can drive directly — hand-build a timing sequence, assert the decoded text — with no sound card, no capture device, and no real-time constraints.


## CW: the Tone Detector

`CwToneDetector` is the CW front end. It measures energy at the CW pitch with a Goertzel filter over a short sliding window, and decides key-down versus key-up with an automatic-gain threshold that floats between a slowly tracked noise floor and signal peak, so it adapts to fading (QSB) without a manual level knob. Its output is a stream of segments:

```
/// A single keyed segment: the tone was On (or off) for this many seconds.
public readonly record struct CwSegment(bool On, double Seconds);
```

Two details make it robust on real signals. **Hysteresis** — separate on and off thresholds — stops it chattering on a marginal signal that hovers at the decision point. And it is **stateful and streaming**: you feed it whatever chunk of audio arrived from the capture device, and it buffers the remainder between calls, so a dit split across two capture buffers is still measured as one dit. A `Flush` at the end emits the final in-progress segment.

> **Jargon, in plain words** — **Hysteresis** means the threshold to turn on is higher than the threshold to turn off, so a wavering signal does not rapidly toggle. **QSB** is ham shorthand for signal fading. **Streaming/stateful** means the object remembers what it had seen so far, so arbitrary chunk sizes do not break a symbol that straddles two chunks.


## CW: the Morse Decoder

`MorseDecoder` takes those on/off segments and recovers characters using the Morse timing standard, measured in 'units' where a dit is one unit: a dit is 1, a dah is 3, the gap between elements is 1, between characters 3, between words 7. It classifies each element and gap by comparing against thresholds set at the midpoints. Critically, it tracks the sender's speed adaptively — the dit length is a running estimate (an exponential moving average) — so it follows a fist that speeds up or slows down:

```
private double _dotSec;
// How fast the dot-length estimate chases the observed timing. Low enough to
// ride out one bad element, high enough to track a real speed change.
private const double Ema = 0.15;
```

The class comment states the design virtue plainly: 'Pure timing logic — no audio, no DSP. That makes it exhaustively unit-testable: feed it a hand-built timing sequence and assert the decoded text.' The Morse character mapping itself lives in `MorseCode` (the ITU table). The whole CW receive chain is therefore: audio → `CwToneDetector` → segments → `MorseDecoder` → text, with only the first stage touching samples.


## RTTY: Async FSK Framing

RTTY is two tones a fixed shift apart. `RttyDecoder` turns that FSK audio into text, and the interesting part is that RTTY is asynchronous — there is no continuous clock to recover. Each character re-synchronizes on its own start bit. For each hypothesized character the decoder locates a start bit (a drop from the idle mark tone to space), samples the five data bits at their centers by comparing mark-versus-space energy with Goertzel — the same tone discrimination the APRS demodulator uses — verifies a stop bit, and maps the five bits through `BaudotCode`.

Because framing is per-character, idle gaps between characters are handled naturally: there is nothing to stay locked to between characters, so the next start bit simply starts the next character. A `Reverse` option swaps mark and space for the sideband case (USB versus LSB tuning), and the decoder is stateful and streaming like its CW counterpart, keeping the unprocessed audio tail between calls.

> **Jargon, in plain words** — **FSK** (frequency-shift keying) sends bits as two tones. **Asynchronous** framing wraps each character in a start bit and a stop bit instead of relying on a shared clock. The **shift** is the gap between the two tones — standard HF RTTY is a 170 Hz shift at 45.45 baud, tones 2125/2295 Hz.


## The Baudot Shift

RTTY uses a five-bit code (Baudot/ITA2), and five bits can only name 32 symbols — not enough for letters, figures, and punctuation. The code solves this with two shift states: LETTERS and FIGURES, selected by special shift codes, so the same five bits mean 'A' or '-' depending on the current state. `RttyDecoder` tracks that running shift state, and turns on **unshift-on-space (USOS)** by default — dropping back to LETTERS after a space — which is how real decoders recover from a missed shift code, since a word break almost always precedes letters. `BaudotCode` holds the table and an encoder that inserts the shift codes when needed.


## Round-Trip Tests

Both modes get the Chapter 6 treatment: a modulator mirror so the decoder can be proven offline. `CwModulator` produces on/off-keyed tone audio and `RttyModulator` produces continuous-phase FSK audio, each purely so a test can modulate known text, decode it back, and assert a match — at multiple sample rates. There is also a `CwPitchMeter` (a Goertzel bank with parabolic interpolation) that measures the actual received tone, which the Zero-Beat feature uses to tune the radio onto the operator's pitch, and `CwDecoder` / offline helpers for convenience.

> **Why it matters** — Decoders are among the easiest code to fool yourself about — a decoder that works on the one recording you tried can fail on everything else. A modulate→decode round-trip at several sample rates, plus hand-built timing cases for the pure back end, turns 'seems to copy' into 'provably inverts its own modulator and decodes these exact sequences.' The two-stage split is what makes the second half of that possible at all.


## Auto-Detect

`RttyAutoDetector` measures an unknown signal's shift and baud rate so the operator does not have to know them in advance. Its design is itself a cautionary tale worth knowing: a first attempt brute-forced the decoder across a grid of candidate (shift, baud) values and scored by how many characters came out — which was rejected, because it systematically rewarded faster, wrong baud rates (more framing attempts per second means more lucky matches on noise). The shipped version instead measures directly: a Goertzel sweep of the passband finds the two tones actually present (an FSK signal has energy at exactly two frequencies regardless of timing), and a second sweep over time finds the baud whose bit period divides the observed symbol runs most evenly. The lesson, recorded in the project history, is that a scoring function can reward the wrong answer; measuring a physical property beats scoring guesses.


## The Honest Limitation

The code does not oversell itself, and neither should this book. As `MorseDecoder`'s own comment says, like every CW reader the first character or two may be garbled until the speed estimate locks, and badly sent ('poor fist') CW degrades gracefully rather than decoding perfectly. Software CW readers copy clean, machine-sent code well and fall off on poor sending, QSB, and interference — an inherent property of the problem, not a defect to fix. RTTY, being a rigid machine standard, copies far more reliably; its real-world gotchas are tuning and mark/space reversal, which is exactly why the `Reverse` toggle exists. Documenting these limits honestly is itself part of the project's discipline.

> **Design takeaways** — The radio won't decode for you, so both modes decode from audio. Each splits into a stateful Goertzel DSP front end and a pure, audio-free back end, and it is the back end's purity that makes the logic exhaustively testable. Modulator mirrors give offline round-trip proofs; adaptive tracking (CW speed, AGC/QSB; RTTY per-character re-sync) handles real signals; and the limits are stated plainly rather than papered over.

> **Maintainer's rule** — Keep the back end audio-free. The moment `MorseDecoder` or the Baudot mapping starts touching samples, you lose the hand-built-case tests that keep them honest. Put all DSP in the front-end detector, keep the logic pure, and prove any decoder change with a round-trip against its own modulator — and when you score candidates (as auto-detect once did), check that your score cannot reward a wrong answer.


# 8. Remote Over the Network (Phase 9)

*Operating the radio across a network by relaying raw CI-V bytes over TCP — gated by a mandatory token, and slotting into the transport seam so the rest of the app never knows the radio isn't local.*

> **What this is / What it's for** — Phase 9 lets the radio sit on a Raspberry Pi somewhere and be operated across a network. This chapter covers the three small classes that do it — a wire protocol, a server that relays CI-V bytes, and a client transport — and why the design barely touches the rest of the program: the remote connection is just another `ICivTransport`.

> **In one sentence** — A `CivTcpServer` next to the radio relays raw CI-V bytes to and from a network client after a mandatory token handshake, and the client side is a `TcpCivTransport` that the Transceiver cannot tell apart from a local serial port.


## The Idea: the Radio, Over TCP

Remote operation could have been a sprawling feature touching every layer. It is not, because of the transport seam from Chapter 4. A CI-V frame is just bytes; the transport moves bytes; so 'the radio is across the network' reduces to 'the bytes travel over TCP instead of a USB cable.' Everything above the transport — the Transceiver, the meters, every Service — runs identically whether the radio is on the desk or on a Pi across a VPN.

> **Jargon, in plain words** — **TCP** is the reliable stream protocol the internet is built on. **44Net / AMPRNet** is amateur radio's own IP network — a real-world reason a radio server might be reachable by more than the operator's own LAN, which is why authentication is mandatory. A **token** here is a shared secret string the client must present to be allowed to control the radio.


## The Three Pieces

The whole feature is three classes in the RigModel layer:

| Class | Runs | Role |
| --- | --- | --- |
| CivNetworkProtocol | both ends | The wire protocol: the AUTH handshake format and token validation. |
| CivTcpServer | at the radio | Wraps the radio's real transport, listens for TCP clients, relays CI-V after auth. |
| TcpCivTransport | at the operator | An ICivTransport that connects to the server — stands in for the serial port. |

The server lives in RigModel because it wraps an `ICivTransport`; the client transport lives there too because it *is* one. Neither needs anything from the Services or UI above.


## The Auth Handshake

Before any CI-V byte is relayed, the client must authenticate. The protocol is deliberately tiny: the client sends `AUTH:` followed by the token, and the server replies `AUTH_OK` or `AUTH_FAIL`. The server enforces this as step one of every connection:

```
// Step 1: require a valid auth handshake before relaying anything.
int authBytesRead = await stream.ReadAsync(authBuffer, serverCt);
var authRequest = authBuffer[..authBytesRead];

if (!CivNetworkProtocol.TryParseAuthRequest(authRequest, out string? providedToken) ||
    !CivNetworkProtocol.ValidateToken(_authToken, providedToken!))
{
    await stream.WriteAsync(CivNetworkProtocol.AuthFailureResponse, serverCt);
    return;   // refuse to relay anything
}
await stream.WriteAsync(CivNetworkProtocol.AuthSuccessResponse, serverCt);
```

The client side mirrors it in `TcpCivTransport.OpenAsync`: connect, send the AUTH request, and if the reply is not `AUTH_OK`, throw and tear the connection down rather than report itself open. Authentication is thus a precondition of the connection being usable at all, on both ends.


## The Token, Validated Safely

Token validation is small but careful, because it guards remote control of a live transmitter. Two precautions stand out:

```
public static bool ValidateToken(string expectedToken, string providedToken)
{
    if (string.IsNullOrEmpty(expectedToken))
    {
        // An unset/blank expected token must never validate — prevents
        // accidentally running an open, unauthenticated server.
        return false;
    }
    byte[] expectedBytes = Encoding.UTF8.GetBytes(expectedToken);
    byte[] providedBytes = Encoding.UTF8.GetBytes(providedToken);
    if (expectedBytes.Length != providedBytes.Length) return false;
    return CryptographicOperations.FixedTimeEquals(expectedBytes, providedBytes);
}
```

First, a **blank expected token never validates** — so a server started without a configured token is not an open relay; it rejects everyone instead. This is the enforcement behind the project rule 'never run a `CivTcpServer` with a blank/empty auth token.' Second, the comparison is **constant-time** (`CryptographicOperations.FixedTimeEquals`), so an attacker cannot learn the token a character at a time by measuring how long a comparison takes. These are modest measures, but they are the right ones for something that can key a transmitter from across a network.

> **Why it matters** — An unauthenticated path to a transmitter is both a security problem and, in amateur radio, a licensing one — the control operator is responsible for what the station emits. Making a blank token fail closed, rather than fail open, means the dangerous default (no auth configured) is the safe one (nobody gets in), which is the correct direction for a fail-safe.


## The Server: Relay and Resilience

Once authenticated, `CivTcpServer` relays in both directions. It subscribes to the radio transport's `DataReceived` and writes those bytes out to the network client, and it reads bytes from the client and writes them to the radio:

```
// client -> radio
int bytesRead = await stream.ReadAsync(relayBuffer, serverCt);
if (bytesRead == 0) break; // client disconnected
await _radioTransport.WriteAsync(relayBuffer[..bytesRead], serverCt);
```

Resilience is woven through it with the same discipline as the Transceiver's loops. The accept loop never lets one bad accept take down the listener; each client runs on its own task; and one client's error is caught so it cannot crash the server for the others. When a client disconnects, the `finally` unsubscribes its radio-data handler, so a dropped client leaves no dangling subscription on the radio transport. A headless Pi running this server is meant to stay up unattended, so no single network mishap is allowed to end the service.


## The Client Transport

`TcpCivTransport` is the quiet triumph of the whole design. Its summary says it outright: 'From Transceiver's perspective this is indistinguishable from `SerialCivTransport` — the rest of the application works unchanged whether the radio is local or remote.' It implements the same four-method `ICivTransport` interface, connecting to the server and authenticating in `OpenAsync`, raising received bytes on `DataReceived`, and sending on `WriteAsync`. The Transceiver holds an `ICivTransport`; whether that reference is a serial port or a TCP client is a construction-time choice it never has to think about again.


## Two Write Gates, One Hazard

Both the server and the client transport carry a write-gate semaphore, for the same reason `SerialCivTransport` does: a `NetworkStream`, like `SerialPort.Write`, forbids overlapping writes, and several sources write concurrently. On the client, the poll loop, scope loop, and UI commands all call `WriteAsync`. On the server, radio-data events fire back-to-back from the radio's read-loop thread, and the server records exactly what goes wrong without the gate:

```
// Radio data events fire back-to-back from the radio read-loop
// thread; a NetworkStream forbids overlapping writes, so serialize
// every write to this client through a per-connection gate. Without
// it a burst (e.g. a scope sweep) makes the second WriteAsync throw,
// and the swallowed exception silently drops that chunk of CI-V data.
```

That comment is a small masterpiece of why-not-just-what: it names the trigger (a scope sweep's burst), the mechanism (overlapping writes throw), and the invisible consequence (a silently dropped chunk of CI-V data). It is the same bug class as the serial write gate in Chapter 4 — independent writers corrupting or losing a stream — recognized again in a new place and fixed the same way.


## What This Is Not

One clarification saves a future maintainer confusion. `CivTcpServer` relays *raw CI-V bytes* to another IcomRigControl client — it is a proprietary auth-plus-relay link, not a general rig-control server. Programs like WSJT-X or N1MM, which speak the Hamlib network protocol, cannot use it. A Hamlib-compatible server (so third-party software could use IcomRigControl as its radio) is a separate, deliberately deferred idea on the version-2 list; it would sit alongside this, not replace it. Phase 9 is specifically about operating IcomRigControl's own radio from another copy of IcomRigControl, over a network.

> **Design takeaways** — Remote operation is three small classes because the transport seam did the heavy lifting: the network link is just another `ICivTransport`, indistinguishable upstream from serial. A mandatory token fails closed (blank never validates) and is compared in constant time. The server is built to stay up unattended — one client's trouble never ends the service — and both ends serialize their network writes to dodge the overlapping-write hazard.

> **Maintainer's rule** — Never allow an unauthenticated relay path: a blank token must fail closed, and auth must precede any byte relay. Keep every `NetworkStream` write behind its gate — a burst that throws and gets swallowed silently drops CI-V data, the hardest kind of bug to notice. And keep `TcpCivTransport` a faithful `ICivTransport`; the moment it needs special-casing upstream, the local-or-remote transparency that makes this feature cheap is gone.


# 9. Audio Architecture

*Three small audio interfaces — play a clip, capture a stream, play a stream — each with a per-platform implementation, and a single factory that is the only place in the program allowed to choose between them.*

> **What this is / What it's for** — Several features need audio — the APRS beacon plays a clip, CW/RTTY decode and remote audio capture a stream, remote audio plays a stream back. This chapter covers the three narrow interfaces those features share, the per-platform implementations behind each (Windows via NAudio; macOS and Linux/Pi by shelling out to the OS's own audio tools), and the one factory that keeps every construction site platform-correct — the discipline a real macOS crash taught the project.

> **In one sentence** — Audio is split into three single-purpose interfaces — `IAudioPlayer` (play a clip once), `IAudioCapture` (read a stream), `IAudioStreamOutput` (play a stream continuously) — and `AudioDevices` is the single factory that picks the right platform implementation, so no caller ever names a concrete audio class.


## Why Audio Is Three Interfaces, Not One

It would be tempting to have one 'Audio' service. The code deliberately does not, because the features need genuinely different shapes of audio, and conflating them produces an interface that is wrong for every caller. There are exactly three needs, and three interfaces:

| Interface | Shape | Who needs it |
| --- | --- | --- |
| IAudioPlayer | Play a whole clip once, then done. | APRS beacon, RTTY one-shot send. |
| IAudioCapture | Read an endless input stream, buffer by buffer. | CW/RTTY decode, Band DVR, remote-audio RX, web RX. |
| IAudioStreamOutput | Play an endless output stream, frame by frame, gaplessly. | Remote-audio RX play-out, web TX into the radio. |

The distinction between the one-shot player and the continuous output is the one worth dwelling on. `IAudioPlayer.PlayAsync` takes a complete `float[]` of samples — perfect for a beacon, where you generate the whole tone burst, play it, and stop. A live remote-audio stream has no 'whole clip': frames arrive from the network forever, and must be played back-to-back without a gap or a click. Trying to serve that with the one-shot player would mean replaying tiny clips in a loop — exactly the gaps and glitches a stream must avoid. So the continuous case got its own interface rather than a contorted use of the first.

> **Jargon, in plain words** — **PCM** (pulse-code modulation) is raw, uncompressed audio — just a list of sample values. **16-bit mono PCM** is one channel of samples, each a 16-bit integer, which is what every interface here moves. **Gapless** play-out means each frame starts exactly where the last ended, with no silence or click between — essential for a live stream, irrelevant for a one-shot clip.


## IAudioPlayer: Play a Clip Once

The oldest and simplest interface. Its own summary states the point of having an interface at all: 'so callers (like AprsBeaconService) don't depend on NAudio directly.'

```
public interface IAudioPlayer
{
    bool IsPlaying { get; }
    Task PlayAsync(float[] samples, int sampleRateHz, string? deviceName = null);
    void Stop();
    List<string> GetAvailableDevices();
}
```

`PlayAsync` takes the complete sample array and a rate; `GetAvailableDevices` lets the UI offer a device picker; `Stop` cuts a clip short. Nothing here knows whether the samples will come out of a Windows sound card or a macOS `afplay` process — that is the implementation's problem, and the caller's blessing. `AudioTransmitter` (Chapter 14) builds its safe key-play-unkey discipline directly on this interface, which is why the beacon and the RTTY one-shot send are both one small layer above `IAudioPlayer`.


## IAudioCapture: the Missing Half

`IAudioPlayer` only plays. For a long time that was all the program could do with audio, and it was a real limit: you cannot decode CW, stream RX audio to a phone, or run the Band DVR without *capturing* audio from the radio's USB sound card. `IAudioCapture` is that missing half, introduced for Phase 12, and its comment says so outright: 'the missing half of the audio stack for Phase 12 remote audio (IAudioPlayer only plays).'

```
public interface IAudioCapture
{
    bool IsCapturing { get; }
    /// Raised for each captured buffer of 16-bit mono PCM at the started rate.
    event EventHandler<short[]>? SamplesCaptured;
    void Start(int sampleRateHz, string? deviceName = null);
    void Stop();
    List<string> GetAvailableDevices();
}
```

Capture is event-driven, not call-and-return: you `Start` it, and it raises `SamplesCaptured` with a buffer of `short[]` PCM for as long as it runs. The buffer size is whatever the device hands back — which is exactly why `FrameAccumulator` (below) exists to reframe it. One capture feeds many consumers across the program: the CW decoder, the RTTY decoder, the Band DVR's ring buffer, and the remote-audio and web-remote RX paths are all just subscribers to a stream of `short[]` buffers.


## IAudioStreamOutput: Continuous Play-out

The third interface is the mirror of capture: a continuous *output*. Its summary draws the line against `IAudioPlayer` precisely: it 'plays a whole clip once (fine for an APRS beacon, useless for a live stream). This one is fed decoded PCM frames as they arrive and plays them back gaplessly.'

```
public interface IAudioStreamOutput
{
    void Start(int sampleRateHz, string? deviceName = null);
    /// Queue one frame of 16-bit mono PCM for continuous play-out.
    void Write(short[] pcmFrame);
    void Stop();
}
```

You `Start` the output at a rate, then `Write` frames as they arrive; the implementation queues and plays them gaplessly. On Windows that is NAudio's `BufferedWaveProvider`; on the Pi and Mac it is a raw-PCM pipe into `aplay`/`play`, which gives something subtle and valuable for free — **back-pressure**. When the OS tool's buffer is full, the `Write` to its stdin blocks, which paces the whole stream to real time without a single line of timing code. The remote-audio engine of Chapter 10 plays its decoded frames through exactly this interface.


## One Implementation Per Platform

Each interface has one implementation per supported platform, and the division of labor is consistent: Windows uses the NAudio library in-process; macOS and Linux/Raspberry Pi shell out to the operating system's own command-line audio tools. That shell-out pattern is a deliberate choice — it avoids a native-library dependency on those platforms, and it reuses battle-tested system tools.

| Interface | Windows | macOS | Linux / Pi |
| --- | --- | --- | --- |
| IAudioPlayer | NAudioPlayer | MacAudioPlayer (afplay) | LinuxAudioPlayer (aplay) |
| IAudioCapture | NAudioCapture | MacAudioCapture (SoX rec) | LinuxAudioCapture (arecord) |
| IAudioStreamOutput | NAudioStreamOutput | MacStreamOutput (SoX play) | LinuxStreamOutput (aplay) |

The Linux/Pi capture matters most of all, because the headless Raspberry Pi at the radio is the whole reason remote audio exists — it must capture the radio's RX audio to stream it. `LinuxAudioCapture`'s comment flags this: it 'is ESSENTIAL for the headless Pi server.' The shell-out implementations also fail honestly: `MacStreamOutput`'s comment notes it 'Requires SoX (brew install sox); if it isn't installed, Start throws a clear message' — a missing dependency produces a readable error, not a silent dead stream.

> **Jargon, in plain words** — **NAudio** is a Windows audio library (used in-process). **afplay** is macOS's built-in clip player; **SoX** ('Sound eXchange', `rec`/`play`) is an installable Mac/Linux audio tool; **ALSA** (`arecord`/`aplay`) is Linux's standard audio system. **Shelling out** means launching one of these as a separate process and piping PCM to or from it, rather than linking a library.


## The Factory: One Place to Choose

With three interfaces and three platforms each, there are nine concrete classes — and the rule that makes this safe is that *callers name none of them*. Exactly one place in the program chooses, the `AudioDevices` factory, and its three methods are the whole decision:

```
public static IAudioPlayer CreatePlayer()
{
    if (OperatingSystem.IsWindows()) return new NAudioPlayer();
    if (OperatingSystem.IsMacOS()) return new MacAudioPlayer();
    return new LinuxAudioPlayer(); // Linux / Raspberry Pi
}

public static IAudioCapture CreateCapture()
{
    if (OperatingSystem.IsWindows()) return new NAudioCapture();
    if (OperatingSystem.IsLinux()) return new LinuxAudioCapture(); // incl. Raspberry Pi
    return new MacAudioCapture(); // macOS (SoX `rec`)
}
```

Every construction site in the app and in the headless Pi server calls `AudioDevices.CreatePlayer()` / `CreateCapture()` / `CreateStreamOutput()` and gets back an interface. The `OperatingSystem.Is...` checks live here and nowhere else, so adding or fixing a platform is a one-file change, and no caller can accidentally hardcode the wrong one — in principle. The reason this is stated so firmly is that once, a caller did.


## The Cross-Platform Bug That Taught the Rule

The factory's own comment records the incident that justifies its existence: 'a hardcoded `new NAudioPlayer()` once crashed macOS.' The full story is a textbook cross-platform failure. `MainWindowViewModel` was correctly fixed to use the platform-aware selection, but a *second* construction site — `SettingsViewModel` — still had a hardcoded `new NAudioPlayer()`. On Windows everything worked. On macOS the app ran fine until the user clicked Settings, at which point constructing the Windows-only `NAudioPlayer` threw `PlatformNotSupportedException` and took down the whole app.

> **Why it matters** — The test suite did not catch it — `NAudioPlayerTests` correctly skips on non-Windows, so nothing failed in CI. It only surfaced by running the real app on a Mac and clicking the one window that happened to build audio a second way. That is the signature of a platform-selection bug: invisible on the development platform, invisible to tests that skip off-platform, fatal the moment a second construction site is reached on the other OS.

Two rules came out of it, both now in CLAUDE.md and both enforced by the factory. First: **there is exactly one place that chooses a platform implementation.** Second, the operational corollary: when you introduce a new platform-specific implementation, grep the whole codebase for the old concrete type's name to find every construction site, and do not consider the port done until you have run the real app on the non-default platform and clicked through every window that might touch it. A green test suite is not evidence here; a running Mac is.


## Reframing: FrameAccumulator

One small helper bridges capture and the codec, and it exists because of a mismatch: audio devices hand back buffers of whatever size they please, but Opus (Chapter 10) needs exactly a fixed number of samples per encode. `FrameAccumulator` absorbs that mismatch — you `Add` whatever arrived, and it returns every complete fixed-size frame it can form, keeping the leftover for next time:

```
public List<short[]> Add(short[] samples)
{
    _buffer.AddRange(samples);
    var frames = new List<short[]>();
    while (_buffer.Count >= _frameSize)
    {
        frames.Add(_buffer.GetRange(0, _frameSize).ToArray());
        _buffer.RemoveRange(0, _frameSize);
    }
    return frames;
}
```

It is deliberately tiny and single-producer (the comment warns it is 'Not thread-safe — call from a single producer (the capture callback)'), because that is exactly how it is used: the one capture callback feeds it, and it emits codec-sized frames. It is the join between 'the device's idea of a buffer' and 'the codec's idea of a frame,' and keeping that conversion in one obvious place keeps both sides simple.

> **Design takeaways** — Audio is three narrow interfaces, not one wide one, because playing a clip, reading a stream, and playing a stream are genuinely different shapes. Each has one implementation per platform (NAudio on Windows; OS tools shelled out on Mac/Linux/Pi), and exactly one factory chooses between them. The shell-out outputs get real-time back-pressure for free, and missing tools fail with a clear message. `FrameAccumulator` reframes device buffers into codec frames at a single, single-threaded seam.

> **Maintainer's rule** — Never construct a concrete audio class directly — always go through `AudioDevices`. When you add or change a platform implementation, grep for every construction site of the type you are touching, and prove the change by running the real app on the non-default platform, not just by a test suite that skips off-platform. That exact gap (a stray `new NAudioPlayer()` in a second view-model) once crashed macOS; the factory exists so it cannot happen again.


# 10. The Remote Audio Engine (Phase 12)

*Real-time, full-duplex radio audio over the network — Opus over UDP, a jitter buffer that reorders and conceals loss, and a symmetric link whose outbound and inbound halves are mirror images, all testable with fakes and no network.*

> **What this is / What it's for** — Phase 12 streams the radio's receive audio to a remote operator and the operator's microphone back to the radio's transmit input, in real time, both directions at once — matching the core capability of Icom's own RS-BA1 remote software. This chapter covers the four pieces that make it work (codec, packet, jitter buffer, link) and why the whole thing can be tested over loopback with no radio and no real network.

> **In one sentence** — `RemoteAudioLink` is a symmetric full-duplex engine — capture → reframe → Opus → UDP outbound, and UDP → jitter buffer → Opus → stream-output inbound — running identically on both ends, with capture and output injected so the network/codec path is provable with fakes.


## The Hardest Service in the Project

CLAUDE.md singles this phase out: do not bolt it onto earlier audio code casually; plan it as its own dedicated phase. The reason is that every other service in the program is either request/response (ask the radio, get an answer) or one-shot (generate a beacon, play it). Remote audio is neither. It is continuous, real-time, bidirectional, and loss-tolerant: packets arrive out of order, late, or not at all, and the stream must keep playing smoothly anyway. That is a genuinely different engineering problem, and it earned four new building blocks rather than an extension of the old ones.

> **Jargon, in plain words** — **Full duplex** means both directions at once — you can hear the radio while your mic streams back. **UDP** sends small datagrams with no retransmission: fast, but packets can drop or reorder. **Opus** is a low-latency audio codec. **Jitter** is the variation in packet arrival time; a **jitter buffer** smooths it out. **PLC** (packet-loss concealment) synthesizes a plausible fill for a packet that never arrived.


## The Pipeline, Both Directions

The engine is best understood as two pipelines that are exact mirrors of each other. The link's own comment lays them out:

```
//   capture -> reframe -> Opus encode -> AudioPacket -> UDP send   (outbound)
//   UDP recv -> parse -> JitterBuffer -> Opus decode -> stream output (inbound)
```

Outbound: audio captured from the sound card is reframed into codec-sized frames (`FrameAccumulator` from Chapter 9), Opus-encoded, wrapped in a sequence-numbered packet, and sent over UDP. Inbound: received datagrams are parsed, dropped into the jitter buffer by sequence, pulled in order at play-out time, Opus-decoded, and written to the continuous stream output. Every arrow has a dedicated class, and the symmetry is what lets one `RemoteAudioLink` type run unchanged on both ends.


## The Codec: Pure-C# Opus

`OpusAudioCodec` wraps Concentus, and the choice of Concentus specifically is a portability decision, stated in its summary: 'Concentus is a pure-C# Opus implementation, so this works on every platform the app targets — Windows, macOS, Linux, and the Raspberry Pi — with no native library.' A native Opus binding would have meant shipping and loading a platform-specific `.dll`/`.so`/`.dylib` on four platforms including ARM; a managed implementation sidesteps all of that. The codec is mono, VoIP-tuned, and frame-based:

```
public OpusAudioCodec(int sampleRate = 16000, int frameMilliseconds = 20)
{
    SampleRate = sampleRate;
    FrameSize = sampleRate * frameMilliseconds / 1000;
    _encoder = new OpusEncoder(sampleRate, 1, OpusApplication.OPUS_APPLICATION_VOIP);
    _decoder = new OpusDecoder(sampleRate, 1);
}
```

The defaults are a considered trade-off: 16 kHz wideband mono at 20 ms frames. The comment explains the rate — '16 kHz (wideband) is plenty for SSB/CW/AM radio audio and keeps bitrate low.' Communications-quality radio audio does not need 48 kHz hi-fi, and a lower rate means less bandwidth and lower latency over a marginal link. Encode and decode both work exactly one `FrameSize` frame at a time, which is why the accumulator upstream has to hand it precise frames. One more detail carries real weight: `Decode(null)` invokes Opus packet-loss concealment — passing null tells Opus to synthesize a fill for a lost frame rather than glitch.


## The Packet: a Tiny RTP-style Header

`AudioPacket` is six header bytes plus the Opus payload — a 16-bit sequence number and a 32-bit sample timestamp, big-endian, in the style of RTP (the real-time transport protocol used by VoIP everywhere). The sequence number detects loss and reordering; the timestamp drives play-out. Serialization is hand-rolled and explicit:

```
buf[0] = (byte)(Sequence >> 8);
buf[1] = (byte)Sequence;
buf[2] = (byte)(Timestamp >> 24);
buf[3] = (byte)(Timestamp >> 16);
buf[4] = (byte)(Timestamp >> 8);
buf[5] = (byte)Timestamp;
```

Writing the bytes by hand (rather than relying on `BitConverter`, whose endianness follows the machine) pins the wire format to big-endian regardless of platform — the same never-leave-it-to-the-platform instinct as the BCD encoder in Chapter 3. `Parse` is defensive in the one way a UDP parser must be: a datagram shorter than the 6-byte header returns null rather than throwing, because a network peer can send you anything. A zero-length payload is legal and meaningful — it is a keepalive, as we will see.


## The Jitter Buffer

`JitterBuffer` is where loss-tolerance lives. UDP gives no ordering and no delivery guarantee, so received packets go into a `SortedDictionary` keyed by sequence number, and are pulled back out in order at play-out time. Three behaviors make it robust, all visible in `GetNext`:

First, it **primes** — it waits until it holds `targetDepth` frames before releasing the first one, building a small cushion to absorb jitter (default depth 3). Second, it **conceals gaps**: if the next expected frame is missing but later frames are waiting, it returns null and advances the sequence anyway, so one lost packet costs one concealed frame, not a permanent desync. Third, it **resyncs** when it falls badly behind:

```
// If we've fallen far behind (big discontinuity or wrap), jump forward.
if (_buffer.Count > _targetDepth * 4)
    _nextSequence = _buffer.Keys.First();
```

That guard handles both a 16-bit sequence wrap and a long stall where packets piled up: rather than grinding through a huge backlog, it jumps to the lowest buffered sequence and carries on, trading a brief skip for staying near real time. The buffer is deliberately not thread-safe — its comment says so — because the link wraps every access in a lock; keeping the buffer itself simple and documenting the contract is cleaner than building locking into it.


## The Link: Symmetric Full Duplex

`RemoteAudioLink` ties the four pieces together and runs three background loops: a receive loop, a play-out loop, and a keepalive loop. The outbound path is not a loop — it is driven by the capture callback, which fires as audio arrives:

```
private void OnSamplesCaptured(object? sender, short[] samples)
{
    if (!SendEnabled || _udp is null || _remote is null) return;
    foreach (var frame in _accumulator.Add(samples))
    {
        byte[] opus = _codec.Encode(frame);
        var packet = new AudioPacket(_sequence++, _timestamp, opus);
        _timestamp += (uint)_codec.FrameSize;
        byte[] datagram = packet.Serialize();
        lock (_sendLock) _udp.Send(datagram, datagram.Length, _remote);
    }
}
```

`SendEnabled` is the outbound gate. The server (at the radio) always streams receive audio; a client streams its microphone only while the operator is transmitting, by flipping `SendEnabled`. The whole callback is wrapped so a send error records `LastError` rather than throwing back into the capture thread — the same never-crash-the-producer discipline as every other background path in the program. Note the sequence number and timestamp advance here, one per frame, exactly as the packet header and jitter buffer expect.


## Client and Server Modes (and NAT)

The one asymmetry between the two ends is how each learns the other's address, and it is handled by two start methods. A **client** calls `Start(localPort, host, port)` with a fixed server address. A **server** calls `StartServer(localPort)` and learns the client's address from whatever packet it receives:

```
// Server mode learns / refreshes the client's address from any packet.
if (_learnRemote) _remote = result.RemoteEndPoint;
```

This reply-to-sender design is deliberately NAT-friendly: the client, typically behind a home router, reaches out to the server, and the server simply answers whoever it heard from — no port forwarding of the client required. But that creates a chicken-and-egg problem: the server cannot send receive audio until it has heard from the client, yet the client might not transmit for a while. The keepalive loop solves it — the client sends a periodic empty-payload packet so the server learns its address immediately, and receive audio can flow before the operator ever keys up. Only the client keepalives; the server, by definition, only ever replies.


## The Play-out Clock and PLC

Inbound audio is not played as it arrives — it is played on a steady clock, which is what actually smooths the stream. The play-out loop ticks once per frame period on a `PeriodicTimer`, pulls one frame from the jitter buffer, decodes it, and writes it to the output:

```
while (await timer.WaitForNextTickAsync(ct))
{
    byte[]? payload;
    lock (_jitterLock) payload = _jitter.GetNext();
    // payload == null => underrun/priming/gap: Opus PLC fills it.
    short[] frame = _codec.Decode(payload);
    _output.Write(frame);
}
```

This is the elegant join between three of the pieces. The timer paces play-out to real time; the jitter buffer decides what the next frame is (or that it is missing, returning null); and `_codec.Decode(null)` turns a missing frame into Opus-concealed audio instead of a click or a gap. A lost packet therefore flows through as: jitter buffer returns null → decode conceals → output plays a plausible fill — no special-casing anywhere, because each piece already does its job.


## Why It Is Injectable

The constructor takes an `IAudioCapture` and an `IAudioStreamOutput` rather than building them, and the comment states the payoff: 'Capture and output are injected so the network/codec/jitter path is testable with fakes.' Real audio devices cannot run in CI, but the hard, bug-prone part of this engine is not the device I/O — it is the packetization, the sequence/timestamp bookkeeping, the jitter buffer, and the loss handling. By injecting the two device interfaces, a test can push a known tone into a fake capture on one link, send it over real UDP loopback to a second link, and assert the tone arrives decoded at a fake output — exercising the entire network and codec path end to end, with no sound card and no radio.

> **Why it matters** — Real-time audio is exactly the kind of code that 'works on my LAN' and then falls apart on a lossy link — and you cannot unit-test a sound card. Injecting capture and output turns the untestable device edges into fakes and leaves the genuinely risky logic (reorder, conceal, resync, keepalive, the play-out clock) under a loopback test. The device-specific parts were already proven separately in Chapter 9; here the concern is the stream, and the stream is what the test covers.

> **Design takeaways** — Remote audio is its own phase because continuous, lossy, bidirectional real-time streaming is unlike every request/response service in the app. Opus-via-Concentus keeps it native-library-free on all four platforms; the packet header is hand-serialized big-endian; the jitter buffer primes, conceals, and resyncs; the link is symmetric full-duplex with a NAT-friendly learn-the-client server mode and client keepalives; and play-out runs on a steady clock with PLC filling losses. Capture and output are injected so the whole path is loopback-testable.

> **Maintainer's rule** — Keep the device edges behind `IAudioCapture`/`IAudioStreamOutput` and keep the loopback test green — it is the only cheap proof the stream still works end to end. Never throw out of the capture callback (record `LastError` instead); never leave the wire format to `BitConverter`; and respect the jitter buffer's single-owner contract — the link's locks are load-bearing, not decoration.


# 11. The Web Remote Server (Phase 13)

*Operate the radio from any phone or tablet browser with nothing to install — a hand-built HTTP + WebSocket server on a bare TcpListener, serving one self-contained page that shows live state, a waterfall, and (over HTTPS) push-to-talk.*

> **What this is / What it's for** — Phase 13 is the feature that goes beyond Icom's own RS-BA1: operate the radio from any phone, tablet, or laptop browser with nothing to install — just open a URL. This chapter covers how a full web remote (live state, a scrolling waterfall, receive audio, and microphone transmit) is built on a plain TCP socket with no web framework, why that constraint was chosen, and the security and platform realities behind it.

> **In one sentence** — `WebRemoteServer` speaks HTTP and the WebSocket protocol directly over a `TcpListener` — no ASP.NET — to serve a single self-contained page that shows live radio state and waterfall, streams RX audio, and (over HTTPS) sends mic audio back, all gated by the same token and the same `TransmitInhibited` guard as every other service.


## The Flagship, and the No-Dependency Rule

This is the headline feature, and it was built under a self-imposed constraint that shapes everything about it: no new dependencies. There is no ASP.NET, no Kestrel, no embedded web server package. The reason is the same one that drove the Concentus choice in Chapter 10 — the server must stay light enough to run on a headless Raspberry Pi and work identically on every platform, including in a field deployment with no internet. A plain `TcpListener` plus the framework's built-in `WebSocket.CreateFromStream` is the entire foundation.

> **Jargon, in plain words** — **HTTP** is how a browser asks for a page. A **WebSocket** upgrades that one-time request/response into a persistent two-way channel, so the server can push live data (meters, waterfall) without the page re-asking. A **TcpListener** is the lowest-level way to accept network connections in .NET — you read and write raw bytes. A **CDN** is a remote host that serves shared web assets; relying on one would break an offline field radio.


## A Server on a Bare Socket

`WebRemoteServer` accepts TCP connections and, for each, reads the HTTP request head itself, decides whether it is a page request or a WebSocket upgrade, and dispatches accordingly. It consumes only the `Transceiver` — Layer 2 — so despite being a network server it obeys exactly the same layering rules as every other service, as its summary insists: 'Consumes only the Transceiver (Layer 2), so it respects the same rules as every other service — including TransmitInhibited, since PTT goes through Transceiver.SetPttAsync.' A browser-facing server that could key a transmitter is precisely where you would fear a bypass of the transmit guard, and the architecture makes that structurally impossible: there is no path to the radio except the guarded `Transceiver`.


## The WebSocket Handshake

The one genuinely non-obvious part of speaking WebSocket by hand is the opening handshake, and it is isolated into its own tiny class, `WebSocketHandshake`, specifically so it can be unit-tested against the RFC's published example. The server must prove it understood the upgrade by hashing the client's key with a fixed, standardized GUID:

```
private const string MagicGuid = "258EAFA5-E914-47DA-95CA-C5AB0DC85B11";

public static string ComputeAcceptKey(string secWebSocketKey)
{
    byte[] hash = SHA1.HashData(Encoding.ASCII.GetBytes(secWebSocketKey + MagicGuid));
    return Convert.ToBase64String(hash);
}
```

That GUID is not a secret and not a choice — it is the constant mandated by RFC 6455, and getting it or the hashing wrong means no browser will complete the connection. This is the never-guess discipline in its purest form: the value and the algorithm come from the standard, and the class is carved out on its own so a test can assert it against the RFC's worked vector. Once the server writes the computed `Sec-WebSocket-Accept` back, it hands the raw stream to the framework's `WebSocket.CreateFromStream`, and the hand-rolled part is over — the framework handles framing from there.


## The Page: One File, No CDN

The entire client is `WebRemotePage.Html` — a single HTML document with inline CSS and JavaScript and, deliberately, 'no external files or CDNs (so it works on an isolated/offline network, e.g. a Pi in the field).' It is mobile-first: a fixed viewport, large touch targets, a big monospace frequency readout, and a connection dot that goes green when the WebSocket is live. Serving the whole UI as one inlined string is unusual for a web app, but it is the right call here — one self-contained page has nothing to fail to load, no second request, and no dependency on anything being reachable. A phone on the Pi's own Wi-Fi in a field with no internet still gets the full interface.


## The State Push and Commands

Over the open WebSocket the server pushes a JSON state object several times a second, and the page sends back small JSON commands. The state is everything the UI shows at a glance:

```
var state = new {
    type = "state", connected = _rig.IsConnected,
    freq = _rig.FrequencyHz, mode = _rig.Mode, ptt = _rig.PttActive,
    inhibited = _rig.TransmitInhibited,
    s = _rig.SMeterS, sdbm = _rig.SMeterDbm, power = _rig.RfPowerPercent,
    swr = _rig.SwrRatio, alc = _rig.AlcLevel,
    audioRate = AudioRateHz, audioAvailable = _captureFactory is not null,
    txAvailable = _txOutputFactory is not null && authed,
    txBusy = _txOwner is not null,
};
```

Commands are the mirror: `{cmd:"tune",delta}` nudges frequency, `{cmd:"freq",hz}` sets it absolutely (a waterfall tap computes the target frequency and sends this), `{cmd:"mode"}` changes mode, `{cmd:"ptt",on}` keys. The command dispatcher is wrapped so a malformed command is ignored rather than allowed to crash the session — 'bad command — ignore, never crash the session' — the same resilience rule as every background loop in the program, applied to untrusted input from a browser. The waterfall itself rides the same channel: when `Transceiver.LastWaveform` changes, the server sends a `{type:"scope",center,span,data}` frame and the page draws a scrolling canvas, with a tap mapped across the span back to a `freq` command.


## Two Tokens, One Keying Rule

Access is gated by the same kind of shared token as the Phase 9 CI-V link, passed in the WebSocket URL's query string and compared in constant time:

```
// Constant-time token comparison (avoids a timing side channel).
private static bool TokensEqual(string? a, string? b)
{
    byte[] ba = Encoding.UTF8.GetBytes(a ?? "");
    byte[] bb = Encoding.UTF8.GetBytes(b ?? "");
    return CryptographicOperations.FixedTimeEquals(ba, bb);
}
```

But the crucial design choice is asymmetric authority between receiving and transmitting. Viewing the radio is relatively harmless; keying the transmitter is not. So the command dispatcher enforces a rule that reads almost like a motto: 'KEYING requires authentication; UN-keying is always allowed.' An un-authenticated viewer can watch and listen, but cannot key — and if they somehow held a key down, un-keying is never blocked. The state object reinforces it from the other side: `txAvailable` is true only when audio TX exists *and* this client is authenticated, so an open (token-less) server never even offers a Talk button. Keying is the privileged act, and it is fenced on every path.

> **Why it matters** — A web server that can transmit on a licensed radio is a serious responsibility — the control operator answers for every emission. Making transmit the one thing that always requires authentication, while leaving un-key and receive open, puts the strictest gate exactly where the stakes are highest and the loosest where they are lowest. It is the same fail-safe direction as Chapter 8's blank-token-fails-closed: the dangerous capability is the hardest to reach.


## RX and TX Audio in a Browser

Audio was added without breaking the no-dependency rule, and the transport choice reflects that: PCM straight over the WebSocket as binary frames, not Opus/WebCodecs. The reasoning was simplicity, universal phone support, and offline operation — every browser can play raw PCM through WebAudio, where WebCodecs support is uneven. Receive audio is captured at 44.1 kHz and decimated to about 11 kHz before sending, because voice-grade radio audio needs little bandwidth and a phone over Wi-Fi appreciates the smaller stream:

```
int outCount = samples.Length / AudioDecimation;  // 44100 / 4 = 11025 Hz
// ... average each group of AudioDecimation samples into one
short v = (short)(sum / AudioDecimation);
```

Transmit is the reverse — the browser captures the microphone and streams PCM back — and it carries a hard single-transmitter rule. The server tracks a `_txOwner`; while one session owns transmit, another's attempt is refused, so two phones cannot cross-key one radio. And as with everything that keys, PTT is always released on disconnect. The transmit path still runs through `Transceiver.SetPttAsync`, so `TransmitInhibited` applies here exactly as it does to the beacon or the keyer — there is no audio-shaped hole in the transmit guard.


## The HTTPS Twist (and Why)

There is a real-world obstacle to microphone transmit: browsers only grant microphone access over a secure context — HTTPS or localhost. Over plain `http://` on a LAN, 'Hold to Talk' is blocked by the browser itself, not by the app. The answer is an optional self-signed HTTPS listener, generated in-process with no external tools or files:

```
using var cert = req.CreateSelfSigned(now.AddDays(-1), now.AddYears(5));
return X509CertificateLoader.LoadPkcs12(cert.Export(X509ContentType.Pfx), null,
    X509KeyStorageFlags.Exportable);
```

The certificate is created at runtime and round-tripped through a PFX so that `SslStream` can use its private key on every platform (a portability wrinkle the comment calls out). When HTTPS is on, each accepted connection is wrapped in an `SslStream` and the identical HTTP/WebSocket logic runs over it — which is why the read/write helpers take a `Stream`, not a `NetworkStream`. The browser shows a one-time self-signed-certificate warning the operator accepts; the link is then encrypted, though by an untrusted issuer. That is the same honest security posture as Phase 9: the token authenticates, HTTP is for a trusted LAN or VPN, and HTTPS encrypts the link without pretending to be CA-verified.

> **Jargon, in plain words** — A **secure context** is a page the browser considers safe (HTTPS or localhost); some capabilities, including the microphone, are only offered there. A **self-signed certificate** encrypts the connection but is not vouched for by a certificate authority, so the browser warns once. `SslStream` is .NET's TLS wrapper around a raw socket.


## Owning the Serial Port

One operational constraint is worth a maintainer's attention. In headless web mode the server's `Transceiver` *polls* the radio, which means it owns the serial port. It therefore cannot coexist with the Phase 9 raw-CI-V relay (`CivTcpServer`) on the same radio at the same time — `--webport` replaces `--civserver`, it does not run beside it. Running both simultaneously would need a CI-V multiplexer that does not yet exist. This is not a bug; it is a direct consequence of two different remote features both wanting to be the one thing talking to the serial port, and the honest resolution is to pick one per run rather than pretend they can share.

> **Design takeaways** — The web remote is a full control surface — state, waterfall, RX audio, mic TX — built on a bare `TcpListener` with zero web-framework dependencies so it runs on a field Pi and offline. The WebSocket accept-key is isolated and RFC-tested; the page is one self-contained file; audio is plain PCM over the socket. Transmit is the privileged act, fenced behind authentication on every path and routed through the guarded `Transceiver`; HTTPS exists to unlock the browser mic, with an in-process self-signed cert.

> **Maintainer's rule** — Keep every radio path through the `Transceiver` — the layering is the transmit-safety guarantee; a direct serial write from here would silently bypass `TransmitInhibited`. Keep keying authenticated and un-keying always allowed. Keep the page dependency-free (no CDN) so field/offline use survives. And remember web mode owns the serial port: it and the Phase 9 relay cannot share one radio without a multiplexer.


# 12. Logging & Backup-of-Record

*The QsoLogger is the resilient backup of record for every contact — a durable file written before anything else, a strict never-lose-a-QSO commit order, and standard ADIF export, all independent of whether any external logging program is alive.*

> **What this is / What it's for** — The `QsoLogger` is the single most philosophically important service in the program. In emergency communications, a logged contact must never be lost because some other program was down. This chapter shows how that principle — 'our own log is the backup of record' — is enforced concretely in code: a durable file created up front, a commit order that writes to disk before memory, and strict isolation from every external integration.

> **In one sentence** — `QsoLogger` writes each contact to a durable timestamped ADIF file *before* adding it to the in-memory list, so a crash, a disk error, or a dead external program can never cost a logged QSO — the local log is the backup of record, and everything else is a best-effort addition on top of it.


## The Principle Behind the Code

CLAUDE.md states the design principle in capital letters: IcomRigControl's own `QsoLogger` is the resilient backup of record for all logged QSOs, independent of whether HRD Logbook, N1MM, or any other external program is running, reachable, or healthy. Integrations with those programs are one-way, best-effort additions — never a dependency the local log needs, and never a gate that could cause a QSO to go unrecorded if the external program is down. This mirrors the operator's EMCOMM discipline — always have a backup plan — applied to logging. The rest of this chapter is how that sentence becomes code, because a principle that lives only in a comment is not a guarantee.

> **Jargon, in plain words** — A **QSO** is a two-way radio contact. **EMCOMM** is emergency communications — operating when normal infrastructure is down, where losing a record can have real consequences. **Backup of record** means the authoritative copy that survives everything else failing. **ADIF** (Amateur Data Interchange Format) is the standard text format every ham logging program can read and write.


## Two Constructors, Two Guarantees

The logger has two constructors, and the difference between them is the difference between a convenience and a guarantee. The in-memory-only constructor takes just the `Transceiver` and keeps the log in RAM — used by tests and callers that do not need persistence. The persistent constructor takes a log directory and does something decisive at the moment of construction:

```
public QsoLogger(Transceiver transceiver, string logDirectory)
{
    _transceiver = transceiver;
    Directory.CreateDirectory(logDirectory);
    var fileName = $"qsolog_{DateTime.Now:yyyyMMdd_HHmmss}.adi";
    SessionFilePath = Path.Combine(logDirectory, fileName);
    File.WriteAllText(SessionFilePath, AdifWriter.GenerateHeader());
    _sessionFileHeaderWritten = true;
}
```

The durable session file is created and its ADIF header written immediately, before a single QSO exists — not lazily on first log, and emphatically not on manual export. By the time the operator makes their first contact, the file is already there waiting. The running app uses this constructor, pointed at a folder under the user's Documents, so every real session is persistent from the first second. Writing the file up front means there is no 'the file didn't exist yet' failure mode at the moment a QSO needs saving.


## The Commit Order That Cannot Lose a QSO

The heart of the whole principle is a four-line method, and the order of its two writes is the entire point. `Commit` writes to the durable file *first*, and only if that succeeds does it add the QSO to the in-memory list:

```
private void Commit(QsoRecord qso)
{
    lock (_logLock)
    {
        if (SessionFilePath != null && _sessionFileHeaderWritten)
            File.AppendAllText(SessionFilePath, AdifWriter.FormatQso(qso) + Environment.NewLine);
        _qsos.Add(qso);
    }
}
```

The method's own comment explains why this order and not the other: 'the durable session file is the backup of record, so it is written FIRST; only if that append succeeds is the QSO added to the in-memory list. If the append throws (disk full, file locked by a cloud-sync client or antivirus), the exception surfaces to the caller and nothing is half-committed.' Think about the alternative order — memory first, then file. A disk error would then leave a QSO that exists only in RAM, shown in the UI as logged but absent from the file that survives a crash: a phantom the operator trusts but will lose. By writing the durable copy first, a failure fails loudly and atomically — the caller can retry, and the in-memory list and the file never disagree. The safe thing and the persistent thing are the same write, and it happens first.

> **Why it matters** — This is the difference between a log that is 'usually saved' and one that is a backup of record. If memory were updated first, the dangerous outcome (a contact that looks logged but was never written to disk) would be the silent one. Writing disk-first makes the durable copy the source of truth and turns any persistence failure into a visible, retryable error instead of invisible data loss — exactly the right direction for EMCOMM.


## Logging and Auto-fill

`LogQso` is the normal entry point. The operator supplies the human parts of a contact — callsign, signal reports, name, grid, notes, contest exchange — and the logger fills the radio parts from the live `Transceiver` at the instant of the call, so the frequency, band, and mode are always exactly what the radio was on, never a stale typed value:

```
var qso = new QsoRecord(
    Callsign: callsign.ToUpperInvariant(),
    FrequencyMHz: _transceiver.FrequencyHz / 1_000_000.0,
    Band: Bands.FromHz(_transceiver.FrequencyHz),
    Mode: _transceiver.Mode,
    DateTimeUtc: DateTime.UtcNow,
    /* ...operator-supplied fields... */
);
```

`QsoRecord` is an immutable record — a contact, once logged, is a fact that does not mutate. The band is derived through the shared `Bands.FromHz` helper, the same one the DX-spot analyzer uses, so a contact and a spot are always classified into bands identically. The timestamp is UTC, as all ham logging is, and the callsign is normalized to upper case so dupe checks and exports are consistent.


## The Received-QSO Path

There is a second way a QSO enters the log, and keeping it separate is important. When a contact arrives over UDP from N1MM, WSJT-X, or HRD (Chapter 13), it already carries its own correct frequency, mode, and timestamp — captured by whichever program made the contact — so it must *not* be re-stamped with this instance's live radio state:

```
public void LogReceivedQso(QsoRecord qso)
{
    Commit(qso);
}
```

`LogReceivedQso` bypasses the auto-fill and commits the record as received. Crucially, it goes through the exact same `Commit` — so a QSO handed over by an external program gets the identical disk-first durability guarantee as one the operator typed. The external program is the *source* of that contact, but IcomRigControl's own file is still its backup of record. The integration adds to the local log; it never replaces or gates it.


## The Snapshot Property and Concurrency

Two threads can log at once — the UI thread when the operator saves a contact, and the UDP listener thread when an external program reports one. Every access to the list is therefore serialized by `_logLock`, and the public `Qsos` property hands out a *copy* taken under that lock rather than the live list:

```
public IReadOnlyList<QsoRecord> Qsos
{
    get { lock (_logLock) return _qsos.ToList(); }
}
```

The comment states the hazard it prevents: callers (UI binding, dupe checks, ADIF export) 'can never enumerate the list while another thread — e.g. the UDP contact listener — is appending to it.' Returning a snapshot means a consumer iterating the log cannot throw a collection-modified exception mid-enumeration, and the file append inside `Commit` cannot interleave with another thread's append. The lock is small and the copy is cheap; the correctness it buys — no corruption, no torn reads, concurrent logging from two sources — is not.


## ADIF: the Portable Format

The durable file and the manual export are both ADIF, produced by `AdifWriter`, because ADIF is the lingua franca every ham logger reads. That choice is what makes the backup of record genuinely useful rather than a private silo: the session file the app wrote QSO-by-QSO can be imported directly into HRD, LoTW, or any other logger later, with no conversion. `ExportToAdif` writes the whole in-memory log on demand, also under the lock. The emphasis throughout is that the file is standard and self-contained — if IcomRigControl itself went away tomorrow, every logged contact would still be in a plain, universally readable text file.


## ADIF Import: Folding In Other Programs' Logs

Export has an inverse. `AdifReader.Parse` reads an ADIF document back into `QsoRecord`s, and `QsoLogger.ImportFromAdif` folds them into the log — so a contest run done entirely in N1MM+, an existing HRD logbook, or a WSJT-X session can be pulled into the backup of record, not just the contacts made live while IcomRigControl was running. The reader is the exact inverse of `AdifWriter`: ADIF declares each value's length as a UTF-8 **byte** count, so the reader advances by bytes, not characters, which is why a value like `José` (five bytes, four characters) and every field after it still line up:

```
// length is a BYTE count; read that many bytes, then decode as UTF-8
int byteLen = int.Parse(lengthText);
var valueBytes = bytes[cursor..(cursor + byteLen)];
string value = Encoding.UTF8.GetString(valueBytes);
```

The reader clears header fields at `<EOH>`, emits a record at each `<EOR>`, skips any record with no callsign, and never throws on malformed input — a stray unterminated tag or a bogus length just ends that record rather than taking down the import. `ImportFromAdif` then commits each parsed QSO through the *same* `Commit` path as everything else, so imported contacts reach the durable session file too, and de-duplicates as it goes:

```
private static bool IsSameContact(QsoRecord a, QsoRecord b) =>
    a.Callsign.Equals(b.Callsign, StringComparison.OrdinalIgnoreCase) &&
    a.Band.Equals(b.Band, StringComparison.OrdinalIgnoreCase) &&
    a.Mode.Equals(b.Mode, StringComparison.OrdinalIgnoreCase) &&
    Math.Abs((a.DateTimeUtc - b.DateTimeUtc).TotalMinutes) < 1.0;
```

The one-minute window absorbs the small clock differences between two programs logging the same contact. Because each committed QSO joins `_qsos`, later rows in the same file are deduped against the ones already imported (a file that lists a contact twice adds it once), and re-importing a file — or importing one that overlaps the live UDP mirror from Chapter 13 — can't create doubles. The method returns an `AdifImportResult(Found, Imported, Duplicates, Error)`; a read failure comes back as `Error` rather than an exception, keeping the same never-throw posture as the rest of the logger.

> **Why import goes through Commit** — It would be easier to append imported records straight to the in-memory list. Routing them through `Commit` instead means imported contacts get the identical disk-first durability guarantee as typed ones — the backup of record stays whole no matter how a contact got into it. The source of a contact (typed, received over UDP, imported from a file) varies; the durability does not.


## The Contest Scoring Model

Contest support is split cleanly into data and computation. A `ContestDefinition` is the runtime description of one contest — exchange labels, allowed bands, a compiled `PointsForMode` delegate, a multiplier strategy and scope, a dupe rule, and scoring metadata. `ContestScoreCalculator.CalculateScore` walks the log once and turns a definition plus the QSOs into a `ContestScoreResult`: total QSO points, the QSO count, the set of distinct multipliers, and — only where it can be computed honestly — a claimed score.

Multipliers are modeled as a strategy that maps each QSO to zero or more string *keys*; the number of distinct keys is the multiplier count. The strategies cover the real contest families: `ExchangeToken` (the last token of the received exchange — Field Day's section, 10-Meter's state), `Grid` (a 4-character Maidenhead locator, for VHF), `ZoneAndCountry` (a CQ zone plus the callsign's DXCC entity, for CQ WW), `Country` (the worked entity excluding the home entities, for ARRL DX), and `Prefix` (the WPX prefix of the callsign). A `MultiplierScope` of `Total`, `PerBand`, or `PerMode` is applied by prefixing each key with the band or mode before the distinct count, so 'the same entity on two bands counts twice' falls out of the set arithmetic:

```
foreach (var key in MultiplierKeys(contest.MultiplierStrategy, qso))
    multipliers.Add(ScopeKey(contest.MultiplierScope, qso, key));

int? claimedScore = contest.ClaimedScoreValid
    ? totalPoints * multipliers.Count
    : null;
```

> **An honest score beats a wrong one (never guess)** — `ClaimedScoreValid` is the honesty switch, and it is the direct application of CLAUDE.md's 'never guess a technical value' rule to scoring. It is true only when a contest's real final score is simply points × multipliers AND both are computable from the log — RTTY Roundup, 10-Meter, International DX, the Illinois QSO Party. It is false for Field Day and Winter Field Day (whose score adds a power/objective multiplier) and for VHF, CQ WW, and CQ WPX (whose per-QSO points depend on continent/band geography the app doesn't resolve). When false, `ClaimedScore` is null and the UI shows the true QSO and multiplier tallies plus a `ScoreNote` instead of a fabricated number. The WPX prefix helper (`WpxPrefix.Of`) is itself a never-guess case: it implements the published prefix rules and is unit-tested against the canonical examples (K5ZD→K5, 2E0ABC→2E0, W1AW/4→W4, PA/K5ZD→PA0, RAEM→RA0).


## The Editable Contest Catalog

Because contest rules change year to year, the catalog is not hard-coded data the operator can't reach. `ContestRule` is the JSON-serializable form of a definition; `ContestCatalog` holds the verified built-in rules (each carrying an `OfficialRulesUrl` and a `RulesVerifiedOn` date) and, on first run, seeds them to an editable `contests.json` under the user's Documents folder alongside a `contests.README.txt`. `Load` reads that file and compiles each rule to a `ContestDefinition`, with a fallback that is the whole point of the design:

```
var rules = JsonSerializer.Deserialize<List<ContestRule>>(json, JsonOptions);
if (rules is { Count: > 0 })
    return rules.Select(r => r.ToDefinition()).ToList();
// ...any failure falls through to:
return _builtIn.Select(r => r.ToDefinition()).ToList();
```

A missing, unreadable, invalid, or empty file never breaks the logger — it silently falls back to the built-in rules, so a bad hand-edit can't take contesting down, and deleting the file regenerates a fresh correct copy. `ToDefinition` parses the strategy/scope enum text resiliently (unknown text falls back to a safe default) and compiles `PointsByMode` + `DefaultPoints` into the `PointsForMode` delegate the calculator calls. This mirrors `SettingsService`'s resilient-load discipline: configuration the user can edit, that degrades to a safe default rather than failing.

> **Jargon, in plain words** — A **multiplier** in contesting is something you can work once for extra score weight — a section, a state, a grid, a DXCC entity, or a callsign prefix — and your score is (QSO points) × (number of multipliers). A **WPX prefix** is the letters-and-digit lead of a callsign (K5ZD → K5). A **DXCC entity** is a 'country' for award purposes, resolved here from the callsign by `DxccResolver`.


## Per-QSO Audio, Best-effort

The logger can attach a short audio recording of each contact, via an injected `IQsoAudioSource` (the Band DVR implements it). This is a feature, and it is deliberately subordinate to the backup-of-record rule — an audio-save failure is never allowed to block the log write:

```
// Never let an audio-save failure block the log write (backup-of-record discipline).
string? audioFile = null;
try { audioFile = AudioSource?.SaveQsoAudio(callsign); } catch { }
```

The pattern is the general shape of every addition layered on top of the core log: wrapped in a try/catch, its failure swallowed into a null, never propagated to the commit. The contact is logged whether or not the audio clip was saved. This is the same relationship the external integrations have to the log, expressed in miniature — the nice-to-have can fail freely, the must-not-lose cannot.

> **Design takeaways** — The backup-of-record principle is enforced by code, not just stated: the durable ADIF file is created at construction, written to before memory on every commit, and shared with the identical durability for both operator-typed and externally-received QSOs. Logging is concurrency-safe via a lock and snapshot copies; the format is portable ADIF so the log outlives the app; and every add-on (per-QSO audio, external integrations) is best-effort and can never block or lose a contact.

> **Maintainer's rule** — Never reorder `Commit` to touch memory before the file — disk-first is the whole guarantee. Never make any external integration a precondition for logging, and never let an add-on's failure propagate into the commit (wrap it, swallow it to null). Keep every list access under `_logLock` and keep handing out snapshot copies. If you change the record or the ADIF output, keep it standard and keep the session file importable — the log must be useful even if this program disappears.


# 13. External Integrations

*Callsign lookup, LoTW via ARRL's own TQSL, and a reverse-engineered HRD Logbook bridge — three integrations that share one rule: they add to the local log, never gate it, and they never throw.*

> **What this is / What it's for** — IcomRigControl talks to the outside ham-radio world: it looks up callsigns (QRZ, HamQTH, Callook), uploads to ARRL's Logbook of the World, and reads/writes Ham Radio Deluxe's log database. This chapter covers all three, and the single discipline they share — every one is a best-effort addition on top of the local backup-of-record log (Chapter 12), structurally unable to throw an exception back into logging or to make a contact depend on an external service.

> **In one sentence** — Every external integration returns a result object instead of throwing, delegates anything that isn't ours to own (ARRL's signing goes to ARRL's TQSL), and sits strictly on top of the local log — so a dead network, a missing tool, or a changed third-party schema degrades a convenience, never the record of a contact.


## The Shape Every Integration Shares

Before the specifics, the pattern, because it is the same three times. Each integration (1) exposes a narrow interface or small class, (2) returns null or a result object on any failure rather than throwing, and (3) is a layer *on top of* the always-reliable local ADIF log, never a replacement or a precondition. This is the backup-of-record principle of Chapter 12 seen from the outside: the local log must function whether or not any of these services is reachable, so each is built so its worst case is 'this convenience did nothing,' never 'logging broke.'

> **Jargon, in plain words** — **Callsign lookup** turns a call like W1AW into a name and location. **LoTW** (Logbook of the World) is ARRL's confirmation service — both operators upload a contact and it is confirmed for awards. **TQSL** is ARRL's official tool that cryptographically signs a log before upload. **HRD** (Ham Radio Deluxe) is a popular commercial logging program with a local SQLite database.


## Callsign Lookup: an Interface That Cannot Throw

Three different lookup services (QRZ.com, HamQTH, Callook.info) sit behind one interface, so the UI and logger consume them interchangeably. The interface's contract is unusual and deliberate — its implementations are *forbidden* to throw:

```
/// Looks up a callsign. Returns null if not found, on any network error,
/// or if the response could not be parsed — never throws.
Task<CallsignInfo?> LookupAsync(string callsign);
```

'Implementations must never throw — a failed or unavailable lookup returns null, never an exception, so a lookup failure never blocks manual QSO logging.' The reasoning is direct: callsign lookup is a convenience that pre-fills a name and grid. If a flaky QRZ connection could throw, a network hiccup during a contact could interrupt the one thing that must always work — writing the QSO down. By making null the only failure mode, the caller writes one simple branch (got info, or didn't) and logging is never at the mercy of a web service. The common `CallsignInfo` record gives all three sources one result shape, so swapping providers changes nothing upstream.


## LoTW: Delegate the Part That Isn't Ours

Uploading to Logbook of the World requires the log to be cryptographically signed with the operator's ARRL certificate. IcomRigControl does not do that signing — and the fact that it refuses to is a deliberate, stated boundary: 'this class never reimplements ARRL's certificate or signing logic.' Signing is delegated entirely to ARRL's own TQSL tool, and `LotwBridge` orchestrates sign-then-upload, returning a result at every step rather than throwing:

```
var signResult = await _tqslRunner.SignAdifFileAsync(adifFilePath, signedPath);
if (!signResult.Success)
    return new LotwUploadResult(false, signResult.Message ?? "TQSL signing failed.");
// ...then HTTP-upload the signed .tq8 to LoTW
```

Reimplementing a security-sensitive signing scheme would be both error-prone and wrong — TQSL is the ARRL-sanctioned tool, and duplicating its certificate handling would risk producing invalid or insecure signatures. Delegating to it is the never-guess discipline applied at the level of a whole subsystem: use the authoritative implementation, do not re-derive it. `LotwBridge` 'never throws — failures at any step are returned as a non-success `LotwUploadResult` with an explanatory message,' so a signing or upload problem surfaces as a readable message, not a crash.


## The TQSL Seam and Testability

TQSL is launched through an interface, `ITqslProcessRunner`, for a practical reason stated in its summary: 'Isolated behind this interface so `LotwBridge` is testable without TQSL actually installed.' This is the same transport-seam idea as `ICivTransport` in Chapter 4, applied to an external process. CI machines do not have ARRL's TQSL installed and could not sign with a real certificate anyway; by putting the process launch behind an interface, a test substitutes a fake runner and exercises all of `LotwBridge`'s orchestration — the sign-failed branch, the file-not-found branch, the upload path — with no real tool present. The one piece that genuinely must shell out to an external binary is isolated to the single smallest class that does only that.

> **Why it matters** — Two different hard-to-test things — a web service and an installed external tool — are both tamed the same way: put the untestable edge behind a narrow interface and make the logic above it return results, not throw. The result is that the orchestration (which branch runs when signing fails, when the file is missing, when upload errors) is fully covered by tests, while the genuinely external part is a thin, swappable shim.


## The HRD Bridge: Reverse-Engineered and Defensive

The most defensive integration by far is the Ham Radio Deluxe bridge, and for good reason: it reads and writes another commercial program's live SQLite database, whose schema is reverse-engineered and officially undocumented. Its summary states its station in the hierarchy plainly: it 'is a bonus convenience layer on top of the always-reliable ADIF export path — never a replacement for it, and it must never throw or corrupt HRD's live database.' Two things could go wrong — the schema could differ from what we expect, or we could damage a file the user's other program depends on — and the bridge is built to make both impossible to turn into a failure.


## Discovering a Schema That Moves

HRD's schema changes between versions. The v6.9/6.10 rewrite renamed the contacts table from `TABLE_HRD_CONTACTS_V01` to `_V07`, uppercased the column names, and changed the file extension. Hardcoding a table name would have broken the moment the user updated HRD. Instead the bridge *discovers* the table at runtime from the database's own catalog:

```
versioned.CommandText =
    "SELECT name FROM sqlite_master WHERE type='table' " +
    "AND upper(name) LIKE 'TABLE_HRD_CONTACTS_V%' ORDER BY name DESC LIMIT 1";
// ...fallback: any table whose name contains CONTACT
```

It takes the newest versioned contacts table, and if none matches, falls back to any table whose name contains CONTACT — so it survives both the known version bump and a plausible future one. Two details show the care: the comment notes that SQLite identifiers are case-insensitive, so the lowercase `col_*` queries still match HRD's new uppercase columns without change; and the table name is taken from the database's own `sqlite_master`, never from user input, so interpolating it into a query is safe from injection. This is the never-guess rule again — read the real schema from the live database rather than assuming a version.


## Read-only, and Never Corrupt

Where the bridge only needs to read — feeding award tracking and 'new one!' spot alerts from HRD's worked history — it opens the database read-only and treats every possible failure as simply 'not available':

```
using var connection = new SqliteConnection($"Data Source={_databasePath};Mode=ReadOnly");
// ...
catch
{
    // Any failure (locked file, corrupt database, permissions,
    // unexpected schema) means "not available" — never throw.
    return false;
}
```

`Mode=ReadOnly` is a guarantee at the connection level that a read path cannot alter HRD's file. `IsAvailable` exists precisely so the app can decide whether to even offer the bridge, by checking that the file exists and has a recognizable contacts table — without writing anything. And every method catches broadly: a locked file (HRD has it open), a corrupt database, a permissions problem, or an unrecognized schema all resolve to a quiet 'not available' or an empty result. The write path returns a result with the reason rather than throwing.

Writing is `HrdLogWriter`'s job. It listens to `QsoLogger.QsoLogged` (so only contacts logged live here, after they are safe in the local log), works on a background thread one contact at a time, and copies HRD's logbook with SQLite's own backup before the first write of a run. `HrdSqliteBridge.WriteQso` then writes only to a table it recognizes: `TABLE_HRD_CONTACTS_V07` or newer, with an `INTEGER PRIMARY KEY`, whose newest contact is stored the way HRD's own Logbook Validator page describes (dates `YYYY-MM-DD`, times `HH:MM:SS`, frequency in whole Hz). Anything else is refused with a reason, shown on the main window's Integrations line.


## Why None of This Can Break Logging

Step back and the three integrations tell one story. Callsign lookup returns null on failure; LoTW returns a result object and delegates signing to TQSL; the HRD bridge returns false or empty and opens read-only. Not one of them can throw an exception into the logging path, and not one of them is a precondition for recording a contact. They are, exactly as CLAUDE.md requires, one-way best-effort additions — the local ADIF log is written first and always (Chapter 12), and everything in this chapter is something extra that happens, or harmlessly doesn't, afterward.

> **Design takeaways** — Three integrations, one discipline: never throw into logging, never gate a contact on an external service, and delegate anything authoritative (ARRL's signing) to its real owner. Lookup sources hide behind one non-throwing interface; LoTW isolates the TQSL process behind a seam so the orchestration is testable; the HRD bridge discovers its schema at runtime, opens read-only, and swallows every failure as 'not available.' All sit strictly on top of the backup-of-record log.

> **Maintainer's rule** — Keep every integration non-throwing and best-effort — a new lookup source still returns null on failure, a new upload path still returns a result object. Never reimplement ARRL's signing; keep it behind `ITqslProcessRunner`. For HRD, keep discovering the table from `sqlite_master`, keep read paths `Mode=ReadOnly`, and never let a write throw or corrupt the live file. If an integration ever becomes something logging waits on, the backup-of-record principle is broken.


# 14. Transmit Safety

*One provable 'won't transmit' guarantee enforced at a single choke point, a transmit primitive that always unkeys, and an automatic rig-saver — the three layers that make keying a licensed transmitter from software safe.*

> **What this is / What it's for** — Keying a transmitter is the one thing this program does that has legal and physical consequences — an unintended transmission can violate the operator's license or damage the radio. This chapter covers the three layers of transmit safety: the single central guard (`TransmitInhibited`) that can block all keying provably, the `AudioTransmitter` primitive that can never leave the radio stuck keyed, and `SwrProtection`, which trips automatically to save the finals from a bad antenna.

> **In one sentence** — All keying funnels through `Transceiver.SetPttAsync`, which refuses to key when `TransmitInhibited` is set but always allows un-keying; `AudioTransmitter` guarantees an unkey via try/finally; and `SwrProtection` watches the SWR meter and trips the inhibit automatically on a fault.


## Why Transmit Is Special

Everything else in this program reads, decodes, logs, or displays — none of it has a consequence worse than a wrong number on screen. Transmitting is different. The operator is legally the control operator responsible for every emission, a stuck transmitter can interfere with others and overheat the radio, and a high standing-wave ratio into a bad antenna can destroy the final amplifier. So transmit is not treated as just another command. It has its own guarantee, its own primitive, and its own automatic protection, and this chapter is about all three.

> **Jargon, in plain words** — **Keying** / **PTT** (push-to-talk) means switching the radio from receive to transmit. **The finals** are the radio's final power-amplifier stage — the expensive part that a bad antenna match can destroy. **SWR** (standing-wave ratio) measures how well power is getting into the antenna; a high SWR means power is reflecting back into the radio. **Un-keying** is returning to receive.


## The One Choke Point: SetPttAsync

The foundation of transmit safety is that there is exactly one method that puts the radio into transmit, and everything that keys goes through it. `Transceiver.SetPttAsync` is that choke point, and the `TransmitInhibited` property is the guard it checks:

```
public async Task SetPttAsync(bool transmit, CancellationToken ct = default)
{
    // Receive-only guard: refuse to KEY (always allow un-key, for safety).
    if (transmit && TransmitInhibited) return;
    var frame = _builder.SetPtt(transmit);
    await _transport.WriteAsync(frame, ct);
    PttActive = transmit;
    PttChanged?.Invoke(this, transmit);
}
```

The property's own comment states the guarantee in the strongest terms: when `TransmitInhibited` is true, 'this Transceiver refuses to KEY the radio through ANY path... This is the central, provable "won't transmit" guarantee.' The word that matters is *provable*. Because there is a single method that keys, and it checks one flag, 'the radio will not transmit' is not a hope spread across the codebase — it is one conditional in one place. An unmissable red banner on the dashboard shows when the inhibit is engaged, so the state is never hidden from the operator.


## Key-blocked, Un-key Always Allowed

The guard is deliberately asymmetric, and the asymmetry is a safety property, not an oversight. The condition is `if (transmit && TransmitInhibited) return;` — it blocks only the *key* direction. A request to un-key (`transmit == false`) sails straight through even when the inhibit is engaged. This is the correct direction for a fail-safe: the dangerous action (start transmitting) is what gets blocked, and the safe action (stop transmitting) is never obstructed, so turning on the inhibit can never trap the radio in a keyed state. It is the same principle as Chapter 11's 'keying requires auth, un-keying always allowed,' here at the lowest level.

> **Why it matters** — A guard that blocked un-keying too would be worse than no guard — it could leave the transmitter stuck on at the exact moment you most want it off. By blocking only the key direction, engaging the inhibit is always safe to do, from any state, instantly. The safe operation is never gated; only the consequential one is.


## Every Keying Path Honors the Guard

A single choke point only works if nothing keys around it, and the `Transceiver` is written so every transmit-capable command checks the guard. PTT, the CW keyer, and voice-memory playback each test `TransmitInhibited` before emitting:

```
public Task SendCwMessageAsync(string text, ...)
{
    if (TransmitInhibited) return Task.CompletedTask; // receive-only
    /* ...build and send CW command 17... */
}

public Task SendVoiceMemoryAsync(int slot, ...) =>
    TransmitInhibited ? Task.CompletedTask // receive-only
                      : _transport.WriteAsync(_builder.SendVoiceMemory(slot), ct);
```

And the features that key *indirectly* inherit the guard for free, because they transmit by calling `SetPttAsync` rather than talking to the transport themselves: the APRS beacon, RTTY audio transmit, remote-audio TX, and the web remote's PTT all key through the one guarded method. The comment on `TransmitInhibited` names them precisely — 'the beacon and remote-audio TX, which key via SetPttAsync.' This is why CLAUDE.md's rule is phrased as it is: new TX-causing code must route through the guarded `Transceiver` methods. Follow that rule and the new feature is safe automatically; break it and you have cut a hole in the one guarantee.


## The Transmit Primitive That Always Unkeys

The second layer addresses a different hazard: not 'should we key?' but 'what if we key and then something throws before we unkey?' Any feature that transmits generated audio (RTTY, the APRS beacon) uses `AudioTransmitter`, whose entire reason to exist is that it can never leave the radio keyed:

```
try
{
    await _transceiver.SetPttAsync(true); // no-op if TransmitInhibited
    await Task.Delay(pttSettleMilliseconds);
    await _player.PlayAsync(audio, sampleRateHz, audioDeviceName);
}
finally
{
    await _transceiver.SetPttAsync(false); // always release
}
```

The discipline is key-first, settle, play, and then *always* unkey via `finally` — so even if playback throws, the radio returns to receive. Its summary names the real hazard plainly: 'leaving the transmitter stuck on is the real hazard this class exists to prevent.' It also acquires a gate so two transmissions cannot overlap (returning false rather than keying on top of an in-progress send), and because it keys through `SetPttAsync`, the inhibit still applies — the comment notes the key is a 'no-op if TransmitInhibited.' Two safety layers compose here: the primitive guarantees an unkey, and the choke point guarantees the key was allowed in the first place.


## SwrProtection: the Automatic Rig-Saver

The third layer acts without the operator. `SwrProtection` subscribes to the meter stream and, if SWR climbs past a threshold *while transmitting*, instantly unkeys and engages the inhibit to protect the finals:

```
private void OnMeter(object? sender, MeterSnapshot m)
{
    if (!ShouldTrip(Enabled, _rig.PttActive, m.SwrRatio, Threshold)) return;
    _ = _rig.SetPttAsync(false);      // unkey immediately
    _rig.TransmitInhibited = true;    // block further TX until the op clears it
    Tripped?.Invoke(m.SwrRatio);
}
```

Notice how it uses the first two layers rather than inventing its own mechanism: it unkeys through `SetPttAsync` and then *sets the very same `TransmitInhibited` flag* the operator's banner controls. After a trip, the radio is not just unkeyed — it is latched into receive-only until the operator fixes the antenna or tuner and clears the inhibit from the dashboard. A momentary high-SWR blip during a fault cannot be re-keyed into repeatedly; the fault stops transmission and keeps it stopped. The default threshold is 3:1, a sane protect-the-radio value, and the whole thing is off unless enabled.


## A Pure Decision, Separately Tested

The trip logic is factored into a pure static method so it can be tested exhaustively without a radio or a meter event:

```
public static bool ShouldTrip(bool enabled, bool transmitting, double swr, double threshold) =>
    enabled && transmitting && threshold > 0 && swr >= threshold;
```

Every condition is a guard against a false trip: it only fires when the feature is enabled, when the radio is actually transmitting (a high SWR reading while receiving is meaningless and must be ignored), when the threshold is a sane positive number, and when SWR has reached it. Pulling this into a pure function means the four-way decision is unit-tested directly — the same split-the-pure-logic-out pattern as the CW and RTTY decoders in Chapter 7 — while the event wiring around it stays trivially thin. A rig-saver that tripped spuriously would be worse than none (it would abort legitimate transmissions), so the exactness of this condition is itself a safety feature.


## Coexistence Without Coupling

`TransmitInhibited` has one more role worth understanding: it is how IcomRigControl shares a radio with another program (such as the companion APRS-Command) without any code coupling between them. When the other program should own transmit, the operator engages the inhibit; IcomRigControl then physically cannot key, by the guarantee above, while still receiving, showing meters, and logging. The guard 'knows nothing about APRS-Command,' as the design notes put it — it is a self-contained master switch, which is exactly what makes it a clean coexistence mechanism rather than a brittle inter-program handshake. One flag, one choke point, serves safety, licensing discipline, automatic fault protection, and multi-program coexistence all at once.

> **Design takeaways** — Transmit safety is three composed layers. `TransmitInhibited` is a single, provable 'won't key' guard checked at the one method that keys, blocking only the key direction so un-key is always safe. Every direct keying path checks it and every indirect one inherits it by routing through `SetPttAsync`. `AudioTransmitter` guarantees an unkey via try/finally. `SwrProtection` trips automatically on a fault, reusing the same unkey and the same inhibit flag, with its decision factored into a separately tested pure function.

> **Maintainer's rule** — Never key the radio except through `SetPttAsync` (or a method that does) — a direct transport write would bypass the one provable transmit guard. Keep the guard asymmetric: block keying, never block un-keying. Any new transmit feature keys through the guarded `Transceiver` and, if it plays audio, through `AudioTransmitter`'s always-unkey pattern. And keep `ShouldTrip` pure and exact — a rig-saver that trips on a receive-time reading or a bad threshold aborts real transmissions.


# 15. The UI Layer: MVVM & Avalonia Realities

*View-models that consume only Services and RigModel, every radio event marshaled to the UI thread, and a hard-won set of workarounds for real Avalonia 12 rendering bugs — written down so nobody rediscovers them the hard way.*

> **What this is / What it's for** — The UI is Avalonia (a cross-platform XAML framework) in the MVVM pattern. This chapter covers how the view layer is kept strictly on top of the Services and RigModel layers, how live radio events reach the screen safely across threads, and — most valuably for a maintainer — the specific Avalonia 12 rendering bugs this project hit and the exact workarounds now encoded as house rules, so they are never rediscovered by accident.

> **In one sentence** — View-models consume only Services and the `Transceiver`, every radio event is marshaled onto the UI thread via `Dispatcher.UIThread.Post`, and a documented set of Avalonia 12 workarounds (ToggleButton over CheckBox, the full three-selector style set, dedicated converters, double `InvalidateVisual`) is treated as non-negotiable because each one fixes a real rendering bug.


## Layer 4, and What It May Touch

The UI is Layer 4 of the architecture from Chapter 1, and its boundary is strict: it consumes Services and RigModel, and it never touches CivEngine directly. A view-model may hold a `Transceiver` and call Services; it may not build a CI-V frame or open a serial port. This keeps every testable concern below the UI, where it can be exercised without a window, and leaves the view layer doing only view-layer work — binding properties, dispatching commands, drawing. The payoff shows throughout this book: nearly every class discussed so far was testable precisely because it lives below this line.


## View-models With the MVVM Toolkit

View-models use CommunityToolkit.Mvvm, whose source generators remove most of the MVVM boilerplate. A field annotated `[ObservableProperty]` generates a full change-notifying property; a method annotated `[RelayCommand]` generates an `ICommand`. `MainWindowViewModel` is the hub — it owns the `Transceiver`, builds its audio through the `AudioDevices` factory (Chapter 9), and exposes the observable properties the dashboard binds to:

```
public partial class MainWindowViewModel : ViewModelBase, IAsyncDisposable
{
    private readonly Transceiver _transceiver;
    private readonly IAudioPlayer _audioPlayer = AudioDevices.CreatePlayer();
    [ObservableProperty] private string _mode = string.Empty;
    // ...many more observable properties the dashboard binds to
}
```

The `partial` keyword is required because the generator emits the other half of the class. Using the toolkit rather than hand-written `INotifyPropertyChanged` keeps the view-models short and focused on behavior, and it means a new bound value is one attributed field, not a dozen lines of property plumbing.

> **Jargon, in plain words** — **MVVM** (Model-View-ViewModel) separates what is shown (View, the XAML) from the state and logic behind it (ViewModel). **Binding** connects a control to a view-model property so the two stay in sync. **CommunityToolkit.Mvvm** is a library whose code generators write the repetitive MVVM glue for you. The **UI thread** is the one thread allowed to touch on-screen controls.


## The UI-thread Rule

The radio's events fire on a background thread — the transport's read loop — but UI controls may only be touched from the UI thread. Every event handler that updates a bound property therefore marshals the update with `Dispatcher.UIThread.Post`, and the code says exactly why:

```
// Dispatcher.UIThread.Post or Avalonia throws "Call from invalid thread"...
_transceiver.FrequencyChanged += (_, hz) =>
    Dispatcher.UIThread.Post(() => { /* update bound properties */ });
_transceiver.ModeChanged += (_, mode) =>
    Dispatcher.UIThread.Post(() => Mode = mode);
```

Skip the marshaling and Avalonia throws 'Call from invalid thread' — a crash that appears only when a real radio pushes an update from its read loop, never in a quiet UI test. This is the view-layer counterpart to the backup-of-record and transmit guards: a rule that is easy to forget in one new handler and that fails in a way local testing will not reveal, so it is written into the code's comments and applied uniformly. The same pattern marshals the waterfall: the `WaveformUpdated` handler posts `Waterfall.PushSweep(waveform)` onto the UI thread.


## The Avalonia 12 Rendering Bugs

The hardest-won knowledge in the UI layer is a set of Avalonia 12 rendering bugs this project hit and diagnosed. They matter because they share a nasty signature: a control renders *wrong* or *invisible* rather than throwing, so nothing tells you it is broken except looking at the running app. The project investigated far enough to tie the 'control invisible until interaction' symptom to a filed upstream issue (AvaloniaUI/Avalonia#20726), and the decision — recorded in CLAUDE.md — was to stay on Avalonia 12 with known, tested workarounds rather than chase versions. Those workarounds are now coding standards, and the next sections are the important ones.

> **Why it matters** — A rendering bug that throws is a nuisance; a rendering bug that silently draws nothing is a trap, because every automated check can pass while the user sees a blank control. The only reliable detector is a human looking at the real app on the real platform — the same lesson as the macOS audio crash in Chapter 9. That is why these fixes were promoted from 'things we tried' to written rules: so they are applied by default and never have to be rediscovered by staring at an empty panel.


## ToggleButton Instead of CheckBox

The bluntest rule: do not use Avalonia's `CheckBox` — use a `ToggleButton`. The `CheckBox` was the third confirmed instance of the 'invisible until interaction' rendering bug (after the `DataGrid` and the waterfall image), and rather than fight it, the project swapped every checkbox for a `ToggleButton`, which renders reliably. There is a parallel rule for tabular data — prefer `ItemsControl` + `DataTemplate` over Avalonia's `DataGrid`, for the same reason. These are not stylistic preferences; they are 'this control has a rendering bug on our version, use the one that works' substitutions, and the CLAUDE.md 'what not to do' list names them explicitly.


## The Three-Selector Style Set

A `ToggleButton` only looks right if it is styled for *all three* of its visual states, and the house rule is that every one needs the complete set copied in full — the checked state, the hover state, and the checked-and-hovered state together:

```
<Style Selector="ToggleButton:checked /template/ ContentPresenter"> ... </Style>
<Style Selector="ToggleButton:pointerover /template/ ContentPresenter"> ... </Style>
<Style Selector="ToggleButton:checked:pointerover /template/ ContentPresenter"> ... </Style>
```

Omit the `:checked:pointerover` combined selector and the button reverts to an unstyled look the moment the pointer hovers over it while checked — a jarring flicker that looks like a bug because it is one, just in the styling rather than the framework. Each toggle gets the full trio, copied completely, every time. It is repetitive, and the rule deliberately forbids trying to be clever about sharing it, because a partial style set is exactly the kind of thing that looks fine until a specific state is reached.


## Dedicated Converters, Not Shared Ones

Where a toggle's label depends on its state, the project uses a small `IValueConverter` — and the rule is that each toggle gets its *own* dedicated converter, not a reused one. `LoggingButtonTextConverter` is the pattern:

```
bool logging = value is bool b && b;
return logging ? "Stop Activity Log" : "Start Activity Log";
```

It is trivial, and that is the point: a converter that encodes one button's two labels is obvious, correct, and impossible to break by changing another button. The temptation to build one parameterized text converter for every toggle is explicitly rejected in the coding standards, because a shared converter couples unrelated buttons and invites a change for one to quietly alter another. There are related rules for the harder binding cases — use an `IMultiValueConverter` with a `MultiBinding` for a per-row lookup against a view-model collection, and set a `ToggleButton`'s `IsChecked` binding to `OneWay` when a `Command` also drives the same property — each a specific fix for a specific misbehavior.


## The Theme System and a ColorPicker Gotcha

The look of the whole app is centralized so every window re-skins together. `App.axaml` declares a vocabulary of named brushes — `ThemeBg`, `ThemePanel`, `ThemeAccent`, `ThemeText`, `ThemeButton`, and so on — and every window binds to them with `DynamicResource` rather than hardcoding hex. A `ThemeManager` (in `IcomRigControl.UI/Theming`) swaps the actual values of those resources at startup and whenever the user saves a new choice in Settings, and sets the app's light/dark `RequestedThemeVariant`. Because the brushes are dynamic, changing their values re-paints every bound control live — the user picks a style, mode, and accent in Settings → Appearance and the app re-skins on Save, no restart.

The optional custom Light-mode background is a thin override on top of that: `ThemeManager` replaces only the `ThemeBg` value from `AppSettings.CustomLightBackground` when the mode is Light, leaving panels, text, and accent at the style's values so a user's color choice can never make text unreadable against its own panel. (The dashboard clock sits on a `ThemeLcd` panel for the same reason — its readability does not depend on whatever background the user picks.)

The wheel the user picks that color with is a `ColorView` from the `Avalonia.Controls.ColorPicker` package — and it came with exactly the silent-rendering trap this chapter is about. A package that ships controls also ships their control *theme*, and that theme must be registered or the control has no template and draws nothing. The fix is one line in `App.axaml`, alongside `FluentTheme`:

```
<StyleInclude Source="avares://Avalonia.Controls.ColorPicker/Themes/Fluent/Fluent.xaml"/>
```

Without it the Settings page showed an empty space where the wheel should be — no error, no log, nothing — precisely the 'invisible until you look' failure mode of the Avalonia rendering bugs above. The resource path was taken from the package assembly's own merged-dictionary list rather than guessed, per the never-guess discipline of Chapter 3.


## The Double-InvalidateVisual Waterfall Fix

The waterfall is a custom-drawn control backed by a `WriteableBitmap`, and it exposed a subtle repaint bug: invalidating the parent control alone did not reliably refresh the rendered image. The fix is to invalidate *both* the child image element and the control itself:

```
WaterfallImage.InvalidateVisual();
InvalidateVisual();
```

That double call, at the end of `PushSweep`, is the encoded form of a CLAUDE.md coding standard: 'Custom-drawn UI controls sometimes need an explicit InvalidateVisual() call on the specific child element, not just the parent UserControl.' On its own the second line looks redundant; it is not — without the `WaterfallImage.InvalidateVisual()` the freshly written bitmap pixels did not always appear. It is the most concrete possible example of this chapter's theme: a one-line workaround that is meaningless without the story behind it, which is why the story is written down beside it.


## Two Radios, Side by Side: the RadioPanel

Supporting two radios at once forced the single most structural change in the UI layer, and it is a clean illustration of why a per-radio surface belongs in its own component. Originally the whole per-radio surface — the VFO head, the waterfall hero, the scope controls, the meter strip, and the collapsible control drawer — lived directly inside `MainWindowViewModel` and `MainWindow.axaml`. You cannot show that twice. So it was extracted into a reusable `RadioPanelViewModel` + `RadioPanelView`, each bound to exactly one `Transceiver`. The main window now hosts the panel as a component and keeps only the station-level chrome for itself:

```
<views:RadioPanelView DataContext="{Binding Panel}"/>
```

`MainWindowViewModel` kept the things that belong to the station rather than to a radio — the menu and its `Open*` commands, the clock, voice, the master receive-only switch, the feature windows — and now exposes a `Panel` that is the per-radio view-model. With one radio there is no visible change at all; with a second radio enabled, a second `RadioPanelView` simply sits beside the first, each driving its own `Transceiver`. The lesson is the ordinary one about components: a surface woven through a window can't be reused, but a self-contained panel bound to one object can be shown as many times as there are objects.

> **Jargon, in plain words** — A **component** here is a self-contained view + view-model pair (`RadioPanelView` / `RadioPanelViewModel`) that can be dropped into a window more than once, each instance bound to its own data. **Station chrome** is the stuff that belongs to the whole station, not to one radio — the menu, clock, and master switches — which stays on `MainWindowViewModel`.


## The RadioManager and Focus

With two radios both receiving and drawing live, something has to arbitrate who owns the one pair of ears, the microphone, and the shared decode/keyer/web/Winlink windows. That is `RadioManager` (a pure Service in Layer 3). It holds the primary `RadioA` and an optional `RadioB`, tracks which one is `Focused`, and exposes `Focus(radio)` / `FocusOther()` and a `FocusChanged` event; the audio, mic, and shared windows follow the focused radio through a single swappable routing seam — deliberately one seam, so it can later become a stereo A-left/B-right split without touching everything else. A second radio is off by default, so a single-radio station behaves exactly as it always did.

The important part is a safety rule, and `RadioManager` enforces it mechanically rather than trusting every keying path to remember it: the non-focused radio is *always* held receive-only. `ApplyInhibit` is the whole guarantee — the focused radio follows the operator's own master receive-only choice, and the other radio is forced inhibited no matter what:

```
private void ApplyInhibit()
{
    Focused.TransmitInhibited = _userTransmitInhibited;
    if (Unfocused is { } other)
        other.TransmitInhibited = true;
}
```

So a stray macro, a push-to-talk, or a scheduled beacon can never key the radio you are not actively operating — the one you can't hear. `RadioManager` only reads and sets each `Transceiver`'s `TransmitInhibited` flag and tracks which radio is focused; it never keys anything itself. That keeps it pure and unit-testable with demo-backed transceivers and no hardware, and it is the same transmit-safety discipline as Chapter 14, applied to the new question two radios raise: not just 'may this radio transmit,' but 'is this even the radio the operator is listening to.'

> **Design takeaways** — The UI is a thin Layer 4 that touches only Services and RigModel, built with CommunityToolkit.Mvvm to keep view-models short. Every background radio event is marshaled to the UI thread or Avalonia throws. A set of real Avalonia 12 rendering-bug workarounds — ToggleButton over CheckBox, ItemsControl over DataGrid, the full three-selector style set, dedicated per-toggle converters, double `InvalidateVisual` — are coding standards precisely because they fix silent, look-at-it-to-find-it defects. And the per-radio surface is a reusable `RadioPanel` component so two radios can show at once, with `RadioManager` arbitrating focus and holding the non-focused radio receive-only.

> **Maintainer's rule** — Keep the UI above CivEngine — a view-model that builds a CI-V frame has broken the layering. Marshal every radio-event handler onto the UI thread. And treat the Avalonia workarounds as rules, not suggestions: no `CheckBox`, no `DataGrid`, the complete three-selector style on every toggle, a dedicated converter per toggle, and both `InvalidateVisual` calls on custom-drawn controls. Each exists because something rendered silently wrong — verify UI changes by running the real app, not just by compiling. And keep the per-radio surface in `RadioPanel`, not back in `MainWindowViewModel`: the moment it re-entangles with the window, two radios can't be shown — and never weaken `RadioManager.ApplyInhibit`, which is what keeps the radio you can't hear from transmitting.


# 16. The Radio Menu & the Set-Item Catalog

*Mirroring the radio's own SET menu — all about 200 to 270 items depending on the model of it — as a data-driven catalog, so one generic read/write frame pair drives every item and the facts themselves come from the radio's manual, not from code.*

> **What this is / What it's for** — The radio has a large on-screen SET menu — the same list of preferences you scroll through on its front panel (screen brightness, SSB filter widths, CW pitch, beeps, connector settings, and on). IcomRigControl mirrors that whole menu on the big screen. This chapter explains how it does so as a DATA-DRIVEN system: a per-radio JSON catalog lists every set item, a single generic command reads or writes any of them, and the catalog data itself is produced by a grounded two-tool extraction pipeline rather than hand-typed.

> **In one sentence** — Every SET-menu preference is one row in a per-model JSON catalog (the single source of truth); a generic `1A 05` read/write frame pair moves the raw bytes; `RadioMenuCatalog` coerces a value to and from those bytes by the row's declared type; and adding or fixing an item is a JSON edit, not a code change.


## What the SET Menu Is

Beyond frequency, mode, and the knobs covered elsewhere, an Icom transceiver carries a long list of configuration preferences in its SET menu — things you would otherwise set by scrolling the radio's own touchscreen. IcomRigControl surfaces that list in a Radio Menu screen so you can change it from the computer. The scale is the first thing to understand: the IC-705 catalog alone declares an `activeCount` of 177 items out of a `totalCount` of 236. Hand-writing C# for each of a few hundred preferences, times three radios, would be both enormous and fragile. So the app does not. It treats the menu as data.

> **Jargon, in plain words** — The **SET menu** is the radio's own settings/preferences list. A **set item** is one preference in it (for example 'SSB RX HPF/LPF' or 'Beep Level'). **CI-V** is the radio's serial control protocol. **Data-driven** means the behavior is described by a data file the program reads, rather than written out as code — change the file, change the behavior, no recompile.


## One Command, Every Item

The whole SET menu is addressable through a single CI-V command group: `1A 05`. To read a preference you send `1A 05 <item hi> <item lo>` with no value, and the radio replies `1A 05 <item hi> <item lo> <value…>`. To write one you send the same frame with the value bytes appended. Every item is just a different two-byte item number carrying a value in its own little format. This uniformity is the entire reason the data-driven approach is possible — there is one wire shape to implement, not hundreds.

`CivCommands` names the pieces so the magic numbers appear once: `MemorySetMenu` is `0x1A` and the sub-command for this whole group is `0x05` (named `GpsSetSub` for historical reasons — the GPS-Set writers were the first users of the `1A 05` frame, and the generic SET-item access was later built on the very same sub-command).


## The Catalog Is the Source of Truth

Each radio has one embedded JSON catalog — `set-items.ic705.json`, `set-items.ic7300mk2.json`, `set-items.ic7300.json` — and it is the single source of truth for that radio's menu. `RadioMenuCatalog.Load(model)` picks the file, reads it out of the CivEngine assembly as an embedded resource, and turns each entry into a `SetItemDef` record:

```
private static string FileFor(RadioModel model) => model switch
{
    RadioModel.IC705      => "set-items.ic705.json",
    RadioModel.IC7300MK2  => "set-items.ic7300mk2.json",
    _                     => "set-items.ic7300.json",
};
```

The design intent is stated right in the class comment: 'The Transceiver stays type-agnostic (it moves raw bytes); this service is the one place that knows an item's type, so adding an item is a JSON edit, not code.' That single sentence is the architecture of this whole subsystem.


## The Per-Item Schema

Each catalog entry is a small object. Reading the first item of the IC-705 file shows the shape, and `SetItemDef` captures it field-for-field. The fields that matter to the program:

| Field | What it means |
| --- | --- |
| item / itemHi / itemLo | The printed 4-hex item number (e.g. "0001") and its two command bytes |
| category / subpath | The SET-menu grouping (Function, Display, Connectors…) and a finer context like "RX" |
| name | The display name shown to the operator |
| type | How to interpret the value: toggle | enum | signed | level | pair | (deferred/other) |
| range / options | [min,max] for signed/enum/level; a code→label map for enum/toggle choices |
| optionsB / labelA / labelB | The second field's choices and the two captions for a "pair" item |
| dataRaw | The reference PDF's raw Data column, kept as provenance |
| readOnly / deferred / civPage | Whether it can be written, whether it's hidden from the v1 screen, and the source page |

> **Jargon, in plain words** — **deferred** means the item is catalogued (so the data is complete and grounded) but hidden from the first-version screen — the data exists even when the UI chooses not to show it yet. **provenance** is a breadcrumb back to where a fact came from: `dataRaw` and `civPage` let a maintainer trace any item straight back to the exact column and page of the radio's CI-V reference.


## Typed Items and Value Coercion

A set item's value is not always a plain number. The radio expects a toggle as `00`/`01`, a choice as a single code byte, a signed trim as an offset, a level as two BCD bytes, and a 'pair' as two BCD fields in one command. `RadioMenuCatalog` is the one place that knows how to turn the screen's plain value into the right bytes, and the reply bytes back, keyed off the item's `Type`:

```
public static byte[] Encode(SetItemDef def, int value) => def.Type switch
{
    "toggle" => new[] { (byte)(value != 0 ? 1 : 0) },
    "enum"   => new[] { (byte)Math.Clamp(value, 0, 255) },
    "signed" => new[] { (byte)Math.Clamp(value + 5, 0, 10) }, // -5..+5 => 00..10
    "level"  => BcdCodec.EncodeLevel(Math.Clamp(value, 0, 255)),
    _        => throw new InvalidOperationException($"Item {def.Item} ({def.Type}) is not writable."),
};
```

`Decode` is the exact inverse and is deliberately defensive — it returns `null` when the reply bytes don't fit the item's type, rather than guessing. The 'pair' type gets its own `EncodePair`/`DecodePair` using plain 2-digit BCD, because a pair carries two fields (byte 0 = field A, byte 1 = field B) in one command, such as a receive filter's HPF and LPF edges. A `SetItemDef.Editable` helper gates which types the UI will even try to write: it is true only when the item is not read-only, not deferred, and one of `toggle`, `enum`, `signed`, `level`, or `pair`.

> **Jargon, in plain words** — **Coercion** here just means converting the operator's simple value (an on/off, a choice number, a percentage) into the exact bytes the radio wants, and back. **BCD** (binary-coded decimal) stores each decimal digit in its own nibble, so the decimal 20 is the byte `0x20` — the format Icom uses for levels and the pair fields. **enum** is a fixed list of named choices; **signed** is a small ±value trim.


## The Generic Frame Pair

The actual bytes are assembled by two tiny, generic methods in `CivFrameBuilder`. They know nothing about any particular item — they just lay an item number and an optional value into the `1A 05` envelope:

```
public byte[] SetMenuItem(byte itemHi, byte itemLo, params byte[] data)
{
    var d = new byte[2 + data.Length];
    d[0] = itemHi;
    d[1] = itemLo;
    data.CopyTo(d, 2);
    return Build(CivCommands.MemorySetMenu, CivCommands.GpsSetSub, d);
}

public byte[] ReadMenuItem(byte itemHi, byte itemLo) =>
    Build(CivCommands.MemorySetMenu, CivCommands.GpsSetSub, new[] { itemHi, itemLo });
```

Everything else is a special case of these two. The clock writer `SetTimeSetItem(itemHi, itemLo, data)` simply forwards to `SetMenuItem`, and the GPS/D-PRS writers (`BuildGpsSet`) are the same frame with a fixed high byte of `0x02`. One envelope, reused everywhere — which means the SET-menu logic benefits from the same framing and checksum code the rest of the engine already trusts.


## Reading Back and Caching

On the `RigModel` side, `Transceiver` stays type-agnostic: it holds the raw value bytes of every set item in a dictionary keyed by the (item hi, item lo) number, and exposes a read-only view plus a `SetItemChanged` event.

```
// Raw value bytes of SET-menu items (command 1A 05), keyed by the (item hi,
// item lo) number. Type-agnostic here — the RadioMenuCatalog (Services) coerces
// value<->bytes by the item's catalog type.
private readonly Dictionary<(byte Hi, byte Lo), byte[]> _setItems = new();
```

`SetSetItemAsync(hi, lo, value)` writes the frame, caches the value, and raises `SetItemChanged`; `ReadSetItemAsync(hi, lo)` just asks, and the reply flows through the normal parse path. In `ApplyFrame`, a `1A 05` read-back or echo (`SubCommand == GpsSetSub`, at least three data bytes) is caught generically, the value is cached under its (hi, lo), and the same event fires — so a change made on the radio's front panel updates the screen exactly like one made from the computer. The write method's comment underlines a safety fact worth keeping: 'None of the SET items key the radio.' Changing a preference can never put the transmitter on the air.


## Turning Items Into Editors

Layer 4 closes the loop. `RadioMenuViewModel` walks the catalog and builds one editor view-model per item, chosen by the same `Type` string the catalog uses:

```
SetItemViewModel? vm = def.Type switch
{
    "toggle" => new ToggleItemViewModel(tx, def),
    "enum"   => new EnumItemViewModel(tx, def),
    "signed" => new SignedItemViewModel(tx, def),
    "level"  => new LevelItemViewModel(tx, def),
    "pair"   => new PairItemViewModel(tx, def),
    ...
};
```

A toggle becomes a `ToggleButton`, an enum a `ComboBox` of its code→label options, a signed item a small slider with a ±readout, a level a 0–100% slider, and a pair two combo boxes writing one two-byte command. Each editor calls `RadioMenuCatalog.Encode`/`Decode` for its item, so the typing rules live in exactly one place and the UI never hand-rolls byte math. Add a well-typed row to the JSON and the right control appears with no new UI code.


## Why Per-Model Catalogs

There are three catalog files rather than one because the three radios number their items differently, even where the item means the same thing. The clock is the clearest example — the same 'set the date' preference lives at different item numbers on each radio:

```
// The clock item numbers differ per radio (IC-7300 00 94/95/96,
// IC-7300MK2 01 32/33/36, IC-705 01 65/66/70) so the model-aware
// Transceiver passes the item bytes in; the data-byte formats are identical.
```

This is why the catalog, not the code, is the source of truth: the shared behavior (the `1A 05` frame, the value formats) is coded once, while the per-model facts (which item number, which choices, which range) are pure data. Loading the right file for the model is the only model-specific decision the code makes.


## Grounding the Data With Two Tools

The catalog is only as trustworthy as its data, and the data starts life as tables inside Icom's CI-V reference PDFs — exactly the kind of multi-column, sectioned source that extraction tools silently corrupt. The project learned this the hard way: an earlier single-tool pass shipped the IC-705 'Tone Control' block with 18 items missing and 10 mislabeled, and it looked perfectly self-consistent. So the regeneration pipeline (documented under `docs/internal/reference/setitems-extract/`) extracts with two deliberately different tools and refuses to write a catalog unless they agree:

| Stage | Tool | What it does (different blind spots) |
| --- | --- | --- |
| Tool A | pdfplumber (pdfminer) | Reads ruled-grid cells, cropped one column at a time |
| Tool B | PyMuPDF / fitz (MuPDF) | Clusters words by x/y geometry — ignores ruled lines |
| Cross-check | crosscheck.py | Fails on ANY code-level disagreement; the rendered page breaks a tie |
| Validate | validate_catalog.py | Asserts contiguity (a gap = a dropped row), count, no dupes, per-type fields, name-in-raw |

Because the two extractors use a different library and a different underlying method, an error that fools one is caught by the other, and the structural invariants fail loudly on the whole class of extraction bug. A further by-hand check diffs the three radios' types against each other — items that share one CI-V command set must type the same — which is how two subtle clock/NTP mis-types were caught (a Time item typed as `level` instead of `time`, an NTP address typed as `date` instead of `text`) that round-trip tests and the structural validator alone could not see.

> **Jargon, in plain words** — **Contiguity** means the item numbers run with no gaps — so a missing row shows up as a hole and fails the check, instead of quietly vanishing. **Invariant** is a rule the result must always satisfy (no duplicates, the count matches the manual's own total). **Blind spot** is a mistake a tool cannot catch about itself; using two tools whose blind spots differ is how you catch what either one alone would miss.


## What the Generic Path Does Not Cover

The pipeline itself needs the PDFs, so it does not run in CI — but the same structural invariants do run on every pull request, via `RadioMenuCatalogValidationTests` against the committed JSON, so a dropped, duplicated, or mis-typed item fails the build. That is the standing guard. One honesty note for maintainers: the catalog also carries a few items typed `time`, `date`, or `text` (the radio clock, the NTP server address). Those are NOT handled by the generic `Encode`/`Decode` or the editor switch above — `Encode` throws for any type outside the five editable kinds. The clock is driven instead by the dedicated `SetTimeSetItem` path (its own feature and chapter), reusing the very same `1A 05` frame. The catalog grounds those items' numbers and formats; the generic Radio Menu screen simply leaves their editing to the purpose-built screen.

> **Why it matters** — A few hundred preferences across three radios is precisely the kind of surface where hand-written code rots — a wrong item number or a mislabeled choice sends a correct-looking CI-V frame to the wrong radio setting, and nobody notices until hardware disagrees. Making the menu data-driven collapses hundreds of would-be code paths into one generic frame plus one typing table, and grounding the data with two independent tools plus loud invariants turns 'the table looks right' into 'two different extractors agree and the structure checks out.'

> **Design takeaways** — One command (`1A 05`) addresses the whole SET menu, so one generic read/write frame pair drives every item. The per-model JSON catalog is the single source of truth; `RadioMenuCatalog` is the one place that knows an item's type; the Transceiver stays type-agnostic; and the UI builds its editors straight off the type. Adding or fixing a preference is a grounded JSON edit, not a code change — and the grounding discipline (two tools must agree, invariants must hold) is part of the data, not an afterthought.

> **Maintainer's rule** — Never hand-type a catalog row from memory or hand-edit the committed JSON to 'fix' an item. Re-run the two-tool extraction pipeline against the real CI-V reference PDFs; if the two extractors disagree or the validator fails, it will refuse to write — fix the source of the disagreement, don't override it. Keep the Transceiver type-agnostic and keep all value⇄bytes coercion in `RadioMenuCatalog`, so the one place that knows an item's type stays the one place. And remember item numbers differ per radio: a change proven on the IC-705 is not proven on the IC-7300 or MK2 until its own catalog is re-grounded.


# 17. More Digital Modes: PSK, MT63, Feld-Hell, SSTV, WSPR

*The rest of the sound-card modes — all built on Chapter 7's split of a DSP front end from a pure back end, with every interop-critical constant copied verbatim from a reference modem rather than guessed.*

> **What this is / What it's for** — Chapter 7 covered CW and RTTY. This chapter covers the rest of the digital modes IcomRigControl generates and decodes from the USB sound card: PSK31 to PSK250 and QPSK31 to QPSK250, MT63, Feld-Hell, SSTV, and WSPR. It explains how they all reuse Chapter 7's two-stage shape and its modulator-mirror round-trip tests, why every byte of their wire format is copied verbatim from a known-good reference implementation, and the extra machinery the harder modes need to lock onto a real off-air signal.

> **In one sentence** — Each mode is still a DSP front end feeding a pure back end, but these modes add forward error correction, differential and four-phase keying, and real blind acquisition — and in every one of them the constants that have to match the rest of the ham world are lifted straight from fldigi or WSJT-X, never reconstructed from memory.


## Where This Builds on CW & RTTY

The previous chapter established the pattern: the radio does not hand you a decode over CI-V, so every mode decodes the receive audio itself; and each mode splits into a stateful DSP front end and a pure, audio-free back end so the hard logic can be tested without a sound card. That idea carries straight into this chapter. The twist is that these modes are harder, so each one adds something: a variable-length alphabet (PSK), forward error correction (MT63, QPSK, WSPR), or a two-dimensional raster (Feld-Hell, SSTV). The Goertzel tone measurement from Chapter 6 is still the shared workhorse underneath all of them.

The same testing discipline carries over too. Every mode here ships a modulator whose real job, like the CW and RTTY modulators, is to make the decoder provable offline: modulate a known message, decode it back, assert a match at several sample rates. The modulators are listed in the project as existing 'purely so a test can modulate known text, decode it back, and assert a match.' That round-trip is the backbone of this chapter's confidence.


## Never Guess a Wire Constant

There is one discipline these modes lean on even harder than CW and RTTY did, and it is worth stating on its own because it shows up in every file below. A mode only interoperates if its wire format matches the rest of the world bit-for-bit. A Varicode table, a Walsh sign convention, an interleave pattern, a convolutional polynomial, an SSTV timing — if any of these is subtly wrong, the mode round-trips cleanly against its own modulator and still fails to decode a single real signal from another program. So these values are never reconstructed from a textbook or from memory; they are transcribed verbatim from a reference modem's own source and the file says exactly which one.

> **Jargon, in plain words** — **Wire constant** here means any value that two different programs must agree on to talk — a code table, a tone spacing, a bit ordering. **Verbatim** means copied character-for-character from the reference source, not retyped from a description of it. **fldigi** and **WSJT-X** are the de-facto open-source reference programs for these modes; their source is the ground truth.

The reference sources used, named in the files: PSK's Varicode and QPSK convolutional table come from the G3PLX/psk31lx data and the ARRL PSK31 specification; MT63's Walsh transform, symbol shape, and interleave patterns from Pawel Jalocha SP9VRC's code as carried in fldigi; Feld-Hell's font and timing from fldigi's Feld7x7-14.cxx and feld.cxx; SSTV's timing and color from JL Barber N7CXI's Dayton 2000 spec; WSPR's encoder, sync vector, and Fano decoder from the WSJT-X / KA9Q source. Each is wherever possible cross-checked a second, independent way before it is trusted.


## PSK31: The Varicode Alphabet

PSK31 sends text in Varicode, a variable-length alphabet designed so the most common letters get the shortest codes (space is '1', 'e' is '11', 't' is '101'). The clever part is a rule that makes framing free: every code starts and ends with '1' and never contains two consecutive zeros, so a bare '00' can only ever occur between characters. The receiver re-synchronizes on every '00' because that pattern cannot appear inside a character. `PskVaricode` holds the table and the comment makes the no-guessing rule explicit:

```
// the table below is the G3PLX PSK31 alphabet taken verbatim from the
// psk31lx package's psk31.cod data file and cross-checked character-for-
// character against the Wikipedia "Varicode" article for ASCII 0-127 — the
// two agreed on every entry. ... Do NOT "tidy" these bit strings.
```

Decoding is a `BitDecoder` with one-bit lookahead: it skips idle zeros in front of a letter, then it feeds bits in and, when it sees the '0' of a possible delimiter followed by another '0', it ends the current character and looks it up. A noise guard clears the buffer if a 'character' ever exceeds the longest legal code, so a burst of static cannot run away. The on-air modulation is differential BPSK: the idle line is a stream of zeros, each '0' bit flips the carrier 180 degrees and each '1' holds it, and a raised-cosine pulse glides the amplitude through zero at every reversal — which is what makes PSK31 only ~31 Hz wide.


## QPSK: Error Correction on Four Phases

QPSK31 runs at the same 31.25 baud and the same Varicode, but instead of a two-state 0/180 reversal it applies one of four phase shifts per symbol, chosen by a rate-1/2, constraint-length-5 convolutional code. That redundancy lets a Viterbi decoder correct errors, so QPSK31 copies better in noise — at the cost of being sideband-sensitive (it cannot be read 'upside down' the way BPSK can). `PskConvolutionalCode` holds the ARRL spec's phase table verbatim, including a pointed warning about the spec itself:

```
// NOTE: the spec's own worked example prints "90" in two places where this
// table says -90 (a dropped minus sign in the example, not the table); the
// table is authoritative — do NOT "correct" it to match that example.
```

> **Jargon, in plain words** — A **convolutional code** turns each input bit into output symbols that also depend on the few bits before it, spreading information so errors can be reconstructed. A **Viterbi decoder** finds the most likely original sequence by tracking the best path to each encoder state. **Soft-decision** means the decoder is fed a confidence (an angle, a correlation) rather than a hard 0/1, which decodes better.

`QpskViterbi` is a 16-state soft-decision Viterbi that reads the differential phase vector per symbol and emits a bit delayed by a fixed traceback depth. One subtle bug is recorded directly in its comment and is exactly the kind of off-by-one that silently corrupts every message: the traceback must descend one more edge than the lag, or it drops the first bit and shifts the whole stream.

`PskDecoder` reads both kinds. Its receive filter is worked out from the transmitted pulse: of all filters that keep the neighboring symbols out, it lets the least noise through. A plain one-symbol average cannot be used for QPSK, because it smears the 90-degree steps. Symbol timing and frequency tracking are averaged over many symbols, and a squelch (`HearsSignal`) keeps noise from printing. The levels were measured, and the whole chain was compared with fldigi's own PSK code; the results are in `docs/internal/audit/FINDINGS.md`.

```
// Descend _depth+1 edges so the final read lands on edge (_t - _depth) — the
// bit we are emitting this step. Reading only _depth edges would return edge
// (_t - _depth + 1), dropping the very first bit and shifting the whole stream.
```

The decoder also needed a DSP change the project flags as 'do NOT revert.' BPSK uses a full-symbol boxcar matched filter, but QPSK's plus/minus-90-degree steps make the pulse-shaped carrier glide across a symbol, so a full-symbol average smears every symbol to the halfway angle (measured, not assumed). QPSK instead samples a short centered boxcar at the pulse's stationary center. The automatic frequency control differs too: BPSK squares the differential to remove its two data phases, QPSK raises it to the fourth power to remove all four — which halves the pull-in range, so the operator must tune closer.


## Reading Many PSK Signals at Once

`PskBand` feeds the **Many PSK Signals** window through the `PskBandService`. It lowers the sample rate to 11,025 a second, asks `PskBandFinder` where the signals are, and gives each one its own `PskDecoder`, first replaying the last five seconds so the start of a message is not lost.

`PskBandFinder` does not look for loud tones. It takes a spectrum through the same filter the decoder uses, and checks at each tone whether the phase moves from symbol to symbol the way PSK does. Noise fails that test however loud it is. A steady carrier fails a second test, because its phase never swings.

- **Copies:** a strong signal can also be read a little to either side of its real tone. `IsCopy`, `DropCopies` and `DropDoubles` keep only the real one.
- **Held letters:** a new line waits for six letters, and the newest letters are held for 48 symbols and dropped if the signal turns out to have ended.
- **The fold-in fault:** `PskDecoder` first took plain averages for its 16 steps per symbol. That let a strong signal 500 or 1000 Hz away appear at the decoder's own tone. The steps now overlap with a smooth weighting (`_sumA`, `_sumB`, `_sumC`). Do not go back to plain averages; `AStrongSignalFurtherAway_DoesNotFoldIn` guards it.

The thresholds were measured with made-up signals and noise. The measurements are in `docs/internal/audit/FINDINGS.md`.


## MT63: Spreading With the Walsh Transform

MT63 is the rugged EMCOMM text mode: 64 differential-BPSK tones spread across the bandwidth, with each character smeared over all 64 carriers by an inverse Walsh-Hadamard transform and then time-interleaved over 32 or 64 symbols. The point is that a burst of interference or a few lost carriers only nicks each character instead of destroying it. The Walsh transform and its specific, non-obvious sign convention are copied verbatim from Jalocha's fldigi code, with a warning not to replace it with the symmetric textbook butterfly:

```
// Note the specific, non-obvious sign convention — the forward transform
// computes (bit2 - bit1) in its second output, the inverse (bit1 - bit2) —
// which MUST be kept exactly ... Do NOT "tidy" these into the textbook
// symmetric butterfly.
```

`Mt63Data` also carries the 512-point Nyquist symbol shape, the two interleave patterns ({4,5,6,7} repeated for short, {1..63,0} for long), and the raw symbol-timing constants (`SymbolLen = 512`, `SymbolSepar = 200`, `DataCarriers = 64`), each annotated with its source file in symbol.dat. `Mt63Encoder` and `Mt63Decoder` are faithful ports of Jalocha's block interleaver and Walsh decoder. The modulator is a direct physical synthesis of 64 staggered (offset-QAM) DBPSK tones rather than fldigi's FFT comb, but it is documented to 'produce the same on-air signal.'


## Two Receivers Per Mode: Known-Timing vs. Blind

Here is the structural idea that separates these modes from CW and RTTY, and it is worth understanding before reading MT63, SSTV, or WSPR. Each of those modes ships two things that sound like the same job but are not. A known-timing demodulator assumes the signal is already perfectly aligned (sync at sample 0, shared clock, nominal frequency) and simply walks the modulator's timeline in reverse. A separate blind-acquisition receiver takes a real off-air recording that starts at an arbitrary time, on a clock you do not share, a few Hz off tune, and has to recover timing and frequency from the audio itself before any decode can run.

| Mode | Known-timing demod (round-trip half) | Blind-acquisition receiver (off-air) |
| --- | --- | --- |
| MT63 | Mt63Demodulator — shared clock | Mt63Receiver — timing + offset search |
| SSTV | SstvDemodulator — sync at sample 0 | SstvReceiver + SstvVisDecoder |
| WSPR | (modulator mirror in tests) | WsprReceiver — dt/df sync search |

The known-timing demodulator is deliberately the decode half of the round-trip test — it proves the transmit timing and mapping are correct with nothing to acquire — and it is 'the core a real receiver will wrap.' The acquisition layer is the genuinely new engineering, and it is where the subtle bugs live. `Mt63Demodulator`'s comment states the division plainly: it 'does NOT do carrier/symbol-timing acquisition — that (the full off-air receiver, with a frequency scan and timing recovery) is a separate later phase.'


## The MT63 Stream-Absolute-Phase Bug

`Mt63Receiver` acquires in three steps: find signal onset by block RMS (so leading silence cannot drag the estimate), find the symbol grid by a matched-filter energy search whose in-bin energy peaks at alignment, and find the carrier offset by squaring the differentials to remove the data phase. A coherence gate then rejects noise: with the frequency corrected the differential is near-real, so the ratio of real energy to total energy is about 1 for a real MT63 signal and about 0.5 for silence, and anything below 0.6 is refused.

> **The bug worth remembering** — A live capture trims its buffer between symbols. The matched correlation's oscillator phase must therefore be referenced to stream-absolute time, not the buffer index — because the differential-BPSK detection only cancels a CONSTANT per-carrier phase, a buffer-relative phase picks up a spurious rotation across every trim boundary and garbles the symbols straddling it. The fix is an `_absBase` (total samples trimmed) folded into the oscillator's starting phase. Feld-Hell is immune to this exact hazard because it measures a Goertzel MAGNITUDE, which has no differential to corrupt — a useful contrast that tells you when the trap applies.

The comment at the correlation routine records the lesson so a future maintainer does not reintroduce it: 'Reference the carrier phase to stream-absolute time (buffer index + absOffset), so trimming the buffer between symbols does not rotate the differential.' Once locked, the receiver is a plain streaming decoder that reuses the exact differential-BPSK maths of the transmit round-trip and feeds soft carrier values to the untouched `Mt63Decoder`. It honestly documents that it locks once and holds — no steady-state clock or AFC re-tracking yet.


## Olivia and Contestia: Decode Everywhere, Keep the Best

Olivia sends one tone at a time out of 4 to 64. A block of 64 tones (32 for Contestia) carries one character per bit of the tone number, each spread over the whole block by a Walsh function and scrambled. `OliviaProfile` turns a name such as 8/500 into tone length, spacing and first tone; `OliviaCode` holds the block code; `OliviaModulator` and `OliviaReceiver` are the two audio ends. All of it follows fldigi's `pj_mfsk.h` by the mode's author, Pawel Jalocha SP9VRC.

The receiver does not acquire and then decode. It decodes every block at every possible starting point and at every tuning error up to eight half-tone steps each way, averages the signal of each over about four blocks, and prints the text of the strongest. So there is no lock to lose, but text comes out several blocks late. Its cost was measured at 0.4 to 1.4 percent of real time.

`Squelch` decides when text is shown. fldigi's floor of 3.0 prints 164 to 1,587 stray characters in ten minutes of plain noise, depending on the setting. At 3.5 the same noise gave 0 to 2, with almost no loss of weak copy, so 3.5 is the default and the **Weak signals** button uses 3.0.

`OliviaTests` pins the encoder to tone numbers printed by fldigi's own encoder, so our sender cannot drift together with our receiver. A message can run for minutes, so `AudioTransmitter.TransmitAsync` takes a cancellation token: it ends the audio, even if the sound device is still opening, and always unkeys.


## MFSK, and How Modes Share One Window

MFSK is an ordinary convolutional code (rate 1/2, seven bits long) and an interleaver over 8, 16 or 32 tones, with short codes for common letters. `MfskProfile` lists the settings, `MfskVaricode` the letters, `MfskCode` the interleaver and the Viterbi decoder; `MfskModulator` and `MfskReceiver` are the two ends. The numbers come from fldigi's `mfsk.cxx`, `viterbi.cxx`, `interleave.cxx` and `mfskvaricode.cxx`.

MFSK has to be tuned to a fraction of a tone. fldigi leaves that to the operator and trims the rest. `MfskReceiver` instead decodes at 33 tuning steps a quarter tone apart, all at once, and prints from the one the error correction fits best. That fit is an average, so it lags; characters wait until it has caught up, which keeps the start of a message and drops most of the noise before it.

`ITextMode` and `ITextModeReceiver` are what the window and `OliviaReceiveService` see: a name, a length in seconds, audio out, audio in. `TextModes.All` fills the picker. **To add another typed-text mode, write its profile, modulator and receiver and add it to that list.** The window and service keep their Olivia names because the saved settings do.


## DominoEX and THOR

Both use incremental frequency keying: each tone is the one before plus 2, plus a value from 0 to 15, wrapped around 18 tones. DominoEX sends letters as one to three such values (`DominoVaricode`). THOR sends MFSK's error-corrected bits, four at a time, with extra codes for a second line of text. `IfkProfile`, `IfkModulator` and `IfkReceiver` hold both. The numbers come from fldigi's `dominoex.cxx`, `dominovar.cxx` and `thor.cxx`.

fldigi takes the strongest tone of each symbol and subtracts. `IfkReceiver` instead works out how likely each tone was, given the noise on the others, and adds up every pair of tones that gives the same value. A tone nearly lost in noise still helps, which is where the better copy on weak signals comes from. `ToneReceiverParts` holds what it shares with MFSK: the running tone measurement, the symbol timing, and printing from the best-fitting tuning step.


## Throb

One symbol is one character: a pair of tones out of 9 (Throb) or 11 (ThrobX). `ThrobCode` holds the tables, taken by script from fldigi's `throb.cxx`, `ThrobProfile` the settings and the sender, `ThrobReceiver` the receiver. Because every pair means something, a signal read one tone too high still gives characters. fldigi leaves that to the operator's tuning. `ThrobReceiver` reads every quarter step up to two tones off and favors the step whose characters are ones people use (`ThrobCode.Usual`).

The idles at the start are all alike, so the purity of the tones cannot show where a symbol starts. The receiver adds their loudness, which rises and falls once a symbol.


## Feld-Hell: A Picture, Not a Decoder

Feld-Hell is the odd one out, and understanding why is instructive. It is a fuzzy facsimile mode: each character is painted as a 14-row dot raster, scanned one column at a time, on-off-keying a single tone. There is no character encoder and no error correction — a human reads the letters off a scrolling raster. So 'receive' is not a blind acquisition problem at all. `FeldHellReceiver` just measures the tone energy in each 1/245-second pixel slot with a single-bin Goertzel, AGC-normalizes it to an intensity, and streams pixels out for the UI to stack into a 14-row-tall scrolling display.

What is interop-critical is therefore only the timing and geometry, not the glyph shapes. `FeldHellProfile` grounds those on fldigi: 17.5 columns per second, 14 rows per column, so 245 pixels per second (the Feld-Hell '245 baud'), with ~4 ms raised-cosine pixel edges. The font in `FeldHellFont` is fldigi's Feld7x7-14.cxx table transcribed verbatim and 'mechanically diffed against source,' but the comment is careful that the shapes are a sender's choice, not a wire constant: the receiver draws whatever pixels arrive. The AGC is a decaying peak over a slow floor, so a long run of 'on' or 'off' pixels cannot permanently re-bias the threshold.

`HellSetting` lists the seven kinds: speed, the distance between the two tones (0 for the on-and-off kinds) and whether the dots have soft edges, all from fldigi's `feld.cxx`. The two-tone kinds have their own reader, `HellShiftReader`, which turns the speed at which the phase moves in each pixel into ink. `FeldHellReceiver` hands its audio over when the kind has two tones, so the service and the window do not need to know.


## SSTV: One Table of Modes, and Reading Through Noise

SSTV sends a still image as tones. `SstvMode.All` is the one table of the 18 modes: each is a VIS code, a size, and the list of tones and scans that make up a line, taken from N7CXI's Dayton 2000 paper. The sender, the receiver and the picker all work from it, so a new mode is one entry. PD modes carry two picture rows in every scan (`RowsPerScan`), and Robot 36 shares its colors between two lines (`ChromaAlternates`); `SstvPainter` is the only class that has to care. `SstvVisDecoder` finds the VIS (Vertical Interval Signaling) header by sliding its whole pattern over the audio at every tuning error up to 100 Hz, and returns the mode, where the first line starts, and the tuning error. The color mapping in `SstvColor` is from the same paper, including the exact per-byte constant:

```
/// 800 Hz span / 255 steps = 3.1372549 Hz per color byte (the spec's constant).
public const double HzPerByte = 3.1372549;
```

`SstvPictureReader` then reads the picture from audio handed over in any size of piece, so the live window (`SstvReceiveService`) and a test on a whole recording use the same code. It fits one straight line through the times of all the sync pulses, which gives both the start and the difference between the two sound cards' clocks; that is what keeps a picture from slanting. The purity of the same pulses tells it how noisy the signal is. On a strong signal it measures the tone over just one dot (`PlainHz`); on a noisy one `SstvToneTrack` picks the strongest tone in a longer window, which costs sharpness and removes speckle. The window lengths in `WindowSec` were chosen by measuring which came closest to the original picture. `SstvBaseband` filters the audio before any of this: measuring the frequency of unfiltered audio was why the first receiver lost pictures in moderate noise. `SstvDemodulator` is the old known-timing reader, kept as a second, independent check of the sender in the tests.


## WSPR: Why Viterbi Is Impossible

WSPR is a weak-signal beacon: it sends a fixed message (callsign + 4-character grid + power in dBm) as 162 four-FSK symbols over ~110.6 seconds, aligned to an even UTC minute, so monitors worldwide can map live propagation. `WsprEncoder` builds the symbols through a constraint-length-32, rate-1/2 convolutional code with the Layland-Lushbaugh polynomials, a bit-reversal interleave, and the fixed 162-bit pr3 sync vector — all copied from the WSJT-X source and verified independently against published packed values (9H1SIX → 67152074) and a full end-to-end vector, not merely self-consistent.

> **Jargon, in plain words** — **Constraint length (K)** is how many past bits each output depends on; the encoder has 2^(K-1) states. A **Viterbi decoder** must track every state, so its cost explodes with K. A **Fano sequential decoder** instead walks the code tree depth-first, tightening and relaxing a running threshold, so it normally visits only a handful of paths — the only tractable option at very large K.

That large K is the whole reason WSPR's receive side looks different. `WsprFanoDecoder`'s comment makes the constraint concrete: 'At K=32 the encoder has 2^31 states, so a Viterbi decoder is impossible; WSPR (like every K=32 FEC) uses the Fano sequential decoder.' It is ported faithfully from KA9Q/K1JT's fano.c, which is license-compatible because this project is GPLv3. `WsprReceiver` ties it together: a sync search over time and frequency, a four-FSK soft demod, de-interleave (guaranteed to invert the encoder's permutation because it is built from the same bit-reversal walk), Fano-decode, then a re-encode confidence gate — because WSPR carries no CRC, the decoder re-encodes its own answer and counts symbol disagreements so pure noise cannot produce a false spot.

> **Why it matters** — These modes are where 'seems to copy' is most dangerous. A decoder that round-trips its own modulator perfectly can still be wrong on the air if one wire constant was retyped instead of copied, or if a blind-acquisition receiver mishandles a buffer trim. The project's answer is two-layered: copy every interop constant verbatim and name the source, and separate the known-timing core (proven by round-trip) from the acquisition layer (where the real-world bugs are), so each half can be reasoned about and tested on its own.

> **Design takeaways** — Everything in this chapter reuses Chapter 7: a Goertzel DSP front end, a pure back end, and a modulator mirror for offline round-trip proof. On top of that, the harder modes add forward error correction (Walsh spreading, convolutional codes + Viterbi, Fano for K=32), and each ships a known-timing demodulator plus a separate blind-acquisition receiver. The recurring failure mode is a mis-copied wire constant or a phase/timing reference that breaks when a live buffer is trimmed — both guarded by grounding and by validation against independent reference vectors.

> **Maintainer's rule** — Never retype a wire constant — a Varicode entry, a Walsh sign, an interleave pattern, a polynomial, an SSTV timing — from memory or a textbook; copy it from the named reference source and cross-check it a second way, because a wrong value round-trips against your own modulator and still fails on the air. Keep the known-timing demodulator as the round-trip's provable core and put acquisition in the separate receiver. And when a blind receiver trims its live buffer, reference every phase to stream-absolute time (the MT63 `_absBase` lesson) or a differential detector will silently garble the symbols at each trim boundary.


# 18. Satellite Tracking & Doppler

*Predicting amateur-satellite passes and auto-correcting Doppler from first principles — a hand-ported, sub-meter-verified orbital propagator feeding pure look-angle geometry, with the honest edges (deep space, stale elements, receive-only tuning) drawn in.*

> **What this is / What it's for** — IcomRigControl predicts when amateur satellites pass over the operator, where to point in the sky, and — while a pass is in progress — how to retune the radio continuously so Doppler shift does not drag the signal out of the passband. This chapter explains the orbital math behind that: a two-line-element parser, a hand-ported SGP4 propagator, observer look-angle geometry, a pass finder, a curated satellite catalog, and the Doppler auto-tune that ties them together. Everything lives in IcomRigControl.Services/Satellites/ and is pure computation — no timer, no UI, no radio — so all of it is unit-testable.

> **In one sentence** — A TLE (two-line element set) feeds a near-earth SGP4 propagator that is verified against the official reference vectors to sub-meter accuracy; the resulting position is turned into az/el/range and range-rate, and range-rate becomes the Doppler correction that retunes the receiver — which is all it ever does, because Doppler auto-tune is receive-only by design.


## Why We Ported SGP4 Instead of Taking a Dependency

Orbital prediction is a solved problem: the SGP4 model and its reference code are decades old and freely published. The maintainer's choice here was not whether to invent new math but whether to take a ready-made orbital NuGet package or port the reference algorithm into the project by hand. The project took the port. The whole satellite subsystem adds no new NuGet dependency — a deliberate goal recorded in the project notes — so it runs unchanged on every target including the Raspberry Pi, with no third-party library to track, pin, or have abandoned underneath it.

The cost of that choice is that the orbital math is now ours to get right, which is exactly why the verification discipline below is not optional. The source comment on the propagator states the provenance plainly: it is 'Ported faithfully from the Vallado / python-sgp4 reference implementation (sgp4init + sgp4 + _initl), WGS72 gravity constants.'

> **Jargon, in plain words** — A **TLE** (two-line element set) is the standard text format NORAD and Celestrak publish an orbit in — two 69-character lines of numbers. **SGP4** (Simplified General Perturbations 4) is the matching math model that turns a TLE plus a time into a position and velocity. **LEO** is low-earth orbit. **Doppler shift** is the frequency change caused by the satellite moving toward or away from you — the same effect that raises and lowers a passing siren's pitch.


## The TLE Parser and the Near-Earth Gate

`Tle` is a pure parser (no I/O, no guessing). `Tle.Parse` reads the two element lines by their rigid fixed-column positions — satellite number, epoch, inclination, eccentricity, and the rest — converting angles to radians and mean motion to radians per minute, the units SGP4 wants. Two corners of the format need care and get it: the two-digit epoch year is windowed (`epochYear2 < 57 ? 2000 + ... : 1900 + ...`), and the implied-decimal exponent fields (the B* drag term) go through a dedicated `ParseExp` that reconstructs values like ' 28098-4' into 0.28098×10⁻⁴. The epoch is also converted to a Julian date using Vallado's `Jday` so later time math is a simple subtraction.

The parser also computes the orbital period and exposes the gate the rest of the system leans on:

```
public double PeriodMinutes => MeanMotionRevPerDay > 0 ? 1440.0 / MeanMotionRevPerDay : double.PositiveInfinity;

/// True for a deep-space orbit (period >= 225 minutes)...
public bool IsDeepSpace => PeriodMinutes >= 225.0;
```

The 225-minute line is the standard SGP4/SDP4 boundary: below it an orbit is 'near-earth' and the plain SGP4 path is valid; at or above it the orbit needs the deep-space companion model. The parser does not reject a deep-space TLE itself — it only flags it — so the file can still be read and listed; the refusal happens one layer up, where it belongs.


## The Propagator and Its Sub-Meter Verification

`Sgp4Propagator` is the near-earth SGP4 itself. Its constructor runs the reference `_initl` and `sgp4init` steps once — de-Kozai-ing the mean motion, deriving the semi-major axis, and precomputing the secular and drag constants (`_cc1`, `_cc4`, `_d2`…`_d4`, the `t*cof` terms, and so on) — using the WGS72 gravity constants (`Mu = 398600.8`, `RadiusEarthKm = 6378.135`, `J2`, `J3`, `J4`). `Propagate(tsinceMinutes)` then does the per-time work: secular update, Kepler's equation solved by the reference's Newton iteration, long- and short-period periodics, and finally a TEME position and velocity in km and km/s.

> **Jargon, in plain words** — **TEME** (True Equator, Mean Equinox) is the inertial coordinate frame SGP4 outputs — an x/y/z frame centered on the earth that does not rotate with it. **WGS72** is the earth-shape/gravity model SGP4 was built against; using it (not the newer WGS84) keeps the port numerically identical to the reference. **De-Kozai** is a small correction to the published mean motion that SGP4 requires before use. **Kepler's equation** relates where a body is on its ellipse to time; it has no closed-form solution, so it is solved by iteration.

This is the never-guess rule applied to orbital mechanics. A port that merely looks right is worthless; the test suite proves it against ground truth. From the class comment: 'Verified against the official SGP4-VER test vectors (sats 00005, 06251, 28057) in the test suite, matching the reference position to sub-meter and velocity to mm/s.' Those three satellites are the standard verification cases (a high-eccentricity orbit, a moderate-drag orbit, and a sun-synchronous LEO), and SGP4-VER is the reference implementation's own published expected output. Matching it to under a meter is the difference between 'we think the math is right' and 'the math reproduces the reference exactly.'


## Why Deep Space Is Rejected, Not Guessed

The deep-space companion model (SDP4) is a large, separate algorithm, and this project does not implement it. The crucial decision is what to do when a deep-space TLE arrives: the propagator refuses rather than running near-earth SGP4 on an orbit it was never valid for. The constructor is blunt about it:

```
if (tle.IsDeepSpace)
    throw new NotSupportedException(
        $"'{tle.Name}' is a deep-space orbit (period {tle.PeriodMinutes:F0} min >= 225). " +
        "This propagator implements near-earth SGP4 only.");
```

Running the near-earth path on a deep-space orbit would not crash — it would return plausible-looking but wrong numbers, which is the worst possible failure for a tool whose job is to point a radio at the right patch of sky. A loud `NotSupportedException` is the honest alternative. The practical cost is nearly zero: essentially every workable amateur satellite is LEO, and the deliberately excluded cases (such as the geostationary QO-100) are out of an IC-705's reach anyway.


## Observer Math: Look Angles and Doppler

`SatelliteObserver` is pure geometry that turns a TEME state into what the operator actually needs. `Observe` places the ground observer in the same inertial frame (on the WGS72 oblate earth, including a velocity term from earth rotation), forms the range vector from observer to satellite, and resolves it into topocentric south-east-zenith components to read off azimuth, elevation, and slant range. The transform follows T.S. Kelso's 'Computing Satellite Look Angles' (Celestrak). It also computes range-rate — the speed along the line of sight — which is the one number Doppler needs:

```
double rangeRate = (rx * rvx + ry * rvy + rz * rvz) / range;
```

Positive range-rate means the satellite is receding, which lowers the received frequency. The Doppler helpers turn that into tuning: `DownlinkTuneHz` gives what to set the receiver to (the satellite's transmitter is fixed; Doppler just moves where you hear it), `UplinkTuneHz` gives what to transmit so the satellite receives on its fixed input, and `DopplerShiftHz` reports the raw shift. `SubPoint` additionally converts the ECI position back to a geodetic lat/lon beneath the satellite (plus height) for a ground-track map, and `FootprintRadiusDeg` gives the visibility-circle radius.

> **Jargon, in plain words** — **Azimuth** is compass bearing (0° = north, clockwise); **elevation** is angle above the horizon (above 0° means the satellite is up and workable). **Slant range** is the straight-line distance to the satellite. **Range-rate** is how fast that distance is changing — the component of velocity along the line of sight — and it alone sets the Doppler shift. **Sub-satellite point** is the spot on the ground directly beneath the satellite.


## Finding Passes: Scan Then Refine

`PassPredictor.FindPasses` answers 'when is it next overhead, and how high does it get?' It uses the classic two-phase approach: a cheap coarse scan to bracket an event, then an accurate refine inside the bracket. It steps the propagator forward (30 s by default, which 'reliably catches LEO passes'), watches elevation cross zero upward to detect acquisition of signal (AOS), walks forward to find the setting crossing (LOS), and refines each horizon crossing by bisection and the elevation peak by a golden-section search.

One design detail is worth preserving: the predictor only emits a fully-bounded pass. If a satellite is still above the horizon when the search window ends, the code stops rather than reporting a truncated pass with a fabricated LOS time:

```
// Only report a fully-bounded pass. If the satellite is still above the
// horizon at the window end, the pass is incomplete...
if (!foundLos)
    break;
```

Refusing to report a half-known pass is the same honesty discipline as the deep-space rejection, at the pass level: better to tell the caller to widen the window than to hand back a LOS time that is really just 'the window ran out.'


## The Curated Catalog and the AO-7/AO-73 Bug

`SatelliteCatalog.All` is a hand-maintained list of currently-active amateur satellites an IC-705 can actually work — FM voice (SO-50, AO-91, the ISS FM repeater, …), inverting linear transponders (RS-44, FO-29, AO-7, AO-73, …), and the ISS APRS digipeater — each with its uplink/downlink frequencies, modes, and access tone. The class comment records that the frequencies are 'GROUNDED on AMSAT's live frequency pages … NOT guessed (never-guess rule).' The orbital math works for any satellite given a TLE; the catalog is just the set worth presenting for operating.

Each entry carries `MatchTokens` — substrings used to pair the catalog entry with a Celestrak TLE by its name line. That pairing is where a real bug lived, and the fix is instructive. Celestrak names AO-7 'OSCAR 7 (AO-7)'. A naive token of 'AO-7' is a substring of 'AO-73', so AO-7's tokens would shadow AO-73 and mis-assign its orbit. A test caught it; the comment documents the fix in place:

```
// Celestrak names it "OSCAR 7 (AO-7)"; match on "OSCAR 7" / "(AO-7)" so the bare
// token "AO-7" cannot shadow "AO-73" (a substring collision caught in testing).
new AmateurSatellite("AO-7 (Mode B)", "AMSAT-OSCAR 7", new[] { "OSCAR 7", "(AO-7)" },
```

> **Why it matters** — A substring match is seductively simple and silently wrong: 'AO-7' matching 'AO-73' produces no error, just a satellite tracked against the wrong orbit — pointing the radio at empty sky. The only reason it was caught is a test that asserted each catalog entry resolves to its own distinct TLE. Matching real-world identifiers (callsigns, catalog names, prefixes) is a recurring trap where 'contains' quietly over-matches; the defense is a test that pins the exact pairing, not a careful reading.


## TLE Fetch and the Import Fallback

`TleStore` holds the element sets and keeps them loadable even with no internet. It mirrors the project's `CtyService` posture exactly: Import (a file already on disk) is the always-works path, and Download is best-effort with a clear manual-import fallback. `DownloadLatestAsync` fetches Celestrak's amateur group, guards against getting an HTML error page instead of elements, caches it, and on any failure returns a message telling the operator to download the file by hand and Import it — it never throws out of its public methods. `Apply` parses both the three-line (name + two lines) and bare two-line forms, skipping malformed entries into a warnings list rather than failing the whole file.

> **Maintainer's rule** — TLEs go stale. The source comment warns that 'a tracker fed a month-old TLE will point at the wrong patch of sky,' and `TleStore` exposes `CacheAgeUtc` precisely so the UI can nag for a refresh. Never treat a cached TLE as permanently valid, and never silence a download failure into a stale-cache success — surface the age and the failure so the operator knows the prediction may be pointing at yesterday's orbit.


## Receive-Only Doppler Auto-Tune

`SatelliteTracker` ties a catalog entry, its current TLE, and the observer into one object and produces a `SatelliteTrackSample` per tick — look angle plus the Doppler-corrected downlink and uplink frequencies — computed in one place 'so the UI stays dumb.' Its constructor builds the propagator, which means a deep-space TLE's `NotSupportedException` surfaces here too. The downlink and uplink corrections move in opposite directions, which is exactly why full-duplex satellite work corrects each independently.

The single most important safety property is stated in the project notes and honored in the code: Doppler auto-tune is receive-only by design. It tunes the downlink and sets the mode through a pass; it never keys the transmitter. The uplink-corrected frequency is computed and shown as a readout for the operator to use manually, so the whole feature can only ever change the receiver — the radio's transmit-inhibit and SWR-guard logic is never even in question here. An azimuth/elevation rotator auto-tracker is a documented future follow-on built on this same orbital core, deliberately parked until real rotator hardware is available to test against.

> **Design takeaways** — The orbital stack is deliberately dependency-free and verified to ground truth: a hand-ported SGP4 checked against the official SGP4-VER vectors to sub-meter accuracy. It refuses what it cannot do correctly — deep-space orbits throw, truncated passes are not reported, stale TLEs are flagged — rather than returning confident wrong answers. Everything above the propagator is pure geometry, so pass prediction, look angles, and Doppler are all unit-testable without hardware. And the one place the radio is touched, Doppler auto-tune, is receive-only, keeping the whole feature safe by construction.

> **Maintainer's rule** — Never ship a change to the propagator, observer, or catalog pairing without the proof. Re-run the SGP4-VER vector test after any touch to the orbital math — sub-meter agreement is the bar, not self-consistency — and keep the per-entry TLE-pairing test, which is the only thing that caught 'AO-7' shadowing 'AO-73.' If deep space is ever wanted, implement SDP4 properly; do not relax the 225-minute gate to let near-earth SGP4 pretend. And keep auto-tune receive-only: tune the downlink, show the uplink, never key.


# 19. Winlink: the Pat Helper-Process Pattern

*Bringing radio email inside the app without reimplementing the Winlink protocol — by bundling a third-party engine (Pat) as a separate helper process and talking to it over its own HTTP API, so IcomRigControl is the cockpit and Pat is the engine.*

> **What this is / What it's for** — Winlink is radio email — a worldwide system for passing messages and ICS/Winlink forms over the air when the internet is down, the classic EMCOMM (emergency communications) use case. This chapter explains how IcomRigControl offers it without writing a single byte of the Winlink protocol: it bundles the open-source Pat client as a separate helper program, supervises that process, and drives it through Pat's own local web API. The design phrase is 'Pat is the engine, IcomRigControl is the cockpit.'

> **In one sentence** — We launch `pat http`, talk to it over HTTP/JSON, point its config at our already-built Rig Server for CAT so TX-Inhibit and the SWR guard still gate keying, and keep every moving part — the config writer, the transport policy, the status parser — pure and resilient, so a down or absent Pat returns null instead of throwing.


## Why Not Reimplement Winlink

Winlink is a large, mature, standards-tracking system: multiple on-air protocols (Pactor, VARA, ARDOP), a message store, form templates downloaded at runtime, and a global network of gateway stations. Reimplementing any serious fraction of that would be a multi-year project, and worse, an unverifiable one — the opposite of this project's honesty discipline. So IcomRigControl does not. It uses Pat (`la5nta/pat`, MIT-licensed, written in Go), pinned at v1.1.0, as the engine. Pat already speaks the Winlink protocols, already downloads the official Standard Templates, and already exposes a clean local HTTP API and JSON config. Our job is integration, not reinvention.

> **Jargon, in plain words** — **Winlink** = email over ham radio. **Pat** = a free, open-source Winlink client program. **CAT** (Computer Aided Transceiver control) = telling the radio to change frequency / key up over a data link. **Pactor / VARA** = two ways of turning data into on-air sound; Pactor uses a dedicated hardware modem, VARA uses the PC sound card. **Helper process** = a second program we start and manage, running beside our own.


## The Engine/Cockpit Split

Pat runs as a genuinely separate operating-system process — not a library we link, not code we call in-process. That boundary is deliberate and does three things at once. It keeps a different-language codebase (Go) at arm's length; it keeps Pat's MIT license and our GPLv3 license cleanly separated (a separate process is not linking); and it means Pat's crashes, hangs, and version quirks cannot take our UI down with them. The two halves of our side live in `WinlinkService` (process supervision plus the HTTP client) and the pure `PatConfigWriter` and `WinlinkTransports` (config and policy, no I/O). `WinlinkService` is explicit about its layer:

```
// This is a Layer-3 Service: it consumes only the
// Pat process and (indirectly, through Pat's own hamlib config) IcomRigControl's Rig
// Server. It touches NO radio layer directly, so Winlink transmit still goes through CAT
// -> the Rig Server -> the TX-Inhibit + SWR guard.
```


## Supervising the Pat Process

`WinlinkService.StartPat` launches `pat --config <configPath> http` — Pat's web-server mode, which reads its listen address from the config's `http_addr`. The launch is quiet (`UseShellExecute = false`, `CreateNoWindow = true`), idempotent (if a Pat we already own is alive, it returns true without starting a second one), and — like every supervision method here — it never throws:

```
if (string.IsNullOrWhiteSpace(patExePath) || !System.IO.File.Exists(patExePath)) return false;
lock (_procLock)
{
    if (_pat is { HasExited: false }) return true;
    ...
    psi.ArgumentList.Add("http");
    _pat = Process.Start(psi);
    return _pat is not null;
}
```

`StopPat` kills the whole process tree (`Kill(entireProcessTree: true)`), waits briefly, and always disposes and clears the handle in a `finally` — best-effort teardown that is safe to call when nothing is running. `Dispose()` simply calls `StopPat()`, so letting the service go away cannot orphan a Pat process. Arguments are added through `ArgumentList` (which quotes each one correctly) rather than a hand-built command string — no quoting bugs, no injection surface from a path with spaces.

> **Jargon, in plain words** — **Supervise** here means: start it, know whether it's alive (`IsPatRunning` checks `HasExited`), and stop it cleanly. **Process tree** = Pat plus any child programs it spawned (e.g. a modem bridge); killing the tree avoids leaving orphans. **Idempotent** = calling it twice does no harm.


## The Resilient HTTP Client

Once Pat is up, we talk to it over HTTP on localhost. `GetStatusAsync` GETs `/api/status` and parses the body; crucially, it swallows every failure and returns null — a Pat that is down, not yet listening, or returning garbage is simply 'no status', never an exception climbing into the UI:

```
try
{
    string json = await _http.GetStringAsync(_baseUrl + "/api/status", ct).ConfigureAwait(false);
    return ParseStatus(json);
}
catch
{
    return null; // Pat down / not yet listening / bad body
}
```

`IsApiReachableAsync` is just 'did status come back non-null', which is how the UI waits for `pat http` to finish starting. The `HttpClient` is injected through the constructor so the client can be tested against a stub listener. And the parsing is factored out into a static, pure `ParseStatus` so it needs no network to test: it reads Pat v1.1.0's documented `Status` fields (`connected`, `dialing`, `remote_addr`, `active_listeners`, `http_clients`, `config_hash`), treats a missing field as its zero value, and returns null on malformed JSON. Every field name is grounded on Pat's own `api/types/types.go`, not guessed.


## PatConfigWriter: Never-Guess on Someone Else's Config

To make Pat use IcomRigControl, we write Pat's `config.json`. This is the never-guess rule (this project's #1 discipline) applied to a *different project's* file format: every key name and value `PatConfigWriter` writes is grounded on Pat v1.1.0's own source — `cfg/config.go`, `cfg/pactor_engine.go`, `cfg/locator.go`, `internal/directories/directories.go` — never assumed. Because Pat's config is plain JSON (unlike WSJT-X's opaque binary QSettings blobs), the writer is a clean parse → merge → re-serialize that preserves every key it does not own:

```
var parsed = JsonNode.Parse(existingJson) as JsonObject
             ?? throw new JsonException("Pat config root is not a JSON object.");
root = parsed;
// --- Identity ---
root["mycall"] = input.MyCall ?? "";
```

Only three things are set: identity (`mycall`, and `locator` only when it is a valid 6-character grid — Pat v1.1.0 requires a well-formed locator, so the writer leaves a blank or short one alone rather than fabricate one), the `hamlib_rigs` entry pointed at our Rig Server, and the one selected transport's modem block. Existing nested values we do not own are read back and preserved — a hand-tuned `pactor` `custom_init_script`, for instance, survives via `GetExistingString`. VARA's `bandwidth` field carries `omitempty` in Pat, so we write it only when it is a real non-zero value.

`Configure` is the safe write wrapper, and it mirrors `WsjtxConfigurator`'s discipline exactly. If the existing file is present but not valid JSON, it refuses — returning `Result.InvalidJson` rather than overwrite a file Pat may have hand-tuned. Otherwise it backs the file up with a timestamped name, writes to a temp file, and copies it over atomically. It returns a `(Result, BackupPath, Message)` tuple and never throws:

```
try { _ = JsonNode.Parse(existing); }
catch (JsonException)
{
    return (Result.InvalidJson, null,
        $"Pat's config at {configPath} is not valid JSON. Not touching it -- " +
        "fix or remove it (or let Pat regenerate it), then try again.");
}
```

> **Why it matters** — Editing another program's config is where an integration quietly corrupts a user's hand-tuned setup. Two rules prevent that: ground every field name in that program's own source (so you never invent a key Pat will ignore or choke on), and never clobber — load-then-modify, preserve unknown keys, refuse non-JSON, back up, write atomically. The result is a 'Point Pat at IcomRigControl' button that is safe to press on an existing, customized Pat install.


## CAT Through the Rig Server

The most important integration detail is how Pat controls the radio's frequency and PTT (push-to-talk, i.e. keying the transmitter). It does *not* get its own serial link to the rig. Instead, `PatConfigWriter` writes a `hamlib_rigs` entry whose `network` is `tcp` and whose `address` is IcomRigControl's already-built Rig Server (the rigctld server, default `localhost:4532`), and each modem block's `rig` field references that entry:

```
rigs[rigName] = new JsonObject
{
    ["network"] = "tcp",
    ["address"] = string.IsNullOrWhiteSpace(input.RigctldAddress) ? "localhost:4532" : input.RigctldAddress,
    ["VFO"] = "",
};
```

Because Pat keys the radio *through* our Rig Server rather than around it, the safety interlocks we already built stay in force: TX-Inhibit (the master receive-only switch) and the SWR guard still gate every transmission, even one Pat initiates. For VARA specifically, `PatConfigInput.VaraPttControl` defaults to true precisely so that hamlib (our Rig Server) keys PTT; the comment warns that setting it false hands PTT to VOX or a modem-owned line and bypasses the guard, which the UI must flag.


## Transport Policy, Pure and Testable

Which on-air path to use is an operator choice, and the design mandates manual selection — never a silent auto-switch, because in an emergency the operator must always know which path is live. `WinlinkTransports` holds that policy as pure, unit-tested logic with no I/O. `PreferenceOrder` is Pactor (cross-platform, primary) → VARA HF → VARA FM (Windows-only fallbacks) → Telnet (last resort, always works). `Available(isWindows)` filters the VARA options out entirely off Windows, so the UI never even offers a path that cannot run:

```
foreach (var t in PreferenceOrder)
    if (isWindows || !IsWindowsOnly(t))
        list.Add(t);
```

`Next` computes the 'try next fallback' target by stepping down the platform-filtered list and wrapping — and an unknown or now-unavailable current (VARA selected, then the config moved to Linux) restarts at the top. `CheckReadiness` turns observed real-world facts into a green/red answer with a plain-language reason: the UI supplies the facts (`ScsSerialPortPresent`, `VaraRunning`, `InternetReachable`) through `TransportPrerequisites`, and the policy over them stays pure. The split is the testability win — the UI probes the messy real world, the decision logic is data-in, answer-out.

> **Jargon, in plain words** — **Transport** = the way the message physically gets on the air (or over the net). **Pactor** needs an external SCS hardware modem. **VARA** is software that uses the PC sound card, and it only ships for Windows. **Telnet** skips radio entirely and reaches a Winlink gateway over the internet — the fallback when radio can't.


## The VARA Sound-Card Handover

VARA owns the PC sound card while it runs, and only one program can hold that device. IcomRigControl has many audio features of its own (RX decode, Band DVR, remote audio, SSTV…), so when a VARA session goes live, the app must stand those down and give the card up — then take it back when VARA is done. The rule is a single pure function:

```
public static bool ShouldReleaseSoundCard(WinlinkTransport transport, bool patConnected)
    => UsesSoundCard(transport) && patConnected;
```

Only the VARA transports use the sound card; Pactor uses the SCS modem's own cabling and Telnet uses no audio, so neither ever triggers a release. `WinlinkService` drives the handover as a small state machine: `NotifyStatus` feeds it the latest Pat status from a poll loop, and `ReevaluateSoundCard` raises the `SoundCardInUseChanged` event — but only on a real transition, so the UI gets exactly one 'release now' and one 'resume now', not a flood. A null status (Pat unreachable) is treated as not-connected, which releases the card back to us — failing safe toward our own audio working again.


## Licensing and Bundling Honestly

Pat ships inside IcomRigControl's installers (a `scripts/fetch-pat.sh` step pins and SHA-256-verifies the v1.1.0 release asset per platform), so the user does not download it separately. `PatConfigWriter.BundledPatPath` returns that bundled binary's location (`<app folder>/pat/pat`, `pat.exe` on Windows) when present, else null so the operator can point at their own copy. `DefaultConfigPath` targets Pat v1.1.0's real XDG config location per OS (`%LOCALAPPDATA%\pat` on Windows, `~/.config/pat` on Linux honoring `XDG_CONFIG_HOME`, `~/Library/Application Support/pat` on macOS) and returns null rather than throw if it cannot resolve. Bundling Pat's binary carries its MIT license text alongside it and credits Pat in the manual — MIT requires shipping the license, and running Pat as a separate process keeps our GPLv3 and Pat's MIT cleanly uncoupled. The one honest gap: Pat publishes no native Apple-Silicon binary, so the Mac fallback documents `brew install la5nta/tap/pat`.

> **Design takeaways** — Don't reimplement a mature external protocol — wrap a trustworthy engine as a separate process and talk to its documented local API. Keep your side in three honest pieces: resilient process supervision + HTTP (never throws, null = down), a grounded load-then-modify config writer (every field verified against the engine's own source, non-JSON refused, atomic + backed up), and pure transport/sound-card policy (no I/O, fully testable). Route the engine's radio control through your existing Rig Server so your safety interlocks still apply.

> **Maintainer's rule** — Treat Pat's config as foreign ground you must not damage. Before changing any key `PatConfigWriter` emits, read it in the matching Pat version's source (`cfg/config.go` et al.) and confirm the name and type — do not assume across Pat versions. Keep `Configure` clobber-proof (refuse non-JSON, back up, write atomically) and keep every HTTP/process call non-throwing. And never let Pat key the radio around the Rig Server: the hamlib rig entry pointing at rigctld is what keeps TX-Inhibit and the SWR guard in force, so that wiring is load-bearing safety, not convenience.


# 20. Being Other Software's Radio: the Rig Server, Companion Launcher & Home Assistant

*Three ways IcomRigControl serves other programs — a Hamlib rig server for WSJT-X and N1MM, a launcher that configures them, and a Home Assistant bridge — all grounded in someone else's contract and all keeping transmit safety by consuming only the Transceiver.*

> **What this is / What it's for** — This chapter covers the places where IcomRigControl is not the end user of the radio but a server to other software: a Hamlib-compatible rig server so programs like WSJT-X and N1MM+ use it as their radio, a launcher that detects and points those programs at it, and a Home Assistant bridge that exposes the radio to home automation over MQTT. All three are outward-facing integrations, and all three share the project's two deepest disciplines — ground every foreign contract in its real source, and route every keying path through the Transceiver so transmit safety is never bypassed.

> **In one sentence** — The rig server speaks the real Hamlib NET rigctl protocol (grounded in Hamlib's own source), the companion launcher probes the real filesystem instead of asserting a guessed path and edits WSJT-X's config surgically, and the MQTT bridge follows Home Assistant's published discovery format — and because each consumes only the `Transceiver`, an external program keying the radio still hits `TransmitInhibited` and the SWR guard.


## The One Rule: Consume Only the Transceiver

Every integration in this chapter sits in Layer 3 (Services) and consumes only the `Transceiver` from Layer 2, exactly like the logging and remote services before it. That single architectural fact is what makes it safe to let outside software drive the radio. A rig-control command from WSJT-X, or a 'Transmit ON' from a Home Assistant automation, does not get a private back door to the serial port — it calls the same `Transceiver` methods the app's own UI calls, so the receive-only master switch (`TransmitInhibited`, Chapter 14) and the SWR guard still stand between any request and an actual keyed transmitter. The outside world can ask the radio to transmit; it cannot make it transmit when the operator has said no.


## The Rig Server: Speaking Hamlib NET rigctl

`RigctldServer` is a TCP server that speaks the Hamlib NET rigctl protocol — the same line protocol a real `rigctld` daemon speaks. Point WSJT-X, N1MM+, JTDX, fldigi, or Log4OM at this host and port, choosing 'Hamlib NET rigctl' as the radio, and they drive IcomRigControl's `Transceiver` for frequency, mode, and PTT over TCP. Its own summary states the purpose precisely: it 'lets other ham software … use IcomRigControl as their radio … the single owner/arbiter of the CI-V port, so the app keeps its scope/decoders/logging while other programs drive frequency/mode/PTT over TCP.'

> **Jargon, in plain words** — **Hamlib** is the standard library most ham software uses to talk to radios. **rigctld** is its network daemon — software connects to it over TCP and sends short text commands (`F` to set frequency, `M` to set mode, `T` to key PTT). **NET rigctl** is that client mode. By speaking the same protocol, IcomRigControl looks to other programs exactly like a radio behind rigctld.


## Grounding a Protocol in Its Real Source

A network protocol is a contract, and guessing a contract is the never-guess rule's classic trap: a protocol you half-remember compiles fine and fails on the wire. So the protocol constants are not invented — they are read from Hamlib's own source, and `RigctldProtocol`'s comment cites exactly where each came from:

```
/// Every value here is grounded in the real Hamlib source, not guessed:
///   • RIGCTLD_PROT_VER = 1 and the dump_state field order come from
///     tests/rigctl_parse.c (the dump_state() handler).
///   • The RIG_MODE_* bit values (64-bit), RIG_VFO_*, and RIG_PTT_*
///     come from include/hamlib/rig.h.
```

`RigctldProtocol` is a pure, testable class: the mode-token mapping between Hamlib's names and our `Transceiver` mode strings, the error codes (`RprtOk = 0`, `RprtEinval = -1`, `RprtEnimpl = -4`), the default port 4532, and the `dump_state` capability block a client reads on connect. That `dump_state` is built from the app's own `BandPlan`, so the frequency coverage and ham-band transmit segments it advertises are the real limits of the two radios this app supports, not a generic backend's. Splitting the pure protocol out from the socket-handling `RigctldServer` is the same shape as the rest of the codebase — the logic a test can nail down lives apart from the I/O.


## Single Owner of the CI-V Port

The rig server solves a real coexistence problem. A radio has one CI-V control port, and two programs both opening it directly will collide. The usual workaround is a serial-port splitter (com0com and friends). The rig server offers a cleaner path: IcomRigControl becomes the single owner of the CI-V port, and every other program talks to *it* over TCP instead of fighting for the serial line. The app keeps running its scope, decoders, and logging while WSJT-X sets the frequency through the server — no splitter needed for the programs that can speak rigctl.

Because rigctl has no authentication of its own, the server binds to `127.0.0.1` (localhost only) by default, and `AllowLan` is the explicit opt-in that binds all interfaces for another computer on the network — a trusted-network choice the operator makes, not a default. `GetLanHosts` reports the addresses to type into the other program, and `ClientCount` shows how many are connected.

> **Why it matters** — Interoperability is where guessing hurts most, because the thing you are integrating with is the ground truth and you do not control it. A rig-control protocol, a config-file format, and a home-automation discovery schema are all contracts owned by someone else — read them from the owner's source or docs, and the integration works the first time on real software. Infer them from memory and you get the special failure of integration bugs: everything looks right on your side and nothing works on theirs.


## The Ham Radio Deluxe Link: Standing In for HRD Rig Control

`HrdRadioServer` answers on TCP 7809 in place of HRD Rig Control, so that DM780, which takes its radio from HRD, can use the `Transceiver`. `HrdProtocol` holds the message format apart from the sockets, as `RigctldProtocol` does. There are two forms: a plain text line, and a 16-byte little-endian header (size, two fixed marks, a checksum left at 0) followed by UTF-16 text. The server recognizes the form of each request and replies in the same one.

The requests come from HRD Software’s own forum post “HRD Radio Control API”. The binary header, `get radios`, `get vfo-count` and the two-VFO requests come from one community source, the open-source JS8Call client (`HRDTransceiver.cpp`). HRD’s license forbids taking its programs apart, so nothing was learned that way. **What DM780 itself sends is not published, so the link is untested with DM780.** For that reason every different request is raised once through `RequestSeen` and shown in the window, with those not understood marked.

- **Identity:** `get id` answers `IcomRigControl`, not HRD’s name. If DM780 insists on another answer, the request list will show where it stopped.
- **Keying:** transmit goes through `SetPttAsync`, and a request while `TransmitInhibited` is set gets `Error`, never `OK`. A session that keyed the radio unkeys it when it ends, however it ends.
- **Local only:** it binds to `127.0.0.1` with no network option, because the protocol has no password.
- **Data mode:** read with `QueryModeStateAsync` (26 00) at most every five seconds, and written back with the radio’s own filter number.


## The Companion Launcher: Probe, Never Guess a Path

`CompanionLauncher` detects and launches the programs that can use IcomRigControl as their radio — the `CompanionApp` set includes WSJT-X, N1MM+, HRD, fldigi, Pat, JS8Call, GridTracker, JTAlert, and the author's own APRS-Command and ActivationPlanner. Detection is deliberately humble, and its summary says why: it probes common install locations 'otherwise relies on a user-supplied path … so we never assert a guessed path as fact — we check the real filesystem, and the user corrects a miss.' The core is a pure function that takes the candidates and an existence check, so it is unit-testable with no real disk:

```
public static string? FindExecutable(
    string? userOverride, IReadOnlyList<string> candidates, Func<string,bool> existsFn)
```

A user-supplied Browse override always wins; otherwise the first candidate that actually exists on disk is used; otherwise nothing is claimed. This is the never-guess rule for file paths — the same discipline the docs standards apply to never citing a path without confirming it exists. `IsRunning` checks the process list, and `Launch` starts the chosen executable. The launcher never pretends a program is installed where it is not; it checks, and when it cannot find one, it asks.


## Configuring WSJT-X Without Corrupting It

For WSJT-X, the launcher goes one step further and can point it at the rig server automatically — which means editing WSJT-X's own `.ini` file, and that is handled with real care because a config file is another program's contract. The settings that can be written safely are plain strings (`Rig` and the CAT network address), so those are set; but WSJT-X stores `PTTMethod` and `SplitMode` as Qt `@Variant(...)` binary blobs whose bytes differ across Qt and WSJT-X versions. Hand-writing one of those blobs risks corrupting the file, so the configurator deliberately does not touch them — the operator sets 'PTT Method = CAT' once in the GUI, where it persists. The field types were verified against WSJT-X's own `Configuration.cpp`, not assumed; the editor refuses to run while WSJT-X is open (it rewrites its settings on exit), backs the file up first, writes atomically, and preserves every other line byte-for-byte. Where it cannot safely configure, it guides instead.

> **Jargon, in plain words** — An **INI file** is a simple `key=value` config file. A Qt **`@Variant`** value is a typed value Qt serializes as an opaque binary blob inside that text file — safe to read past, dangerous to hand-write. Editing **atomically** means writing a temp file and swapping it into place, so a crash mid-write never leaves a half-written config.


## Home Assistant Over MQTT

The third integration points the other way: it publishes the radio *to* home automation. `HomeAssistantMqttBridge` connects to an MQTT broker, announces the radio as a Home Assistant device, publishes live state, and accepts commands back. The entities it exposes are read-only sensors for frequency, signal, SWR, power, and supply voltage, plus two writable controls — a mode `select` and a `Transmit` switch. It publishes on the `Transceiver`'s change events and, like every network service in the book, is resilient: broker I/O never throws back into the radio's event dispatch.

> **Jargon, in plain words** — **MQTT** is a lightweight publish/subscribe messaging protocol common in home automation — devices publish values to named 'topics' and subscribe to command topics. **Home Assistant** is a popular open-source home-automation hub. **MQTT Discovery** is Home Assistant's convention: publish a specially-formatted config message to a known topic and the device appears automatically, no manual setup.


## Discovery, Grounded on Home Assistant's Own Docs

The topic layout and the discovery config payload are built by `HomeAssistantDiscovery`, a pure, no-I/O class — and, keeping with this chapter's theme, every key and format is grounded in Home Assistant's published MQTT Discovery documentation rather than guessed. The discovery topic follows the documented `<discovery_prefix>/<component>/<object_id>/config` shape (default prefix `homeassistant`), and the payload uses Home Assistant's own key names. The topic helpers read straight from the code:

```
public static string StateTopic(string topicRoot, string key) => $"{topicRoot}/{key}/state";
public static string CommandTopic(string topicRoot, string key) => $"{topicRoot}/{key}/set";
public static string AvailabilityTopic(string topicRoot) => $"{topicRoot}/status";
```

The availability topic plus a Last-Will-and-Testament message is what lets Home Assistant show the radio as unavailable the moment the app or broker connection drops, rather than displaying a stale last value forever. The MQTT client library (MQTTnet) and its exact API were themselves pinned by reading the real assembly before use — the never-guess rule applied even to a NuGet package's method names.


## Keying Is Still Gated

The `Transmit` switch is where the chapter's two themes meet. Home Assistant can send a 'Transmit ON' command, and the bridge calls the `Transceiver`'s keying method to honor it — which means `TransmitInhibited` and the SWR guard apply exactly as they would to a button press in the app. When the radio is in receive-only mode, the request is refused and the switch republishes its OFF state so Home Assistant's UI snaps back to reality rather than showing a transmit that never happened. The same is true of the rig server's PTT command: an external `T 1` to key the radio is refused when transmit is inhibited, returning the Hamlib error code rather than keying. No outward-facing integration gets to bypass the one guard that protects the radio and the operator's license.

> **Design takeaways** — Three outward-facing integrations, one architecture: each is a Layer-3 service that consumes only the `Transceiver`, so transmit safety is inherited, not re-implemented. The rig server makes the app the single owner of the CI-V port and speaks a protocol grounded in Hamlib's own source; the companion launcher probes the real filesystem instead of asserting a guessed path and edits WSJT-X's config surgically without touching its binary blobs; the Home Assistant bridge follows the published MQTT Discovery format. Every foreign contract came from its owner's source or docs, never from memory.

> **Maintainer's rule** — Keep every outward integration on top of the `Transceiver` — the instant one opens the serial port or keys the radio directly, it has escaped `TransmitInhibited` and the SWR guard, and an external program or a home automation can key the radio against the operator's wishes. And keep grounding foreign contracts in their real source: the rigctl constants from Hamlib, the WSJT-X fields from `Configuration.cpp` (never hand-write an `@Variant` blob), the MQTT keys from Home Assistant's docs, and a program's path from the real filesystem — never from a plausible guess.


# 21. Station Automation: Scheduler, Alerts & Macros

*Three engines that let the station act on its own — timed tasks, meter-triggered alerts, and a little macro language — all built on one pattern: a pure, unit-tested decision core wrapped in a thin service that wires it to timers, events, and the radio.*

> **What this is / What it's for** — Three features let the station do things without you standing over it: the Scheduler runs a task at a set UTC time each day (start a net, beacon, record, power on/off); the Alerts engine watches the radio's meters and notifies you when one crosses a threshold; and Macros let you save a short script of radio actions and fire it with a button or a function key. This chapter is about the design pattern all three share, because that pattern is the real lesson.

> **In one sentence** — Each engine is a pure, audio-free, radio-free decision function that a unit test can drive directly — IsDue(), ShouldFire(), MacroScript.Parse() — wrapped in a thin service that connects it to a timer, an event, or the radio, so the hard thinking is testable and the wiring stays dumb.


## The Pattern: Pure Core, Thin Wiring

Automation code is dangerous to get wrong: a scheduler that double-fires, an alert that storms every meter tick, a macro that leaves the radio transmitting. The project's answer is the same shape every time. Pull the decision — 'should this fire now?', 'is this script valid?' — into a pure function with no timers, no I/O, and no radio. Then write a thin service that owns the timer or the event subscription and calls that pure function. The pure part gets exhaustive unit tests; the thin part has almost nothing left to get wrong.

> **Jargon, in plain words** — A **pure function** takes its inputs as plain arguments and returns a result with no side effects — no clock reads buried inside, no network, no hardware. That is exactly what makes it testable: you hand it a situation and assert the answer. **Edge-triggered** means something fires on the moment a condition becomes true, not continuously while it stays true. A **sink** is just a destination for an output — here, 'show on screen', 'push to phone', 'speak aloud'.


## Scheduler: Once a Day via a Pure IsDue()

`Scheduler` fires `ScheduledTask`s — a positional record of an id, a UTC `"HH:mm"` time, an action name, a parameter, and an enabled flag. The service owns a `System.Threading.Timer` that ticks every 20 seconds, several times within any given minute. The whole problem of 'fire exactly once at the right minute, and no more' is isolated into one static, pure method:

```
public static bool IsDue(ScheduledTask task, DateTime nowUtc, DateTime lastFired)
{
    if (!task.Enabled) return false;
    if (!TimeOnly.TryParse(task.TimeUtc, out var t)) return false;

    bool sameMinute = nowUtc.Hour == t.Hour && nowUtc.Minute == t.Minute;
    bool firedThisMinute = lastFired != default &&
                           lastFired.Date == nowUtc.Date &&
                           lastFired.Hour == nowUtc.Hour &&
                           lastFired.Minute == nowUtc.Minute;
    return sameMinute && !firedThisMinute;
}
```

The timer's `Check` method is the thin wiring: under a lock it walks the tasks, asks `IsDue` for each (passing the last-fired time it remembers in a `Dictionary<string, DateTime>`), records the ones that fire, and raises `TaskDue` outside the lock. **Why 20 seconds, not 60?** A once-a-minute timer could drift past the target minute and miss it entirely; sampling several times inside the minute guarantees a hit, and the fired-this-minute check stops the extra ticks from firing the task again. **Why does dispatch live elsewhere?** The class comment is explicit: 'Action dispatch lives in the UI (which owns the services).' The Scheduler decides *that* a task is due; the UI thread decides *what* a 'Beacon' or 'RecordStart' action actually does, because that is where the services it needs are wired up.

> **Jargon, in plain words** — A **positional record** is a C# one-line immutable data type — `record ScheduledTask(string Id, string TimeUtc, ...)`. The project reuses this shape for everything it persists to settings (ScheduledTask, OperatingProfile, AlertRule, Macro), so they all serialize to JSON the same way.


## Alerts: Edge-Triggered Rules Over the Meters

An `AlertRule` watches one meter — SWR, signal in dBm or S-units, power %, ALC, supply voltage, or current draw (the `AlertMetric` enum) — and compares it to a threshold with an `AlertOp` of `AtOrAbove` or `AtOrBelow`. When the value crosses, it fires up to three notifications. The rule itself is a positional record with an `Enabled` flag, the three notify flags (`NotifyOnScreen`, `Push`, `Speak`), a `CooldownSeconds`, and an optional `Message`. Like the Scheduler, every piece of decision logic is pure and static in an `AlertRules` helper class, and the stateful part is a separate `AlertRuleEvaluator`.

The central rule — and the whole reason this is not just 'value past threshold' — is edge-triggering with a cooldown, one pure line:

```
public static bool ShouldFire(bool matchingNow, bool wasMatching,
    double secondsSinceLastFire, int cooldownSeconds) =>
    matchingNow && !wasMatching &&
    (cooldownSeconds <= 0 || secondsSinceLastFire >= cooldownSeconds);
```

Read it plainly: fire only when the value is in the alerting range now (`matchingNow`) **and was not** last time (`!wasMatching`) — the rising edge — **and** enough time has passed since the last fire. Without the `!wasMatching` edge test, an SWR sitting at 3:1 would fire on every single meter update, dozens of times a second. The edge means it fires once when SWR first goes high. The value must drop back out of range to **re-arm** the rule, and the cooldown is a floor on how often even repeated edges can re-fire, so a value chattering right at the threshold cannot storm you with alerts.


## Where the Edge State Lives

`AlertRuleEvaluator` is the stateful owner of those two facts per rule: was it matching last time, and when did it last fire. It keeps them in parallel arrays indexed alongside the rule list, and its `Evaluate(snapshot, now)` method is called once per meter snapshot:

```
bool matching = AlertRules.Matches(r.Op, value, r.Threshold);
double since = _lastFired[i] == default
    ? double.PositiveInfinity
    : (now - _lastFired[i]).TotalSeconds;

if (AlertRules.ShouldFire(matching, _wasMatching[i], since, r.CooldownSeconds))
{
    _lastFired[i] = now;
    fired.Add(new Alert(r.Name, AlertRules.ComposeText(r, value), now,
                        r.NotifyOnScreen, r.Push, r.Speak));
}
_wasMatching[i] = matching;
```

The evaluator is still pure in the sense that matters: no radio, no sinks, no clock of its own — `now` is passed in. That is what lets a test feed it a sequence of snapshots and assert exactly which alerts fire. One subtle, deliberate touch: a disabled rule sets `_wasMatching = false`, so it **re-arms** and can edge-trigger cleanly the next time it is enabled, rather than being stuck 'already matching'. A blank `Message` makes `ComposeText` build a plain-language line like 'SWR at or above 2 — now 3.1'.


## Sinks That Never Break the Meter Loop

`AlertRulesEngine` is the thin wiring for alerts. Its constructor subscribes to `Transceiver.MeterUpdated`; `OnMeter` hands each snapshot to the evaluator and dispatches whatever fires. The engine is explicitly READ-ONLY — its class comment says it 'only reads meters and notifies; it never keys, tunes, or changes the radio' (that is the separate SWR guard's job). The three sinks are an `Alerted` event (for the on-screen banner and history), a `PushSink` (phone push via ntfy), and a `SpeakSink` (spoken announcement). The crucial design property is that **a sink failure can never break the meter polling loop**:

```
private void Dispatch(Alert alert)
{
    try { Alerted?.Invoke(alert); } catch { /* a UI handler must never break the meter loop */ }

    if (alert.Push && PushSink is not null)
        _ = SafePushAsync(alert);

    if (alert.Speak && SpeakSink is not null)
    {
        try { SpeakSink.Invoke(alert); } catch { /* voice is best-effort */ }
    }
}
```

Every sink call is wrapped so an exception is swallowed rather than propagated back up the `MeterUpdated` event into the radio's polling. The push sink goes further: `SafePushAsync` awaits the network call inside its own try/catch so a dropped connection to ntfy.sh cannot throw into the loop either. This mirrors a rule stated throughout the project: network-calling services must never throw back into the Transceiver's event dispatch. There is also a public `Raise(Alert)` so other features can route their own notifications through the same three-sink fan-out instead of re-implementing it.


## Macros: a Small, Safe Language

The Macros feature lets the operator save a short script and run it. Rather than embed a scripting runtime (which would be a large dependency and a sandboxing problem), the project ships a tiny in-house line-based language: one command per line, `#` and `//` comments, and `REPEAT <n> … END` (plus `REPEAT FOREVER … END`) blocks that may nest. The verbs are the `MacroVerb` enum: `FREQ`, `MODE`, `PTT`, `CW`, `WAIT`, `FILTER`, `SPLIT`, `POWER`, `SAY`, and `LOG`. `MacroScript` is a pure static parser — no radio, no I/O — so it is fully unit-testable.

The defining safety idea is that **every argument is validated at parse time**, so a saved macro is known-good before it ever runs. `Parse` returns a `MacroParseResult` carrying either a validated `MacroProgram` or a list of `MacroParseError`s, each with the 1-based line number. `FREQ` must parse to hertz (via the unambiguous `OperatingProfiles.ParseFrequencyHz`); `MODE` must be one of `AcceptedModes` (which the comment notes mirrors `Transceiver.StringToModeCode`); `CW` is bounded to `MaxCwLength` = 30 characters (the radio's keyer limit); `WAIT` accepts `2`, `2.5s`, or `500ms` up to one hour; `FILTER` must be 1, 2, or 3. The errors are plain English a non-programmer can act on:

```
case "FILTER":
    if (arg.Trim() is not ("1" or "2" or "3"))
    { error = $"FILTER must be 1, 2, or 3. Got \"{arg}\"."; return false; }
    node = new ActionNode(lineNo, MacroVerb.Filter, arg.Trim(), rawLine);
    return true;
```

Block structure is validated too: a `Stack` of open frames catches an `END` without a matching `REPEAT` and, at end of input, any `REPEAT` still open without its `END`. Because parse-time validation is exhaustive, the runner can treat a parsed argument as canonical and re-parse it with the non-`Try` helpers (`ParseFrequencyHz`, `ParseWaitMs`) that are allowed to assume validity.

> **Jargon, in plain words** — **Parse-time validation** means the program is checked for correctness when you save it, not when it runs. The win is that a mistake surfaces at the desk ('Line 3: MODE must be one of LSB, USB, …'), never as a half-executed macro that already retuned the radio before hitting a bad line.


## Running a Macro: an Injected Sink

`MacroRunner` executes a parsed `MacroProgram` — but it does not know anything about a radio. It runs against an injected `IMacroActions` interface (frequency, mode, PTT, CW, filter, split, power, say, log), every method taking a `CancellationToken`. That injection is what makes the runner fully unit-testable: a test passes a fake sink and asserts the exact sequence of calls a script produces, with no hardware. The real sink is `TransceiverMacroActions`, which maps each action onto the live `Transceiver`.

`RunAsync` walks the node tree, raising `StepStarting` as each action begins (so the UI can highlight the running line) and honoring the `CancellationToken` before every step and every loop iteration — that token is how the Stop button works, surfacing as an `OperationCanceledException` that `RunAsync` turns into a `Stopped` result. `REPEAT FOREVER` is simply a `while (true)` that checks the token each pass.


## Always Unkey in a Finally

A macro can key the transmitter, so the one thing that must never happen is a macro ending — normally, by Stop, or by an error — with the radio left transmitting. The runner guarantees it with a `finally`:

```
finally
{
    // Safety net: never leave the radio keyed, however the run ended.
    try { await _actions.PttAsync(false, CancellationToken.None).ConfigureAwait(false); }
    catch { /* best-effort */ }
}
```

`CancellationToken.None` is deliberate: the unkey must run even when the run was cancelled, so it does not pass the (already-cancelled) token that would skip it. This is the macro mirror of the transmit discipline every other feature follows — key-first-on, unkey-always-off, in a finally that fires on every exit path.


## Why Keying Routes Through the Transceiver

`TransceiverMacroActions` is a thin adapter: `PttAsync` calls `_tx.SetPttAsync`, `CwAsync` calls `_tx.SendCwMessageAsync`, `PowerAsync` calls `PowerOnAsync`/`PowerOffAsync`, and so on. Nothing in the macro layer talks CI-V directly. That is the whole point: because every keying action goes through the `Transceiver`'s own methods, the station-wide safety that lives there applies automatically. Its class comment states it: keying 'goes through the Transceiver's own methods, which refuse to key when TransmitInhibited is set and are cut by the SWR guard — so a macro is held to the same transmit safety as every other feature.' `SAY` and `LOG` route to optional UI callbacks and simply no-op when not supplied.

> **Why it matters** — Automation that acts on its own is exactly where a bug does unattended damage — a scheduler that fires twice, an alert that storms, a macro that transmits forever. Isolating the decision into a pure function (IsDue, ShouldFire, Parse) turns each of those risks into something a unit test pins down precisely, and keeps the timer/event/radio wiring so thin there is little left to break. The edge+cooldown rule and the always-unkey finally are small lines carrying most of the safety.

> **Design takeaways** — One pattern, three engines: pure core + thin wiring. The Scheduler decides due-ness in a static IsDue and lets the UI dispatch the action. The Alerts engine keeps all logic in AlertRules/AlertRuleEvaluator and makes every sink failure non-fatal to the meter loop. The Macro language validates completely at parse time, runs against an injected sink for testability, cancels cleanly, and always unkeys — and because keying flows through the Transceiver, TX-Inhibit and the SWR guard still govern every macro.

> **Maintainer's rule** — Keep the decision in the pure core and keep the core free of clocks, radios, and I/O — pass the time and the snapshot in as arguments. When you add a verb, metric, or action type, validate it at parse/rule time, not at run time, and route anything that can key through the Transceiver so the transmit guards still apply. Never remove the unkey-in-finally, and never let a sink or network call throw back into the meter or scheduler loop.


# 22. Testing Strategy

*How a hardware control program is tested without hardware — fakes at the seams, round-trip proofs for every signal chain, exact-byte assertions, and the hard-learned rule about timing in tests that cross real sockets.*

> **What this is / What it's for** — This program controls a radio, streams audio, and talks over networks — none of which exist in a test runner. Yet it has a large, fast test suite. This chapter explains the handful of techniques that make that possible: substituting fakes at the interface seams, proving signal chains with modulate→demodulate round-trips, asserting exact bytes where a value must be precise, and the specific timing discipline that keeps socket-based tests from flaking.

> **In one sentence** — Every hardware or network edge is behind an interface, so tests inject a fake and exercise the real logic over fakes or loopback; signal chains prove themselves with round-trips; precise values are pinned byte-for-byte; and any test that relays through more than one background task uses a generous timeout or polling, never a single tight delay.


## Testing a Program That Needs a Radio

The obvious objection to testing this program is that its whole job is to talk to a physical IC-7300 that a CI machine does not have. The answer running through every previous chapter is that the hardware and the network live behind narrow interfaces — `ICivTransport`, `IAudioCapture`, `IAudioStreamOutput`, `ITqslProcessRunner` — and a test supplies a fake. What is left to test is then the part that actually has bugs: the framing, the decoding, the state machine, the protocol, the resilience. The suite is xUnit, it is fast, and it runs on every platform because nothing in it touches a real device.


## The Fake at the Transport Seam

The keystone fake is a `FakeCivTransport` — an `ICivTransport` that records what was written and lets a test inject bytes as if the radio had sent them:

```
public class FakeCivTransport : ICivTransport
{
    public event EventHandler<byte[]>? DataReceived;
    public Task OpenAsync(CancellationToken ct = default) { /* mark open */ }
    public Task WriteAsync(byte[] data, CancellationToken ct = default) { /* record */ }
    // a test raises DataReceived to simulate the radio replying
    DataReceived?.Invoke(this, data);
}
```

With it, the entire `Transceiver` can be tested with no serial port: a test calls `SetFrequencyAsync` and asserts the recorded bytes are the exact CI-V frame; it raises `DataReceived` with a meter reply and asserts the decoded `SMeterDbm` is right. This is the direct payoff of the transport seam from Chapter 4 — the single design decision that made the whole radio layer testable. The fake is a handful of lines because the interface it implements is deliberately tiny.


## Round-trip Tests as Proof

For the signal-processing chains, the suite uses a technique already met in Chapters 6 and 7: the round-trip. Because every modulator has a matching demodulator, a test can run a known input all the way through encode and straight back through decode and assert it comes out unchanged — no radio, no sound card, just math. The APRS pipeline does it end to end (modulate a packet to audio, demodulate it back, assert the same packet), and CW and RTTY do the same with their modulator mirrors, at multiple sample rates. The file names say it plainly — `AprsReceiveRoundTripTests`, `EndToEndPipelineTests`. A round-trip is a strong proof: if any layer's encode and decode disagree by a single bit, it fails, and it does so deterministically.

> **Jargon, in plain words** — A **fake** (or mock/stub) is a stand-in for a real dependency that a test controls — here, a fake radio connection. A **round-trip test** runs data through a transform and its inverse and checks you get the original back. **Loopback** is a real network connection from the machine to itself, used to test network code without a second computer. **xUnit** is the .NET testing framework the suite uses.


## Exact-byte Assertions

Where a value must be precisely right — a CI-V frame, a BCD-encoded frequency, a CTCSS tone, a WebSocket accept key — the test asserts the exact bytes, not a plausible-looking shape. This is the testing face of the never-guess discipline from Chapter 3: the BCD tests pin `88.5 Hz → 00 08 85`; the APRS address tests match the 1.0.1 spec's worked example `!4903.50N/07201.75W-` byte for byte; the WebSocket handshake is checked against the RFC's published vector. Asserting exact bytes is what catches the silent, off-by-a-bit errors that 'it looked right' never would — the whole reason the frame builder and codecs were written to be byte-deterministic in the first place.


## The Seams That Make It Possible

It is worth naming how much of the architecture exists partly for testability. Every interface introduced in this book doubles as a test seam: `ICivTransport` lets the Transceiver run on a fake radio; `IAudioCapture`/`IAudioStreamOutput` let `RemoteAudioLink` push a tone through real UDP loopback to a fake output (Chapter 10); `ITqslProcessRunner` lets `LotwBridge` be tested with no TQSL installed (Chapter 13); the pure functions (`ShouldTrip`, `MorseDecoder`, `BcdCodec`, `WebSocketHandshake.ComputeAcceptKey`) are directly unit-testable because they take data and return data. The lesson for a maintainer is that when you add a feature with a hardware or network edge, putting that edge behind an interface is not just clean layering — it is the thing that lets the feature be tested at all.


## The Flaky-socket Lesson

One category of test is genuinely hard: a test that relays through more than one background task and a real socket. The project hit this concretely, and CLAUDE.md records it. A `TcpCivTransport` test waited a fixed two seconds for data to traverse a five-hop async relay chain — radio transport → `CivTcpServer` → network → `TcpCivTransport` read loop — and it flaked once under full-suite system load, when those two seconds were not enough. A fixed delay encodes a guess about timing, and under load the guess was wrong.

> **Why it matters** — A flaky test is worse than a missing one: it erodes trust in the whole suite, so a real failure gets dismissed as 'just the flaky one.' The root cause here was not the code under test but the test's assumption that a multi-hop async relay would always finish within a fixed, tight window. The fix is not a longer fixed sleep — that just moves the guess — but to wait on the actual completion signal with a generous ceiling.


## Generous Timeouts and Polling

The fix, now a coding standard, is to wait for the event with a generous timeout and a clear failure message, or to poll for the condition — never a single tight fixed delay:

```
var completed = await Task.WhenAny(tcs.Task, Task.Delay(TimeSpan.FromSeconds(10)));
Assert.True(completed == tcs.Task,
    "Timed out waiting for DataReceived to fire — the relay chain (radio
    transport -> CivTcpServer -> network -> TcpCivTransport) did not complete
    within 10 seconds.");
```

Two things make this good. The ten-second ceiling is generous enough that normal load never reaches it, so the test does not flake — but it is still a ceiling, so a genuinely hung relay fails rather than hanging forever. And the assertion message names the exact chain that must have completed, so when it *does* fail, the maintainer knows precisely what did not happen. A sibling test with a shorter chain uses the polling form — a loop that rechecks the condition every 50 ms until a deadline — which is the same idea: wait for the real signal, bounded by a generous deadline, instead of guessing a duration. Verified stable across many consecutive full-suite runs after the change.


## What Tests Cannot Catch

The suite is large and it is honest about its limits, and those limits recur as a theme in this book. A green suite did not catch the macOS audio crash (Chapter 9), because the relevant test correctly *skips* off-platform — so it passed on Windows and in CI while the real Mac crashed. A green suite cannot see an Avalonia control that renders invisibly (Chapter 15), because nothing throws. The conclusion, stated throughout, is that tests prove the logic and the protocols, but platform-specific rendering and real-device behavior must be verified by running the actual app on the actual platform. The suite is necessary and trusted; it is not, by itself, sufficient, and knowing which failures it structurally cannot see is part of using it well.

> **Design takeaways** — Hardware and network edges live behind interfaces, so tests inject fakes and exercise the real logic over fakes or loopback. Signal chains prove themselves with deterministic round-trips; precise values are asserted byte-for-byte. The architecture's seams are test seams. Multi-hop socket tests use a generous timeout or polling with a descriptive message, never a tight fixed delay — and the suite's blind spots (off-platform skips, silent rendering bugs) are covered by running the real app, not by the suite alone.

> **Maintainer's rule** — Add a feature, add its seam: a hardware/network edge goes behind an interface so it can be faked. Prove a new signal path with a round-trip against its own inverse, and pin any must-be-exact value byte-for-byte. Never time a multi-task/real-socket test with a single tight delay — wait on the real completion with a generous ceiling and a message naming the chain. And never read a green suite as proof a platform-specific or on-screen behavior works; run the app to confirm that.


# 23. Build, Packaging & Signing

*One codebase to four platforms, installers built on each runner's own tools, and code signing that is optional, credential-gated, and inherited from a central account — so the same pipeline produces a signed release or an honest unsigned one with no change.*

> **What this is / What it's for** — The last concern is shipping: how one C#/.NET 10 codebase becomes installers for Windows, macOS, Linux, and the Raspberry Pi, and how those builds get code-signed so operating systems do not warn users away from them. This chapter covers the two GitHub Actions workflows, the per-platform packaging, and a signing design whose defining property is that it is optional and credential-gated — the same pipeline ships signed or unsigned without editing the pipeline.

> **In one sentence** — A CI workflow builds and tests on every push; a release workflow publishes self-contained builds per platform, packages each with that platform's native installer tooling, and signs them through steps that self-gate on whether the signing credentials are present — so signing is an optional, inherited capability, never a build-breaking requirement.


## One Source, Four Platforms

The whole project targets .NET 10 and Avalonia 12 specifically so that one codebase runs on all four supported platforms — Windows, macOS, Linux desktop, and Raspberry Pi OS on ARM64. That choice, defended in CLAUDE.md's framework-version decisions, is what makes a single release pipeline possible: there is one set of projects to build, and the per-platform work is confined to producing the right runtime-specific binary and wrapping it in the right installer. The .NET version is pinned to `10.0.x` in every workflow, so a runner never silently builds against a different SDK.

> **Jargon, in plain words** — A **RID** (runtime identifier, e.g. `win-x64`, `osx-arm64`, `linux-arm64`) names the OS-and-CPU a build targets. A **self-contained** publish bundles the .NET runtime into the app so the user installs nothing else. **Code signing** attaches a verified publisher identity to a binary so the OS trusts it. **Notarization** is Apple's extra cloud check that a macOS app is signed and malware-scanned. **CI** (continuous integration) is the automated build-and-test on every change.


## Two Workflows: CI and Release

There are two GitHub Actions workflows with distinct jobs. `ci.yml` runs on every push: it restores, builds the UI project (which pulls in every layer), and runs the full xUnit suite — the gate that keeps `main` green. `release.yml` runs when a version tag is pushed, and it is the one that produces shippable artifacts for all four platforms. Keeping them separate means ordinary development gets a fast build-and-test signal, while the heavier, multi-runner packaging only happens when you actually cut a release by tagging.

```
# ci.yml — every push
- name: Build UI (all app layers)
  run: dotnet build IcomRigControl.UI/IcomRigControl.UI.csproj -c Release --no-restore -v minimal
- name: Test
  run: dotnet test IcomRigControl.Tests/IcomRigControl.Tests.csproj -c Release -v minimal
```


## Self-contained Publish per RID

The release workflow's portable-build job runs on a matrix of operating systems and produces a self-contained publish for each RID, so each platform's artifact carries its own runtime and the user needs no prior .NET install:

```
dotnet publish IcomRigControl.UI/IcomRigControl.UI.csproj
  -c Release -r ${{ matrix.rid }} --self-contained true
  -o publish/${{ matrix.rid }}
```

The matrix is the mechanism that turns one codebase into four binaries: the same publish command runs on a Windows runner for `win-x64`, a macOS runner for the Apple RIDs, and Linux runners for `linux-x64` and the Pi's `linux-arm64`. The zip-up step even branches on `runner.os` — `Compress-Archive` on Windows, `zip` elsewhere — a small reminder that cross-platform packaging means using each runner's own tools rather than assuming one shell.


## Installers on Native Runners

Beyond the portable zips, the release workflow builds a real installer for each platform, each on its own native runner using that platform's standard tooling: NSIS for the Windows `Setup.exe`, a `.dmg` for macOS (via `create-dmg` and a `make-macos-app.sh` script), and `.deb`/`.rpm` packages for Linux. The principle is the same one that shaped the audio layer in Chapter 9 — use the platform's own native tool rather than a lowest-common-denominator substitute. A Windows user gets the NSIS installer they expect; a Mac user gets a `.dmg` they drag to Applications; a Debian or Raspberry Pi user gets an `apt`-installable `.deb`.


## Signing That Is Off by Default

The defining decision of the whole packaging story is that code signing is optional and credential-gated. Every signing step self-gates on whether its credentials or config are present, so the pipeline runs identically whether or not signing is set up — it simply produces a signed artifact when the secrets exist and an unsigned one when they do not. The Windows signing step is the clearest example:

```
- name: Sign installer (Azure Trusted Signing)
  if: ${{ vars.AZURE_SIGNING_ACCOUNT != '' }}
  uses: azure/trusted-signing-action@v0
  # ...endpoint, account, cert-profile from account-level secrets/vars
```

The `if:` condition means the step is skipped entirely until the account-level variable `AZURE_SIGNING_ACCOUNT` is set, and the macOS job self-gates the same way on `APPLE_SIGNING_IDENTITY`. Crucially, the signing configuration lives at the GitHub *account* level (secrets and variables inherited by every repo), so the workflow YAML holds only references like `secrets.AZURE_TENANT_ID` — nothing sensitive, which is why the repository can even be public. Set the config once at the account level and every app signs; leave it unset and every app ships unsigned, from the exact same workflow.

> **Why it matters** — Tying signing to a build-breaking requirement is a common and painful mistake — it means a contributor without the certificates cannot build a release at all, and it tempts people to commit secrets into the repo. Making every signing step self-gate on credential presence inverts that: the default (no credentials) is a clean unsigned build, signing is a capability you add by configuring an account, and no secret ever lives in the tracked YAML. The same pipeline serves a solo developer with no certs and a fully-signed public release.


## The Delegating Windows Shim

For local builds the same philosophy appears in `build/sign-windows.ps1`, and it is deliberately tiny because it holds no configuration at all — it delegates to one central signer shared by every KE4CON app:

```
$signScript = $env:SIGN_SCRIPT
if (-not $signScript -and $env:SIGNING_DIR) { $signScript = Join-Path $env:SIGNING_DIR "sign.ps1" }
if (-not $signScript -or -not (Test-Path $signScript)) {
    Write-Warning "Central signer not found ... SKIPPING signing. Output will be UNSIGNED."
    exit 0
}
```

The shim resolves the central signer through two environment variables (`SIGN_SCRIPT`, then `SIGNING_DIR`) — no default path is written in the repository, because where the signer lives is private to the owner's computer — and if it cannot find it, it *warns and exits zero* — unsigned, never failed. The central signer in turn gates on `az login`, skipping cleanly when the developer is not authenticated. So a local packaging run produces a signed build if you are logged in and an unsigned one if you are not, with no change to the command. No per-repo signing config, no secrets in the tree, one publisher identity for every app — the repo-level file is just a forwarder.


## macOS Notarization in the Cloud

macOS is the most involved target because Apple requires not just signing but notarization, and the workflow does the whole dance on GitHub's macOS runner — no physical Mac needed at release time, which means a tag pushed from Windows can produce a signed, notarized `.dmg`. The signing order is specific and load-bearing: inner dylibs first, then the main executable, then the bundle (never `--deep`), using the entitlements in `build/entitlements.mac.plist` that grant the JIT/hardened-runtime exceptions a .NET app needs; then notarize the `.app`, staple the ticket, repackage the stapled app into the `.dmg`, and finally sign the `.dmg` itself. Each piece self-gates on `APPLE_SIGNING_IDENTITY`, so until the Apple secrets are set the job simply builds an unsigned `.dmg`.


## The Honest Unsigned Fallback

Because signing may be off — the certificates cost money and may lapse — the project treats the unsigned path as a first-class, documented outcome, not an embarrassment. The build scripts ship unsigned output cleanly, and the user documentation always includes the exact clicks to get past the Windows SmartScreen 'unknown publisher' warning and the macOS Gatekeeper 'unidentified developer' block. This is the same honesty discipline that runs through the whole project — the backup-of-record log, the frankly-stated CW decoder limits, the hardware-verification caveats on the memory-write feature. A signed release is the goal when credentials are present; an unsigned release with clear instructions is the honest, working fallback when they are not, and the pipeline supports both without pretending either is the only one.

> **Design takeaways** — One .NET 10 / Avalonia 12 codebase ships to four platforms through a matrix that publishes self-contained per-RID builds and packages each with the platform's native installer. A CI workflow gates every push on build-and-test; a release workflow produces the artifacts on a tag. Signing is optional and credential-gated at every step, configured once at the account level (nothing sensitive in the YAML), delegated locally to a central shim that skips cleanly — so the identical pipeline yields a signed release or an honest, documented unsigned one.

> **Maintainer's rule** — Keep signing optional: every signing step self-gates on credential presence, and no secret ever enters the tracked YAML or a per-repo file — reference account-level secrets/vars and delegate local signing to the central shim. Build each platform's installer with that platform's native tool on its own runner. And keep the unsigned fallback documented and working; a release path that only functions with certificates present is a path that will one day not function at all.
