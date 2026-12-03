# Programming Guide — build pipeline

The Programming Guide is the third of the three core documents: a developer/maintainer
code book that explains **how AND why** the code works. Every section answers *What it
does → Why it was built this way → How it works*, grounded in the real source with
exact code excerpts. It is the one core document with **no screenshots**.

## Pipeline

```
programming-guide/
  build.py          -> ../published/IcomRigControl_Programming_Guide.docx (+ .md mirror)
  chapters/*.json   One JSON file per chapter (the living source of truth).
```

`build.py` imports the shared house style from `../docs_generators/style.py`. Run
`python build.py` to regenerate the `.docx` and the `.md` mirror. `GUIDE_OUT` overrides
the `.docx` path when Word has the file locked.

Blocks reuse the shared renderer: `h1`, `h2`, `p`, `steps`, `bullets`, `table`, `code`,
and `callout` (kinds `note`/`tip`/`important`/`warning`). The programming-guide callout
conventions ride on those four kinds with specific labels:

- **"What this is / What it's for"** (`note`) — opens each chapter.
- **"In one sentence"** (`tip`) — the one-sentence version, also near the top.
- **"Jargon, in plain words"** (`note`) — defines a term inline where it first appears.
- **"Why it matters / Design takeaways"** (`important`) — closes each chapter.
- **"Maintainer's rule"** (`warning`) — the one rule a future maintainer must not break.

## Chapter outline (frozen — the contract)

Organized by the project's four architecture layers (CivEngine → RigModel → Services →
UI), bracketed by an orientation chapter and cross-cutting chapters. Grounded in the real
classes; do not invent names or paths.

1. **Orientation & Architecture** — what the program is, the backup-of-record philosophy,
   the four layers and the "never mix concerns across layers" rule, the three supported
   radios, the tech stack, and how to read this book.
2. **CI-V Framing & the Frame Builder** — `CivFrameBuilder`, `CivCommands`, `Build()`, the
   `FE FE … FD` frame, radio/controller addresses.
3. **BCD & the "Never Guess a Value" Discipline** — `BcdCodec` (frequency and CTCSS tone),
   verified-from-source as a worked example.
4. **The Transport Seam** — `ICivTransport` and why every serial path is mockable.
5. **Reading the Radio: the Transceiver** — the `RigModel` layer: properties, events, the
   polling loop, meter decode, and `Dispatcher` thread-marshaling.
6. **The AFSK / AX.25 / APRS Pipeline** — modulate ↔ demodulate, HDLC, FCS, AX.25,
   `AprsParser`, and the modulate→decode round-trip test philosophy.
7. **Decoding Modes: CW & RTTY** — the Goertzel-based DSP, streaming decoders, round-trips.
8. **Remote Over the Network (Phase 9)** — `CivTcpServer`, `TcpCivTransport`,
   `CivNetworkProtocol`, and the non-empty auth token.
9. **Audio Architecture** — `IAudioPlayer` / `IAudioCapture` / `IAudioStreamOutput`,
   platform selection via `AudioDevices`, and the every-construction-site lesson.
10. **Remote Audio Engine (Phase 12)** — Opus/Concentus, the jitter buffer, `RemoteAudioLink`.
11. **The Web Remote Server (Phase 13)** — `WebRemoteServer`, the WebSocket handshake,
    PCM-over-WebSocket audio, and the in-process self-signed HTTPS listener.
12. **Logging & Backup-of-Record** — `QsoLogger`, ADIF, the resilience principle, QSO audio.
13. **External Integrations** — callsign lookup, LoTW/TQSL, the defensive HRD SQLite bridge,
    N1MM/WSJT-X UDP.
14. **Transmit Safety** — `AudioTransmitter`, the `TransmitInhibited` guard, `SwrProtection`.
15. **The UI Layer: MVVM & Avalonia Realities** — view-models and the documented Avalonia
    workarounds (ToggleButton over CheckBox, multi-binding converters, `InvalidateVisual`).
16. **Testing Strategy** — fakes, round-trip tests, the flaky-socket-test lesson, and the
    platform-skipped audio tests.
17. **Build, Packaging & Signing** — cross-platform targets, Azure Trusted Signing, CI.

Version 1.0.0.
