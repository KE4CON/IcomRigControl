# IcomRigControl — Change Log

A running list of changes, newest first, so you can see at a glance what was
done and when. Each entry notes the pull request (PR) and the commit it landed
in, so it can always be traced back in the git history.

---

## 2026-12-03

### Appearance — pick your own Light-mode background color from a color wheel

**Requested by the owner:** in Light mode, let the user choose the page
background color they want from a color wheel, and save it as their default.

- **New "Custom light-mode background" control in Settings → Appearance.** A
  color wheel (Avalonia's `ColorView`, ring style) plus a **"Use my own
  background color (Light mode)"** on/off toggle. Turn the toggle on, drag around
  the wheel to pick any shade, and click **Save Settings** — the whole app
  re-skins to that background immediately, and the choice is saved as your
  default so it comes back every time you open the app.
- **Scope is deliberately just the page background.** Panels, text, buttons, and
  the accent color stay the chosen style's values, so your pick can't make text
  unreadable against its own panel. A bad/blank value is ignored (falls back to
  the style's own light background — warm sand for *Soft raised*).
- **Light mode only.** The custom color is ignored in Dark mode, and the
  *Night (red)* style ignores it entirely (same as it ignores mode and accent),
  to protect night vision.
- Stored as `CustomLightBackground` (a `#RRGGBB` string) in `settings.json`;
  empty means "use the style's default." Uses the `Avalonia.Controls.ColorPicker`
  package (part of Avalonia itself, same 12.1.0 pin — no new third-party
  dependency). All 527 tests still pass.

### User interface — reach the Settings button on any screen

**Problem reported:** on the running app there was no visible way to get to
Settings — the button sat below the bottom edge of the window on smaller
screens, and the toolbar of buttons ran off the right edge, with no scrollbar to
reach either.

- **Tool buttons now wrap instead of running off-screen.** The row of 15 tool
  buttons across the top of the dashboard was changed from a single
  non-wrapping row to a wrapping layout (Avalonia `WrapPanel`), so the buttons
  flow onto a second line as needed and the **Settings** button is always
  visible. *(PR #12 — commit f9b3471)*
- **The window now auto-fits whatever screen it opens on.** On start-up the app
  measures the screen it is on and, if the designed window is taller or wider
  than the usable screen area, shrinks the window to about 95% of that area and
  re-centers it — so no content (including Settings) can fall off the bottom on a
  small display. This is DPI-aware, so it works correctly on high-resolution and
  scaled displays. *(PR #12 — commit ff1e977)*
- **Window default size adjusted** from 500 × 980 to 520 × 900, with a sensible
  minimum size (360 × 400) and open-centered behavior. *(PR #12)*

> Status: PR #12 is **open** (not yet merged at the time of writing).

### Documentation — Programming Guide completed (v1.0.0)

The third and final core document — the developer/maintainer **Programming
Guide** — was written in full and merged to `main`. It is a code book (no
screenshots) built on the same per-chapter pipeline as the other guides, with
every claim grounded in the real source code.

- **17 chapters, all complete:** 1 Orientation & Architecture · 2 CI-V framing ·
  3 BCD / never-guess · 4 the transport seam · 5 the Transceiver · 6 AFSK /
  AX.25 / APRS pipeline · 7 CW / RTTY DSP · 8 remote network (Phase 9) · 9 audio
  architecture · 10 remote audio engine (Phase 12) · 11 web remote server
  (Phase 13) · 12 logging & backup-of-record · 13 external integrations · 14
  transmit safety · 15 UI / MVVM & Avalonia · 16 testing strategy · 17 build,
  packaging & signing.
- Merged across **PRs #3–#10.**

### Documentation — Installation Guide finished

- **Chapter 12 (Callsign Lookup) enriched and rebuilt** — added a step-by-step
  "Using It in the Logger" section (the Lookup button fills in Name and Grid
  Square) and a "What the Status Line Tells You" table explaining every status
  message, all grounded in the real logger screen. *(PR #11 — commit 7daf8d4)*
- With this, all 14 Installation Guide chapters are complete.

### Documentation — PDFs collected for all three core documents

- Generated printable **PDF** versions of all three core documents into
  `docs/published/`, alongside the existing Word (`.docx`) files:
  - `IcomRigControl_Installation_Guide.pdf`
  - `IcomRigControl_User_Manual.pdf`
  - `IcomRigControl_Programming_Guide.pdf`

> **All three core documents (Installation Guide, User Manual, Programming
> Guide) are now complete.**

---

### UI modernization — design finalized, build starting

A full visual redesign was explored with interactive mockups and the direction is
now settled. Key decisions:

- **Selectable theme, chosen in Settings only** (no selector on the main
  dashboard — by request). Three independent choices:
  - **Mode:** Light or Dark (a real light theme).
  - **Style (11):** Modern, SDR console, Hardware, Retro terminal, Minimal flat,
    High-contrast, Soft raised, Blueprint, Field / tactical, Nord, Night (red).
  - **Accent (10):** Cyan, Blue, Teal, Green, Lime, Amber, Orange, Red, Pink,
    Purple.
- **Default for a fresh install: Soft raised · Light · Amber.** Changeable
  anytime in Settings; the choice persists across restarts.
- **Tool buttons move to the top, grouped by function** (Logging; Decode &
  Keyer; DX & Propagation; Remote; Tools & Setup) instead of one long row.
- **Two intentional per-style behaviors — to be documented in the manual so they
  aren't mistaken for faults:** (1) the **Retro terminal** style draws CRT
  scanlines across the whole screen, including the frequency readout, buttons and
  meters; (2) **Night (red)** locks to dim red on black and ignores the accent
  picker and the light/dark toggle, to preserve night vision.
- A contrast bug found during review (Field / tactical light-mode frequency
  digits were dark-on-dark) is noted and will be fixed in the build; a legibility
  pass across every style × mode is part of the work.

> Status: approved; implementation starting on its own branch/PR. The theme
> system centralizes colors so every window re-skins together.

---

## Still planned

- **UI theming build** — see the finalized design above; implementation in
  progress.

---

*This log is maintained by hand as work lands. For the complete, authoritative
history see the git commit log (`git log`).*
