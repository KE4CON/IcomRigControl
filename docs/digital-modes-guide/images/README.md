# Digital Modes Operating Guide — images (screenshot placeholders)

Screenshots embedded in the Digital Modes Operating Guide. The build (`build.py`)
embeds each image referenced by an `{"image": {"path": "images/…"}}` chapter block.
**Until a referenced file exists here, that figure renders as the dashed "SCREENSHOT"
placeholder** (with its caption), so the build never breaks — drop the file in and
rebuild (`python build.py`) to make the real screenshot appear.

Capture these from the running app on your own machine. PNG is ideal for UI
screenshots (sharper text than JPG); keep each a reasonable size (a window-sized
grab, well under ~2 MB). The build scales each to a centered ~4.6-inch width
automatically. Crop to just the window or the relevant part of the dashboard.

## Expected files (the screenshot placeholder list)

| # | File | Chapter | What it should show |
|---|---|---|---|
| 1 | `02-decode-keyer-group.png` | 2 — Setup | The dashboard's **DECODE & KEYER** button group (CW Decode, RTTY Decode, PSK31 Decode, MT63 Transmit, Feld-Hell Transmit, Keyer) and the **REMOTE** group's Rig Server and Companion Programs buttons. |
| 2 | `02-alc-meter.png` | 2 — Setup | The dashboard meter switched to **ALC** during a test transmit, ALC barely moving; the red **Receive-Only / TX-Inhibit** banner visible if it helps show it. |
| 3 | `03-cw-decode-window.png` | 3 — CW | The **CW Decode** window: Start/Stop/Clear/Save, the Pitch (Hz) box and WPM readout, Zero Beat and CW Auto with the Filter box, the Reverse toggle, and the scrolling decoded text. |
| 4 | `03-keyer-window.png` | 3 — CW | The **Keyer Memories** window: the CW memories M1–M8 with text boxes and Send buttons, Save Messages and Stop CW, and the voice-memory T1–T8 buttons. |
| 5 | `04-rtty-decode-window.png` | 4 — RTTY | The **RTTY Decode** window: Start/Stop/Clear/Save, the Reverse and Auto buttons, the profile label, the scrolling text, and the transmit box with Send and Live TX. |
| 6 | `05-psk-decode-window.png` | 5 — PSK | The **PSK31 Decode** window: Start/Stop/Clear/Save, the Mode picker and Center (Hz) box, the green tuning hint, the scrolling text, and the transmit box with Send. |
| 7 | `06-mt63-transmit-window.png` | 6 — MT63 | The **MT63 Transmit** window: the Bandwidth and Interleave pickers, the sent-text log, and the type-to-transmit box with Send. |
| 8 | `07-feldhell-transmit-window.png` | 7 — Feld-Hell | The **Feld-Hell Transmit** window: the single Tone (Hz) box, the sent-text log, and the type-to-transmit box with Send. |
| 9 | `08-sstv-transmit-window.png` | 8 — SSTV | The **SSTV Transmit** window: the Mode dropdown, the Choose Image… and Calibrate Drive… buttons, the central image preview, the Send Image and Stop Sending buttons, and the status line. |
| 10 | `09-rig-server-window.png` | 9 — FT8 / Rig Server | The **Rig Server (Hamlib / rigctl)** window: the Port box (4532), the "Allow other computers on my network" toggle, Start/Stop, the connected-programs count, the address list, and the status line. |
| 11 | `09-wsjtx-radio-settings.png` | 9 — FT8 / Rig Server | WSJT-X **Settings → Radio** set for IcomRigControl: Rig = "Hamlib NET rigctl", Network Server = `127.0.0.1:4532`, PTT Method = CAT, Test CAT green. |
| 12 | `09-companion-programs-window.png` | 9 — FT8 / Rig Server | The **Companion Programs** window: the rig address at the top and one card per program (WSJT-X, N1MM+, HRD) with its Program file box, Re-detect/Launch, and the WSJT-X "Point at IcomRigControl" button. |

## Notes

- Use your **own** screenshots of the running app. Do not drop in Icom's or anyone
  else's copyrighted product images.
- If you add a figure to a chapter later, give it an `{"image": {"path": "images/…"}}`
  block and add a row here so the list stays complete.
- The main User Manual uses the same dashed-placeholder mechanism; this guide's figures
  are independent (its own files, listed above).
