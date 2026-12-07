# Winlink Integration Design — "One Roof"

**Status:** **Approved to build** (2026-12-07) — scheduled after Wave 3 completes. Pinned Pat
version to bundle: **v1.1.0** (latest stable as of 2026-12-06).
**Date:** 2026-12-07
**Audience:** maintainer / engineering note (internal). Users don't need this.

## Goal

Bring **Winlink** (radio email + the ICS/Winlink HTML forms) **inside IcomRigControl**, so the
station runs from one program — "one-stop shopping." Keep the EMCOMM discipline of *always
having a fallback*: the operator picks the transport, with a documented order of preference.

Transport preference (operator-selected, not silent auto-switch):

1. **SCS Pactor hardware modem** — primary. Cross-platform (works on Linux/Pi too).
2. **VARA HF / VARA FM** — fallback. **Windows only** (VARA is a Windows `.exe`).
3. **Telnet (internet)** — ultimate fallback. Always available when there's any IP path.

## Pat release status (checked 2026-12-07)

Pat is now a **stable 1.x** project — relevant because it means a settled config schema and API to
build against. From the [releases page](https://github.com/la5nta/pat/releases):

- **v1.1.0 — 06 Dec 2026 (latest).** Notably: **"Add support for PTB (PACTOR-TCP-Bridge) as a new
  PACTOR engine"** (a TCP path to Pactor alongside the existing serial `ptc-go` path — see the
  Pactor notes below); "Improve sandboxed form support and harden the web API"; "Require a valid
  6-character Maidenhead locator"; "Add a systemd user unit for running pat without root" (handy for
  an unattended Pi node).
- **v1.0.1 — 01 Nov 2026.** "Harden web UI against untrusted message and form content"; requires
  **Go 1.26+** to build; adds PNG/BMP image conversion.
- **v1.0.0 — 19 Apr 2026 (first stable).** **Config breaking changes** our writer must target the
  1.x schema for: `gpsd_addr` → `gpsd.addr`; `serial_tnc.baudrate` → `serial_tnc.hbaud`;
  `serial_tnc.rig` removed. Web config: "Remove unsupported PACTOR and AX.25 PTT Control options"
  (so Pactor PTT is the modem's job, not a Pat toggle — consistent with our transport matrix).
- **v0.18.0** earlier added a `pat init` config wizard, `pat version --check`, SIGHUP live config
  reload, a `{FormFolder}` template tag + a Standard-Forms update spinner, and VARA HF/FM busy-channel
  detection + bandwidth fixes.

**Implications for this design:**
- **Target the v1.x config schema** in the config writer (the renamed `gpsd.addr` / `serial_tnc.hbaud`
  fields; a 6-char grid is now required). Pin a known-good Pat version and track updates deliberately.
- **PTB (PACTOR-TCP-Bridge)** is worth evaluating: it exposes Pactor over **TCP** instead of only a
  serial device, which can be cleaner for an embedding app (and for a networked/remote Pactor setup).
  Your local SCS PTC-IIpro/DR-7800 still work via the standard serial path; PTB is an *additional*
  option to test, not a requirement.
- **"Harden the web API"** (v1.0.1/v1.1.0) may add CSRF/origin or auth behavior a controlling app must
  satisfy — verify against the v1.1.0 milestone/compare before relying on specific API calls.
- **Packaging note:** the Windows release asset is **32-bit (`windows_i386`)**; Pi assets are
  `linux_arm64` and `linux_armhf`. We bundle the prebuilt binary (building from source would need
  Go 1.26+), so Go version isn't our concern unless we ever compile Pat ourselves.

## Core idea: Pat is the engine, IcomRigControl is the cockpit

We do **not** reimplement the Winlink protocol (B2F, CMS auth, compression, modem glue) and we
do **not** merge code (Pat is Go, we're C#/.NET). Instead:

- **Bundle [Pat](https://github.com/la5nta/pat) (MIT license) as a helper process.** Launch it
  in `pat http` mode on localhost and drive it from IcomRigControl over its HTTP/JSON API.
- **Forms are the official Winlink "Standard Templates" — the same library Winlink Express
  uses.** Confirmed from Pat's source (`internal/forms/forms.go`): Pat checks
  `https://api.getpat.io/v1/forms/standard-templates/latest`, downloads the archive, and tracks
  it in a `Standard_Forms_Version.dat` file using Winlink's own version numbering — with a code
  comment noting it matches "Winlink Express" field behavior. There's an in-app updater
  (`POST /api/formsUpdate`) and a catalog (`/api/formcatalog`). So the operator gets the same
  forms and the same fill-the-form procedure they know from Express.
- IcomRigControl supplies: the **UI chrome** (transport picker, connect/session, status, launch,
  inbox framing), **CAT/frequency** via its existing **Rig Server (rigctld, port 4532)**, the
  **TX-Inhibit / SWR guard** (when PTT is keyed via CAT), and the **fallback logic**.

### Why this is the right shape

- Matches what IcomRigControl already is: cross-platform, headless-Pi-capable, **rigctld-native**
  (Pat consumes exactly the Rig Server we ship), scriptable.
- Winlink Express can't be embedded this way (Windows-only, closed, no Hamlib). Pat can.
- Pactor path is fully open (no proprietary modem), so it works on the Pi and in the EMCOMM
  group's Windows PCs alike.

## Architecture (respects the project's layer rules)

```
IcomRigControl UI  ── WinlinkViewModel / WinlinkWindow (transport, connect, status, open forms)
        │
IcomRigControl Services ── WinlinkService (Layer 3)
        │   • launches & supervises the bundled `pat` binary (pat http, localhost)
        │   • writes Pat's config.json (the "Point Pat at IcomRigControl" auto-config)
        │   • HTTP/JSON client to Pat: /api/status, /ws, /api/connect, /api/disconnect,
        │     /api/formcatalog, /api/forms, /api/formsUpdate, mailbox endpoints
        │   • reads status to arbitrate the sound card (VARA case)
        │
   (over TCP)  Rig Server (rigctld :4532) ◄── already shipped; Pat uses it for CAT/frequency
   (external)  pat.exe / pat  ◄── bundled per-platform binary
   (external)  SCS Pactor modem  /  VARA.exe  ◄── own the radio audio + PTT
```

`WinlinkService` consumes only the Rig Server + the Pat process — no CivEngine, no direct serial.
It is a process manager + HTTP client + a **pure, unit-testable Pat-config writer** (mirroring the
existing `WsjtxConfigurator` / `Com0comHelper` pattern). Pat's config is **JSON**, so the writer is
cleaner than the WSJT-X `.ini` surgery.

## Transport matrix — who owns CAT, PTT, and audio

| Transport | CAT / frequency | PTT | Audio / modem | Platforms | Sound-card conflict? |
|---|---|---|---|---|---|
| **Pactor (1st)** | IcomRigControl **Rig Server** (rigctld) | SCS modem keys radio directly | SCS hardware modem (its own cabling) | Win / Linux / Pi | **None** — IcomRigControl keeps its audio features |
| **VARA HF/FM (2nd)** | IcomRigControl **Rig Server** (so TX-Inhibit/SWR guard apply) — or VOX | VARA via CAT (preferred) or VOX | VARA.exe owns the **PC sound card** | **Windows only** | **Yes** — IcomRigControl must release audio capture during a VARA session |
| **Telnet (last)** | n/a | n/a | n/a (internet) | all | none |

**Key consequences:**
- **Pactor caveat:** let Pat take frequency control **solely from the Rig Server**; do **not** also
  wire the SCS modem's CAT line, or you get two CAT consumers on one radio. The modem only needs
  the audio + PTT lines.
- **VARA caveat (sound card):** only one app can hold the radio's USB sound card. When a VARA
  session is active, `WinlinkService` auto-stops IcomRigControl's own audio features (RX decode,
  remote audio, Band DVR, SSTV, etc.) and resumes them on disconnect — driven by Pat's
  `/api/status` or `/ws`. On the Pi this would also hit ALSA "device busy," but VARA is Windows-only
  anyway, so the Pi only ever uses Pactor/Telnet.
- **PTT safety:** keying PTT **via CAT through the Rig Server** keeps IcomRigControl's TX-Inhibit
  and SWR guard in force for Winlink transmit. If the operator configures VOX or a TNC/VARA-owned
  PTT line instead, that guard is bypassed — the UI must say so plainly.

## The fallback workflow (EMCOMM redundancy)

A **Transport** selector in the Winlink window: **Pactor ▸ VARA (Windows) ▸ Telnet**. Selecting one
rewrites Pat's active-modem config and validates prerequisites (SCS serial port present / `VARA.exe`
running / internet reachable). **Manual selection, not silent auto-switch** — the operator must
always know which path is live. A "Try next fallback" button steps down the list. Platform gating:
the VARA option is shown/enabled only on Windows (`OperatingSystem.IsWindows()`); Pactor and Telnet
everywhere.

## "Point Pat at IcomRigControl" — the config auto-write

On first use (and when the transport changes), `WinlinkService` writes Pat's `~/.wl2k/config.json`
(back it up first, write atomically — same discipline as `WsjtxConfigurator`):

- `hamlib_rigs`: `{ "icomrigcontrol": { "network": "tcp", "address": "localhost:4532" } }`
- **Pactor:** a `pactor` block with the SCS modem's serial `path` + `baudrate`, `rig: "icomrigcontrol"`.
- **VARA:** a `varahf` (or `varafm`) block, `rig: "icomrigcontrol"`, `ptt_ctrl: true` (CAT PTT via us).
- **Telnet:** no modem block needed.

Pat also accepts config over its API (`PUT /api/config`), so we can push settings without touching
the file if preferred.

## UI plan (honest about Avalonia's limits)

Avalonia has no reliable cross-platform embedded WebView, so we **don't** try to render Pat's web
GUI inside the app. Instead:

- **IcomRigControl natively owns:** transport selection, connect/disconnect, live session status
  (from `/ws`), the RMS/gateway list, forms catalog browse, and launch — a polished native panel.
- **Compose/fill a form** opens **Pat's own web GUI** (the exact Express-style HTML forms) in the
  app's **built-in browser pane** or the default browser, pointed at `localhost:<pat port>`. The
  form internals stay the official Winlink templates (we must not restyle those — parity is the
  point); we polish everything *around* them.
- Later optional polish: a fully native compose screen driven by `/api/forms` + `/api/formcatalog`,
  if we want to avoid the browser hop. Deferred — the web GUI is already complete and correct.

## Licensing & attribution checklist

- **Pat (MIT):** bundling/redistribution OK. Ship Pat's `LICENSE` + copyright
  ("Copyright (c) 2020 Martin Hebnes Pedersen (LA5NTA)"). Note Pat's own statement that it is **not
  affiliated with the Winlink Development Team / Winlink 2000**. Track upstream (don't hard-fork);
  consider contributing fixes back. Good-citizen, not absorb-and-hide.
- **VARA (proprietary):** **not** bundled. The operator installs VARA and enters their **own VARA
  registration** into VARA itself. IcomRigControl only detects `VARA.exe` and writes Pat's VARA
  config — it never handles the registration number.
- **Winlink Standard Templates (forms):** **downloaded at runtime** by Pat's updater — not bundled
  or redistributed by us. This is also how Express works.
- **Winlink network:** governed by the Amateur Radio Safety Foundation; use requires a registered
  callsign (the operator has one). The client's license grants no network rights — registration does.

## Build sequencing (Rule #1 — foundations first)

1. **This design doc** — approve first. *(done when you say go)*
2. **`WinlinkService` + pure Pat-config writer** (launch/supervise `pat http`, write/validate
   config.json, poll `/api/status`). Unit tests on the config writer (like `WsjtxConfigurator`).
3. **Transport selection + fallback + platform gating** (Pactor / VARA-Windows / Telnet), with the
   sound-card release on VARA sessions.
4. **Winlink UI:** native transport/session/status panel; "Compose form" opens Pat's web GUI in the
   built-in browser pane.
5. **Companion Programs integration** (detect/launch Pat; the "Point Pat at IcomRigControl" button)
   + **docs** (a User Manual Winlink chapter; a note in the Digital Modes guide).
6. **Packaging/CI:** bundle the per-platform `pat` binary (Windows `.exe` for your PC + the EMCOMM
   group; Linux/ARM for the Pi) and wire its presence into the installer.

Each step lands as its own PR, merged when CI is green (same flow as the Wave work).

## Risks / open questions

- **Pat binary bundling** adds installer size + per-platform binaries + an upstream-tracking chore.
- **SCS driver on non-Linux:** Pat's serial Pactor support references the external `ptc-go` project;
  on Windows the SCS driver must be installed. Verify against your PTC-IIpro and DR-7800 on real
  hardware. If the serial path is fiddly, evaluate the new **PTB (PACTOR-TCP-Bridge)** engine added in
  Pat v1.1.0 as an alternative.
- **Forms parity:** the templates come via `api.getpat.io` (a mirror), so spot-check a couple of ICS
  forms against your Winlink Express install before trusting full parity.
- **No embedded WebView** → the compose step hops to a browser pane. Acceptable; revisit if you want
  it fully native.
- **VARA registration/port details** and the exact VARA TNC TCP ports to put in Pat's config need a
  real Windows VARA install to confirm.

## What you get

A single program that does radio control, the waterfall, logging, the digital modes, **and** Winlink
email + the real ICS/Winlink forms — with Pactor first, VARA as a Windows fallback, and Telnet as the
last resort. Fully open and Pi-capable on the Pactor path; your EMCOMM group's Windows + IC-7300 can
run the same app with VARA as their backup.
