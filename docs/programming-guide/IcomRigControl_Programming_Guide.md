# IcomRigControl Programming Guide

*How and why the code works — a developer and maintainer's code book, grounded in the real source.*

*Generated December 02, 2026 · Markdown is the living source of truth.*


---


# 1. Orientation & Architecture

*What IcomRigControl is, the one principle that shapes every design choice, and the four layers the whole code base is built from.*

> **What this is / What it's for** — This chapter is the map for everything that follows. It explains what IcomRigControl does, the single principle that drives its design, and the four-layer architecture every later chapter slots into. Read it first; every other chapter assumes you know which layer it lives in and why.

> **In one sentence** — IcomRigControl is a cross-platform C# desktop application that controls three Icom radios over their CI-V serial protocol, and it is organized into four strictly separated layers so that the hard, testable parts (the protocol and the radio model) never depend on the screen.


## What This Program Is

IcomRigControl is a desktop application for amateur-radio operators that controls three Icom transceivers — the **IC-7300**, the **IC-7300MK2**, and the **IC-705** — over a serial control link, and layers a full operating ecosystem on top: a spectrum waterfall, a QSO (contact) log, digital-mode decoding (CW and RTTY), HF APRS, remote operation over a network, and a browser-based phone/tablet client. It runs on Windows, macOS, Linux, and the Raspberry Pi from one code base.

> **Jargon, in plain words** — **CI-V** (Computer Interface V) is Icom's decades-old serial control protocol — short binary messages that tell the radio to change frequency, read a meter, key the transmitter, and so on. **QSO** is ham shorthand for a two-way contact with another station. **Transceiver** means a radio that both transmits and receives; in this book, capital-T **Transceiver** also names the C# class that models one.

The program is written in **C# on .NET 10**, with an **Avalonia 12** user interface. It is a real, shipping application with a large automated test suite (527 tests at the time this guide was written). This book is not a tour of the screens — that is the User Manual's job. This book explains the code: what each part does, why it was built the way it was, and how it actually works, quoting the real source.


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
| xUnit | The test framework. | Runs the 500-plus-test suite. Platform-specific pieces are skipped on the wrong OS rather than failed (the testing chapter explains). |

Two dependencies are worth flagging now because they were chosen for cross-platform reach specifically: **Concentus**, a pure-managed Opus audio codec (no native library, so it runs on the Pi), used by remote audio; and **PdfPig**, a pure-managed PDF reader used to import ICS-205 plans. Both appear in their feature chapters. The rule for adding any package is to list it in `CLAUDE.md` first — the project keeps a single authoritative NuGet list there.


## How to Read This Book

The chapters are ordered from the bottom of the stack upward, so each builds on the last. Chapters 2–4 are the CivEngine foundation (framing, BCD, the transport seam). Chapter 5 is the Transceiver, the heart of the RigModel layer. Chapters 6–7 cover the packet-audio and digital-mode DSP. Chapters 8–11 are the network, audio, remote-audio, and web-remote subsystems. Chapters 12–14 are the Services that make it an operating ecosystem — logging, integrations, and transmit safety. Chapter 15 is the UI layer, 16 is the testing strategy, and 17 covers build, packaging, and code signing.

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
