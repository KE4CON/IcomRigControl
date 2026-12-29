# IcomRigControl — Change Log

A running list of changes, newest first, so you can see at a glance what was
done and when. Each entry notes the pull request (PR) and the commit it landed
in, so it can always be traced back in the git history.

---

## 2026-12-29

- **See every PSK signal at once (PR #232).** The new **Many PSK Signals** window, in the **DECODE & KEYER** menu, lists every PSK31 or PSK63 signal the radio lets through, one line each, with a mark on stations calling CQ. Click a line to read all that station has sent, and **Open in PSK window** to follow or answer it. This is the last of the DM780 pieces Jim approved; DM780's own list also covers CW and RTTY, ours does not. Building it also showed a fault in the new PSK receiver of PR #228: a very strong station 500 or 1000 Hz away could be read as if it were on your tone. That is fixed. Tested on a computer with made-up signals, not yet over the air. User Manual chapter 4060. 21 new tests.
- **An experimental way to use DM780 with IcomRigControl as its radio (PR #231).** Jim asked to use his own copy of DM780 alongside this program. DM780 gets its radio from HRD Rig Control, so the **Rig Server** window now has a **Ham Radio Deluxe link** that answers in Rig Control's place on the same port (7809). It covers frequency, both VFOs, split, mode, data, filter, transmit and the main knobs, and lists what the other program asked for, so a first try shows anything missing. It is off until you start it, reaches this computer only, respects Receive-Only and the SWR guard, and unkeys the radio if the other program disappears while transmitting. Built from HRD Software's published list and one open-source program that uses the same connection; **not yet tried with DM780**. User Manual chapter 7010. 32 new tests.
- **SSTV: 15 more picture types, and a much better receiver (PR #230).** SSTV Transmit and SSTV Receive now handle 18 types instead of three: Martin M1 and M2, Scottie S1, S2 and DX, Robot 36 and 72, PD50 to PD290, Pasokon P3, P5 and P7, and Wraase SC2-180. The picker shows how long each takes. Comparing with another SSTV program showed that the old receiver missed pictures completely in moderate noise. The new one finds and draws them with the noise as strong as the signal, corrects mistuning of up to about 100 Hz, and keeps pictures from slanting when the two sound cards differ in speed. **Stop Sending** ends a picture part way. Tested on a computer, not yet over the air.
- **Six more kinds of Hell, receive and transmit (PR #229).** The Feld-Hell windows now have a **Kind** picker: Feld-Hell, Slow Hell, Hell X5, Hell X9, FSK Hell 245, FSK Hell 105 and Hell 80, more of the DM780 modes Jim asked for. The two fast kinds show a page of five lines, because one line scrolls by too quickly to read. **Stop Sending** ends a transmission part way, and the status line says about how long it will take. Tested on a computer against fldigi's own Hell code, not yet over the air.
- **PSK: a much better receiver, and four more modes (PR #228).** The PSK31 Decode window now also has PSK250, QPSK63, QPSK125 and QPSK250, for eight modes in all. Comparing with fldigi's own PSK code showed that this program's signals were right, but its reader copied much less of a weak signal than fldigi's and often lost the first letter. The reader was rebuilt: in a noise test on a computer it now copies about as much as fldigi's in the PSK modes and more in the QPSK modes, and it keeps the first letter. It also stays quiet on plain noise, and the tuning hint then says **No signal heard**. Messages now start and end the way fldigi expects, so the last letter of a QPSK message is no longer lost there. Tested on a computer only, not yet over the air.
- **Console layout: less scrolling on a big monitor (PR #227).** Jim asked whether a bigger screen would get rid of most of the scrolling. A wider one already did, but on a taller one the knob sections and More controls stayed at their laptop heights, so all the extra room went to the waterfall. Now, once the panel is taller than 1,000 points, half of the extra height goes to the knob sections, a quarter to More controls and the rest to the waterfall. Laptop screens look exactly as before. Checked at 2,560 × 1,380 (a 27-inch monitor): every section fits with no scrolling. Jim then saw that the boxes in a row ended at different heights, which looked jagged; every box in a row now reaches the bottom of the tallest one.
- **Throb, receive and transmit (PR #226).** Another of the DM780 modes Jim asked for, with six settings: Throb1, 2 and 4 and ThrobX1, 2 and 4. It is very slow and very narrow, and prints in capitals. It is in the **Text Modes** window. Checked in both directions against the fldigi program on a computer; not yet tried on the air. User Manual chapter 4085. 16 new tests.
- **DominoEX and THOR, receive and transmit (PR #225).** Two more of the DM780 modes Jim asked for: nine DominoEX settings and seven THOR settings. Tuning is easy in both, because only the step from one tone to the next matters. The menu item **Olivia / Contestia / MFSK** is now **Text Modes (Olivia, MFSK, THOR…)**, and the window has two pickers: the kind of mode, then its setting. Checked in both directions against the fldigi program on a computer; not yet tried on the air. User Manual chapter 4085. 29 new tests.
- **Console layout: a taller waterfall (PR #224).** Jim asked for the scope and waterfall to be "just a tad bit taller". The scope panel now keeps at least 230 points (it was 170), and the Knobs & switches sections scroll inside a slightly shorter area (270 instead of 330 points) rather than pushing the waterfall down. On a 1440 × 880 window the waterfall panel grows from about 170 to about 225 points.
- **Console layout on the IC-705: both VFOs with their band, mode and repeater details (PR #224).** Jim approved a drawing of the IC-705's own frequency area, since its two VFOs are often on different bands (a 2 m repeater on one, 70 cm on the other). Now, on the IC-705, the big frequency has chips for its band, mode, **DUP−/DUP+** and **TONE/TSQL**, and in FM a repeater line with the frequency you really transmit on, the offset and the tones. The other VFO shows its own band and mode (newly read with command 26 01). The radio cannot report the other VFO's tones or shift, so under it the program shows what it read the last time that frequency was in use, marked "Remembered", and nothing if it was never in use; it never swaps VFOs by itself to read them. The label says **VFO A** or **VFO B** once you click A or B in the program, and goes back to **VFO IN USE** when it sees the two frequencies change places without the program's doing (someone pressed A/B on the radio), rather than show a wrong letter. The program now reads the two tone frequencies (1B 00 / 1B 01) on the IC-705, and a simplex reply of 10 to the split read (0F) is no longer ignored, so a DUP− shown once goes back to simplex. The IC-7300 and IC-7300MK2 display is unchanged. Not yet tried on a real IC-705.
- **MFSK, receive and transmit (PR #223).** The next of the DM780 modes Jim asked for. **DECODE & KEYER → Olivia / Contestia** is now **Olivia / Contestia / MFSK**, and its Mode list has nine more settings, MFSK4 to MFSK128. MFSK16 is the usual one, at about 60 words a minute. The program finds the signal by itself up to four tones off center. Checked in both directions against the fldigi program on a computer; not yet tried on the air. Pictures sent inside MFSK are not read. User Manual chapter 4085. 27 new tests.
- **Start each Ham Radio Deluxe program from here (PR #222).** Jim asked for a way to start HRD's rotor control and satellite programs, and the others, from inside IcomRigControl. The **Ham Radio Deluxe** card in **REMOTE → Companion Programs** now has five buttons: **Rig Control**, **Logbook**, **DM780**, **Satellite Tracking** and **Rotor Control**. They only start the programs; HRD's settings are not touched. Also fixed: the program looked for HRD in a folder, and under a file name, that HRD does not use, so it would not have found it by itself. Not yet tried on a computer with HRD installed. User Manual chapter 7020. 5 new tests.
- **Olivia and Contestia, receive and transmit (PR #221).** Jim asked for the digital modes that Ham Radio Deluxe's DM780 has and this program lacks. The first two are in: **DECODE & KEYER → Olivia / Contestia** opens one window that reads and sends both. They are slow, very tough typing modes that print text from signals you can barely hear. All 18 Olivia and 19 Contestia settings are there, starting at Olivia 8/500. The receiver finds a signal up to 250 Hz off tune by itself (8/500) and says how strong it is and how far off. Before you send, the window shows how long the message will keep the radio transmitting; **Stop Sending** ends it early, and anything over 9 minutes is refused so you can identify in time. A **Weak signals** button reaches a little further into the noise. Checked on a computer against the free fldigi program, in both directions and in every setting. Not yet tried on the air. New User Manual chapter, "Olivia and Contestia". 27 new tests.
- **HRD Logbook: contacts you log now really go into HRD (PR #220).** The manual said the HRD bridge adds each new contact to Ham Radio Deluxe's logbook, but that step was never connected, so it only ever read HRD's log. It is connected now. The unused writing code also had the wrong date, time and frequency formats for HRD 6.9 and later; it now follows HRD Software's own Logbook Validator page, and adds signal reports, name, grid, state and notes. To protect your HRD log, the program copies it to Documents/IcomRigControl/HrdBackups before the first contact after each start (five copies kept), skips a contact that is already there, and writes nothing to a logbook it does not recognize or one from an HRD older than 6.9. The **Integrations** line says what happened to each contact. Contacts logged before this version are not sent: export them as ADIF from the QSO Logger and import that file in HRD. Tested with made-up logs only, not yet with a real HRD.
- **User Manual: where Ham Radio Deluxe does more (PR #220).** Jim asked for a fair word about what Ham Radio Deluxe does better than this program. The HRD, N1MM and WSJT-X chapter now compares the two: HRD's hundreds of radios, 200-plus awards, dozens of digital modes with up to 40 signals at once, rotator control and paid support, beside what this program offers. Taken from HRD's own website.

## 2026-12-24

- **Console layout: the needle meter's inner scale now stands out when you pick a meter (PR #219).** Trying PR #218, Jim found that clicking PO, SWR, ALC, Vd or Id seemed to do nothing on the needle meter. The inner scale did change, but while receiving it was drawn so faint and small that the change was easy to miss. Now the inner scale is never faded: it is drawn in the accent color with its name in large letters, and only the outer S scale is dimmed a little while you transmit. A new line under the meter says in words which scale the needle is reading, for example "The needle is reading S now. Inner scale: SWR, read while you transmit."
- **Console layout: raised, 3D-looking knobs, and the needle meter gets a scale for each transmit meter (PR #218).** Jim liked how the knobs turn now and asked for them to look more 3D. The small knobs and the main dial are now drawn raised, with a soft shadow, a bevelled rim and a domed face, all shaded from the theme's own colors so they suit light and dark views; they turn exactly as before, and the small knobs are a little bigger (42 instead of 36 points). He also found that the needle meter kept the S scale whichever of PO, SWR, ALC, Vd or Id he clicked. The needle meter now has two scales, like a radio's meter: S on the outer arc, read while receiving, and the chosen transmit meter on the inner arc, read while transmitting, with its own marks (watts to the radio's rated power, SWR spread like a real SWR meter and red from 3:1, ALC, volts, amps to 4 A on the IC-705 and 25 A on the 7300s). The scale being read is drawn clearly and the other faded. A short sentence under the meters now says what the chosen one measures, so Vd and Id need no looking up: in Icom's words, the drain voltage and drain current of the final amplifier transistors (IC-705 Basic manual, p.32).
- **Console layout: a needle S-meter to choose, the other VFO always shown, knobs that turn in a circle, and a filter width that follows PBT (PR #217).** Four things Jim asked for while trying the sectioned Console. (1) **Settings > Appearance > Signal meter (Console layout)** chooses the SIGNAL box's **Bar (segments)** (the default, as before) or a **Needle meter** of our own plain design on the same S1-S9 / +60 dB scale. (2) The radio's other VFO is now shown all the time, in smaller numbers to the right of the big frequency, instead of only during split; the big one says **RECEIVE + TRANSMIT** (or **RECEIVE** in split) and the small one **OTHER VFO** (or **TRANSMIT (SPLIT)**, lit). They do not say A or B, because the radio has no command that tells the program which VFO it is on (command 07 has no read form), and the program does not guess. It uses the other-VFO reading that PR #216 keeps up to date every second. (3) The Console's knobs now turn by circling the mouse round them, clockwise for up, instead of by dragging up and down. The turn counts only how far you move round, so grabbing a knob never makes it jump and passing the gap at the bottom does not throw it to the other end. The wheel and arrow keys work as before. (4) The words under the filter picture now say roughly what gets through once PBT 1 and PBT 2 are apart, such as **≈ 1.8 kHz getting through (2.4 kHz filter)**, and the picture never shows PBT making the passband wider than the filter (it used to, if the two were turned outwards). Icom's references do not give the hertz per PBT step, so this follows the free program wfview (one community source) and is marked **≈** and on the hardware check sheet. IC-705 2 m / 70 cm VFO display: next, in its own PR.
- **The program now follows the radio, not just the other way round (PR #216).** Jim asked whether changes made on the radio show in the program. Before this, only the frequency, the mode and the meters did; the knobs and switches were read once when you connected, split and FIL1/2/3 never, and connecting tuned the radio to 14.074 MHz. Now the program reads the radio's own frequency at connect and leaves it there, and keeps asking while connected: frequency, mode, split and the other VFO every second (so the screen catches up even with the radio's CI-V Transceive off), and every knob and switch a few at a time, all of them within about five seconds, without slowing the meters or the waterfall. A knob you are turning in the program is not read back for a moment, so it never jumps back. No radio can be asked which VFO (A or B) is selected, so the program knows that only when you chose it in the program. Radio Menu settings are still read when that window opens and on Refresh. Not yet tried on a radio.
- **Console layout: knobs and switches in sections, each beside what it changes (PR #215).** Jim found that turning PBT 1 or PBT 2 told him nothing, because the filter picture was hidden under **More controls**, and asked for the controls to be grouped by job the way the radio groups them, each with its own picture or meter. The Console's long rows of knobs and switches are now sections: **RECEIVER** (volume, RF gain, squelch, preamp, AGC and the attenuator, over the signal bar with SQUELCH OPEN / squelch closed and OVF), **RECEIVE FILTER** (the filter picture with PBT 1, PBT 2, the filter width, FIL1-3, SHARP/SOFT and the notch around it; the picture now gets wider and narrower with the real filter width, and **Center PBT** puts both PBT knobs back to the middle), **NOISE** (NB, NR, ANF and their levels), **TRANSMIT** (RF power beside a power-out bar, mic gain beside an ALC bar, compressor, monitor, VOX, TX width, split), **CW** (shown in CW and CW-R only), **FM & TONES** (shown in FM and DV only) and **RADIO**. Settings with up to four choices show every choice with the one in use lit, instead of one button that steps through them. Knobs read in words: PBT and the notch say **center**, **left 12** or **right 30** (not "-50"), RF power reads in watts, BK-IN delay gives its time at your CW speed, and a level knob is dimmed and says, for example, **NB is off** while its switch is off. PBT and the notch show positions rather than hertz because Icom's command references do not give the hertz per step; that is now on the hardware checklist. Which control goes in which section is one table in the program, so sections are easy to rearrange as Jim tries it. The Classic layout keeps its drawer; its PBT and notch sliders get the same readouts and its filter picture the real width. User Manual chapter 1025 rewritten for the sections. 37 new tests.
- **Radio Menu: the original IC-7300's remaining settings, and scope edges on all three radios (full-control pass) (PR #214).** The IC-7300's Radio Menu list was rebuilt from Icom's newer IC-7300 manual (version 11a), with two independent PDF readers that must agree. Every setting the program already had came out the same, except the contest "present number", which now starts at 1 as the manual says. 216 of its 217 settings can now be changed from the program, up from 142, including 18 settings only the newer manual lists (the [▲]/[▼] and microphone key settings, a fourth scope edge per band, and the PTT port function). Newly usable on the IC-7300: the FM split offsets, the scope and RTTY colors, PTT tune, quick RIT clear, the AF/IF output choice and the [VOX/BK-IN] and [AUTOTUNE] key settings. The band scope's fixed edges are now settable on all three radios (IC-7300 and MK2: 52 each, IC-705: 51): type a lower and an upper edge in MHz, and nothing is sent unless both are inside the row's band. Also fixed: the IC-705's contest "present number" was wrongly hidden. Still not in the list: the IC-7300's opening message (text), the IC-705's manual GPS position items and, on purpose, the MK2's network address settings. Not yet tried on a real radio.
- **Radio Menu: the IC-705's remaining settings, color settings and complete pick-lists (full-control pass, group 7b) (PR #212).** The IC-705's Radio Menu list used to stop at item 0238 (the scope edges); it now runs to item 0362, the end of Icom's table, adding 124 settings: audio scope, CW/RTTY decode, GPS, voice recorder, VOX, NB and display. The radios' color settings (the IC-705's scope and display colors, the IC-7300MK2's scope, waterfall and decode colors) now have red, green and blue sliders and a color sample. A bug is fixed: many pick-lists showed only the first one or two choices, because the menu builder stopped reading a list at the first bracket or could not spell out a range such as "0.0s to 2.0s"; VOX delay, Band Edge Beep, the MK2's subnet mask and others now show every choice, on all three radios. The IC-705's scope color settings were filed under SD Card and are now under Scope. The MK2's network address and port settings stay off the list on purpose: changing them from the program could cut off a network connection to the radio. Not yet tried on a real radio.
- **Station address book: load a roster file, or type members in (PR #211).** Jim asked for two ways to put a club roster into the address book, and worried that nobody would remember a fixed column order. **Load roster file…** now matches each column by its name (Call or Callsign, Name or First Name and Last Name, City or Location, State, County, Notes) in any order, leaves out columns it doesn't need, and shows the columns and the first stations as they will be saved before anything is saved; any column can be changed there. Choose **Add to my member list** (a second club's roster; a station in both keeps its details where the new file is blank) or **Replace my member list**. **Save a blank roster file…** gives a file with the column names already in it. For typing members in, **Enter** saves and the form clears for the next station. Corrections made in the address book still win over any roster. Net Control's **Load member list…** matches columns by name too, and a roster's notes now reach the address book. User Manual chapter 8090, "Loading a Roster File", with a new picture. 8 new tests.
- **Net logging, part 6: the net script on screen (PR #209).** Jim asked for the net's preamble and script to be on screen for all three radios, so net control isn't working from memory. Each saved net can now have its own **Net script** (in **Save or change a saved net**; a blank line between steps, and **Use the sample script** gives a starting point). **Read the net script** (beside **Go to net**) opens it in large print, one step at a time, with **Back**, **Next**, **Start over** and text-size buttons; the arrow keys and space bar step through it. Fill-ins such as `{NET}`, `{NCS}`, `{DATE}`, `{LOCAL}`, `{UTC}`, `{FREQ}`, `{MODE}` and `{COUNT}` are filled in as each step is shown. A net without its own script shows the preamble and closing instead. The script is only words to read: nothing is transmitted and the radio is not changed. Saved nets from before this change load as they were. User Manual chapter 8090, "The Net Script on Screen", with a new picture. 6 new tests.
- **Voice announce, the radio's own internet time, CI-V output for ANT, key settings, and a Radio Menu number fix (full-control pass, group 7a) (PR #210).** The Classic drawer and the Console's More controls gain **RADIO VOICE ANNOUNCE**: **Say all**, **Say frequency** and **Say mode** make the radio speak with its own voice (CI-V 13 00/01/02, all three radios). **Set Radio Clock** gains **Radio gets internet time itself** on the IC-705 and IC-7300MK2: the radio fetches the time over its own network connection (1A 07), and the window reads the result (1A 08) until it says succeeded or failed. The IC-7300MK2 gains a **CI-V out (ANT)** switch (1C 04), so an outside tuner or amplifier on the [ANT] jack can follow the band. The **Radio Menu** now lists the key settings Icom documents: the MK2's [VOX/BK-IN], [AUTOTUNE], [▲], [▼] front keys, its microphone [UP]/[DN] keys and the CW [KEYER/DECODE] key, and the IC-705's remote microphone [A], [B], [▲], [▼] keys. **Bug fixed:** Radio Menu pick-list and −5..+5 settings were sent in plain binary, not the BCD (binary-coded decimal) Icom uses, so any value of 10 or more went out wrong (for example VOX delay 15 was sent as 0x0F instead of 0x15, and the CW dot/dash ratio was always wrong); decoding had the same fault. Still to come in group 7b: the color settings, the network address settings, and the IC-705's Radio Menu items after its scope edges (about 120 settings, audio scope to display). Not yet tried on the radios.
- **A test that failed now and then is fixed (tests only) (PR #213).** One scope test failed about one run in three on the Mac with "Collection was modified". The cause was in the test's stand-in for the radio, not the program: the stand-in kept the commands it was sent in a plain list, and the scope loop kept adding to it while the test read it. It now hands each reader its own copy. The program's real connections (USB, network, remote) already send one command at a time, so nothing changes for users.

- **Net logging: the station address book (PR #208).** Jim asked for a place to keep the stations that check in to his nets, on his own computer, so their details come in by themselves next time. **NET LOGGING → Station address book** lists every station from your past nets and your member list, with how many nets each has been on and when it last checked in. Find a station, fix its name, location, county or state, or add a note, and click **Save**: that is what fills in at the station's next check-in, in every Net Control window, and the note shows under the check-in form. **New station** adds a member before their first net, **Undo my changes** goes back to the details from past nets and the member list, and **Save as CSV…** saves the whole book. Your changes are kept in Documents/IcomRigControl/Logs/Nets (stations.json, with a backup copy), so the program's backup takes them; your past nets themselves are never changed.
- **IC-705 D-STAR and tone settings (full-control pass, group 6) (PR #207).** On the IC-705 the controls (the Classic drawer and the Console's switches) gain **DSQL** (OFF / DSQL / CSQL, the D-STAR squelch), **Tone type** (every choice on the radio's TONE button, including the split transmit/receive ones), **Share pictures**, and the radio's SET > DV Set items **DV data TX** (PTT / Auto), **Fast data**, **GPS data speed** and **DV TX delay**. The FM tones panel gets a **CSQL** code picker (00-99) beside the DTCS code. All are read from the radio when it connects. Built from Icom's IC-705 command reference; not yet tried on the real radio. Three IC-705 commands were left out on purpose: the "TX output power setting" (24), because the reference does not say what it switches; sending D-STAR data (22 00), because it would go out over the air; and the radio's automatic D-STAR data output (22 01).
- **Net logging, part 4: saved nets that tune the radio (PR #206).** Net Control now keeps the nets you run often under **Saved nets**: each remembers its name, NCO call, frequency, mode and filter, when it meets, and on the IC-705 its repeater settings (DUP− or DUP+, the offset and the CTCSS tone, as TONE or TSQL). Pick one and click **Go to net**: the radio goes to that frequency and mode, then the filter, and on the IC-705 in FM the duplex, offset and tone; an empty window also fills in the net name and NCO call. It only tunes, it never transmits. While you are on a saved net, a red line warns if the radio moves more than 1 kHz away from it. The IC-7300 and IC-7300 Mark II have no repeater duplex, so they get the frequency, mode and filter only. Saved nets are kept in Documents/IcomRigControl/Logs/Nets (net-setups.json, with a backup copy), shared by every Net Control window and taken by the program's backup. Built from Icom's IC-705 command reference; the repeater settings are not yet tried on a real IC-705.
- **TX band edges (full-control pass, group 5) (PR #205).** New window, **TOOLS & SETUP > TX Band Edges**. **Read from radio** lists the radio's fixed TX bands and its user band edges; type a new lower and higher edge in MHz and click **Write** to change a user edge, and the window reads it back so it shows what the radio kept. An edge can only be changed after it has been read. Nothing in the window transmits. Built from Icom's command references and the IC-7300 manual. Not yet tried on a real radio.
- **Net logging, part 3: several nets open at once (PR #204).** Jim asked to run more than one net at a time. **NET LOGGING → Start another net (new window)** opens another Net Control window with its own roster, net name, start time and saved file, up to six at once, for example an HF net and a 2 m repeater net on the same evening. Each window's title now names its net, so the windows can be told apart. Every open net is saved as you go, and if the program closes unexpectedly, **Net Control (run a net)** brings every net that was running back, each in its own window. Past nets and the member list are shared by all the windows; a past net can be open in only one window at a time, so closing two copies can never overwrite one with the other. A net saved by earlier versions is still picked up as the first net.
- **The radio's own memory keyer (full-control pass, group 4).** The Keyer window has a new **Radio's Memory Keyer M1-M8** section. **Read from radio** shows the eight messages stored inside the radio (the ones its own KEYER screen sends), and **Write** stores your edit back, up to 70 characters each, with ^ for joined letters and * for the contest number. Write only works after that channel has been read, so you always see what you replace. Storing never keys the radio. Built from Icom's command references and the IC-7300 manual. Not yet tried on a real radio. (PR #203)
- **Net logging, part 2: a NetLogger-style check-in list (PR #202).** Each check-in now has **County** and **State**, and **Mobile** and **QRP** marks. Each roster row has a **Status** menu (In net, Short time, Checked out, Not heard, No response) and a **Role** menu (Net control, Alternate NCO, Logger, Relay, Liaison), shown as tags beside the call; stations no longer in the net are dimmed. A **Talking** button outlines the station that has the frequency. **List by** shows the roster in check-in order, by callsign, or in **calling order** (Emergency, Priority, Welfare, traffic, short time, then everyone else; called stations and stations who left go to the bottom), and a find box narrows it. Stations from your past nets fill in their name, location, county and state as you type the call, and **Load member list…** reads your club roster from a text or CSV file so members fill in too. A station who checked out can check in again on the same row. **Log all to QSO log** logs every station worked in one step (never twice; not heard and no response are skipped), and **Save net as ADIF** writes the net for any logging program. The text and CSV reports gain the new columns (in the CSV they come after Comment, so older spreadsheets still line up). Nets saved by part 1 still open. Also fixed: the priority badge's label was dark on a dark badge in light themes; it is now white. Written from NetLogger's public user guides only.
- **Memory channels and every scan type (full-control pass, group 3).** The scan line, in both the Classic drawer and the Console's More controls, now has a **scan type** box with every scan Icom lists for the radio (programmed, fine programmed, ∂F, fine ∂F, memory, select memory, and mode select on the IC-705), a **Resume** ON/OFF button and a **SEL scan** button (ALL, SEL1-3). A new **MEMORY** line goes to a channel by number, to P1/P2 (IC-7300 and IC-7300MK2) or to a memory group (IC-705), copies a channel to the VFO, marks it as a select channel, and **Writes** or **Clears** it. Write and Clear change the radio's memory, so each needs a second click within four seconds. Built from Icom's command references and the IC-7300 manual. Not yet tried on a real radio. (PR #201)
- **Net logging, part 1: a net can no longer be lost (PR #200).** Jim asked for NetLogger-style net logging in its own place. Net Control now has its own **NET LOGGING** menu, right after LOGGING (the menu item is **Net Control (run a net)**). Every check-in is now saved to your computer the moment you add it, mark a station called, or remove a row. If the program closes unexpectedly, or you close the window by mistake, open Net Control again and the net comes back exactly as it was. Before this, the roster lived only in the open window, and closing it lost the whole net. **Start new net** is now **Close net and start a new one**: the net you ran is kept in a new **Past nets** list, and **Open** brings any past net back to read, export again or carry on. Nets are kept in Documents/IcomRigControl/Logs/Nets, so the program's backup takes them too. If a saved file is ever damaged it is kept, not deleted, and the copy before the last change is loaded. Also: the report's frequency is now the radio's frequency at the first check-in, not wherever the radio happens to be when you save the report. Only one Net Control window opens at a time. Statuses and roles, saved nets that tune the radio, and the on-screen net script come in the next parts. Written from NetLogger's public user guides only; none of its code was looked at.

## 2026-12-23

- **The radio's own scope settings (full-control pass, group 2).** The scope strip, in both the Classic and Console layouts, now has buttons for the settings in the radio's own scope menu: **Radio hold**, sweep **Speed** (FAST / MID / SLOW), **Center type**, **VBW** (narrow or wide), **Scope in TX** (IC-705 and IC-7300MK2), and on the IC-7300MK2 the **Marker** position and a **Scroll** button for the SCROLL-C and SCROLL-F modes. Each button follows the radio if you change the setting there. Built from Icom's command references for the IC-705 and IC-7300MK2. Not yet tried on a real radio. (PR #199)

## 2026-12-21

- **More of the radio's own controls (full-control pass, group 1).** Jim asked for every control Icom publishes a computer command for. A line-by-line check of Icom's command references for the IC-705 and IC-7300MK2 found what was still missing; this is the first group. New in the Classic drawer and the Console's switches, on all three radios: **TX width** (the SSB transmit bandwidth, WIDE / MID / NAR), **AGC time** (the exact time behind FAST / MID / SLOW), **Radio TS** (the radio's own tuning step) and **XFC** (listen on your transmit frequency). Under the S-meter, **BUSY**, **TONE** and **OVF** light up while the radio shows them. On the IC-705 the repeater row now shows the offset and lets you type a new one. On the IC-7300MK2: **APF** and **APF peak**, **IP+**, the radio's own **TX inhibit** switch, and **RX ANT**. The Radio Menu can now set the split offset (IC-705) and the FM split offsets (IC-7300MK2). Fixed: the DUP−/DUP+ buttons were shown on the IC-7300 and IC-7300MK2, which have no duplex, so the radio ignored them; they are now on the IC-705 only. Not yet tried on a real radio. (PR #198)
- **Filter width control (PR #197).** You can now set the width of the selected receive filter (FIL1, FIL2 or FIL3) from the program, the same setting as the radio's own filter width: a **FILTER WIDTH** list with **−** and **+** buttons, in the Console layout's knob strip and in the Classic layout's Radio Controls drawer. SSB and CW go from 50 Hz to 3.6 kHz, RTTY to 2.7 kHz, AM from 200 Hz to 10 kHz; FM has no width, so it is grayed out there. The command comes from Icom's IC-705 CI-V reference; the IC-7300 and IC-7300MK2 use the same command according to two independent community sources. Not yet tried on a real radio.
- **Knob pointer no longer hides the knob (PR #196).** In the Console layout the mouse pointer used to turn into a large up-and-down arrow over a knob, sitting right on top of it while you dragged or scrolled. It now stays the ordinary small arrow, so you can see the knob and its value change. Dragging, the mouse wheel and the arrow keys work as before.
- **The main window now names its layout (PR #195).** With a light theme the Console layout keeps the same colors as Classic, so it was hard to tell the switch had happened. A box to the right of the **SWR** button, under the menu bar, now says **View: Classic**, **View: Light Console** or **View: Dark Console** (Dark mode or the Night style). It updates when you save Settings, and clicking it opens Settings.

## 2026-12-20

- **The picture-taking tool can no longer touch your settings (PR #194).** The developer-only command that photographs every window for the manuals (`--capture-shots`) used your real settings. It switches Receive-Only (TX Inhibit) on partway through, so when it was closed early on 2026-12-20 it left TX Inhibit switched on in the owner's settings (put back the same evening). It would also have used the saved connection, so with a radio set up it could have connected to it. The tool now runs entirely in its own throw-away folder, always starts in Demo mode, and refuses to run otherwise. Normal use of the program is unchanged.
- **New "Console" layout for the main window (PR #193).** Settings > Appearance > **Main window layout** now offers **Console** next to **Classic front panel** (still the default). The console puts a big frequency display, bar meters and a large main tuning dial across the top; the scope and waterfall with a column of transmit buttons beside it; one row of band buttons and one of mode buttons, lit for the band and mode you are on; and a strip of round level knobs (every receive and transmit level) and switches at the bottom. **More controls** opens everything else (scan, repeater offset, band stacking, FM tones, scope colors and edges, activity log, APRS beacon). The bar meters use each radio's own scales: 10 W and 4 A on the IC-705, 100 W and 25 A on the IC-7300 and IC-7300MK2. The IC-705 also gets 2m, 70cm and DV buttons. It follows the theme; for the dark console look choose Dark and Amber. The change applies when you save Settings, no restart. New User Manual chapter, "The Console Layout." Not yet tried on a real radio.
- **Sharper waterfall (PR #192).** The waterfall is made of the radio's 475 scope points, stretched to the width of the window. It used to be smoothed while being stretched, which blended neighbouring columns and made signals look soft. It is now drawn with hard-edged columns, like the radio's own screen, on the main window and in the Band DVR replay. A test keeps it that way.

## 2026-12-19 — Engineering foundation

- Align Codex and Claude with the Full tier. Record review gaps and the proposed recovery exercise in the findings ledger. No runtime changes.

## 2026-12-19 — Emergency operations

- Sync KE4CON 1.5.0 and share P17 between Claude and Codex. Operator trials remain open.

## 2026-12-19

- **Network connection to the radio, part 3b: transmit audio over the network (PR #188).** In Network mode the sound IcomRigControl transmits now goes to the IC-7300MK2 or IC-705 over the same connection: RTTY, PSK31, MT63, Feld Hell, SSTV, WSPR, the HF APRS beacon, the voice keyer, auto-drive, and Talk on the phone web remote. Settings' audio output list offers "Radio over the network (Network mode)", used automatically unless you chose another output. The audio is sent at real-time pace, and the radio is un-keyed only after its last sound has played. Keying is unchanged and still honors Receive-Only. On the radio, set MENU > SET > Connectors > MOD Input > DATA MOD to LAN (IC-7300MK2) or WLAN (IC-705); the User Manual's Operating Over the Network chapter has the details. Also: the phone web remote's Talk now uses the transmit-audio output the digital modes use, instead of always the computer's default output. Not yet tried on a real radio.
- **The printable hardware test checklist builds on a Mac or Linux too (PR #187).** `docs/internal/TESTING_CHECKLIST.pdf` is rebuilt with the Network-mode checks added this week. Its builder (`python docs/internal/build_testing_checklist.py`) used to need Windows' Arial font; it now also finds Arial on macOS and a look-alike on Linux.
- **Antenna Tuning (SWR) window: tune a screwdriver antenna or a magnetic loop (PR #186).** Open it from TOOLS & SETUP → Antenna Tuning (SWR), or the new **📈 SWR** button. While it's open, SWR is read about ten times a second instead of twice. A big colored bar shows the reading, with a gold line at the best SWR so far and the frequency where it happened. One graph shows SWR over the last 30 seconds, so you can see the dip as the motor or capacitor moves. A second graph shows SWR against frequency, like a RigExpert-style antenna analyzer. A **Tone** beeps higher as SWR falls, so you can tune by ear. **Key tune carrier** sends a low-power carrier (1–25%, RTTY, AM or FM) that unkeys itself after up to 30 seconds. **Run SWR sweep** keys briefly at up to 41 steps across a range and draws the antenna's dip. Both respect Receive-Only, stay inside the ham bands (never 60 m), and put your power, mode, data mode, filter and frequency back afterward. Also fixed: every meter on the main window showed the previous reading (half a second old). It now shows the reading just taken. Which modes give a steady carrier still has to be checked on the real radios. The User Manual has a new chapter, "Tuning an Antenna with the SWR Window."
- **Network connection to the radio, part 3a: hear the radio over the network (PR #185).** In Network mode the radio's receive audio now comes over the same connection, so the decoders (CW, RTTY, PSK31, MT63, Feld Hell, SSTV, WSPR, HF APRS), the Band DVR, the RX Audio window and the phone web remote's Listen can all hear the IC-7300MK2 or IC-705 with no USB cable. Every audio-input list offers "Radio over the network (Network mode)", and it is used automatically unless you chose a different input. Transmit audio (your microphone to the radio) is part 3b; until then use USB for voice and digital-mode transmit. Also: the phone web remote's Listen now uses the radio-audio input the decoders use, instead of always the computer's default input. Not yet tried on a real radio.
- **Network connection to the radio, part 2: the Settings choice (PR #184).** Settings → Radio Connection now has a fourth choice, **Network**, next to Demo, Serial (USB) and Remote. Type the radio's address on your network, the network user name and password you set on the radio, and restart: IcomRigControl logs in to the IC-7300MK2's Ethernet jack or the IC-705's Wi-Fi and controls the radio as it does over USB. The password is kept with your other secrets, never in settings.json. The radio's audio does not come over the network yet (that is part 3), and this has not yet been tried on a real radio. The User Manual (Getting Connected, Operating Over the Network, Settings Reference) and the Installation Guide explain the setup on both radios.

## 2026-12-18

- **Network connection to the radio, part 1: the engine (PR #183).** IcomRigControl can now speak Icom's own network protocol, the one RS-BA1 uses to reach a radio's built-in network port with no computer at the radio: the IC-7300MK2's Ethernet jack and the IC-705's Wi-Fi. This first part logs in to the radio with its network user name and password, keeps the session alive, and carries radio-control (CI-V) commands both ways, so frequency, mode, meters, the scope and logging can work over the network exactly as they do over USB. There is nothing to click yet: the next part adds a "Network (Icom LAN)" choice in Settings, and the part after that carries the radio's audio. USB and the existing Remote mode are unchanged. Icom has never published this protocol, so it was worked out from two open-source programs, wfview (GPL-3.0) and kappanhang (MIT), and checked against both; they are credited in the User Manual's Licenses & Credits chapter. It has not yet been tried on a real radio.
- **Engineering Standard 1.4.1 (PR #182).** Updated the shared rules from 1.3.2. Before proposing a change, check prior decisions, corrections and commitments. Explain what changed and keep the approved choice until the owner agrees to a replacement.

## 2026-12-12

### Manual pictures retaken from the program

89 pictures in the manuals were retaken straight from IcomRigControl, so they show it as it is today —
including the new HELP menu — in the default color theme a new user sees. A new command,
`python docs/screenshots/capture.py`, retakes them whenever a window changes, in demo mode and cut off from
your own logs and settings (it runs on Linux, including WSL on Windows). A list of every picture says which
ones the command makes and which ones need a photo of the radio or another program; the two labeled
dashboard figures keep their earlier versions until their labels are re-measured. Also: the engineering
standard copy is updated to 1.3.2.

### New HELP menu; the web manual gets the house look and PDF downloads

A **HELP** menu now sits at the right end of the menu bar. **User Manual (online)** opens every
IcomRigControl guide at **https://ke4con.github.io/IcomRigControl/** — always the newest version, searchable,
readable on a phone or tablet. **What's new** opens this Change Log there, and **About IcomRigControl** shows
the version, copyright and license. The web manual itself now uses the same navy-and-gold look as the
printed guides and has a **PDF** button beside each guide for anyone who wants to print. Also: the
engineering standard copy is updated to 1.3.1.

### CLAUDE.md trimmed to the rules; the build history has its own file

CLAUDE.md, the instructions file the AI assistant reads at the start of every session, had grown to about
2,200 lines, most of it the story of how each feature was built. That story moved, word for word, to
`docs/internal/planning/BUILD_HISTORY.md`; the Version 2 list and parked ideas moved to
`docs/internal/planning/BACKLOG.md`. CLAUDE.md is now about 600 lines: a one-line status for every feature,
the rules that still apply, what still needs testing on real radios, and the decisions made today. Nothing
in the program changed.

### Settings and passwords move out of Documents

Your settings used to be in **Documents → IcomRigControl\settings.json**, passwords included. Documents is
often copied to the cloud by OneDrive or iCloud Drive, so your QRZ, Club Log, eQSL and other passwords could
end up there. Settings now live in a private settings folder: on Windows **%APPDATA%\IcomRigControl**, on a
Mac **~/Library/Application Support/IcomRigControl**, on Linux **~/.config/IcomRigControl**. Passwords, API
keys and access tokens are kept in their own file, **secrets.json**, which on a Mac or Linux only your user
account can read. **You do not need to do anything:** the first time this version starts it moves your old
settings file by itself, checks the copy, deletes the old file and leaves a note called settings-moved.txt.
Your logs, recordings and other data stay in Documents → IcomRigControl. The Backup and Restore window now
shows both folders and backs up both settings files; older backups still restore correctly.

### The phone/tablet web remote now always needs an access token

The web remote used to start with the Access token box empty; anyone on the same network who found the
address could then watch and tune the radio (but not transmit). It now refuses to start without a token,
so nobody can see or operate the radio without it. A new **New token** button next to the box makes a
random token that is easy to type on a phone, such as `k7dm-x3qa-9fwe`. On the Raspberry Pi, `--webport`
now needs `--webtoken`; without it the server prints an error with a suggested token and does not start.
**If you used the web remote without a token, set one before your next session.** The rig server for
WSJT-X and similar programs is unchanged: its protocol has no password, so it stays on this computer
only unless you turn on network access yourself.

### The IC-7300MK2 is marked "not yet tested"

The IC-7300MK2 works through the same commands as the IC-7300, but it has never been connected to a real
MK2, because the author's radio has not arrived yet. The README, the Radio Model hint in Settings, the User
Manual's welcome chapter and the Installation Guide now say so plainly. Nothing else changed; the MK2 can
still be chosen. The note comes off once the radio has been tested.

### Signing details removed from the public files

The signing account name, certificate profile and the folder where the signing script lives on the
owner's computer were written in comments in `release.yml` and `build/sign-windows.ps1`, and in the
Programming Guide. None is a secret, but the KE4CON Engineering Standard keeps them out of public
repositories. They are gone. Local signing now finds the shared signing script only through the
`SIGN_SCRIPT` (or `SIGNING_DIR`) environment variable; without it, the build warns and produces an
unsigned program, as before. Releases built on GitHub are signed exactly as before.

### Warning boxes back to the house colors; the docs check no longer leaves files changed

The red "Warning" boxes in every guide had drifted to a darker red (`F5B7B1` / `B00020`) from the KE4CON
house style ("Look B": pale red `FDECEA`, border `D9534F`, label `A32A2A`, as in the APRS-Command manuals).
They are back to the house colors and every Word file is regenerated. Separately, `python docs/build_all.py
--check` (the docs drift guard) used to leave every published Word file rewritten after it ran; it now puts
back each file it touched. The guides' text is unchanged. The PDFs still show the old color until they are
rebuilt with Word on Windows.

### Package list complete, an unused package removed, and a security pin now tested

CLAUDE.md now lists every package the app uses, with its version (System.IO.Ports and the test packages
were missing). `Avalonia.Controls.DataGrid` was referenced but never used, so it is removed — one less
download and nothing to break. A new test fails if the app ever loads a native SQLite older than 3.50.2,
which would bring back security issue CVE-2025-6965. A stray empty file named `0` that was committed by
accident is deleted. Nothing the user sees changed.

### Every pull request is now built and tested on Windows, macOS and Linux

The automatic checks used to build and test on Linux only. They now run on all three systems the app
supports, build the whole solution (`IcomRigControl.slnx`), and fail if the compiler reports any new
warning — the KE4CON Engineering Standard's quality gate. Nothing in the app changed.

### CLAUDE.md no longer repeats the engineering standard

About 220 lines of CLAUDE.md were general rules that now live in the KE4CON Engineering Standard
(`standards/`): the Avalonia and .NET version decisions, the platform construction-site lesson, the
C#/Avalonia coding rules, test-timing rules, paste/editor safety, most of "What NOT to do", the session
checklist, and an older copy of the documentation standards. They are replaced by short pointers to the
standard, so the two can never disagree. Every IcomRigControl-specific rule — and every rule stricter than
the standard (local-only UDP, never-throwing lookups, TQSL signing, HRD schema checks, the CivTcpServer
token, Remote Audio as its own phase) — stays word for word. Nothing in the app changed.

### Adoption audit against the KE4CON Engineering Standard — findings ledger filled in

The project was compared with every part of the engineering standard, and the gaps are now listed in
`docs/internal/audit/FINDINGS.md` — one line each, with the items that need the owner's decision marked.
The ledger's audit hooks are filled in (build and test commands, everything that parses outside input,
every path that can key the transmitter), and the two audit sessions from 2026-08-15 moved into it from the
old `AUDIT_METHODS.md`, which was a copy of the standard's audit methods and is deleted (the methods are in
`standards/QA.md`). Two of those old entries were out of date and are corrected: the Po/ALC meter formulas
and the scope span were fixed on 2026-12-08 and now only await confirmation on a real radio. Nothing in the
app changed.

### Adopted the KE4CON Engineering Standard 1.2.2 — registration (Pass 1)

This project now follows the KE4CON Engineering Standard: a copy is in `standards/`, CLAUDE.md imports its one-page summary, and a weekly check warns when the copy falls behind. Nothing in the project's code or documents changed. The adoption audit (comparing the project with every part of the standard and fixing the gaps) follows in later pull requests; its findings go in `docs/internal/audit/FINDINGS.md`.

## 2026-12-11

### Dashboard figures: numbered region callouts, and the waterfall now fills completely (PR #165)

Two fixes to the dashboard screenshots after a read-through of the figures against the text:

- **The waterfall no longer leaves a white band.** The demo spectrum scrolls in about one
  row per frame, so a timed wait could never reliably fill a tall panel — every dashboard
  figure showed an un-filled white strip beneath the waterfall. The screenshot harness now
  pumps the waterfall completely full (a few hundred lightly-jittered copies of the live
  demo waveform, so stable carriers read as the same vertical streaks the real scope draws)
  before each capture. All **17** dashboard figures across the User Manual, Installation
  Guide, and Digital Modes Guide were re-captured with the full waterfall.
- **The guided-tour figures now carry the labels the text promised.** The User Manual's
  "Main Dashboard" tour and the Installation Guide's "First Launch" figure describe each
  region of the front panel, but the screenshots were plain captures. A new repeatable step
  (`docs/tools/annotate_dashboard.py`) draws numbered callouts with leader lines onto the
  dashboard, each keyed to a legend beneath the figure — 12 regions for the full tour, 6 for
  the first-launch shot. The two captions were updated to match (and the tour caption's
  stale "and the open drawer" clause, which a single on-screen capture can't show, was
  dropped).

### Manual images: the web reader now shows the screenshots, and the D-STAR / GPS windows are populated (PR #164)

Two fixes to the manual artwork:

- **The GitHub Pages web reader now embeds the screenshots.** The reader's generator
  (`docs/build_reader.py`) had always turned a figure into the placeholder text
  `[Figure: …]` rather than an actual picture, so the iPad/web reader at the Pages URL
  showed empty figure boxes even after the screenshots were added to the guides. It now
  inlines each screenshot as a de-duplicated base64 image (the one dashboard render is
  reused across many figures, so it is stored once), keeping the reader a single
  self-contained, offline file. A figure whose file is missing — the handful of hardware
  and operating-system photos the operator supplies — still falls back to a labeled
  placeholder. The Pages site rebuilds the reader from the source on every push to the
  main branch, so the images appear automatically once this lands.
- **The IC-705 D-STAR and GPS / D-PRS figures now show a worked example.** In demo mode
  those two windows had no incoming traffic, so their "received" panels were blank in the
  screenshots. The screenshot harness now seeds them with a realistic example — a heard
  D-STAR call (W1AW) with its routing and message, and the radio's own GPS fix plus two
  received D-PRS stations — so the User Manual figures show the windows doing their job.

### Installation Guide — currency pass: CAT sharing via the Rig Server, menu-bar wording, backup & files

A staleness audit of the Installation Guide found several places that had fallen behind the app.
Brought the whole guide current:

- **CAT sharing now leads with the built-in Rig Server (ch.13).** The guide previously presented
  `com0com` + `hub4com` as the primary way to share the radio's one serial port. Rewrote it to lead
  with IcomRigControl's own **Rig Server** (Hamlib NET rigctl, `127.0.0.1:4532`, REMOTE menu) as the
  recommended path — no virtual ports, and the Receive-Only switch and SWR guard still protect the
  other program — and demoted `com0com` + `hub4com` to the serial-only fallback for programs that can
  use nothing but a COM port (HRD rig control, DM780, fldigi CAT). Added a pointer to the Companion
  Programs window's auto-setup, and updated the three-program setup to prefer the Rig Server.
- **Menu-bar navigation drift** — reworded "click the X button on the dashboard / a strip of buttons"
  to "open the <menu> menu and choose X" in the first-launch (ch.5), web-remote (ch.7), remote-audio
  (ch.8), and HRD (ch.9) chapters, and rewrote ch.5's dashboard description as the transceiver
  front-panel + top menu bar (LOGGING / DECODE & KEYER / DX & PROPAGATION / REMOTE / TOOLS & SETUP).
- **Backup & Restore + files list (ch.14)** — documented the built-in **Backup & Restore** window
  (TOOLS & SETUP) as the one-click backup path alongside copying the folder by hand, and expanded the
  "Where Your Files Live" table (SSTV pictures, voice-keyer recordings, TLE/cty.dat/models) with a note
  that the whole `IcomRigControl` folder is the thing to keep.
- No change to the macOS/Windows signing text: both platforms are code-signed (macOS also notarized),
  which the guide already stated correctly. Also refreshed the stale "signing not set up yet" comments
  in `release.yml` to reflect that both are configured.

### Digital Modes Guide — currency pass: MT63 / Feld-Hell / SSTV receive + menu-bar wording

A staleness audit found the guide still described MT63, Feld-Hell, and SSTV as transmit-only, though
their receive windows shipped on 2026-12-05 (Wave 1). Brought the whole guide current:

- **Added a "Receiving" section** to the MT63 (ch.6), Feld-Hell (ch.7), and SSTV (ch.8) chapters —
  each with step-by-step use, a controls reference, and the key gotcha (MT63 receive must match the
  sender's Bandwidth/Interleave and locks once; Feld-Hell receive is a picture you read by eye, no
  Save; SSTV receive auto-detects the mode from the VIS header). Grounded in the User Manual's
  4070/4080/4090 receive coverage and CLAUDE.md's Wave-1 entries.
- **Removed every "transmit only / planned later version" claim** for those three modes from their
  subtitles, "In a nutshell" callouts, notes, honest-limitations, troubleshooting, and operating
  examples; retitled the SSTV chapter "Sending and Receiving a Picture".
- **Fixed the intro "Which Window Does What" table** (MT63/Feld-Hell/SSTV now Receive = Yes, with both
  windows named) and the paragraph after it; the **setup "where the windows live" list** (now the full
  DECODE & KEYER menu contents); the **FAQ** ("which modes can I receive" + "can I send a picture");
  and the **glossary** (SSTV + Martin/Scottie/Robot now "sends and receives").
- **Menu-bar navigation drift** — reworded "the DECODE & KEYER group of buttons / on the dashboard,
  click X" to "the DECODE & KEYER menu / open the menu and choose X" across all chapters (the main
  window moved to a top menu bar on 2026-12-06).

Regenerated the `.md` mirror (drift-checked + deterministic), `.docx`, and `.pdf`.

## 2026-12-10

### Digital Modes Guide — add the WSPR chapter

The Digital Modes Operating Guide was missing WSPR, which shipped (transmit Dec 6, receive Dec 8)
after the guide's last update. Added a full **WSPR chapter** (new ch. 10, "WSPR — Beacon Your Signal
Worldwide"), in the guide's plain-language operator voice and grounded in the real UI:

- What WSPR is and why it's different (a worldwide propagation *beacon*, not a QSO), the two windows
  (WSPR Transmit / WSPR Receive), the even-UTC-minute clock requirement, step-by-step transmit and
  receive, full controls references, the power table (dBm → watts), the standard WSPR dial-frequency
  table, reading results on wsprnet.org, an operating example, honest limitations, and troubleshooting.
- Grounded against the real control labels (Callsign / Grid (4) / Power / Tone / Start on even minute /
  Beacon message / Transmit / Cancel / Calibrate Drive; and the receive Start/Stop/Clear/Open wsprnet.org
  + the UTC/Call/Grid/Power/SNR/Freq/Map spot columns) and the standard WSPR frequencies.
- Renumbered Troubleshooting → 11 and Glossary → 12 (git mv, order line only — no reflow); updated the
  intro "Which Window Does What" table (WSPR row), the FT8 chapter's forward-reference, the glossary
  (WSPR + dBm terms), and the FAQ (the WSPR even-minute/clock question).

Regenerated the guide's `.md` mirror (drift-checked + deterministic), `.docx`, and `.pdf`.

NOTE for the next pass: this guide still describes MT63 / Feld-Hell / SSTV as transmit-only, but their
receive windows shipped (Wave 1, Dec 5). That receive catch-up is a separate follow-up PR.

### Programming Guide — caught up with the last two weeks of subsystems

The Programming Guide had not been updated since Dec 3 while a large amount of code shipped.
Brought it current: **six new chapters** (16-21), two expanded chapters, and a refreshed
orientation, all grounded in the real source (every quoted class/method/constant verified
against the code, not guessed).

- **Ch. 16 — The Radio Menu & the Set-Item Catalog:** the data-driven CI-V `1A 05` engine, the
  per-model JSON catalog as single source of truth, and the two-tool PDF-extraction grounding.
- **Ch. 17 — More Digital Modes:** PSK/QPSK (Varicode, convolutional code + Viterbi), MT63
  (Walsh/OFDM), Feld-Hell, SSTV, and WSPR (Fano decoder) — built on Ch. 7's two-stage pattern,
  with the "copy interop constants verbatim from fldigi/WSJT-X" discipline.
- **Ch. 18 — Satellite Tracking & Doppler:** the hand-ported, SGP4-VER-verified orbital core,
  look-angle/Doppler math, and receive-only auto-tune.
- **Ch. 19 — Winlink:** the Pat helper-process pattern (bundle the engine, talk to its API,
  ground config edits in Pat's own source).
- **Ch. 20 — Being Other Software's Radio:** the Hamlib rigctld server, the companion launcher,
  and the Home Assistant/MQTT bridge — all consuming only the Transceiver so transmit safety holds.
- **Ch. 21 — Station Automation:** the Scheduler, the edge-triggered Alerts engine, and the safe
  macro language (parse-time validation, always-unkey).
- Expanded **Ch. 1** (architecture map + feature list + current test count) and **Ch. 15**
  (the two-radio `RadioPanel` + `RadioManager` focus seam); Testing/Packaging renumbered 22/23.

Regenerated the guide's `.md` mirror (drift-checked), `.docx`, and `.pdf`.

### Testing — comprehensive hardware checklist + print-ready PDF

Rewrote `docs/internal/TESTING_CHECKLIST.md` from the stale 2026-08-15 slice into a full,
per-radio checklist covering **every** function the app now has (21 sections: connection,
freq/mode/split/bands, meters, scope, control panel, Radio Menu, memory/ICS-205, every digital
mode, APRS, 705 D-STAR/GPS, logging/awards/contesting, DX/propagation/satellite, all remote
paths, Winlink, companion programs, station tools, two-radio, cross-platform). Items are tagged
[705]/[7300]/[MK2] where they're per-radio, and the known "pending hardware confirmation" writes
are called out. Added a pure-Python generator (`docs/internal/build_testing_checklist.py`,
reportlab) that renders the Markdown into a print-ready PDF with a tick box and a blank
"Notes / result" column on every line, plus a committed `TESTING_CHECKLIST.pdf`. Internal doc
(not a shipped artifact); the Markdown stays the single source, the PDF regenerates from it.

### Meters — re-verified every scale against the CI-V references + Hamlib; fixed the high-SWR curve

Re-grounded the meter decoder (`MeterDecoder.cs`) the same rigorous way as the Radio Menu
catalogs: read each meter's breakpoints straight off the rendered IC-7300, IC-7300MK2 and
IC-705 CI-V reference pages (image = ground truth), then cross-checked against Hamlib's
independent, real-radio-measured calibration tables.

- **Confirmed correct (no change):** the S-meter (0=S0 / 120=S9 / 241=S9+60 dB), Po
  (143=50% / 213=100%), ALC (120=Maximum), supply-voltage Vd (IC-705 0/75=5 V/241=16 V;
  IC-7300 family 0/13=10 V/241=16 V), and drain-current Id (IC-705 121=2 A/241=4 A;
  IC-7300 family 97=10 A/146=15 A/241=25 A) all match the references exactly, on all three
  radios. The earlier model-aware Vd/Id split and the non-linear Po/ALC fixes hold up.
- **Fixed — SWR above 3.0.** All three CI-V references publish the SWR curve only up to
  `raw 120 = SWR 3.0` and stop. The code had invented two points beyond that (`raw 170 =
  5.0`, `raw 240 = 10.0`), so at a genuine 6:1 SWR it displayed ~10:1. The one independent
  source that grounds the high end — Hamlib's measured IC-7300/IC-705 cal table — puts
  `raw 240 = SWR 6.0`. The curve is now `0=1.0, 48=1.5, 80=2.0, 120=3.0` (grounded on the
  Icom references) plus `240=6.0` (grounded on Hamlib), clamped at 6.0; the fabricated
  points are removed. The low 1.0–3.0 range — the part that matters, since the radio's own
  tuner refuses to tune above 3:1 — is unchanged, so the SWR-protection guard is unaffected.

This retires the long-standing "meter scaling pending / shares the IC-7300 decoder" caveat on
paper for every meter; only the final on-air confirmation on each real radio remains.

A fourth independent verification pass on the Set-menu catalogs: cross-referencing against
**Hamlib's** Icom source (`rigs/icom/ic7300.c`, `icom.c`) — command tables written by different
people, tested against real radios. Third-party tools like Hamlib and wfview deliberately expose
only a *generic* CI-V subset (frequency/mode/levels/functions/scope), not the full ~200-item SET
menu, so they can only spot-confirm overlapping items — but where they overlap they're a genuinely
independent check.

- **Confirmed:** Hamlib independently places the speech-language item at exactly the numbers our
  catalogs use — IC-7300 **0039**, IC-705 **0053** — validating that numbering from a separate source.
- **Corrected:** the IC-705 speech-language **option labels** were reversed. The IC-705 CI-V
  reference PDF prints item 0053 as `00=Japanese / 01=English`, but the IC-7300 reference, the
  IC-7300MK2 reference, **and** Hamlib all say `00=English / 01=Japanese`. The 705 PDF is the lone
  outlier (a likely Icom-doc typo), so the 705 catalog is corrected to the three-source consensus
  (`00=English`). The fix lives in the extraction pipeline (a documented cross-source correction, so
  it survives regeneration), with a note recorded on the item itself. It's flagged in the hardware
  testing checklist so the real IC-705 settles it definitively — and it's the **only** cross-source
  conflict the entire verification effort turned up.

### Radio Menu — regrounded the IC-7300 catalog, and a cross-model check caught two IC-705/MK2 bugs

Completes the Radio Menu re-grounding by rebuilding the **IC-7300** Set-menu catalog with the same
two-tool pipeline, and adds a third independent verification pass that caught two real defects in the
IC-705/IC-7300MK2 catalogs the previous PR had just shipped.

The IC-7300 has **no standalone CI-V reference** — its `1A 05` Set-menu lives in the full operating
manual (section 19, pages 162–165) as a flat, different-format command table. The extractors were
adapted to that format and the catalog rebuilt:

- **IC-7300: 199 items, numbers 0001–0199 fully contiguous**, two-tool verified (pdfplumber grid vs.
  PyMuPDF geometry agree on every item). This **recovered 7 real items the old catalog had silently
  dropped**. The five items where the two tools captured different amounts of option text were each
  **verified by eye against the rendered manual page** (Band Edge Beep, the USB control-line setting,
  the clock Date, the contest Number Style, and the AUTOTUNE front-key item) — all confirmed correct.
- **Categories are derived, not guessed.** The full-manual table has no category headers, so each
  item's group is cross-referenced to the already-correct IC-705 catalog by name, with a keyword
  fallback for 7300-only items. The *items* (code/type/options) are fully grounded; only the
  *grouping* is this convenience layer. The 7300 correctly shows **no SD Card** group (it has no card
  slot) and a clean Time Set group of exactly Date/Time/UTC.

**A new three-way cross-model consistency check** (items shared across the three radios must be typed
the same — they share one CI-V command set) found **two real mis-types in the IC-705/IC-7300MK2
catalogs** that round-trip tests and the structural validator could not catch (both were
"well-formed"):

- the **clock Time** item was typed as a 0–2359 *level* instead of a *time* (wrong editor/encoding);
- the **NTP Server Address** was typed as a *date* instead of *text*.

Both are fixed. The IC-705/IC-7300MK2 catalogs were regenerated with the improved typer (the two type
fixes plus name tidy-ups like "RTTY RTTY" → "RTTY" and restoring mode qualifiers such as
"SSB Mode Select"). The IC-7300 is now in the strict C# contiguity gate alongside the other two.
Full suite: **1636 passing, 0-warning build.**

### Radio Menu — regrounded the IC-705 and IC-7300MK2 Set-menu catalogs (two-tool verified)

Fixes a real grounding defect and rebuilds the data behind the **Radio Menu** screen for the
IC-705 and IC-7300MK2. The catalogs are generated from the radios' CI-V reference PDFs, and the
earlier one-tool extraction had **silently mis-read the tables**: on the IC-705 the whole *Tone
Control / TBW* block was scrambled — 18 items missing and 10 mislabeled (e.g. an item shown as
"RX Bass" was really *SSB TX Treble*, and "TBW (WIDE)" was really *AM TX Treble*). On a real radio
that means editing a mislabeled item would send a correct CI-V frame to the **wrong setting**. The
IC-7300MK2 was affected too, and both catalogs were missing dozens of real items.

What changed:

- **New two-tool extraction pipeline** (`docs/internal/reference/setitems-extract/`). Every item
  must be produced **identically by two independent PDF extractors** — pdfplumber (ruled-grid
  cells) and PyMuPDF/fitz (word-coordinate geometry) — before any catalog is written; where they
  disagree, the rendered page breaks the tie. The old single extractor that caused the defect is
  retired. A **structural validator** then asserts the whole error class: code contiguity (a gap =
  a dropped row), count vs. the agreed extraction, no duplicates, and per-type required fields.
- **Corrected catalogs.** IC-705 **161 → 236** items, IC-7300MK2 **223 → 267** items, with the Tone
  Control / TBW blocks now correct and the HPF/LPF and TX-bandwidth *pair* option tables reusing the
  already-grounded IC-7300 values. Items whose data lives only on a detail page (scope colors,
  fixed-edge frequencies, etc.) are catalogued but marked **deferred** — listed, not editable in
  v1 — so an uncertain item can never send a frame to the radio.
- **CI enforcement** (`RadioMenuCatalogValidationTests`). The same structural invariants now run as
  a C# test on every PR's *Build and Test*, so a dropped, duplicated, or mis-typed item fails the
  build — mechanical enforcement, not memory. Full suite: 1635 passing, 0-warning build.

The IC-7300 catalog (built from the full-manual's interleaved CI-V table, a different format) has
its own re-grounding in the next PR; validation already shows it needs the same treatment.

### Per-radio UI — Band Map bands and Satellites follow the selected radio

Finishing the per-radio sweep across the whole app. Two more places now match what the selected
radio can actually do:

- **Band Map** — the band drop-down (used when *Follow radio* is off) listed **2 m** and **70 cm**,
  which the HF-only IC-7300/IC-7300MK2 can't use. Those two bands now appear only on the **IC-705**,
  the same as the main-panel band buttons.
- **Satellites** — amateur satellites operate on 2 m/70 cm, so the **Satellites** window is now shown
  only when the **IC-705** is selected (like D-STAR and GPS). On the HF-only radios it's hidden, since
  they can't tune the birds.

A full audit of every window and menu confirmed nothing else is mis-gated: the spectrum scope, meters,
levels, FM repeater tones, split, and all the audio decode/transmit modes stay available on all three
radios (they're shared), and only genuinely 705-only features (VHF/UHF, D-STAR, GPS, battery) are hidden
on the 7300/MK2.

### Per-radio mode pickers — DV (D-STAR) only on the IC-705

Continuing the "show only what the selected radio can do" cleanup: the **mode** drop-downs in
the **Operating Profiles** and **Go-Kit Banks** windows now offer **DV (D-STAR)** only when an
**IC-705** is selected. The IC-7300 and IC-7300MK2 are HF-only and don't do D-STAR, so their mode
lists stop at FM — you can no longer accidentally save a profile in a mode the radio can't use.
(Tones stay on all three radios: the 7300/MK2 do FM repeater tones on 10 m and 6 m, confirmed in
their CI-V references.) This matches the Memory Channel Editor, whose mode picker is gated the
same way.

### Memory Channel Editor — the grid is now fully hand-editable

The Memory Channel Editor used to show every channel as read-only text: you could read channels
from the radio or import an ICS-205 plan, but you couldn't actually type a channel in — and the
"Add Channel" button produced a blank row with no way to fill it. (A wiring audit flagged this as
the same class of bug as the split transmit frequency being shown with no entry box.) Now every
cell is an editable control: **RX (MHz)** and **TX (MHz)** are text boxes (type frequencies in
megahertz, like `146.520`, the same forgiving way as the dashboard box; leave TX blank for
simplex), **Mode** / **RX Tone** / **TX Tone** are drop-downs, **Name** is a text box, and a **✕**
button removes a row from the list. **Write All Channels** now parses every row first: blank rows
are skipped, and if a frequency can't be read it tells you which row to fix instead of writing a
half-set. The write sends RX frequency, mode, repeater/squelch tones and the split TX frequency
(the channel name stays an on-screen label). The User Manual's Memory Channels chapter was
corrected to match (it had described editing in hertz that the read-only grid never actually did).

### Split — type the transmit frequency directly (no VFO hopping)

Working split is now point-and-type. Before, to set your transmit frequency you had to hop
between the radio's two VFOs the way you would on the radio itself, which was not obvious from
the screen. Now, when you turn **Split** on, a small **TX (MHz)** box and a **Set TX** button
appear next to the red **TX** readout: type your transmit frequency (for example `14.079`),
click **Set TX**, and that's it — IcomRigControl sets the radio's other VFO for you behind the
scenes (CI-V command 25 01). The VFO **A / B / A=B / A⇄B** buttons are still there if you prefer
the radio's own way. The User Manual's dashboard chapter now walks through setting up and running
split step by step.

### Spectrum scope — pick your own background color, and one combined control

The spectrum scope got two improvements. First, you can now **choose the background color** of
the trace area (the band behind the green spectrum line, above the waterfall): a small colored
**BG** swatch sits in the scope's button row — click it, pick any color, and the trace redraws on
it instantly; a **⟲** button resets it to the default near-black. Your choice is saved between
sessions. It's a look-and-feel setting only — it never touches the radio or the signals.

Second, under the hood, the trace and the waterfall were merged into **one drawing control**
instead of two stacked ones. Before, they were separate pieces that met at a seam, and the
waterfall's top edge could clip the bottom of the spectrum trace (you'd see the noise-floor line
get cut off, or a thin band of leftover background between the floor and the waterfall). Now the
trace, a single divider line, and the waterfall are all drawn together in one coordinate system,
so the floor always meets the waterfall cleanly and the two can never drift apart or overlap. No
change to how you use it — it just looks right at every window size.

### Main window — VFO head layout, split two-frequency display, and a spectrum-scope fix

The front-panel **VFO head** was rearranged into two columns — the big frequency readout
and the tuning dial on the left, the control rows (RIT/ΔTX, frequency entry, VFO A/B, ATU,
scan, duplex, transmit/power) filling the width on the right — so the head stays short and
the waterfall keeps its height. A new **Split** toggle sits next to the mode: when split is
on, a smaller **transmit** frequency appears under the main readout with a red **TX** tag
(the radio's unselected VFO, read live over CI-V command 25 01), the way a commercial rig
shows both frequencies at once. The tuning dial was trimmed slightly and the head's padding
tightened to give the spectrum scope a little more height.

Two real bugs in the spectrum scope were fixed along the way:

- **The scope froze after a few seconds.** The frame parser keeps a running byte buffer
  across reads and was being fed from more than one thread at once (the demo radio, and in
  principle any transport that delivers on multiple threads), which corrupted the buffer and
  dropped the large scope-waveform frames first — so the waterfall stalled while the small
  meter readings kept updating. Frame reception is now serialized with a lock, so the scope
  runs continuously.
- **The spectrum trace had no visible noise floor and ran into the waterfall.** The trace
  and the waterfall could overlap when the window was short, hiding the floor line and the
  divider; they are now laid out so they can never overlap. The trace itself was polished:
  a brighter, thicker floor line with real noise texture (a gentle display curve lifts the
  low end so the floor "breathes" instead of looking flat), tall signal peaks, and a clear
  green divider line where the trace meets the waterfall.



The Radio Menu gained a compound **"pair"** editor (two little dropdowns on one row) and
un-deferred the IC-7300's Tone Control/TBW passband items: the per-mode **RX HPF/LPF**
filters (SSB/AM/FM/CW/RTTY, `1A 05 00 01/04/07/10/11`) and the **SSB transmit bandwidth**
edges (WIDE/MID/NAR + SSB-D, `1A 05 00 14/15/16 + 01 96`). Each is two BCD fields in one
command — HPF + LPF, or higher-edge + lower-edge — grounded on the IC-7300 full manual
§19 (p.19-9), read from the rendered diagrams (HPF `00`=Through/`01-20`=100-2000 Hz, LPF
`05-24`=500-2400 Hz/`25`=Through; TBW higher `2500/2700/2800/2900`, lower `100/200/300/500`).
Gap #4 of the finish-the-list push. (The MK2/705 passband items use different item numbers
and need their own grounding pass — still deferred.) 1,627 tests green.

### DTCS — digital tone squelch code + polarity (command 16 4B + 1B 02)

The FM-tones panel gained **DTCS** (digital tone squelch, a.k.a. DCS): a **DTCS** function
toggle (on/off), a code picker (the standard DTCS/DCS codes), and **TX Rev** / **RX Rev**
polarity buttons with a **Set** button that sends the code to the radio. Grounded on the
IC-705 CI-V reference: DTCS on/off = `16 4B` (p.4), code+polarity = `1B 02` (p.22, read
nibble-by-nibble from the rendered diagram — byte① = TX/RX polarity nibbles, byte② = 0 +
first octal digit, byte③ = second+third digits). Fixes two stale matrix notes that had it
as `16 5D`. Gap #3 of the finish-the-list push. 1,622 tests green.

## 2026-12-09

### ∂F scan — sweep a span centered on your current frequency (command 0E 03 + Ax)

The SCAN row gained a **∂F scan** control: a span picker (±5 kHz, ±10, ±20, ±50, ±100, ±500 kHz,
±1 MHz) and a **∂F Scan** button that sweeps that window centered on the current frequency —
no scan edges needed. Grounded on command `0E`: `03` starts a ∂F scan, `A1`–`A7` select the
span (IC-705 ref p.3 + IC-7300 §19 p.160, byte-identical). Receive-only; never keys. Gap #2
of the finish-the-list push. 1,617 tests green.

### Duplex — FM repeater direction (Simplex / DUP− / DUP+, command 0F)

A **DUP** row in the VFO head sets the FM duplex direction: Simplex, DUP− (transmit below RX)
or DUP+ (transmit above RX), for working repeaters. Grounded on command `0F` sub `10`/`11`/`12`
(IC-705 CI-V reference p.3; the cross-model audit already certified `0F` byte-identical on the
7300/MK2). The offset *amount* is the radio's own per-band setting; these buttons pick the
direction and never key the radio (work under Receive-Only). First gap closed in the
finish-the-list push toward v1.0. 1,614 tests green.

### Passband graphic — a live picture of the receive filter (like the radio's FILTER screen)

The RECEIVE panel now draws a small live **passband graphic** at the top: the receive
filter's shape as a green trapezoid with a dashed center marker. It is driven entirely by
live radio values — the twin-PBT edges (14 07 / 14 08), the manual notch at its position
(14 0D) with its width (16 57), and the SHARP/SOFT DSP filter skirt (16 56) — and redraws
the instant any of them change (here or on the radio). It is a schematic of the shape, not
a calibrated hertz scale, and says so. A grounding check while building it corrected a
coverage-matrix doc error: manual notch on/off is command **16 48** (16 50 is Dial lock);
the code already used 16 48. Pure UI — suite stays 1,611 green.

### Fixed-mode scope edges — set the band edges from the program (command 27 1E)

In Fixed mode the scope strip now shows an **Edges** group (slot 1–4 + lower/higher MHz +
**Set**) that stores the window's band edges into one of the radio's four fixed-edge slots
and shows it, grounded on command `27 1E` + `27 16`. The range code is derived per-model
from the lower frequency (codes 01–13 are identical on all three radios, 0.03–74.80 MHz;
the IC-705 adds 14–17 for VHF/UHF), and an out-of-range frequency is refused rather than
guessed. Also corrected the fixed-edge-slot count from 3 to the grounded **4** (01–04).
This completes scope "set from the app" (reference level + span were already settable).
1,611 tests green.

### Band stacking — one-click recall of the last-used frequency/mode on a band

The Radio Controls drawer gained a **band-stacking recall** row (band + register 1/2/3 +
**Recall**), grounded on command `1A 01`. The radio keeps the last three frequency+mode
combinations you used on each band in numbered "registers"; pick a band and a slot and
click **Recall** to read that register and tune straight to it. Band codes are model-
specific (grounded: GENE is code 11 on the IC-7300/MK2 and 15 on the IC-705, which also
adds 2 m and 70 cm); registers 1/2/3 are shared. 1,601 tests green.

### RX refinements — DSP filter shape (SHARP/SOFT) and manual notch width (WIDE/MID/NAR)

Two more receive-quality controls joined the Radio Controls drawer as stepped buttons:

- **Filter shape** — the DSP IF filter type, SHARP or SOFT (command `16 56`).
- **Notch width** — how tight the manual notch cuts: WIDE, MID, or NAR (command `16 57`).

Both subs are byte-identical on the IC-7300, IC-7300MK2, and IC-705 (grounded from each
CI-V reference — which corrected the earlier mis-noted sub numbers 5C/5D). They read back
from the radio on connect and reuse the existing function engine. The remaining RX items —
the full tone-squelch **type** selector (`16 5D`) and **DTCS** code (`1B 02`) — are FM/DV-
focused and remain a planned follow-up. 1,600 tests green.

### Scan — start/stop a band or memory scan from the panel

The VFO head gained a **SCAN** row with **Scan** and **Stop** buttons, grounded on command
`0E` (`01` = start, `00` = stop), byte-identical on the IC-7300, IC-7300MK2, and IC-705.
**Scan** is context-aware like the radio's own key: a programmed (band) scan in VFO mode, a
memory scan in Memory mode. Scanning only listens — it never transmits, so it works even in
Receive-Only. The finer scan types (fine, ∂F, select-memory, mode-select) remain on the radio's
own keys and are a planned follow-up. 1,599 tests green.

### SWR meter now warns you — amber at 2:1, flashing red at 3:1

The SWR tile in the meter strip changes color on its own so a high reading catches your eye:
solid **amber** at about 2:1 (caution — check the antenna), and **red + pulsing** at about
3:1 or higher (stop transmitting — that much reflected power can harm the radio's finals). At a
healthy SWR the tile looks normal. This is an at-a-glance *warning* only; it does not stop
transmit. The optional **SWR guard** (Settings) remains the hard protection — it auto-unkeys and
trips Receive-Only (the big red banner) at its threshold. Thresholds are the standard HF values
(2:1 caution / 3:1 danger).

### Antenna tuner (ATU) — on/off and one-touch Tune, on the main display

The radio's built-in automatic antenna tuner is now controllable from the app, grounded on
command `1C 01` (`00` = off, `01` = on, `02` = start a tuning cycle), confirmed identical on
the IC-7300, IC-7300MK2, and IC-705:

- The VFO head gained an **ATU** row with a **Tuner** on/off toggle and a **Tune** button.
- A prominent **📡 Tune** button also sits on the top controls line, next to **☰ Radio
  Menu**, because tuning is a frequently-used action that should always be one click away.

Switching the tuner in/out does not transmit. **Tune** starts a tuning cycle, which emits a
brief burst of RF — so it is gated by **Receive-Only (TX inhibit)**: when Receive-Only is on,
**Tune** does nothing and the status line says so. The tuner's on/off state reads back from
the radio and lights the toggle. 1,598 tests green.

### VFO A/B — switch, equalize, and exchange the two VFOs

The VFO head gained a small **VFO** row with four buttons — **A**, **B**, **A=B**, and
**A⇄B** — mirroring the matching keys on every supported radio (IC-7300, IC-7300MK2, IC-705):

- **A** / **B** switch to VFO A or VFO B.
- **A=B** copies the VFO you are on onto the other one (handy before working split).
- **A⇄B** swaps the two VFOs.

Grounded on command `07` (`07 00` = VFO A, `07 01` = VFO B, `07 A0` = equalize, `07 B0` =
exchange), confirmed identical across the three radios. Each button sends the command straight
to the radio, exactly like pressing the front-panel key; the big frequency readout shows where
you landed. 1,596 tests green.

### RIT and ΔTX — fine-tune receive or transmit without moving the dial

The VFO head now has a small **RIT / ΔTX** bar, mirroring a control every supported radio
(IC-7300, IC-7300MK2, IC-705) has built in:

- **RIT** (Receiver Incremental Tuning) shifts only what you hear by a small amount, leaving
  the dial and your transmit frequency put — the classic fix for a station tuned slightly off.
- **ΔTX** shifts only your transmit frequency instead.
- A single offset number (in hertz) serves both; **+ / −** nudge it 10 Hz at a time and
  **Clear** zeros it. A button fills with the accent color when it is on.

Grounded byte-for-byte on the IC-705 / IC-7300MK2 / IC-7300 CI-V references (command 21:
`21 00` offset frequency as 2-byte BCD + sign, `21 01` RIT on/off, `21 02` ΔTX on/off). The
panel reads the radio's current RIT state on connect, and the offset is capped at ±9.99 kHz
(it is a fine correction — tune the dial for anything larger). 1,595 tests green.

### Radio Menu — IC-7300 ACC/USB and audio-level settings added

Filling the honest gap left by the previous IC-7300 pass: the audio-level and a few related
settings that had not yet been added are now in the menu, each read directly from the
IC-7300 Full Manual's control-command table (no values assumed):

- **ACC/USB AF Output Level**, **ACC/USB IF Output Level**, **ACC MOD Level** and
  **USB MOD Level** (the connector audio levels) under Connectors.
- **SPEECH Level** and **REF Adjust** (reference-frequency calibration) under Function.
- **LCD Backlight** under Display.
- The beep, band-edge-beep and RF/SQL settings added last pass now show their real
  on/off and option labels (OFF/ON, Auto/SQL/RF+SQL, and so on) instead of bare numbers.

One setting is deliberately left out — the USB-to-REMOTE CI-V address — because changing it
from the computer would break the link the program uses to talk to the radio. 1,580 tests green.

### Radio Menu — IC-7300 labels and Tone Control rebuilt from its own manual

Following up on the look-and-feel pass, the **IC-7300's** menu is now as faithful as the
IC-705's and IC-7300MK2's:

- **Tone Control / TBW is back.** The IC-7300's per-mode Bass and Treble controls (SSB /
  AM / FM, receive and transmit) are now listed in their own group, as sliders that run
  −5 to +5 just like the rig — they had been missing entirely.
- **Everyday settings now read like the radio.** The beep and RF/SQL controls, the TX-delay,
  split, RTTY, speech, notch and screen-capture settings, the ACC/USB and CI-V connector
  settings, and the display settings were renamed to match the words on the radio's own
  screen, and a few that were in the wrong group (the CW-normal-side, screen-capture,
  date and opening-message settings) were moved to where the rig keeps them.
- **Grounded, not guessed.** Every name and command byte was read directly from the
  IC-7300 Full Manual's own control-command table (section 19) and its settings-menu pages —
  no values were assumed. A handful of deep, less-common settings that aren't on the rig's
  main settings screen, and a few ACC/USB audio-level items, are honestly left for a later
  confirmed pass rather than guessed.

Nothing about how it talks to the radio changed — the commands for the settings that were
already there are untouched. 1,580 tests green.

### Radio Menu — made to look and feel like the radio's own menu

The Radio Menu now mirrors the rig's own SET menu far more faithfully, so you don't have to
re-learn where anything lives:

- **Same groups, same order.** The setting groups now appear in the exact order the radio
  shows them (Tone Control/TBW, Function, Connectors, Display, and so on, per model), and
  the settings inside each group are in the radio's own order too.
- **Tap to open.** Groups start closed, like a table of contents; tap a heading (▸) to drop
  its settings down (▾) and tap again to close — the same drill-in/drill-out feel as the rig.
  Sub-sections the radio nests (for example Tone Control/TBW's RX and TX halves) show under
  small grey sub-headings.
- **Black screen, white lettering**, to match the radio's own display.
- **Real on-screen names.** For the **IC-705** and **IC-7300MK2**, each setting's name, group,
  sub-section and order were re-grounded against the radio's own operating manual (read
  column-by-column from the real pages), so they read just like the rig. The **IC-7300** is
  now correctly grouped and ordered; tidying its labels word-for-word (and adding its Tone
  Control settings) is a planned follow-up.

Nothing about how it talks to the radio changed — it still reads and writes over CI-V and
never transmits. 1,580 tests green.

### Radio Menu — one-click button on the main window

The **Radio Menu** is a screen you'll use often, so it now has its own **☰ Radio Menu**
button right on the main window — on the controls line just under the menu bar, in your
accent color — so you don't have to hunt for it in the drop-down menus. It's still in
**Tools & Setup > Radio Menu** as well; the button is just a shortcut to the same window.

### Radio Menu — the window (change any radio setting from the computer)

The screen that puts the engine to work: a new **Radio Menu** window (menu: **Tools &
Setup > Radio Menu**) that mirrors your radio's own built-in SET menu on the computer.

- Open it and it reads every setting's current value live from the radio and lists them
  by group — **Function**, **Display**, **Connectors**, and the rest — exactly the groups
  the radio uses. Each setting shows a plain-English name and the right control for it: an
  **On/Off** switch, a choice **dropdown**, a −5…+5 trim slider, or a 0–100% level slider.
- Change one and it's sent to the radio immediately — the same as changing it on the
  radio's own menu, with no separate "apply all". Change a setting on the radio's front
  panel and the window updates to match. A **Re-read from radio** button refreshes
  everything on demand.
- It loads **your** radio's menu (the item numbers differ by model), so the IC-705 shows
  its D-STAR/GPS groups that the IC-7300 and MK2 don't have. It never transmits, so it
  works with Receive-Only on.
- A new full User Manual chapter (**Radio Menu**) explains it step by step. The demo mode
  remembers and echoes settings, so the screen is usable without a radio attached.

Honest note: the everyday settings are well proven; a few of the less-common ones are
byte-correct per Icom's reference but await a check on real hardware.

### Radio Menu — the engine (Phase 1)

The plumbing behind the upcoming **Radio Menu** screen, which will mirror the radio's own
SET menu over the control cable. This is engine-only groundwork — nothing visible in the app
yet — built on the grounded per-radio catalogs added in Phase 0.

- The control layer gained generic **read and write of any SET-menu item** by its number
  (CI-V `1A 05`): `SetMenuItem`/`ReadMenuItem` in the frame builder, and
  `SetSetItemAsync`/`ReadSetItemAsync` on the Transceiver, which cache each value and raise a
  `SetItemChanged` event when a value is set or read back from the radio. None of these key the
  radio. The existing clock writer now rides on the same generic path.
- A new **`RadioMenuCatalog`** loads **just the selected radio's** catalog file (the per-radio
  JSON, so the IC-705, IC-7300MK2, and IC-7300 each get their own item numbers — e.g. "Beep
  Level" is item `0029` on the 705 but `0022` on the MK2) and converts a plain value to/from the
  exact bytes each setting wants (on/off, a choice, a −5…+5 trim, or a 0–255 level).
- 14 new tests (per-model write frames, read-back parsing, catalog loading, and value
  conversion); full suite green; 0-warning build; no new packages.

The Radio Menu **window** is the next phase.

---

## 2026-12-08

### WSPR receive — the window (see who you're hearing)

The screen half of WSPR receive: a new **WSPR Receive** window (menu: **Decode & Keyer >
WSPR Receive**) that puts the decoder engine to work. Set the radio to Upper Sideband on a
WSPR dial frequency, click **Start**, and every even minute the app decodes whatever WSPR
beacons it heard and lists them — callsign, grid, power, signal-to-noise, and audio
frequency, newest first. Each station with a known grid has a **Map** button that opens
OpenStreetMap at its location, and an **Open wsprnet.org** button jumps to the worldwide
spot map in your browser. It listens only — nothing here ever keys the radio. Because WSPR
works in two-minute cycles, the first stations can take a couple of minutes to appear; the
status line tells you what it's doing the whole time. There's a full new User Manual chapter
walking through every control, and the WSPR Transmit chapter now points to it (its old "WSPR
receive is a planned later addition" notes are gone — it's here).

### WSPR receive — the decoder engine (listen for WSPR beacons)

The program can already *transmit* WSPR (the weak-signal beacon mode that maps live
propagation); this adds the engine that *decodes* WSPR off the radio's receive audio, so a
later update can show you who's being heard and where. WSPR is deliberately buried in noise,
so it leans on heavy error-correction: there is no quick checksum, the message is wrapped in
a very long forward-error-correcting code that an ordinary decoder can't unwind, so the
decoder has to search intelligently for the one message that fits. This change adds that
search (the standard "Fano" sequential decoder), the step that finds the signal in time and
frequency within the audio, the four-tone reader, and the step that turns the recovered bits
back into a plain callsign + grid + power. It is the behind-the-scenes half only — there is
no new window yet; the WSPR Receive window that puts it on screen comes next. Everything was
checked by feeding the program's own (independently verified) WSPR transmitter back into the
decoder and confirming it reads the message back perfectly, including through added noise,
and that it does **not** invent a message out of pure static. Confirming it against a real
off-air WSPR signal is part of the on-radio testing session.

### Fixed-mode scope axis — the frequency numbers stay correct in Fixed mode

The spectrum scope has two ways of showing the band: **Center** mode (the picture is
centered on your operating frequency and follows you as you tune) and **Fixed** mode (the
picture covers a fixed stretch of band between a low and a high edge that don't move).
Until now the frequency numbers across the top — and click-to-tune — were reliable only in
Center mode; in Fixed mode they could drift to the wrong values because the program kept
re-reading the Center-mode span setting, which has nothing to do with the fixed band's
width. Now the program takes the fixed band's edges straight from the radio's own scope
data and leaves them alone, so in Fixed mode the numbers sit exactly on the fixed low and
high edges and stay put as you tune inside the window — only the signals (and your position
in the band) move, not the labels. Click-to-tune lands on the right frequency in both modes.
The **Span** box applies to Center mode; in Fixed mode it's grayed out and the current fixed
width is shown beside it, so you always know how wide a slice you're seeing. (No-hardware
demo mode now shows a genuinely static Fixed window too, so you can see the behavior without
a radio connected.)

### Set Radio Clock — set your radio's date and time from the computer

A new **Set Radio Clock** window (menu: **Tools & Setup > Set Radio Clock**) writes the
date, time, and UTC offset into your radio over the control link, so the radio shows the
right time in one click. This is the cure for a radio whose little coin-cell backup battery
has gone weak or dead and forgets the clock every time it's switched off — a very common
IC-7300 complaint.

Pick where the time comes from: **this computer's clock**, **internet time (NTP)**, or — on
the IC-705 — the radio's own **GPS**. Turn on **Set automatically when the radio connects**
and the clock is corrected for you every time the program links up, hands-free. Setting the
clock never transmits, so it works even with Receive-Only on. Works on all three radios
(IC-7300 / IC-7300MK2 / IC-705); the control commands differ per model and were taken
byte-for-byte from Icom's own CI-V references (the IC-705 and MK2 are confirmed from the
official reference guides; the original IC-7300's date and time are long-proven, with the
world-time-offset direction worth a quick confirmation on real hardware).

### Two radios at once — the shared radio panel (internal refactor, no visible change)

The second step toward running two radios side-by-side. The main window's front panel —
the frequency readout and tuning dial, the spectrum/waterfall, the meters, and the
collapsible radio-control drawer — was pulled out into a single reusable **radio panel**
so the very same panel can be shown once for each radio in the next change. The station
chrome (the top menu, the clock, voice, and every tool window) stays put.

This is purely an internal reorganization: with one radio the main window looks and works
exactly as before. The side-by-side second panel, clicking a panel to pick which radio you
hear and transmit on, and the Settings switch to turn the second radio on all arrive in the
next change — which is where the plain-language User Manual chapter for two-radio operating
will land.

### Two radios at once — the foundation (no visible change yet)

Groundwork for running two radios side-by-side (for example the IC-7300 on HF and the
IC-705 on 2 m/70 cm). This change adds the plumbing only — there is **no visible change**,
and a single-radio station behaves exactly as before. The buttons and the second panel come
in the follow-up.

- A new behind-the-scenes **radio coordinator** can hold a primary radio and an optional
  second radio, and tracks which one is **focused** (the one you hear and operate). The
  safety rule it enforces: whenever a second radio is connected, the radio you are **not**
  operating is always held **receive-only**, so nothing can key the wrong rig.
- The master Receive-Only (TX-Inhibit) switch now runs through that coordinator. With one
  radio it is exactly the single radio's guard as before; with two it will apply to the
  focused radio and hold the other.
- New (unused until the follow-up) settings for a second radio: an enable switch, its model,
  and its connection (off by default).

The side-by-side second panel, clicking a panel to switch which radio you hear and transmit
on, and a Settings section to turn the second radio on all arrive in the next change, which
is where the plain-language User Manual chapter will land.

### Macros & scripting — the Macros window (write and run them)

The buttons for the macro engine: a **Macros & Scripts** window (top menu **TOOLS & SETUP >
Macros & Scripts**). Write a macro as a list of plain commands — one per line — give it a name,
and run the whole list with one click, or assign it a **function key** (F1–F12) and fire it from
the main window.

- **The window:** your saved macros on the left; on the right a name box, an optional function-key
  picker, a big editor, **Save / Run / Stop / Insert example / Delete**, a live run log that shows
  each line as it happens, and a status line. **Insert example** drops in a complete working macro
  (including a repeat loop) to start from.
- **Save checks your work:** if a line is wrong, it is not saved — the log lists each problem with
  its line number in plain English, so a saved macro always runs.
- **Function keys:** pick F1–F12 for a macro and press that key on the dashboard to run it
  (one at a time).
- **Safe:** keying inside a macro still obeys **Receive-Only (TX Inhibit)** and the **SWR guard**,
  and a macro always unkeys the radio when it finishes, stops, or errors. **Delete** asks you to
  confirm first.

Fully documented: a comprehensive **Macros & Scripts** User Manual chapter (plain-language — what a
macro is, why/when to use one, a step-by-step first macro, a cookbook of ready-to-use examples, and
a full command-by-command reference) plus a one-page **Macro Command Card** quick reference. PR #118.

### Macros & scripting — the engine (no buttons yet)

Groundwork for a big feature: **macros and scripts** — named, saved sequences of radio actions you
can run with one click or a function key (for example "set 20 m FT8", "call CQ on CW", or a repeating
band-check). This change adds the engine only; the window to write and run them comes next, and its
full plain-language manual chapter will be written with you then (you asked that the macro
documentation leave nothing unexplained).

- A small, safe **macro language**: one command per line — `FREQ`, `MODE`, `PTT`, `CW`, `WAIT`,
  `FILTER`, `SPLIT`, `POWER`, `SAY`, `LOG` — with `REPEAT <n> … END` and `REPEAT FOREVER … END` loops
  (which can nest). Blank lines and `#` / `//` comments are ignored.
- Every line is **checked when you save it**, so a bad command, a wrong mode, or a missing `END` is
  caught up front with a plain-English message and the line number — a saved macro is known-good
  before it ever runs.
- **Transmit safety:** running a macro drives the real radio through the same code as everything else,
  so **Receive-Only (TX Inhibit)** and the **SWR guard** still block keying. And a macro can **never
  leave the radio keyed** — the runner always unkeys when it finishes, stops, or errors.
- **Stop any time:** a running macro (including a `REPEAT FOREVER`) stops promptly when asked.

Engine only — no user-visible buttons in this change. Pure, fully managed, cross-platform (runs on the
Pi); 36 new tests. PR #117.

### See and control the radio from Home Assistant (MQTT)

Your radio can now appear in **Home Assistant**, the popular free smart-home program, over **MQTT**
(the lightweight messaging system smart-home devices use). Open the new **Home Assistant (MQTT)** item
in the **REMOTE** menu, type your MQTT broker's address (usually the Home Assistant machine, port 1883),
and click **Connect** — the radio shows up in Home Assistant on its own, with nothing to configure by hand.

- **What appears:** a single device with live **Frequency**, **Signal**, **SWR**, **Power output**, and
  **Supply voltage** sensors, a **Mode** selector (that also sets the mode), and a **Transmit (PTT)**
  switch (that also keys the radio).
- **Safe by design:** keying from Home Assistant goes through the same radio code as everything else, so
  **Receive-Only (TX Inhibit)** and the **SWR guard** still block transmit — and the Transmit switch snaps
  back to off if keying was refused.
- **Automatic setup:** uses Home Assistant's MQTT Discovery, so you don't edit any Home Assistant files.
  Cross-platform (Windows, macOS, Linux, Raspberry Pi) — the MQTT library is fully managed, no native parts.
- **Security:** MQTT has no built-in protection, so use a broker on your own trusted network, give it a
  username and password, and don't expose it to the internet. Your broker password is saved only on this
  computer (settings.json, kept out of the shared code).

Added `MQTTnet` as a dependency (fully managed, cross-platform including the Pi). New User Manual chapter
in Part 7 (Remote & Networking). PR #116.

### Mac users: the easy way to install Pat (Homebrew), and clearer "Pat is bundled" wording

Pat (the Winlink engine) already ships **inside** IcomRigControl on every platform, so the Pat
path is normally filled in for you and there's nothing to install. But Pat's *own* download page
has no simple Mac installer (Intel-only, no Apple-Silicon build), which led some Mac users to think
Winlink wasn't supported. Clarified the docs and the fallback note:

- The **Winlink** chapter no longer says "IcomRigControl does not include Pat — download it." It now
  explains Pat comes **bundled** (the Pat-program box is already filled in), with a manual install only
  needed in the rare case your copy didn't include it.
- **On a Mac, the simplest manual install is Homebrew:** `brew install la5nta/tap/pat` (it builds a
  native binary for Apple Silicon or Intel), then `which pat` gives the path to enter. This is now in
  the chapter's callout, the field description, the start-up steps, and the troubleshooting list.
- The bundled-install fallback note (`INSTALL-PAT.txt`) and the Apple-Silicon readme now recommend the
  Homebrew tap for a native binary instead of only pointing at Rosetta.

No code change — documentation and the packaging fallback note only.

### Automatic transcripts of your contacts (plus a delete-safety check on recordings)

Every contact that gets a per-QSO audio clip (saved while the **Band DVR** is monitoring) is now
also **transcribed to text** automatically, in the background, a few seconds after you log it. The
transcription runs entirely **on your own computer** — offline, nothing uploaded — using a managed
speech-to-text engine that works on Windows, macOS, Linux, and the Raspberry Pi:

- In the **QSO Logger**, a transcribed contact shows a new **📝** button on its row (next to the
  ♪ audio button). Click it to open the transcript in your text editor, or hover to read it in a
  tooltip.
- The transcript is saved as a plain **.txt** file right next to the audio clip (same name), so it
  persists and can be opened in any program.
- Both the audio clips and the transcripts now appear in the **Band DVR recordings manager**, where
  you can open or delete them — so the files don't pile up unmanaged.
- Transcription is tuned for English and, like the audio, **can never block or delay logging a
  contact** (backup-of-record discipline). It's a quick written reminder, not a precise record —
  play the audio clip when the exact words matter. The first transcript downloads a one-time
  ~140 MB language model (needs an internet connection just that once); after that it works offline.

**File-delete safety:** deleting a recording or transcript in the Band DVR manager now always pops
an **"⚠ Are you absolutely sure?"** confirmation first (for both the per-file **Del** and
**Delete all**), so a stray click can't wipe a recording you wanted. Click **Cancel** and nothing
is deleted. (The engine for this feature landed in PR #113; this PR adds the wiring, the QSO-log
button, the recordings-manager integration, and the delete confirmations.)

### Scope controls: set the span, reference level, and Center/Fixed mode from the program

The spectrum scope now has its own little control strip along the top — a **Span** box, a
**Ref** slider, and a **Center / Fixed** mode button — so you can drive the scope from the
program instead of digging through the radio's menus:

- **Span** picks how wide a slice of the band the scope shows (5 kHz up to 1 MHz). Narrow it
  to zoom in for fine tuning; widen it to survey a big stretch of band.
- **Reference level** (−20.0 … +20.0 dB, in half-dB steps) slides the whole picture up or down
  so weak or strong signals sit where you can see them. It only changes how the scope is drawn.
- **Center vs. Fixed mode** switches between the scope tracking your operating frequency
  (Center) and showing a fixed band segment that doesn't move as you tune (Fixed). The
  frequency numbers along the top — and click-to-tune — now re-label correctly in **both**
  modes, which they did not do before: in Fixed mode the axis follows the radio's fixed edge
  frequencies instead of your VFO.

All three controls also stay in step with the radio the other way: change the span, reference
level, or Center/Fixed mode on the radio's own front panel and the program updates to match
within about a second. The commands are grounded byte-for-byte on Icom's published CI-V
reference (the Center/Fixed command had a latent one-byte bug — it needs a two-byte field — now
fixed), and the live scope geometry is read straight from the waveform data the radio streams.
The less-common controls are correct on paper and awaiting a final check on real hardware.
_(PR #112)_

### Correct meter readings — the voltage and current meters are now right for each radio

The supply-voltage (Vd) and drain-current (Id) meters are **calibrated differently on each
radio**, and the program had been using one formula for all of them — so some readings were
wrong. This came out of a top-to-bottom check of Icom's own CI-V command tables for all three
radios (IC-7300, IC-7300MK2, IC-705). The reason is physical: the **IC-705** is a 10-watt radio
that runs on a battery, so its meters read a small range (battery volts up to 16 V, current up
to about 4 A). The **IC-7300 and IC-7300MK2** are 100-watt radios on a power supply, so their
meters read a different range (the useful 10–16 V band, and current up to about 25 A). The
program now picks the right scale for whichever radio you selected. Before this, a full-current
reading on the IC-705 showed about 23 A instead of 4 A, and the IC-7300's voltage read several
volts low.

The same check also found two scale errors that were wrong on **all three** radios and are now
fixed: the **power (Po) meter** is not a straight line (half power is reached partway up the
scale), and the **ALC meter** reaches its maximum partway up the scale too — both had been read
as if they ran the full way, so power read low and ALC read very low. The good news from the
check: apart from these meters, every command the program sends is **identical** across all three
radios, so the program's one shared command set is correct — only the meter calibration needed to
be made radio-specific. Grounded byte-for-byte against all three official CI-V references. _(PR
#111)_

### Scope span now stays in sync with the radio (correct axis labels either way)

The frequency numbers across the top of the waterfall — and where a click lands when you
click-to-tune — are only right if the program knows how wide a slice of the band the scope is
showing (its **span**). Until now the program only tracked the span it set itself, so if you
changed the span on the **radio's own menu**, the picture re-scaled but the labels and
click-to-tune did **not** — they stayed on the old span, which is a quietly wrong and misleading
state. Now the program reads the radio's span back about once a second while the scope is
running, so a span change made anywhere — in the program or on the radio — keeps the labels and
click-to-tune honest against what you actually see.

This also corrects a mistaken note in the previous entry: the spectrum scope's **span is in fact
reachable over CI-V** (command 27 15), and so is the **reference level** (27 19) — earlier notes
said they weren't. The span-set command was also fixed to the real byte format from the IC-705
CI-V reference (it had been sending a non-standard value). Making span and reference level
_adjustable from the program_ is a possible next step. Grounded byte-for-byte on the IC-705 CI-V
reference (p. 26–27); 19 new tests. _(PR #110)_

### Full radio-control parity — every CI-V control now in the panel

The main-window **Radio Controls drawer** now mirrors every radio front-panel/menu control that
the radio exposes to computer control (CI-V). On top of the controls already there, this adds:

- **Receive sliders:** PBT 1 / PBT 2 (twin passband tuning) and the manual-notch position.
- **Transmit sliders:** CW break-in delay, VOX gain, anti-VOX, and the display backlight.
- **Function switches:** repeater **Tone**, **TSQL** tone squelch, and **Split**.
- **Stepped controls:** **Filter** (FIL1 / FIL2 / FIL3) and CW **break-in** (OFF / Semi / Full).
- **FM TONES panel:** two CTCSS tone-frequency pickers (the standard 50-tone set) for the
  repeater tone and tone squelch.

The only radio settings the program still can't reach are the ones Icom didn't put on CI-V —
mainly the **spectrum scope's reference level and span**, which stay on the radio. New control
frames are byte-correct against the IC-705/IC-7300 reference; the less-common ones are still
pending confirmation on live hardware (if one misbehaves, set it on the radio and let us know).
All three supported radios (IC-7300, IC-7300MK2, IC-705) share the same CI-V control set, so one
panel serves them all. 3 new tests. _(PR #109)_

### RX audio equalizer and notch (shape the receive sound, kill a whistle)

A new **RX Audio EQ / Notch** window (DECODE & KEYER menu) processes the radio's receive audio
in software, on the computer, and plays the shaped result to the PC speakers:

- A **three-band equalizer** (Low / Mid / High, ±12 dB) to tailor the receive tone, with a
  **Flatten EQ** button to reset to flat.
- A **notch** that removes a single steady tone (a heterodyne / tuning whistle) while leaving
  voices and code untouched — set the frequency by hand, or turn on **Auto** and it finds the
  loudest whistle and parks the notch on it, following it if it drifts.

Everything is **receive-only**: it shapes only what you hear, never touches the radio's own
filters, and never transmits. Controls are live (sliders re-shape the running audio with no
restart), settings persist, and it works on every platform including the Raspberry Pi.

Under the hood: standard biquad filters (the canonical RBJ "Audio EQ Cookbook" peaking/notch
formulas — grounded, not invented) in a pure, unit-tested `RxAudioEqualizer`; the auto-notch
finds the dominant tone with a Goertzel passband sweep (`DominantTone`); a resilient
`RxAudioProcessorService` wires capture → shaping → playback. 11 new tests. _(PR #108)_

### Spectrum trace with Peak Hold, Persistence, and Markers

The main-window spectrum scope gained a live **spectrum trace** above the waterfall — a single
wavy line showing the band *right now* — with three on-screen tools you can toggle from a button row:

- **Peak Hold** — a slow-decaying yellow line that remembers the highest point each frequency has
  reached, so a signal that blips on too briefly to catch on the moving trace still leaves a mark
  that lingers for a few seconds. A **Reset** button clears it.
- **Persistence** — faint fading "phosphor" ghosts of the last several sweeps behind the live line,
  making a steady signal easy to tell from a fleeting pop.
- **Markers** — click the trace to drop a labeled pink vertical line at that frequency (a net, a DX
  spot, a frequency to watch); a **Clear** button removes them all.

All three are view-only: they change only what you see on screen, never the radio, the waterfall, the
audio, or anything on the air. The peak-hold math (a pure, unit-tested max-hold accumulator with a
per-sweep decay) lives in the engine layer; the trace itself is a theme-independent custom-drawn
control fed the same spectrum data the waterfall receives. _(PR #107)_

### Live "right now" band forecast in the Propagation window

The Propagation window gained IcomRigControl's own **live band forecast** — a "what can I work
*right now*?" estimate computed on your computer from today's real solar flux and K-index, aimed at
**your** location (or a DX station's grid you type in).

- Per-band Good/Fair/Poor/Closed ratings (160–10 m) with a plain reason for each (e.g. "night — F2
  faded", "daytime D-layer absorption", "grey-line enhancement", "geomagnetic storm (K=6)").
- Optional **DX grid** input: enter a Maidenhead grid and it forecasts that path, showing its
  distance and beam heading and judging day/night at the path midpoint.
- A color-coded **next-24-hours outlook** grid (one row per band, one cell per hour) that moves only
  day/night while holding today's solar numbers steady — honestly labeled, because predicting future
  solar weather is a different job.
- An honest "what this is" note: it's a live estimate (a transparent rule of thumb — no exact MUF, no
  signal strength), **not** a forward VOACAP prediction. For forward, statistical path planning on a
  future date, it points the operator to the companion **ActivationPlanner** (KE4CON) and its real
  VOACAP engine. The two pair up: IcomRigControl for now, ActivationPlanner for planning ahead.

Grounded (never-guess): the solar-flux→band ladder follows hamqsl.com's own published SFI table (our
live-data source); the K-index downgrade follows NOAA SWPC's G-scale HF wording; the day/night band
behaviour is standard HF-propagation guidance; and the new great-circle geometry is verified against
known city-pair distances/bearings. New pure engines `PropagationForecast` and `GeoMath`, plus
`GreyLine.IsDaylight`/`SolarDeclinationDeg`; 30 new tests. User Manual ch. 5030 reworked. No new
dependencies.

### Logbook Analytics — operating rhythm and records

Logbook Analytics gained a new row of insight into **when** you operate, plus a plain-language
**Operating records** panel — all computed from this app's own log (including any ADIF you have
imported), still read-only and needing no radio.

- **Operating records** panel: active days (distinct UTC dates with a contact), average QSOs per
  active day, your single best day and its count, and your longest run of consecutive active days.
- **QSOs by day of week (UTC)** — seven vertical bars, Sun…Sat — shows your weekday vs. weekend
  pattern.
- **QSOs by month (UTC)** — twelve vertical bars, Jan…Dec — shows your seasonal/contest pattern.
- Clarified the scope note: because imported ADIF history already lands in this app's log, exporting
  from **any** other logger (HRD, Log4OM, DXKeeper, N1MM, …) to ADIF and importing it here folds it
  into every Analytics total and chart — with full dates and times. ADIF is the one universal bridge;
  no per-program readers are needed. (The Awards window can additionally read HRD directly, but that
  path carries no times, so the hour/day/month charts need the ADIF import.)

All new figures are pure tallies in `LogAnalytics` (`ByDayOfWeek`, `ByMonthOfYear`, `ActiveDays`,
`BestDay`/`BestDayCount`, `LongestDailyStreak`, `AvgQsosPerActiveDay`); 3 new tests. User Manual
ch. 3040 updated. No new dependencies.

### Upload logged QSOs to eQSL.cc

IcomRigControl can now **send each QSO you log straight to your eQSL.cc account** the moment you make
it — the last of the "works with other online logs" set (ClubLog, QRZ, Cloudlog/Wavelog, and the
N1MM broadcast). Best-effort **on top of** IcomRigControl's own local log: if eQSL is unreachable,
your contact is still safely logged here.

- Turn it on in **Settings → eQSL.cc (upload)**: your eQSL **username** (your callsign / account
  name) and your eQSL **password** (eQSL has no separate API key).
- Only contacts logged **live here** are uploaded; contacts mirrored in from another program are not
  (same echo-guard as the other uploaders). Duplicates are reported, never added twice.
- Grounded against eQSL's own real-time interface spec (`eqsl.cc/qslcard/ImportADIF.txt`): a
  multipart `POST https://www.eqsl.cc/qslcard/ImportADIF.cfm` with the ADIF in the `Filename` file
  field and `EQSL_USER` / `EQSL_PSWD` as raw form fields; success is "Result: x out of y records
  added". We POST over HTTPS so the password never rides in a URL.
- The password is a secret, kept only in the local (git-ignored) settings file, like the QRZ/HamQTH,
  Cloudlog, Club Log, and QRZ-logbook credentials.

New `EqslClient` (pure ADIF-file builder + result/message parsers + an injectable-HttpClient upload)
and `EqslUploader` (hooks the `QsoLogged` event). 16 new tests. User Manual ch. 3070 gains an
"Upload to eQSL.cc" section — completing the QRZ / eQSL / Club Log upload trio. _(PR #104)_

### Upload logged QSOs to your QRZ.com logbook

IcomRigControl can now **send each QSO you log straight into your QRZ.com logbook** the moment you
make it — another member of the "works with other online logs" set (alongside the Club Log and
Cloudlog/Wavelog pushes and the N1MM broadcast). Best-effort **on top of** IcomRigControl's own
local log: if QRZ is unreachable, your contact is still safely logged here.

- Turn it on in **Settings → QRZ.com Logbook (upload)**: paste your **logbook API key** — the key on
  your QRZ logbook's Settings → API page. (This is **not** your QRZ login; that one, used for
  callsign lookups, is separate. Uploading requires a QRZ subscription on QRZ's side.)
- Only contacts logged **live here** are uploaded; contacts mirrored in from another program are not
  (same echo-guard as the other uploaders). Duplicates are **not** overwritten — QRZ reports the
  duplicate and the existing entry (and any confirmation) is left untouched.
- Grounded against QRZ's own Logbook API Developer Guide: `POST https://logbook.qrz.com/api`,
  form-encoded `KEY` + `ACTION=INSERT` + `ADIF`, response `RESULT=OK` / `FAIL` / `AUTH`, and QRZ's
  required identifiable `User-Agent` (sent as `IcomRigControl/1.0`, no personal detail).
- The logbook API key is a secret, so it's kept only in the local (git-ignored) settings file, like
  the QRZ/HamQTH, Cloudlog, and Club Log credentials.

New `QrzLogbookClient` (a pure response parser + an injectable-HttpClient upload) and
`QrzLogbookUploader` (hooks the `QsoLogged` event). 11 new tests. User Manual ch. 3070 gains an
"Upload to your QRZ.com logbook" section. _(PR #103)_

### Upload logged QSOs to Club Log in real time (DXCC tracking)

IcomRigControl can now **send each QSO you log straight to your Club Log account** the moment you
make it — the DXCC/award-tracking addition to the "works with other online logs" set, alongside the
Cloudlog/Wavelog push and the N1MM broadcast. It's best-effort **on top of** IcomRigControl's own
local log: if Club Log is unreachable, your contact is still safely logged here.

- Turn it on in **Settings → Club Log (DXCC / award tracking)**: enter your Club Log login e-mail,
  password, the callsign your log is filed under (blank = your station callsign), and your API key.
- Uploads **one contact at a time, as you make them** — exactly what Club Log's real-time feature is
  for. For a big first-time catch-up, use Club Log's own ADIF upload page instead (Club Log firewalls
  programs that bulk-post to the real-time endpoint).
- Only contacts logged **live here** are uploaded; contacts mirrored in from another program are not
  (same echo-guard as the broadcast and Cloudlog push).
- Grounded against Club Log's own official example form (`clublog.org/test_realtime.html`):
  `POST https://clublog.org/realtime.php`, `multipart/form-data`, with exactly the fields
  `email`, `password`, `callsign`, `api`, `adif`. Success is HTTP 200 ("QSO OK" / "QSO Modified").
- The password and API key are secrets, so they're kept only in the local (git-ignored) settings
  file, like the QRZ/HamQTH and Cloudlog credentials.

New `ClubLogClient` (a pure form-field builder + an injectable-HttpClient upload) and
`ClubLogUploader` (hooks the `QsoLogged` event). 12 new tests. User Manual ch. 3070 gains an
"Upload to Club Log for DXCC tracking" section. _(PR #102)_

### Push logged QSOs to a Cloudlog / Wavelog web logbook

IcomRigControl can now **upload each QSO you log to a Cloudlog or Wavelog site automatically** —
the web-logbook half of the "works with other loggers" story, alongside the N1MM broadcast. It's
best-effort **on top of** IcomRigControl's own local log: if the site is down, your contact is
still safely logged here.

- Turn it on in **Settings → Cloudlog / Wavelog (web logbook)**: enter the site URL, a read-write
  API key, and your station profile ID.
- Only contacts logged **live here** are uploaded; contacts mirrored in from another program are
  not (same echo-guard as the broadcast).
- Grounded against Cloudlog's own API controller (`Api.php` `qso()`) and the Wavelog v1 docs —
  `POST {site}/index.php/api/qso` with `{key, station_profile_id, type:"adif", string}`, success
  is HTTP 201. Works with both Cloudlog and Wavelog.
- The API key is a secret, so it's kept only in the local (git-ignored) settings file, like the
  QRZ/HamQTH passwords.

New `CloudlogClient` (pure endpoint/body builders + an injectable-HttpClient upload) and
`CloudlogUploader` (hooks the `QsoLogged` event). 15 new tests. User Manual ch. 3070 gains an
"Upload to a Cloudlog or Wavelog web logbook" section. _(PR #101)_

---

## 2026-12-07

### JS8Call added to the Companion Programs hub

**JS8Call** — keyboard-to-keyboard weak-signal messaging (a cousin of FT8, by KN4CRD) — is now a
card in **REMOTE → Companion Programs**, so you can detect and launch it from one place. Like
WSJT-X, it's a separate program that takes the radio's USB sound card itself and controls the
radio over CAT, so it uses IcomRigControl **as its radio** over the Rig Server: in JS8Call
**File → Settings → Radio**, set **Rig** to **Hamlib NET rigctl**, enter the rig address, and
**PTT Method** to **CAT** (start the Rig Server first). Receive-Only and the SWR guard still
protect transmit; don't run it at the same time as another sound-card digital mode. JS8Call runs
on Windows, macOS, and Linux.

Executable name grounded (`JS8Call.exe`, from the JS8Call build guide), with the usual
detect-or-paste-path fallback. 3 new tests. User Manual ch. 7020 (Companion Programs) gains the
JS8Call row. _(PR #100)_

### Live QSO broadcast to other loggers (N1MM-style contactinfo)

IcomRigControl can now **broadcast each QSO you log, live over the network**, in the standard
N1MM "contactinfo" format — so another logger (Log4OM, N1MM+, DXKeeper, HRD, …) records the
contact automatically, with no file to export. It's the automatic counterpart to ADIF, and it's
**in addition to** IcomRigControl's own backup-of-record log, never instead of it.

- Turn it on in **Settings → N1MM / WSJT-X Integration → Broadcast QSOs**, set the destination
  (IP:port, default 12060).
- Only contacts logged **live here** are sent; contacts mirrored *in* from another program are
  never re-broadcast, so two programs pointed at each other can't echo a contact in a loop.
- Grounded against N1MM's own External UDP Messages spec — in particular the frequency fields
  are emitted in the spec's **units of 10 Hz** (verified against the spec's own 352519 example),
  so third-party loggers show the right frequency.

New `ContactPacketBuilder` (pure/grounded) + `ContactUdpBroadcaster` (hooks a new
`QsoLogger.QsoLogged` event that fires only on live logging). 12 new tests. User Manual ch. 3070
gains a "Turn on live QSO broadcast" section. _(PR #99)_

### New manual chapter: using other logging programs (for people who don't run HRD)

A new User Manual chapter, **"Using Other Logging Programs"** (ch. 3070, right after the HRD /
N1MM / WSJT-X chapter), for operators who want to use IcomRigControl without Ham Radio Deluxe.
It explains, in plain language, that IcomRigControl is not tied to any one logbook:

- **ADIF** export/import moves your contacts into **any** logger ever made.
- The **Rig Server** (Hamlib NET rigctl) lets almost any logger use IcomRigControl **as its
  radio** — with Receive-Only and the SWR guard still in force.
- A by-operating-system table of popular choices: **Log4OM** (Windows), **CQRLOG** (Linux/Pi),
  **QLog** (cross-platform), **Cloudlog / Wavelog** (web), **DXKeeper**, **N3FJP ACLog**,
  **MacLoggerDX** — with how each connects and which to pick on Windows, Mac, Linux/Pi, or for a
  club.

The chapter is explicit that **Ham Radio Deluxe stays fully supported** (it is the author's own
logger, and the HRD bridge is unchanged); these are additional options for people who don't run
it. Documentation only — no code change. _(PR #98)_

### GridTracker and JTAlert added to the Companion Programs hub

The two programs most often run with WSJT-X now appear in **REMOTE → Companion Programs**, so
you can launch them from one place: **GridTracker** (the live FT8 grid map) and **JTAlert**
(decode alerts). Both attach to WSJT-X's UDP decode stream, **not** the radio, so they already
coexist with IcomRigControl — the hub detects and launches them and guides the settings that
matter:

- If more than one program reads WSJT-X's stream (IcomRigControl's own logger plus GridTracker
  and/or JTAlert), point WSJT-X's **Settings → Reporting → UDP Server** at a **multicast**
  address so they all receive it.
- The classic **JTAlert ↔ HRD** clash (port contention, double-logged QSOs) is avoided by one
  rule, now in the guidance: let **JTAlert own the WSJT-X stream and log into HRD**; don't also
  turn on HRD's own WSJT-X capture.
- JTAlert and HRD are Windows-only; **GridTracker is cross-platform** (Windows/macOS/Linux).

Executable names grounded (GridTracker2.exe / JTAlert.exe), with the usual detect-or-paste-path
fallback. 4 new tests. User Manual ch. 7020 (Companion Programs) gains a "WSJT-X decode
companions" section. _(PR #97)_

### Grid Map (VUCC) — a world map of every grid square you've worked

New **Logging → Grid Map (VUCC)** window. It draws every Maidenhead grid square in your log
as a green box on a world map, with your own station as a red diamond, so you can see your
grid coverage at a glance and how it builds toward VUCC (the VHF/UHF Century Club award). A
line at the top counts your unique grids against the 100-grid milestone.

- Reads grids from this app's log **plus** your Ham Radio Deluxe logbook (if the HRD bridge is
  on) — the same source as the Awards window. Read-only: it never touches the radio.
- Reuses the shared world-map projection + coastline used by the satellite and beacon maps
  (one projection, never a second copy that can drift), and the grid-square geometry is
  derived from the already-verified Maidenhead decoder so the box and the decoder can't
  disagree (a grid square is exactly 2° × 1°; FN31 → the New York box, 41–42°N / 74–72°W).
- 12 new tests for the grid-square bounds. User Manual new ch. 3035 (Grid Map), slotted next
  to Awards. _(PR #96)_

### Project license stated plainly: GPL-3.0-or-later

Made IcomRigControl's own license explicit and consistent everywhere. The program is — and
always was — free and open-source; its license is the **GNU General Public License v3
(GPL-3.0-or-later)**, the same license family used by APRS-Command, WSJT-X, and fldigi. In
plain terms: you're free to use, study, share, and modify it, and if you pass along a changed
version you make your source available under the same terms.

- The full GPLv3 text was already in the repo's `LICENSE` file; this just states it clearly
  where people look — a new **License** section in the README and a plain-language paragraph
  in the manual's *Licenses &amp; Credits* chapter.
- Fixed one spot that disagreed: the Linux **RPM** package metadata said `License: Proprietary`
  — now correctly `GPL-3.0-or-later`.
- Clarified how the licenses fit together: IcomRigControl is GPLv3; the components it bundles
  keep their own, separate, permissive licenses (Pat = MIT, Avalonia/CommunityToolkit/NAudio =
  MIT, SQLitePCLRaw = Apache-2.0, Concentus = BSD-style), which is normal and compatible. Each
  component's own license text ships with it. _(PR #95)_

### Winlink integration — step 5 (final): the Pat engine ships inside the installers

The last Winlink piece — you no longer have to download Pat separately. Every release now
**bundles the Pat program** right inside the IcomRigControl installer for your platform, and the
Winlink window finds it automatically (it still lets you point at your own copy if you prefer).

- **Windows, Linux (x64 and Raspberry Pi arm64)** get the matching prebuilt Pat 1.1.0 binary,
  checked against a known fingerprint so a corrupted or tampered download is never shipped.
- **Apple Silicon Macs** get a **native build** of Pat — Pat publishes no Apple Silicon binary, so
  (since Pat is open source) the release build compiles one from Pat's own source, verified through
  Go's module checksum system. Intel Macs use Pat's official Intel build. (If for any reason the
  native build can't be made, it falls back to the Intel binary, which runs through Rosetta 2.)
- If bundling ever can't complete on a given build, the package includes a short note telling you
  how to install Pat by hand — Winlink still works, you just point it at your own Pat.

**License:** Pat is free, open-source software under the MIT License by Martin Hebnes Pedersen
(LA5NTA). We honor that fully — Pat's complete license text ships in the `pat` folder beside the
program, and Pat is credited in the manual's Licenses & Credits chapter. This completes the Winlink
integration (engine config → transport policy → the Winlink window → the Companion Programs button →
bundling). _(PR #94)_

### Winlink integration — step 4 of the build: "Point Pat at IcomRigControl" and a guide note

A convenience and a signpost to round out the Winlink work:

- The **Companion Programs** window (REMOTE menu) now has a **Point Pat at IcomRigControl**
  button on the Pat row — the Pat equivalent of the existing WSJT-X button. One click writes
  your call sign and grid, the Rig Server address, and your chosen Winlink transport into Pat's
  settings (keeping everything else Pat already has), so you can set Pat up to run on its own
  without opening the full Winlink window. (For a full session, the REMOTE → Winlink window is
  still the place — it does this and runs Pat for you.)
- The **Digital Modes Operating Guide** chapter on running programs through the Rig Server now
  carries a short note pointing to Winlink, so readers there know radio email is driven the same
  way and where its full chapter lives.

_(PR #93)_

### Winlink integration — step 3 of the build: the Winlink window (radio email & forms)

The first **visible** piece of Winlink. A new **Winlink** item appears in the dashboard's
**REMOTE** menu, opening a window that is the cockpit for the bundled **Pat** engine:

- **Choose how to carry the traffic** — a picker with **Pactor** (an SCS hardware modem, the
  primary path, every operating system), **VARA HF / VARA FM** (a software modem, **Windows
  only** — hidden on Mac, Linux, and the Raspberry Pi), and **Telnet** (straight over the
  internet, the last resort and the way to test). A **Check** button tells you in plain words
  whether the chosen path is ready, or exactly what is missing.
- **Start / Stop Pat** — IcomRigControl points Pat at itself (your call sign and grid from
  Settings, the radio through the Rig Server, the chosen transport) without disturbing any of
  your other Pat settings, then launches it. A live status line with a green/red dot shows
  whether you are connected, calling, or ready.
- **Open Winlink** — opens Pat's own message-and-forms screen in your web browser, where you
  compose email and fill in the ICS/Winlink forms.
- **The VARA sound-card reminder** — because VARA takes over the radio's sound card for a whole
  session, a red banner appears while a VARA session is live telling you to stop IcomRigControl's
  own audio features (the decoders, Band DVR, Remote Audio) until it ends. Pactor and Telnet
  don't touch the sound card, so nothing is given up with those.

Transmit safety is unchanged: the radio is driven through the Rig Server, so Receive-Only and
the SWR guard still apply when Winlink keys the transmitter. You still need the free Pat program
and a Winlink account. Documented in the new User Manual chapter "Winlink (Radio Email and
Forms)". _(PR #92)_

### Winlink integration — step 2 of the build: transport policy and VARA sound-card handover (internal, no UI yet)

The second piece of the **Winlink** plumbing — still no screen yet, but the rules the window will
follow. IcomRigControl can use three ways to carry Winlink traffic, and this step teaches it the
"always have a fallback" order and when each one is usable:

- **Pactor** (an SCS hardware modem) is the primary path and works on every operating system.
- **VARA HF** / **VARA FM** are the next choices, but they run on **Windows only** — on a Mac,
  Linux, or Raspberry Pi they are hidden entirely, so you never see a path that can't run.
- **Telnet** (straight over the internet) is the always-available last resort.

The program never silently switches between them — you always pick — but it can now tell you, in
plain words, whether the one you picked is ready (for example "VARA HF is not running. Start the
VARA program first, then connect."), and work out the next one to try when you ask for a fallback.

It also handles the **sound-card handover** that VARA needs: VARA takes over the radio's USB sound
card for the whole session, and only one program can hold that card at a time. So while a VARA
Winlink session is live, IcomRigControl automatically stands its own audio features down (the
decoders, Band DVR, remote audio, SSTV, and so on) and picks them back up the moment the session
ends. Pactor and Telnet don't touch the sound card, so with those nothing is given up. _(PR #91)_

### Winlink integration — step 1 of the build: the Pat engine plumbing (internal, no UI yet)

Groundwork for bringing **Winlink** (radio email and the ICS/Winlink forms) inside
IcomRigControl. The plan is "Pat is the engine, IcomRigControl is the cockpit": the open-source
**Pat** program does the Winlink protocol, and IcomRigControl drives it — with **Pactor** as the
primary transport, **VARA** (Windows) as a fallback, and **Telnet** as the last resort, always
operator-selected. This first piece has no screen yet; it is the plumbing underneath:

- A **Pat configuration writer** that points Pat at IcomRigControl's **Rig Server** for frequency
  control and fills in the chosen transport — preserving every other Pat setting it doesn't own.
- A **Pat process supervisor + status reader** that launches Pat and reads whether it is connected.

Every Pat setting name and value is grounded on Pat's own source code (version 1.1.0), not guessed.
The visible Winlink window, the transport picker, and the User Manual chapter come in the next
steps. _(PR #90)_

### Auto-grid from the IC-705 GPS (Wave 3)

The **GPS / D-PRS** window (IC-705 only) can now set your station's **Maidenhead grid locator**
from the radio's GPS fix with one click. After **Read my GPS**, the grid worked out from your
position shows in amber (for example **Grid: EN60ek**); **Set as my station grid** saves it. That
grid is what the program logs with your contacts, uses as a grid-based contest multiplier, and puts
in your **WSPR** beacon — so a single click keeps the whole station correct whenever you move to a
new operating location, with no looking it up by hand. Read/compute only — nothing here keys the
radio. The latitude/longitude-to-grid math is grounded on the Wikipedia Maidenhead worked example
(48.146°N, 11.625°E ⇒ JN58td) and round-trips with the existing grid decoder. _(PR #89)_

### Manuals web reader — read every guide on a phone or tablet, offline (documentation)

Added an offline, searchable **web reader** that bundles every guide — the User Manual,
Programming Guide, Installation Guide, Digital Modes Guide, and the Change Log — into one page
you can open in any browser, add to an iPad or phone home screen, and read without an internet
connection. It is generated from the same single source of truth as the printed guides (the
per-chapter JSON and the change-log diary), so it is always current and can never drift.

- **One place, everything searchable.** A single search box finds any word across all five guides
  at once and jumps you straight to the section, with the matching text highlighted.
- **Reads like an app.** A sidebar lists every guide and chapter; light and dark modes; it remembers
  your choice. Built to feel at home on an iPad in portrait.
- **Works offline.** Once loaded, it keeps working with no signal — the whole manual travels with you
  to the radio, the field, or a site with no Wi-Fi.
- **Print one section.** Every chapter has a **Print this section** button. It opens just that
  chapter on its own clean page (navigation and search stripped away) and prints it — a copy to keep
  by the radio. On a computer the print dialog opens by itself; on an iPad or iPhone, where a
  home-screen web app can't print on its own, the button opens the page in the browser and shows how
  to print it (tap Share, then **Print**).
- **Always the freshest copy, automatically.** A GitHub Pages workflow rebuilds and republishes the
  reader on every change, so the version on your iPad home screen updates itself. (The repository
  owner turns this on once in the repo's **Settings → Pages**.)

Built with no new dependencies (pure Python standard library) and nothing committed to the repo — the
reader is a build output, generated fresh each deploy. `docs/build_reader.py` and the Pages workflow
are self-contained, so the same "freshest manual on your iPad" setup can be dropped into other
projects. _(PR #85)_

### User Manual reorganized into topical Parts (documentation)

Grouped the User Manual's 61 chapters by subject into nine Parts — Getting Started · Operating
the Radio · Logging & Awards · Digital Modes · DX & Propagation · APRS, D-STAR & IC-705 · Remote
& Networking · Station Tools & EMCOMM · Reference — instead of the build-date order they had
accumulated in, so related features now sit together (the IC-705 topics in one place, all the
digital modes together, and so on). Chapters adopt a **gap-numbering** scheme (each Part a
thousands range, chapters stepped by ten) so a future feature's chapter drops into its Part with
no renumbering of the rest. No chapter content changed except the handful of "next chapter"
transition lines the new order affected. This is now a global house documentation standard. The
Programming Guide and Digital Modes Guide get the same grouping in a follow-up. _(PR #84)_

### IC-705 battery and power monitor (Wave 3)

A new **IC-705 Battery** window (TOOLS & SETUP menu, shown only when the radio is set to the
IC-705) reports what the radio actually tells us about its power — honestly, with nothing invented:

- **Power source** — whether the radio is on an **external power supply** or its **battery pack**
  (CI-V command `1A 0B`), with a **Refresh** button.
- **Supply voltage (live)** — the radio's supply voltage, updating continuously from the meter poll.
- **Low-battery warning** — a red warning when, **on battery**, the voltage falls to or below a level
  you set (default 6.5 V). On an external supply (near 13.8 V) no warning shows — the warning only
  makes sense against a discharging battery.
- **No percent, no "hours remaining" — on purpose.** The IC-705 does not send its charge level over
  the cable, and a figure guessed from voltage alone (or from an assumed current draw) could mislead
  in the field. The window shows only what the radio truly measures.

Also corrected the supply-voltage scaling for **all** radios to the reference's real calibration
(16 V at raw 241, not 255), so the main dashboard's always-visible **SUPPLY** meter tile — which
already shows the voltage on the IC-7300/MK2 too — now reads true volts. Command and voltage scale
grounded on the official IC-705 CI-V reference, not assumed. Pure `PowerSource` state + event on the
`Transceiver`; 4 new tests plus corrected voltage tests; full suite green, 0-warning build, no new
dependencies. User Manual new chapter (IC-705 Battery and Power). _(PR #83)_

### ICS 217A — Communications Resource Availability Worksheet (Wave 3)

Go-Kit Banks now bridges, both directions, to the **ICS 217A** radio-resource worksheet — the
incident master list of every frequency/channel available:

- **Export** a bank as an ICS 217A worksheet (printable **text** or **CSV**), using the official
  FEMA v3 columns (Channel Configuration · Channel Name/Trunked Radio System Talkgroup · Eligible
  Users · RX/TX Freq N or W · RX/TX Tone/NAC · Mode A/D/M · Remarks), MHz to four decimals.
- **Import ICS 217A…** (CSV, or best-effort fillable PDF) into a new bank — build the worksheet
  first, then load the frequencies into the radio.
- **Radio-fit filter (the key safeguard):** an imported worksheet is filtered to the radio selected
  in Settings. A resource is left out — and listed in an **import report** with the reason — when its
  mode isn't one the radio can operate (**DMR, P25/StarCom, NXDN, trunked** talkgroups; **D-STAR**
  on a non-IC-705) or its frequency is outside the radio's range (e.g. 2 m on the HF-only IC-7300,
  700/800 MHz on either). So one master 217A with everything in it can be imported on the IC-7300
  or the IC-705 and each takes only what it can actually use — nothing unusable is ever loaded.

Columns and conventions grounded on the real FEMA ICS Form 217A (v3). Lives inside the Go-Kit Banks
window (no separate window). Pure, unit-tested `Ics217A` core (export, CSV/PDF import, per-radio
`ToBank` filter) reusing the ICS-205 CSV/PDF parsing and `BandPlan` coverage — 12 tests, full suite
1200 green, 0-warning build, no new dependencies. CSV template at `samples/ICS-217A-template.csv`;
User Manual chapter 54 extended. _(PR #82)_

### Go-Kit Banks (Wave 3)

A new **Go-Kit Banks** window (TOOLS & SETUP menu) keeps named, portable sets of channels for a
deployment — "County ARES", "SKYWARN", "Field Day":

- **Banks** group channels under a deployment name; keep as many as you like.
- Each **channel** has a name, frequency, mode, an optional CTCSS/PL tone (shown as a reminder),
  and a note. **Apply** retunes the live VFO (frequency + mode) in one click.
- **Export bank (share)…** writes the whole bank — name, notes, every channel — to a `.gokit.json`
  file that can be **Imported** back on another machine or shared across a club, so a team runs from
  one standard frequency set. Also **Export as text** (printable) and **CSV**.
- Per-bank **notes** (net schedule, kit contents) travel with the exported file.

Receive-only — Apply tunes but never keys, and (by design) does not write the repeater tone (that's
a Memory-editor operation). Distinct from Operating Profiles (flat favorites) and Memory Channels
(radio memory): go-kit banks group and are portable. Built on a pure, unit-tested `GoKit` core
(channel description, text/CSV listing, JSON export/import) reusing the `OperatingProfiles` naming/
frequency helpers — 8 tests, full suite 1188 green, 0-warning build, no new dependencies. New
setting `GoKitBanks`. New User Manual chapter 54 (reference chapters renumbered 54–59 → 55–60). _(PR #81)_

### Radiogram / NTS (Wave 3)

A new **Radiogram / NTS (EMCOMM)** window (LOGGING menu) composes, keeps, and prints formal
National Traffic System messages:

- **Compose** a radiogram by filling in the plain parts (To, Text, Signature) and picking a
  precedence; the window builds the ARRL-standard preamble (number · precedence · handling ·
  station of origin · check · place · time · date) automatically.
- **The check is counted for you** — the text word/group count updates live as you type and
  can never drift from the message body.
- **Precedence** (Routine / Welfare / Priority / Emergency, written R/W/P/EMERGENCY),
  optional **handling instructions** (HXA–HXG), a **TEST** prefix for exercise traffic, and an
  **ARL** check prefix for numbered-radiogram texts.
- **Live preview** of the finished radiogram, a persistent **message log** with per-message
  **Mark sent / Delivered / Save… / Delete**, and an auto-advancing message number.
- **Save…** writes both the printable form and the on-air sending form (with the BT/AR
  prosigns) to a text file.

Receive/log-only — it never keys the radio; you pass the message yourself. Built on a pure,
unit-tested `NtsRadiogram` core (check count, precedence code, preamble, printable/transmit
rendering) — 10 tests, full suite 1180 green, 0-warning build, no new dependencies. Preamble
order, precedence codes, the ARL check prefix, the TEST prefix, and the HX handling codes are
grounded on ARRL FSD-218 and the ARRL Methods & Practices Guidelines (never-guess). New
settings `Radiograms` / `NextRadiogramNumber` / `RadiogramPlaceOfOrigin`. New User Manual
chapter 53 (reference chapters renumbered 53–58 → 54–59). _(PR #80)_

---

## 2026-12-06

### Net Control (Wave 3)

A new **Net Control (EMCOMM)** window (LOGGING menu) is the net control operator's clipboard for
running a directed net:

- **Take check-ins** — type a station's call (plus optional name, location, priority, a traffic
  flag, and a comment) and it drops into the live roster, time-stamped in UTC. Duplicate callsigns
  are refused so each station appears once.
- **Four color-coded priorities** — Emergency (red), Priority (amber), Welfare (blue), Routine
  (gray) — so urgent stations stand out and you call them first.
- **Work the net** — a per-station **Mark called / ✓ Called** toggle tracks who you've
  acknowledged, and a live tally ("12 checked in · 1 EMERGENCY · 3 with traffic · 4 not yet
  called") updates as you go.
- **Preamble & closing scripts** — a collapsible panel holds the text the NCO reads on air,
  remembered between sessions.
- **Export** — save the net as a printable **text** report, a **CSV**, or a standard **ICS 309
  Communications Log** (text or CSV) that uses the exact same format as the ICS Forms window, so a
  net drops straight into incident paperwork with no retyping.
- **Log QSO** — optionally write any check-in into the program's own local QSO log (backup of
  record).

Receive/log-only — it reads only the current frequency and never keys the radio. Built on a pure,
unit-tested `NetLog` core (roster tally, de-duplication, text/CSV report, and the ICS 309 bridge
reusing `Ics309Exporter`) — 13 tests, suite 1170 green, 0-warning build, no new dependencies. New
settings `NetName` / `NetControlCall` / `NetPreamble` / `NetClosing`. New User Manual chapter 52
(reference chapters renumbered 52–57 → 53–58). _(PR #79)_

### ICS forms export — ICS 309, ICS 214, and ICS 213 (Wave 3)

A new **ICS Forms (EMCOMM)** window (LOGGING menu) turns this program's own contact log into the
standard emergency-communications paperwork, and composes a general message:

- **ICS 309 Communications Log** — one row per radio contact (Date/Time · From · To · Subject),
  built automatically from your QSOs. The traditional ARES/RACES/ACS communications log.
- **ICS 214 Activity Log** — the official FEMA NIMS form; each contact becomes a "Notable
  Activities" entry, with the numbered header fields (Incident Name, Operational Period, Name,
  ICS Position, Home Agency) and the "Prepared by" footer.
- **ICS 213 General Message** — the official FEMA NIMS single-message form you compose (To, From,
  Subject, Message, Approved by), printed in the ten-block order with blank Reply/Replied-by lines.

Each form shows a live fixed-width Preview and saves as plain **text** (to print) or **CSV** (to
open in a spreadsheet or paste into an agency's own template). The two log forms can be limited to
an **operational period** (UTC From/To), or cover the whole log. All header/message values are
operator-supplied and remembered between sessions — the app never invents an incident name or a
time. Receive-only: it reads the log and writes a file, never touching the radio.

The ICS 214 and ICS 213 field names and column headers were taken verbatim from the official FEMA
NIMS ICS Forms booklet (never-guess rule); the ICS 309 follows the layout the widely-used ARES/
RACES and Winlink copies agree on (it is an amateur form, not a current federal one). Built on
three pure, unit-tested exporters (`Ics309Exporter`, `Ics214Exporter`, `Ics213Message`) — 15 tests.
New settings `IcsIncidentName` / `IcsOperatorName` / `IcsPosition` / `IcsHomeAgency`. New User
Manual chapter 51 (reference chapters renumbered 51–56 → 52–57). _(PR to follow)_

### Band Map (Wave 2)

A new **Band Map** window (DX & PROPAGATION menu) shows DX-cluster spots laid out by
**frequency** around your dial — lowest at the top, your VFO marked, and the spot nearest your
dial highlighted in green — so you can see who is where on the band and click **Tune** to jump
there. It complements the DX Cluster window (which lists spots newest-first): the Band Map is
frequency-ordered, one band at a time, and spots age out after about 30 minutes so it stays
current. **Follow radio** (on by default) tracks whatever band you're tuned to; turn it off to
pin a band from the picker. New ones (DXCC countries not yet in your log) are flagged with a gold
★. It makes its own cluster connection using the same saved login as the DX Cluster window, so
either or both can be open. Built on a pure, unit-tested `Bandmap` core (frequency sort, one
entry per callsign with newest-wins, 30-minute aging, nearest-to-dial). New User Manual chapter 50
(reference chapters renumbered 50–55 → 51–56). _(PR to follow)_

### FT8 traffic monitor (Wave 2)

A live **FT8 Traffic** monitor added to the DX & PROPAGATION menu. It listens to WSJT-X's own
UDP broadcast feed and shows every signal WSJT-X decodes, inside IcomRigControl: a running list
with the time, signal report (dB), real on-air frequency, callsign, grid, DXCC entity, and the
decoded text — stations calling **CQ** highlighted in gold, with a ★ CQ-only filter and a running
CQ count. Each row has a **QRZ** button to look the station up. It is strictly receive-only: it
opens a UDP port and reads WSJT-X's messages, never transmitting or touching the radio. Turn on
"Accept UDP requests" in WSJT-X (Settings → Reporting, port 2237) and click Start. The WSJT-X
NetworkMessage protocol parser was grounded byte-for-byte on WSJT-X's own `NetworkMessage.hpp`
and verified with packets built to that layout. New "FT8 Traffic" window and menu item; settings
`WsjtxTrafficPort` (2237) and `WsjtxTrafficAddress` (blank = localhost; a 224–239 address =
multicast). New User Manual chapter 49 (reference chapters renumbered 49–54 → 50–55). _(PR to follow)_

### Top toolbar replaced with a single menu bar

The grouped rows of feature buttons across the top of the dashboard were replaced with one **menu
bar**: the five groups (LOGGING, DECODE & KEYER, DX & PROPAGATION, REMOTE, TOOLS & SETUP) are now
menus, and every feature is an item on its menu. This keeps the top of the window to a single line
no matter how many features are added, so the spectrum waterfall — the hero — keeps its space as
the feature set grows. The menu bar is sized to match the height of the clock chip beside it, so
the two read as a matched pair. The IC-705-only items (D-STAR, GPS / D-PRS) still appear only for
that radio. Separately, the bottom **Radio Controls** drawer bar now spells out what it does — it
reads "▸ Show Radio Controls … click to expand" when closed and "▾ Hide Radio Controls …" when open,
with an accent outline — so it's obvious it is a control you click, not a header. User Manual
chapters updated throughout (toolbar → menu wording). _(PR to follow)_

### Voice keyer (Wave 2)

A software voice keyer added to the DECODE & KEYER tools. Record short spoken messages — your
CQ call, a contest exchange, a quick "73" — once in your own voice, then transmit any of them
with a single click. Recordings are saved as ordinary WAV files under
`Documents\IcomRigControl\VoiceKeyer\`, so there is no slot limit (unlike the radio's own handful
of built-in voice memories) and they travel with the computer. Every send goes through the shared
safe-transmit path, so Receive-Only (TX-Inhibit) and the SWR guard gate all keying and the radio
is never left keyed; the transmit level follows the shared digital-mode drive/ALC calibration. New
"Voice Keyer" window and dashboard button; four starter messages (CQ, My Call, Exchange, 73). New
User Manual chapter 48. _(PR to follow)_

### Contest rate meter + Cabrillo export (Wave 2)

Two operating aids added to the QSO Logger's Contest Mode. A **live rate meter** shows, as a gold
line, your current contacts-per-hour (based on the last ten minutes), how many you logged in the last
hour, your session average, your best single hour, and your total — refreshed each time you log or
import a contact. A **Cabrillo export** writes a standard Cabrillo v3 `.log` for contest submission to
`Documents\IcomRigControl\Logs\`: station details come from Settings → My Station, the contest id is
pre-filled (and flagged for you to confirm when it isn't a verified id, since contest ids are set by
each sponsor, not by the Cabrillo standard), with Operator/Power category pickers, and a CLAIMED-SCORE
line only when the contest's score is honestly points × multipliers. Grounded on the official WWROF
Cabrillo specification. _(PR #71)_

### Documentation reconciled — the JSON pipeline is now the single source of truth

Closed a long-standing drift between the documentation that actually ships and the features the
program has. For months, new feature chapters were written into the old root `UserManual.md`, but the
**published** User Manual is built only from the per-chapter JSON pipeline (`docs/user-manual/chapters/*.json`),
which never received them — so the shipped manual was missing every recent feature, while also carrying
foundational and reference chapters the root file lacked (and a retired "EMMCOM" chapter). Both files had
drifted, in opposite directions.

- **Ported every missing feature into the JSON pipeline**, each at full house depth (every control named and
  tabulated, honest limitations, a troubleshooting section): Logbook Analytics, Rig Server, Companion Programs
  (with sharing-one-radio and com0com CAT port sharing), CW Trainer, CW Send Trainer, PSK31, MT63, Feld-Hell,
  SSTV, WSPR, NCDXF Beacon Monitor, D-STAR, GPS / D-PRS, Satellite tracking, Operating Profiles, Alerts, and
  Backup & Restore. The User Manual went from 36 to **53 chapters**.
- **Reconciled the stale early chapters** to the real app: the tool buttons are a grouped toolbar **across the
  top** (LOGGING, DECODE & KEYER, DX & PROPAGATION, REMOTE, TOOLS & SETUP), and the main window is now a
  transceiver **front panel** (rotary tuning dial, hero waterfall, collapsible Radio Controls drawer, six-meter
  strip, radio-model badge). Rewrote the Dashboard Tour accordingly and fixed the chapter-to-chapter pointers
  after re-ordering.
- **Retired the root `UserManual.md`.** It was explicitly legacy; all references now point at the pipeline.
- **One command, one source of truth, a drift guard.** Added `docs/build_all.py` to regenerate every document,
  a source-of-truth manifest in `CLAUDE.md`, and a CI check (`python docs/build_all.py --check`) that rebuilds
  the deterministic Markdown mirrors and fails if any committed mirror differs from a fresh build — so the
  published docs can never silently fall behind their source again. The published `.docx`/`.pdf` are
  locally-built release artifacts (the `.pdf` needs Microsoft Word) and are not drift-checked.

PR (this change).

### WSPR Transmit — beacon your signal worldwide (Wave 1)

Added a **WSPR Transmit** button (DECODE & KEYER group) — WSPR ("whisper," Weak Signal Propagation Reporter)
beacon transmit, with no external software or modem. The last Wave 1 digital mode.

- **What it sends.** The fixed WSPR message — your plain callsign, 4-character grid, and power in dBm — as a
  162-symbol, four-tone signal about 1 minute 51 seconds long. The worldwide WSPRnet network decodes it and
  maps who heard you, so you can see which bands are open to where even at a fraction of a watt.
- **Even-minute timing.** WSPR must start one second into an even UTC minute. Click Transmit and the app shows
  a countdown, waits for the window, then keys the radio (through the shared AudioTransmitter, so Receive-Only /
  TX-Inhibit and the SWR guard still gate keying) and beacons.
- **Controls.** Callsign, 4-char grid, a power picker (dBm with the watt equivalent), the audio tone (default
  1500 Hz), an even-minute toggle, a live message preview, Transmit / Cancel / Calibrate Drive.
- **Grounded, not guessed.** Every encoding step is taken verbatim from the WSJT-X WSPR encoder — callsign and
  grid/power packing, the K=32 rate-1/2 convolutional code (polynomials 0xF2D05351 / 0xE4613C47), the
  bit-reversal interleave, and the pr3 sync vector. Verified independently against published packing values
  (9H1SIX → 67152074; "JM75" 37 dBm → 1905381) and a full end-to-end reference vector (W8ZLW AA00 3 → its known
  162 symbols). 12 tests; full suite 1072 green; 0 warnings; no new dependencies.
- **Honest limits.** Transmit only for now (to see reports, use wsprnet.org); plain callsigns only; needs an
  accurate PC clock; a real on-air WSPRnet decode is the final confirmation. User Manual chapter 31.

PR #70.

### Feld-Hell Receive — read Feld-Hell off the air (Wave 1)

Added a **Feld-Hell Receive** button (DECODE & KEYER group) — the off-air receive companion to Feld-Hell Transmit.

- **A picture, not a decode.** Feld-Hell is a fuzzy picture mode with no sync and no character decoder — a
  human reads the dot raster by eye. So receive is a streaming per-pixel tone measurement (a single-bin
  Goertzel at the carrier over each 1/245 s slot) with an automatic-gain-control that normalizes each pixel
  to a grey level. The pixels scroll across a strip drawn **twice-tall** (each 14-row column repeated just
  below it), so a full line is always readable whatever the vertical alignment — the same approach fldigi uses.
- **No blind acquisition needed.** Unlike MT63/SSTV there is nothing to lock onto; a tone magnitude is
  phase-independent, so trimming the internal buffer between audio callbacks can never corrupt anything. A
  stream-absolute pixel position keeps the grid continuous across trims.
- **Controls:** Start / Stop / Clear, an editable **Center (Hz)** tone (persisted, reused from the transmit
  side), and a signal-present hint. There is no Save — it is a picture you read; the manual points to a
  screenshot. Receive-only — it never keys the radio.
- **Grounded + verified.** Display timing (245 dots/second, 14 rows per column) is grounded on fldigi's own
  Feld-Hell figures; the receiver is verified by painting the modulator's own output back onto the strip —
  a pixel-fidelity round-trip (≥97%, the right bar for a fuzzy mode), an exact chunked-equals-one-shot
  streaming invariant, recovery after lead-in silence through the AGC, and silence producing no lit pixels.
- CivEngine `FeldHellReceiver`; Services `FeldHellReceiveService`; UI `FeldHellReceiveViewModel` +
  `FeldHellReceiveWindow`. 8 tests; 0-warning build; no new NuGet. User Manual ch.30 (Field/EMCOMM → 31,
  Revision History → 32). PR #69.

### MT63 Receive — decode MT63 off the air (Wave 1)

Added an **MT63 Receive** button (DECODE & KEYER group) — the off-air receive companion to MT63 Transmit.

- **Blind acquisition.** MT63 carries no start-of-message marker, so the receiver finds the signal itself:
  a matched-filter energy search over one symbol period recovers the 64-tone symbol timing, and squaring
  the differential-BPSK (the classic trick that removes the 0/π data phase) measures and corrects the
  carrier offset — capture range about ±SymbolRate/4 (±2.5 Hz at 1000 Hz BW). Then it streams: each whole
  symbol is correlated as it arrives, differentially detected, and fed to the existing `Mt63Decoder`
  (Walsh/interleave), emitting printable text.
- **Match the sender.** As with transmit, you only pick **Bandwidth** (500/1000/2000) and **Interleave**
  (Short/Long) to match the station; a **LOCKED** indicator and a tuning hint show when it is copying.
- **Save** writes the decoded text to `Documents/IcomRigControl/Decoded`.
- **Receive-only** — nothing here keys the radio. New `Mt63Receiver` (CivEngine, stateful streaming
  acquisition + decode) and `Mt63ReceiveService` (Services), plus the receive view/window. The carrier
  phase reference is stream-absolute so trimming the live buffer between symbols can't rotate the
  differential (the subtle bug found and fixed during the chunked-streaming test). Decoding is grounded on
  SP9VRC's MT63 code as carried in fldigi and verified by decoding the app's own signal after lead-in
  silence, in live-sized chunks, and with a deliberate ~2 Hz tuning offset. **Honest limitation:** locks
  once and holds (no steady-state re-tracking yet), one signal at a time, and a real over-the-air receive
  is the final confirmation (hardware session).
- 9 new tests (5 blind-acquire round-trips across 500/1000/2000 BW × 44.1/48k + long interleave; carrier-
  offset measure+correct; chunked streaming; silence rejection; live service). Full suite **1053 green**;
  0-warning build; no new NuGet. User Manual new Chapter 29. _(Wave 1; PR pending.)_

### SSTV Receive — receive and display pictures off the air (Wave 1)

Added an **SSTV Receive** button (DECODE & KEYER group) — the off-air receive companion to SSTV Transmit.

- **No mode picker — it detects the mode for you.** The receiver listens for the VIS tone burst at the
  start of every SSTV transmission, locks to the announced mode (Martin M1, Scottie S1, or Robot 36), and
  paints the picture line by line as it arrives. Click **Start**, tune an SSTV signal in on USB, and watch.
- **Per-line sync.** Each scan line is re-aligned to its own 1200 Hz sync pulse — whose position is read
  from that mode's own timeline, so the line-leading sync (Martin/Robot) and Scottie's mid-line sync are
  handled the same way — so pictures stay straight under normal conditions.
- **Save** writes the received picture as a PNG to `Documents/IcomRigControl/SSTV`.
- **Receive-only** — nothing here keys the radio. New `SstvFreq` (shared tone estimator), `SstvVisDecoder`,
  `SstvReceiver` (CivEngine), `SstvReceiveService` (Services), and the receive view/window. Decoding is
  grounded on the N7CXI Dayton SSTV spec and verified by receiving the app's own test images with the mode
  hidden and lead-in silence. **Honest limitation:** within-line slant from a sound-card speed mismatch is
  not auto-corrected yet, and a real over-the-air receive is the final confirmation (hardware session).
- 10 new tests; full suite **1044 green**; 0-warning build; no new NuGet. User Manual new Chapter 28 (also
  fixed the Table of Contents, which was missing the CW Send Trainer entry). _(Wave 1; PR pending.)_

### CW Send Trainer — practice sending, graded strictly (Wave 1)

Added a **CW Send Trainer** button (DECODE & KEYER group) — the sending companion to the CW Trainer.

- **You key, it grades — strictly.** The trainer gives you a target (and plays its rhythm); you key it back
  and it is decoded by the **same `MorseDecoder` the app uses to copy real CW off the air**. Sloppy keying
  reads as the wrong letters and is shown honestly — the grade is never fudged to pass.
- **Two inputs, straight-key-first (LICW):** an on-screen **KEY** pad / the space bar (keyboard straight
  key), or a real straight key / paddle keyed into a code-practice oscillator or the radio's CW sidetone,
  captured via the sound card. The keyboard path auto-grades after a short pause; the sound-card path grades
  on each pause (the Morserino-32 echo model).
- **Fist quality score:** on an exact match it measures your timing against the Morse standard (dash = 3
  dots, 1/3/7 spacing) and gives a 0–100 score with plain-language advice ("dahs a touch short").
- **Receive-only:** uses the speakers and (optionally) the input device — never keys the radio.
- New: `CivEngine/CwKeyTimer.cs` (straight-key timing → segments), `CivEngine/CwSendGrader.cs` (honest
  decode + timing analysis), `Services/CwSendTrainerService.cs` (sound-card path), the
  `CwSendTrainer{ViewModel,Window}`, and four `AppSettings.CwSendTrainer*` fields. 8 new tests; suite 1034
  green; 0-warning build; no new NuGet. User Manual ch.27.

### CW Trainer — learn Morse by sound, LICW method (Wave 1)

Added a **CW Trainer** button (DECODE & KEYER group) that opens a sound-first Morse **copy** trainer built
on the Long Island CW Club (LICW) method.

- **Learn by sound, never by sight:** it plays characters and you type what you hear — the dots and dashes
  are never shown. Characters are introduced a few at a time in the LICW learning order (Beginners
  Carousels 1–3).
- **Farnsworth timing:** a fast per-character speed with slower spacing, so you learn each letter's rhythm
  while still having thinking time. Character WPM, effective WPM, and tone pitch are all adjustable.
- **Three modes:** Echo (one character at a time), Groups (random character groups), and Words & signals
  (common on-air words, abbreviations, and the prosigns AR/SK/BT/BK, heard as whole sounds).
- **Reveal & check** scores each round position-by-position and marks your mistakes; **Practice my misses**
  drills just the characters you got wrong; a 90% target is suggested before advancing.
- Uses the computer's speakers only — it never touches the radio and never transmits.
- **Grounding (never-guess):** the Farnsworth timing is the ARRL/KE3Z standard, verified against that
  standard's own worked example; the LICW character order is from the club's published curriculum, with one
  obvious source typo corrected to the only ordering consistent with the club's own "all letters covered"
  statement (documented in code and flagged for confirmation).
- A strict **sending** trainer (grading your keying through the app's own CW reader) is the planned
  companion — this release is the copy trainer. Documented in User Manual Chapter 26. 23 new tests
  (1026 total green); 0-warning build; no new dependencies.

### Alerts — operator-defined meter watchers (Wave 0 #4)

Added an **Alerts** button (TOOLS & SETUP group) that opens an **Alerts** window where you set rules that
watch the radio's meters and warn you when a value crosses a limit.

- Each rule watches one meter value — **SWR**, signal (dBm), S-units, power %, ALC, **supply voltage**, or
  current draw — and fires when it rises **at or above** or falls **at or below** your threshold.
- Three ways to be told: **on-screen** (dashboard status line), **phone** (push via ntfy, using the topic
  set in Settings), and **voice** (spoken aloud using the Voice feature). Pick any combination per rule.
- A rule fires **once** when the value first crosses the limit and re-arms when it drops back; a per-rule
  **cooldown** (default 60 s) stops repeat alerts while a value hovers at the threshold.
- Per-row **Enable / Disable** and **Delete**, an **Add starter rules** button (editable High SWR ≥ 2.0 and
  Low supply voltage ≤ 11.0 V), and a live log of alerts fired this session.
- Read-only by design: alert rules only watch and warn — they never key or tune the radio. (That is the
  separate SWR guard's job, which acts on the radio to protect the finals.)
- Completes **Wave 0** of the feature expansion. Documented in User Manual Chapter 25. 20 new tests
  (1003 total green); 0-warning build; no new dependencies.

### Operating profiles — one-click band/mode favorites (Wave 0 #3)

Added a **Profiles** button (TOOLS & SETUP group) that opens an **Operating Profiles** window: named
one-click setups that retune the radio to a saved frequency and mode (and optionally an IF filter).

- Three ways to build the list: **Add profile** from a small form, **Save current radio setup** to
  capture whatever the radio is tuned to right now, and **Add starter FT8 presets** for the standard
  40/20/15/10m FT8 dial frequencies (7.074 / 14.074 / 21.074 / 28.074 MHz USB — grounded on WSJT-X's
  conventional frequency list, not guessed).
- Each row has **Apply** (tunes the live VFO — receive only, never keys) and **Delete**. These are
  app-side favorites, deliberately separate from the radio's own memory channels.
- Forgiving frequency entry: type MHz with a dot (`14.074`) or the full grouped form (`14.074.000`).
- Persisted in settings (load-then-modify). 11 tests (naming, frequency parse/format, description,
  starter presets, and an AppSettings JSON round-trip). **Full suite 983 green; 0-warning build; no
  new NuGet.** User Manual new Chapter 24.

### CAT port sharing helper — com0com + hub4com (Wave 0 #2, part B)

Added a one-click helper that writes the exact commands to share one radio's CAT (CI-V) serial
port among several Windows programs that can **only** talk to a serial port and can't use the Rig
Server — chiefly **Ham Radio Deluxe's** Rig Control, DM780, and Satellite. Open it from the
Companion Programs window with **Advanced: CAT port sharing (com0com)…**.

- **What it does:** you pick the radio's real COM port, its baud, and one virtual COM port per
  program; it generates two ready-to-run `.bat` scripts — an **install** script (run once, as
  Administrator, to create the com0com virtual port pairs) and a **startup** script (runs hub4com,
  the splitter, at every boot). It never installs the driver or runs anything itself.
- **Grounded, not guessed:** every `setupc` and `hub4com` command form was taken verbatim from two
  authoritative sources — the official com0com/hub4com ReadMe and a verified KN3U walkthrough — so
  the generated commands match the real tools (`install <n> PortName=COM# -`; `hub4com --baud=…
  --octs=off --no-default-fc-route=All:All --bi-route=0:1,2 \\.\COM5 \\.\CNCB0 \\.\CNCB1`).
- **Cross-platform:** com0com/hub4com are Windows-only, so on macOS/Linux the window shows the right
  answer instead — use the Rig Server, or `socat` for serial-only programs.
- `Com0comSetupcPath` / `Com0comHub4comPath` / `Com0comRealPort` / `Com0comBaud` persisted
  (load-then-modify). 15 new tests (command forms, endpoint-index scaling, both scripts, the
  cross-platform note). **Full suite 966 green; 0-warning build; no new NuGet.** User Manual §14.10.
- Honest limitation: com0com needs a kernel driver you install, and the commands are byte-correct
  per the two sources but not yet end-to-end hardware-verified. This completes Wave 0 #2.

### Station Programs hub — launch your other apps (Wave 0 #2)

Grew the **Companion Programs** window (REMOTE group) from three programs to seven, so it can
launch your whole station from one place and tell you how each one shares the radio.

- **Added:** APRS-Command, ActivationPlanner, fldigi, and Pat (Winlink), alongside the existing
  WSJT-X / N1MM+ / HRD. Executable names for your own apps are grounded in their real projects
  (`Aprs.Desktop.exe`, `ActivationPlanner.UI.exe`, both net10.0), not guessed; detection still
  falls back to a Browse/paste override.
- **Per-program coexistence guidance (honest, not over-claimed):** APRS-Command → TX-Inhibit +
  a CI-V splitter (it owns VHF/UHF APRS; IcomRigControl stays HF); ActivationPlanner → no radio
  control, just runs alongside; fldigi → its own CAT (can't use a network rigctld), so give it
  its own CI-V path; Pat → can use the Rig Server directly (add a Hamlib rig at the rig address,
  network=true). WSJT-X auto-config is unchanged.
- `AprsCommandPath` / `ActivationPlannerPath` / `FldigiPath` / `PatPath` persisted
  (load-then-modify). 9 new tests (display/process/candidate coverage + grounded exe names).
  **Full suite 953 green; 0-warning build; no new NuGet.**
- Note: FieldCommand-IMS (a Python/Linux web server) and Direwolf (a dependency APRS-Command
  launches itself) are deliberately not exe-launch rows. The one-click **com0com + hub4com**
  setup helper is the next PR.
- Docs: User Manual §14.5 expanded with a per-program table.

### Backup & Restore (Wave 0 #1 of the feature expansion)

First feature of the ~29-feature expansion the user approved (build all, continuously, one PR
each). A new **Backup & Restore** button in the TOOLS & SETUP group saves the whole
IcomRigControl data folder into one standard ZIP and restores it later — the operator's
backup-of-record discipline applied to the program itself.

- **`BackupService` (Services, Layer 3):** pure filesystem, no radio layers, fully unit-testable
  by pointing it at a temp root. Categories (`[Flags] BackupCategory`): Settings, Logs,
  ReferenceData, Decoded, Audio. `CreateBackup` writes a ZIP (atomically via a temp file +
  move) with a small JSON manifest; `RestoreBackup` extracts selected categories with a
  **safe-merge default** (keep existing files unless Overwrite is on) and a **zip-slip guard**
  (entries that resolve outside the data root are refused); `InspectBackup` reads a backup's
  contents without extracting. Never throws — per-file problems are warnings, not failures.
- **UI:** `BackupRestoreViewModel` + `BackupRestoreWindow` — include-toggles (ToggleButtons with
  the full three-selector style set), an Overwrite toggle, Create/Restore buttons (file pickers
  in the code-behind, work runs off the UI thread), and a status line. Audio is off by default
  (large); a credential-privacy warning is shown because a Settings backup can contain saved
  passwords.
- 11 new tests (round-trip, category filtering, merge vs. overwrite, invalid/missing file,
  path-traversal rejection, inspect). **Full suite 944 green; 0-warning build; no new NuGet.**
- Docs: User Manual Chapter 23; Field/EMCOMM → 24, Revision History → 25.

### Flaky CI test hardening (no more false "Build and Test" failures)

The CI "Build and Test" check had begun failing intermittently on unrelated (even docs-only)
PRs — always one of a small set of timing/networking tests, never a real regression.

- **Root cause:** xUnit runs test collections in parallel, so while a test that waits on a
  real TCP/UDP socket or a background reader loop was waiting, the other ~900 tests saturated
  the CI runner's CPU and starved the timing-sensitive work. It then "randomly" timed out
  (e.g. `TcpCivTransportTests.RadioDataReceived…` even at a 30-second timeout) or dropped an
  injected reply (`TransceiverMemoryTests.ReadMemoryChannel…`).
- **Fix #1 — serialize the I/O/timing tests.** A single non-parallel xUnit collection,
  `SerialIo` (`SerialIoCollection.cs`), now groups every real-socket / background-reader /
  wall-clock-timing test class (19 classes). They run sequentially and not concurrently with
  the parallel unit-test pool, so the timing work gets the machine to itself. Same technique
  as the existing `DxccGlobal` collection.
- **Fix #2 — remove the one genuine race.** The memory-read test injected its simulated radio
  replies after a fixed `Task.Delay` guess that the read had reached its await. It now polls
  until the read's request frame is actually written, then injects — race-free regardless of
  load.
- Verified 933 green across three consecutive local full-suite runs. No production code
  changed; this is test-infrastructure only.

### Digital Modes Operating Guide — SSTV and RTTY contesting folded in

The standalone **Digital Modes Operating Guide** (the project's fourth core document) was
brought up to the complete, final mode set now that SSTV and the RTTY contesting aids have
shipped. It had been written just before those two landed, so it covered everything *except*
them.

- **New chapter 8 — SSTV.** A full house-depth chapter on sending a picture: what SSTV is and
  sounds like, when to use it, the three modes (Martin M1, Scottie S1, Robot 36) tabulated,
  opening the **SSTV Transmit** window, choosing a mode and an image, setting drive, sending,
  a controls reference, a worked on-air example on 14.230 MHz, honest limitations, and a
  troubleshooting table. The old FT8 chapter is now chapter 9; Troubleshooting and Glossary
  followed to 10 and 11.
- **RTTY chapter — contesting aids.** A new "Contest aids that pair with RTTY" section covering
  the QSO Logger's Contest Mode: the live dupe / new-multiplier banner, super-check-partial
  suggestions, the F1–F8 function-key macros (whose output pastes into the RTTY transmit box),
  and MASTER.SCP import/download.
- Intro mode map, the cross-mode Troubleshooting & FAQ, and the Glossary all updated for SSTV
  and the contest terms (dupe, multiplier, super-check-partial, MASTER.SCP, VIS, RGB). Cover,
  headers, README, and the screenshot-placeholder list updated to list SSTV.
- Every instruction is grounded in the real app UI (`SstvTransmitViewModel`/`SstvTransmitWindow`
  and the QSO Logger contest controls), not guessed labels. Rebuilt to `.docx`/`.pdf` in
  `docs/published/`.

### SSTV image transmit

Send a still picture over the air as **Slow-Scan Television (SSTV)** audio — no external software,
no hardware. A new **SSTV Transmit** button in the DECODE & KEYER group opens a window that fits a
picture to the chosen mode and sends it.

- Three modes, the common HF set: **Martin M1** (320×256, ~114 s), **Scottie S1** (320×256, ~110 s),
  and **Robot 36** (320×240, ~36 s). Mode choice is persisted; receiving software reads the VIS code
  at the start and switches itself automatically.
- Pick any PNG/JPG/BMP/GIF; it is scaled to fit and letterboxed on black (no distortion), and the
  preview shows **exactly** what will be transmitted.
- Transmit goes through the shared `AudioTransmitter`, so TX-Inhibit and the SWR guard still gate
  keying, and the saved auto-drive/ALC gain is applied.
- **Grounded, not guessed:** all timing, VIS codes, and the 1500–2300 Hz brightness mapping come
  verbatim from the N7CXI "Proposal for SSTV Mode Specifications" (Dayton 2000). An independent
  check asserts each mode's rendered body duration against the spec's own published transmission
  times (Martin 114.3 s, Scottie 109.6 s, Robot 36 36.0 s), and a modulate→demodulate round-trip
  proves the color mapping and left-to-right scan order.
- CivEngine DSP: `SstvColor`, `SstvImage`, `SstvMode`, `SstvModulator` (continuous-phase),
  `SstvDemodulator` (known-timing, 3-point linear-prediction frequency estimator). UI:
  `SstvImageLoader` (Avalonia decode + fit + BGRA→RGB), `SstvTransmitViewModel`,
  `SstvTransmitWindow`. 20 tests; suite 933 green; 0-warning build; no new NuGet.
- **Receive is a later phase** (needs a scrolling image display + off-air sync); this ships transmit.
- User Manual ch.22.

### NCDXF beacon propagation map

The "table now, map later" follow-up to the NCDXF Beacon Monitor: a **🗺 World map** button in
the Beacons window opens a new **NCDXF Beacon Propagation Map** that shows the same session signal
survey as a picture instead of a table.

- The 18 International Beacon Project stations are drawn at their real locations on a flat world
  map (reusing the satellite map's coastline + equirectangular projection — now factored into a
  shared `WorldMapProjection` so there is one coastline parser, not two).
- Each beacon's dot is colored by the best signal heard from it this session (green strong / amber
  fair / red weak / gray not-heard yet — the same traffic-light as the table). The beacon
  transmitting right now on the tuned band gets a bright white ring and its callsign, and the ring
  roves around the map every 10 seconds as the schedule steps. Your own station is a red diamond.
- Beacon coordinates are **grounded, not guessed**: each station carries its published Maidenhead
  grid locator (from the IBP station list), and a new pure `MaidenheadLocator` converts the grid to
  latitude/longitude — verified against the Wikipedia worked example (Munich 48°08′N 11°36′E ⇒
  JN58td decodes back to ≈48.146°N, 11.625°E).
- Read-only: the map draws, it never tunes or keys. Works fully offline. The window carries the
  same plain-language explanation in a "What this map shows" panel, and the User Manual chapter
  explains it in full (§18.6).

15 new tests (Maidenhead decode incl. the Munich anchor, 4-char square center, bad-input null;
all 18 beacons decode to sane in-hemisphere coordinates). Full suite 913 green, 0 warnings, no new
NuGet. User Manual ch.18 (new §18.6, limitations/troubleshooting renumbered).

### RTTY/CW contest operating ergonomics

The QSO Logger's Contest Mode now helps you run faster and cleaner — live feedback as you
type, callsign completion, and programmable exchange macros. The DSP for RTTY/CW already
existed; this adds the operating aids on top. All grounded and testable.

- **Live dupe / new-multiplier banner** — as you type a callsign (and the received exchange),
  a colored line shows where you stand *before* logging: red "DUPE — already worked on 20M",
  gold "★ NEW — new multiplier!", or green "✓ new station". The multiplier test reuses the
  exact scoring logic that tallies the finished log (new public `ContestScoreCalculator.
  ScopedMultiplierKeys` / `WouldBeNewMultiplier`), so the prediction and the score always agree.
- **Super-Check-Partial (SCP)** — a row of full-callsign suggestions that contain what you've
  typed, drawn from your own log plus an optional **MASTER.SCP** master list. Click one to fill
  the callsign box. New pure `SuperCheckPartial` matcher (exact → begins-with → contains, shorter
  first) and `MasterScpStore` (import/cache/best-effort-download, same honest posture as the
  cty.dat loader; download-by-hand fallback to supercheckpartial.com).
- **Function-key macros (F1-F8)** — eight editable canned messages with placeholders
  ([MYCALL] [CALL] [RST] [SERIAL] [NR] [EXCH] [NAME]) expanded live by the new pure
  `ContestMacroExpander`; click a key to expand against the current contact and copy to the
  clipboard, then paste into the RTTY transmit box to send. A misspelled placeholder is left
  visible rather than silently blanked. Macros persist in settings (load-then-modify).
- Added a **Callsign** field to Settings → My Station (feeds `[MYCALL]`).
- Storage is unchanged: every contest contact still writes through to the standard ADIF session
  log in `Documents\IcomRigControl\Logs\` — these are operating aids, not a new data store.

17 new tests (macro expansion incl. serial padding / unknown-placeholder / empty context; SCP
ranking + dedup + max; MASTER.SCP parse/import round-trip; new-multiplier matches the scorer).
Full suite 898 green, 0 warnings, no new NuGet. User Manual §7.3; Settings gains the callsign box.

### Satellite world ground-track map (follow-on PR)

A **World map** button at the top of the Satellite window opens a flat world map for the
selected satellite, so you can see where it is over the earth — not just where it is in your
sky. It is a deliberate, one-off exception to the project's no-in-app-map stance (the user chose
"sky plot now, world map next").

- **World map window** — an equirectangular world map that draws, live (updating every second):
  the **sub-satellite point** (green dot — the spot on the ground directly beneath the satellite),
  the current **footprint** (green circle — the area that can hear/work the bird right now), the
  **ground track** over one full orbit (yellow line, broken cleanly where it crosses the map edge),
  and **your own location** (red diamond). A readout underneath gives the sub-point latitude/
  longitude, altitude, and footprint radius.
- **Coastlines are built in** — a compact public-domain world outline (Natural Earth 110 m,
  grounded, not hand-drawn) is embedded in the app, so the map works with no internet.
- **Receive-only** — the map only draws; it never tunes or keys the radio.
- New sub-satellite-point and footprint math in `SatelliteObserver` (ECI→geodetic + GMST for the
  sub-point longitude; footprint half-angle `acos(Re/(Re+alt))`), a `GroundTrack`/`SubPointAt`
  helper on `SatelliteTracker`, the custom-drawn `WorldMapControl` (same in-place-collection
  repaint fix as the sky plot), and `WorldMapViewModel`/`WorldMapWindow`.
- **5 new tests** — the sub-point math is cross-checked independently (an observer standing at the
  sub-point must see the satellite within 1.5° of straight up), plus footprint bounds/monotonicity,
  ground-track sampling, and LEO period. Full suite **881 green**.
- Honest limitation: the map math is verified against known coordinates, but a live visual pass of
  the window in the running app is still pending (the dev-run window couldn't be resolved this
  session), and an on-air pass on the real IC-705 is still pending.

### Satellite tracking — catalog, window, and Doppler auto-tune (PR 2 of 2)

The user-facing half of satellite tracking, built on the orbital core from PR 1. A new
**Satellites** button in the DX & PROPAGATION toolbar group opens a window that tracks amateur
low-earth-orbit satellites for your location and can keep the receiver tuned through a pass.

- **Curated satellite catalog** (`SatelliteCatalog`) — the amateur birds an IC-705 (2 m / 70 cm)
  can actually work, with uplink/downlink frequencies, mode, and CTCSS tone built in: FM voice
  (SO-50, AO-91, ISS FM, PO-101, AO-123, TEVEL-2), inverting linear SSB/CW (RS-44, FO-29, AO-7,
  AO-73, JO-97, TO-108), and ISS APRS. Frequencies **grounded on AMSAT's live pages** (never-
  guess). Each entry matches its orbit data by name tokens taken from the **real Celestrak name
  lines** — which caught a genuine bug: the token "AO-7" is a substring of "AO-73", so AO-7 was
  shadowing AO-73; fixed by matching AO-7 on "OSCAR 7"/"(AO-7)" and covered by a test.
- **TLE source** (`TleStore`) — downloads the current amateur element set from Celestrak and
  caches it, with a by-hand **Import** fallback for field use (same honest posture as the
  cty.dat country-file loader). Never throws; parses both named and bare two-line forms.
- **Tracker** (`SatelliteTracker`) — pure, tested: ties catalog + elements + your location into a
  live sky position and the **Doppler-corrected downlink and uplink frequencies** for any instant.
- **Satellite window** — a circular **sky plot** (overhead radar: current position + next-pass
  arc), a live Az/El/range and Doppler readout, a 24-hour **next-passes** table (start, max
  elevation, direction, length), and a **Doppler auto-tune** toggle that keeps the receiver on
  the moving downlink through a pass. **Receive-only by design** — it never keys the transmitter;
  the uplink is shown for manual tuning, so TX-Inhibit and the SWR guard are never in question.
- A review of the sky-plot control caught a real repaint bug before it shipped: the bound point
  collections are mutated in place each tick, so `AffectsRender` alone never fires — the control
  now also listens for collection changes and calls `InvalidateVisual()` (the CLAUDE.md custom-
  control rule).
- Your location comes from the APRS latitude/longitude in Settings; the last-selected satellite
  is remembered (`SatelliteLastSelected`).
- **22 new tests** (catalog + name matching incl. the AO-7/AO-73 collision, TLE parse/import,
  tracker Doppler sign relationships). Full suite **876 green**, 0-warning build, **no new
  packages**. User Manual chapter 21 added.
- **Honest limitations** documented: no antenna-rotator control yet (planned follow-on on this
  same orbital core), receive-only auto-tune, LEO-only, elements must be kept fresh, and not yet
  confirmed against a live on-air pass. A **world ground-track map** is the next planned PR.

### Satellite tracking — orbital core (PR 1 of 2)

Groundwork for working amateur satellites with the IC-705: predicting passes and
auto-correcting Doppler. This PR is the **orbital engine only** — pure, tested math with no
user-visible window yet (that lands in PR 2 with the catalog and the Satellite window).

- **Hand-rolled SGP4** (your call over adding an orbital-mechanics NuGet package), ported
  faithfully from the standard Vallado / python-sgp4 reference, **near-earth path**. All in
  `IcomRigControl.Services/Satellites/`:
  - `Tle` — parses a NORAD two-line element set (the standard way satellite orbits are
    published), including the quirky implied-decimal drag field and the epoch → Julian date
    conversion. Flags a **deep-space** orbit (period ≥ 225 min).
  - `Sgp4Propagator` — given a TLE and minutes-since-epoch, returns the satellite's position
    and velocity in space. Deep-space orbits are **rejected with a clear error** rather than
    propagated with wrong numbers — essentially every workable amateur satellite is low-earth-
    orbit, so this covers them all honestly.
  - `SatelliteObserver` — turns that space position into **what you point at**: azimuth,
    elevation, range, and range-rate from your grid, plus the **Doppler** tuning math (which
    frequency to listen on and transmit on as the bird approaches and recedes).
  - `PassPredictor` — finds upcoming **passes**: when the satellite rises (AOS), its highest
    point, and when it sets (LOS), each with the compass bearing.
- **Verified against the OFFICIAL SGP4 test vectors** (never-guess rule): the propagator is
  checked against the published Vallado reference output for three satellites — matching
  position to **under a meter** and velocity to a hair — not just "looks self-consistent."
- **17 new satellite tests** (9 official vectors + TLE parsing + deep-space rejection +
  zenith/horizon geometry + Doppler + pass-predictor sanity). Full suite **854 green**,
  0-warning build, **no new packages**.
- **Rotator groundwork**: you asked how hard automatic az/el antenna tracking of a LEO
  satellite would be — this same core computes the pointing angles a motorized rotator needs,
  so that future feature now has its foundation. Captured in the backlog.

PR 2 (next): a curated amateur-satellite list (names + up/down frequencies), a Celestrak TLE
download with a manual-import fallback, the Satellite window (next passes, live sky position,
countdown), and the Doppler auto-tune tie-in.

### D-PRS position transmit (beacon your own position) for the IC-705

The IC-705 **GPS / D-PRS** window now also sets up the radio to beacon your own position over
D-STAR. New **Transmit — D-PRS beacon setup** section:

- **GPS source** (command `1A 05 0281`) — Off / Internal GPS / Manual position.
- **GPS TX Mode** (`1A 05 0287`) — Off / D-PRS / NMEA. Enabling a non-Off mode lets the radio
  beacon on its own schedule, so it is **refused while TX-Inhibit is on** (the picker snaps back
  to Off and says why) — Receive-Only genuinely means it.
- **D-PRS identity** — symbol (`1A 05 0291` + select `0290`), SSID (`0295`), comment
  (`1A 05 0297` + select `0296`); persisted in AppSettings and restored next session.
- **Manual position** (`1A 05 0286`) — type a lat/lon (or **Use my GPS fix** to copy the last
  read fix), for a fixed station or no-sky-view use.
- **Grounded, not guessed**: every item number and value code comes from the IC-705 CI-V
  Reference GPS Set table (pp. 18-21). The position **encoder** is the exact inverse of the
  receive decoder — round-trip tested, and the lat/lon byte output matches the same verified
  vectors (N 40°26.767′ → `40 26 76 70 01`; W 087°39.000′ → `00 87 39 00 00 00`).
- **Layers**: `DPrsPositionCodec.Encode{Latitude,Longitude,AltitudeMeters,ManualPosition}`;
  `CivFrameBuilder` `SetGpsSelect`/`SetGpsTxMode`/`SetManualPosition`/`SetDPrsSymbolNo1`/
  `SelectDPrsSymbol`/`SetDPrsSsid`/`SetDPrsCommentNo1`/`SelectDPrsComment`; `Transceiver`
  `SetGpsSelectAsync`/`SetGpsTxModeAsync` (bool, TX-Inhibit-gated)/`SetManualPositionAsync`/
  `SetDPrsSymbolAsync`/`SetDPrsSsidAsync`/`SetDPrsCommentAsync`; `GpsDPrsViewModel` +
  `GpsDPrsWindow` transmit section; AppSettings `DPrsSymbol`/`DPrsSsid`/`DPrsComment`.
- 12 new tests (encode round-trips incl. S/E and sub-1° longitude, vector match, builder frames,
  and the TX-Inhibit gate on GPS TX Mode). Full suite 837 green; 0-warning build; no new NuGet.
- **Honest limitation**: the transmit frames are byte-correct per the reference but not yet
  confirmed against a real IC-705 (hardware session). The radio runs its own beacon timer — there
  is no "send one beacon now" button.

Docs: User Manual ch.20 (new §20.6); CLAUDE.md; memory. PR: `claude/ic705-dprs-tx`.

### GPS and D-PRS (receive) for the IC-705

The IC-705 now has a **GPS / D-PRS** window (dashboard DECODE & KEYER group, shown only when the
selected radio is an IC-705). It completes the GPS/D-PRS half of the D-STAR scope reversal. It is
**receive-only** — nothing here keys the radio.

- **Own GPS fix** — a **Read my GPS** button reads the radio's own position (command `23 00`):
  latitude/longitude in plain form, plus altitude, course, speed, and UTC time, with a
  **Show on map** link to OpenStreetMap at those coordinates.
- **Received D-PRS stations** — a live list (one row per call sign, updated in place) of stations
  heard sending D-PRS positions over D-STAR (command `20 03`, Position/Object/Item records). Each
  has an **aprs.fi** link (the map substitute, exactly like the HF APRS window). An **Auto RX**
  toggle lets the radio push positions automatically; **Read last** polls once.
- **Grounded, not guessed**: the packed-BCD position layouts were extracted nibble-by-nibble from
  the official IC-705 CI-V Reference ("Manually entered position data" / "MY position data" /
  "GPS/D-PRS data," pp. 23-25) — latitude 5-byte `dd°mm.mmm` (sign nibble S=0/N=1), longitude
  6-byte `ddd°mm.mmm` (W=0/E=1), altitude 4-byte 0.1 m (sign +=0/-=1), course/speed/date BCD. The
  decoding was independently verified by round-tripping known coordinates (N 40°26.767′, W
  087°39.000′) as the required second check.
- **Layers**: `DPrsPositionCodec` (CivEngine, pure/defensive — missing "FF" fields → null, never
  throws); `CivFrameBuilder.ReadMyPosition`/`ReadDvRxPosition`; `Transceiver` `MyPosition`/
  `DPrsStation` state + `MyPositionReceived`/`DPrsStationReceived` events, parsed in `ApplyFrame`
  (the parser leaves `20`/`23` as no-subcommand, so the sub bytes live in `Data`); UI
  `GpsDPrsViewModel` + `GpsDPrsWindow`.
- 15 tests (codec decode of lat/lon/alt/course/speed/date + FF-handling, builder frames, and
  end-to-end `23 00` / `20 03` dispatch through the Transceiver). Full suite green; 0-warning build;
  no new NuGet.
- **Honest limitation**: the position math is byte-correct per the reference and verified against
  known coordinates, but not yet confirmed end-to-end against a real IC-705's GPS output (hardware
  session). D-PRS position **transmit** (beaconing own position over DV) is the next step.

Docs: User Manual ch.20; CLAUDE.md IC-705 feature entry. PR: `claude/ic705-gps-dprs`.

---

## 2026-12-04

### D-STAR (DV) support for the IC-705 — call-sign routing, message, RX decode

The IC-705 now has a **D-STAR** window (dashboard DECODE & KEYER group, shown only when the
selected radio is an IC-705). This **reverses** the earlier "D-STAR deliberately left out"
scope note — the user asked for it, and it's testable because the user owns a real IC-705.

- **Grounded, not guessed**: every CI-V byte was extracted from the official IC-705 CI-V
  Reference ("Command formats," pp. 22-25), not assumed — DV MY call = `1F 00`, TX call signs
  UR/R1/R2 = `1F 01`, TX message = `1F 02`, RX call-sign data = `20 00`, RX message = `20 01`,
  auto-RX output = `20 00 00`.
- **New `DStarCodec`** (CivEngine, pure): ASCII encode/decode for the fixed-width call-sign
  (8), note (4), and message (20) fields — upper-cased, invalid characters dropped,
  space-padded; `0xFF` "not received" fill treated as blank.
- **New `DStarRxDecoder`** (CivEngine, pure): decodes received DV call signs
  (caller/note/called/RPT1/RPT2) and the received message from the radio's `20 00` / `20 01`
  blocks; defensive (short/garbled → "no data", never throws).
- **`CivFrameBuilder`**: `SetDvMyCall`, `SetDvTxCalls`, `SetDvTxMessage`, `ReadDvRxCall`,
  `ReadDvRxMessage`, `SetAutoDvRxCall`. **`Transceiver`**: the matching async methods, cached
  DV state, and `DvRxCallReceived` / `DvRxMessageReceived` events (parsed from incoming `20`
  frames in `ApplyFrame`).
- **D-STAR window** (`DStarViewModel` + `DStarWindow`): switch to DV mode; set MY call + note,
  UR/RPT1/RPT2 (with a one-click **Simplex CQ** that sets UR=CQCQCQ), and the TX message; a
  live **Received** panel (caller / called / repeaters / message) with **Read last RX** and an
  **Auto RX** toggle. DV routing persists in `AppSettings` (load-then-modify).
- Tests: +16 (codec round-trips, exact builder frames, RX decode incl. all-0xFF "no data" and
  short-block safety). Suite **810 green**; 0-warning build. No new NuGet.
- **Honest limitation** (shown in the window + manual): the TX frames are byte-correct per the
  reference but are **pending confirmation on real IC-705 hardware**. GPS / D-PRS is the next PR.

### NCDXF beacon monitor (propagation by region)

A new **Beacons** window (top toolbar, DX & PROPAGATION group) that follows the
**NCDXF / IARU International Beacon Project** — 18 beacons worldwide sharing five frequencies
on a strict, atomic-clock-synced 3-minute cycle. Because the timing is fixed, you always know
*which* beacon is on *which* band right now, so hearing it tells you the path is open.

- **New `NcdxfBeacons`** (Services, pure, 10 tests): the 18 beacons (4U1UN … YV5B) and five
  frequencies (14.100 / 18.110 / 21.150 / 24.930 / 28.200 MHz), with the slot math — which
  beacon is transmitting on a given band at any UTC instant, seconds left in the slot, and the
  next transmission time. Grounded against ncdxf.org and verified against three real published
  schedule cells (YV5B 00:00 on 18.110, OA4B 00:00 on 21.150, VR2B 01:20 on 14.100).
- **Live schedule display**: the window always shows which beacon is up on the tuned band (or
  20m as a reference) with a countdown to the next 10-second slot, and highlights that beacon's
  row in gold.
- **One-click band tuning**: tap **20m / 17m / 15m / 12m / 10m** and the radio tunes to that
  beacon frequency in CW.
- **Signal tally by region, color-coded**: while tuned, each beacon's best signal this session
  is recorded from the S-meter and shown green (strong) / amber (fair) / red (weak) / gray
  (none) — so the 18-row table reads as a propagation snapshot by part of the world. (A visual
  world **map** of the same data is a planned follow-up — see CLAUDE.md backlog.)
- Consumes only the Transceiver (tuning honors the usual state); the 1-second clock stops when
  the window closes. Suite **794 green**; 0-warning build.

### Voice announcements (hands-free / accessibility)

The app can now **speak** — frequency and mode, an on-demand status read, and the important
alerts — through the platform's built-in text-to-speech. A master **Voice** toggle and an
**🔊 Announce** button sit by the dashboard clock; off by default.

- **New `SpeechPhrases`** (Services): pure, unit-tested phrasing — frequency in megahertz,
  modes expanded ("USB" → "upper sideband"), S-meter ("S 9 plus 13"), callsigns spelled out,
  and the FCC-ID / SWR-trip / new-DXCC alert lines.
- **New `ISpeechService` + `SpeechServiceFactory`**: platform TTS the same way as the audio
  factory — Windows SAPI via PowerShell (no new NuGet), macOS `say`, Linux/Pi `espeak`. Text is
  written to the child process's stdin, never the command line, so there's no injection/quoting
  risk. Never throws; a missing engine just means nothing is spoken.
- **New `VoiceAnnouncer`**: speaks freq+mode after tuning settles (debounced ~0.7 s), a full
  status read on demand, and the ID-due / SWR-trip alerts. Consumes only the Transceiver; every
  path is guarded so TTS can't throw back into event dispatch; utterances are serialized.
- **Wiring**: dashboard **Voice** toggle (persisted `VoiceEnabled`, load-then-modify) + **Announce**
  button; the FCC-ID reminder and SWR-trip now also speak when voice is on. **Settings** gains
  three choices of what to speak (frequency/mode, ID reminder, alerts) with a note that Linux/Pi
  needs `espeak`.
- Tests: +20 (phrasing cases + factory type + empty-text no-op). Suite **784 green**; 0-warning build.

### Logbook Analytics dashboard

A new **Analytics** window (top toolbar, LOGGING group) that turns your QSO log into a
picture: totals, breakdowns, and trends over time — pure computation over this app's own log
(the backup of record), no hardware needed.

- **New `LogAnalytics`** (Services) computes, from a set of QSOs: total QSOs, unique callsigns,
  DXCC entities, US states, grid squares, the date range; QSOs per band and per mode (ranked);
  QSOs per year (gap years filled with zero); a 24-slot active-hours histogram (UTC); cumulative
  DXCC-entity growth by year; and the top entities. Pure tally — fully unit-tested (7 new tests).
  Entities use the shared `DxccResolver`, so a loaded cty.dat makes these figures exact too.
- **New `LogAnalyticsViewModel` + `LogAnalyticsWindow`**: stat tiles plus simple bar charts drawn
  with plain Avalonia primitives (ItemsControl + UniformGrid; bar pixel-lengths precomputed in the
  view-model) — no chart library, no new dependency. Horizontal bars for year/band/mode/growth/top
  entities; a 24-column vertical histogram for active hours; a Refresh button; and a "busiest hour"
  line shown in both UTC and local time.
- Suite **764 green**; 0-warning build.

### Full, exact DXCC via cty.dat country-file import

DXCC entity resolution (Awards, DX Cluster "new one!" alerts, contest scoring) can now use
the full AD1C **cty.dat** country file — all ~340 entities with exact-callsign and prefix
overrides — instead of only the built-in curated ~150-entity table. The built-in table stays
as the always-available fallback.

- **New `CtyDatabase`** (CivEngine-free, in Services): parses cty.dat. Format grounded against
  fldigi's `src/misc/dxcc.cxx` parser and a real WSJT-X cty.dat (not assumed — per the
  never-guess rule): records split on `;`; eight colon-terminated header fields; comma-separated
  alias list; the `(n)` CQ / `[n]` ITU / `<lat/lon>` / `{aa}` / `~n~` override markers stripped to
  recover the bare prefix; `=CALL` exact callsigns. Lookup matches an exact callsign first, then
  the longest prefix. Never throws — a bad record is skipped and reported as a warning.
- **New `CtyService`**: Import a cty.dat you supply (cached under `Documents/IcomRigControl/cty.dat`
  so it reloads on startup), or a best-effort **Download latest** from country-files.com / N1MM
  with a clear fall-back to manual download if the host refuses automated requests.
- **`DxccResolver`** gains an optional loaded country file it consults first (exact, then longest
  prefix), falling back to the curated table — so every existing consumer upgrades with no change.
- **Startup**: a previously imported cty.dat reloads automatically.
- **UI**: a "DXCC country file (cty.dat)" section in the Awards window — current status, an
  **Import cty.dat…** file picker, and **Download latest**.
- **Settings**: `CtyDatPath` (load-then-modify).
- Tests: +27 (parser markers/exact/prefix/malformed-record; resolver priority + curated fallback;
  service import/cache/download success + graceful failure). Suite **757 green**; 0-warning build.
  DXCC tests serialized in a non-parallel collection since the loaded country file is process-wide.

### Radio model name shown at the top of the main window

The main window's VFO head now shows a colored badge with the **radio model the program is set
up for** — `IC-7300`, `IC-7300MK2`, or `IC-705` — just above the frequency readout, so the
operator can see at a glance they're running the program for the correct radio.

- **New `MainWindowViewModel.RadioModelName`**, set at startup from the model chosen in Settings
  via `BandPlan.DisplayName(radioModel)` (the same source as the bands header and frequency
  coverage). Like those, it's set once at construction — changing the model in Settings takes
  effect on the next restart.
- **UI:** an accent-colored badge bound to `RadioModelName` at the top of the VFO head in
  `MainWindow.axaml`, with a tooltip noting it's set in Settings and applies on restart.
- Docs: User Manual §2.3 (renamed "Radio Model Badge, Frequency Display, and Mode").
- Suite: 730 tests green; 0-warning build (compiled bindings validate the new binding).

### Auto-drive / ALC calibration — the Calibrate Drive UI (part 2 of 2)

The user-facing half: a one-click **Calibrate Drive (ALC)** that auto-sets the transmit audio
drive for the in-app digital modes so the radio's ALC reads clean (barely flickering).

- **New Auto-Drive / ALC Calibration window** (`AutoDriveViewModel` + `AutoDriveWindow`): a
  clear "this keys your transmitter — use a dummy load" warning, a **Start calibration** button
  that runs the part-1 search loop (keys a test tone, reads ALC, lowers drive until clean) with
  live per-step status, **Cancel**, and **Reset to 100%** (undo). On success it saves the drive
  gain to `AppSettings.TxDriveGain` (load-then-modify) and shows the result; it refuses when
  TX-inhibit is on. Reports Converged / FloorReached (lower the radio's USB MOD level) /
  Inhibited / Aborted.
- **Entry points (both, per the plan):** a **Calibrate Drive (ALC)…** button in the control
  panel's Transmit section AND in each digital-mode window — RTTY, PSK31, MT63, Feld-Hell.
- **The calibrated drive actually applies:** each digital-mode transmit now sets
  `AudioTransmitter.Gain = TxDriveGain` just before sending, so the saved level takes effect
  live across RTTY/PSK/MT63/Feld-Hell (CW uses the radio's own CI-V keyer, so it has no audio
  drive to calibrate).
- Honesty gate carried through to the window and User Manual §2.9.1: byte-correct per the IC-705
  reference, but the target ALC + tone params aren't yet fine-tuned on real hardware (the loop
  only needs "barely moving vs. climbing", so it still does the right thing).
- Full suite 730 green; no new NuGet deps. Docs: User Manual §2.9 + new §2.9.1, this entry,
  CLAUDE.md roadmap entry marked part-2 done.

### Auto-drive / ALC calibration — the closed-loop engine (part 1 of 2)

Groundwork for **auto-calibrating the transmit drive** for the in-app digital modes so the
radio's measured **ALC** sits at the digital target (near zero / just flickering — more than
that means the audio is overdriving the transmitter and splattering). This part is the
engine + plumbing, with **no user-visible change yet**; the buttons follow in part 2.

- **Honest framing (standing never-guess note):** ALC is a **read-only meter** (CI-V 15 13).
  You don't "set the ALC" — you tune **drive** until ALC reads clean. The drive knob is our own
  generated **TX-audio amplitude**, so this needs no radio-menu write.
- **The drive knob:** `AudioTransmitter` gained a `Gain` (0–1) that scales the generated audio
  before it's played, so every in-app digital mode (RTTY/PSK/MT63/Feld-Hell) shares one
  calibrated drive level. Gain 1.0 passes the audio through unchanged (the pre-calibration
  path is byte-for-byte untouched). Persisted as `AppSettings.TxDriveGain` (default 1.0).
- **The calibrator:** `AutoDriveCalibrator.SearchAsync` binary-searches the gain for the highest
  value whose ALC is still at the clean target. The one hardware step — "transmit a steady tone
  at gain g and report peak ALC" — is **injected**, so the search is deterministic and fully
  unit-tested; the real probe (`CreateToneAlcProbe`) keys the radio through `AudioTransmitter`
  (so `TransmitInhibited` + the SWR guard still gate keying) and reads `Transceiver.AlcLevel`
  off the live meter poll. It refuses to measure when TX is inhibited (a non-transmitting radio
  reads ~0 ALC and would otherwise look falsely "clean").
- Reports **Converged / FloorReached** (even min drive too hot → lower the radio's USB MOD level)
  **/ Inhibited / Aborted**, and caps how many times it keys the radio.
- 11 new tests (search convergence against synthetic ALC curves, floor/inhibit/cancel paths,
  tone generation, gain scaling + clamping). Full suite 730 green; no new NuGet deps.

### Radio control front panel — the new main window (part 2 of 2)

The visible half of the **radio controls** work. The main window is now a transceiver-style
**front panel**: the spectrum **waterfall is the hero** (as large as the window allows), the
**radio controls collapse** into a drawer so the waterfall can expand to nearly the whole
window, and there is a **tuning dial** you can spin with the mouse.

- **Tuning dial:** a round dial in the VFO head — drag it like a knob (clockwise tunes up,
  counter-clockwise down) — plus ◄ / ► nudge buttons and a 10 Hz / 100 Hz / 1 kHz **step**
  selector. Tuning is clamped to the selected radio's frequency coverage.
- **Collapsible Radio Controls drawer:** one bar toggles the whole control surface. Inside:
  mode buttons, the radio-aware band buttons, stepped preamp (OFF/AMP1/AMP2) and AGC
  (FAST/MID/SLOW), function toggles (NB, NR, ANF, notch, COMP, MONI, VOX, TPF, dial lock,
  20 dB attenuator), and sliders for the RX levels (AF, RF gain, squelch, NR, NB) and TX
  levels (RF power, mic, comp, monitor, CW speed, CW pitch). Drawer starts **collapsed** so
  the waterfall fills the screen on open.
- **Live two-way:** every control reflects the radio's real state and updates when you change
  something on the radio's own front panel (`RefreshControlsAsync` runs on connect; the
  `LevelChanged`/`FunctionChanged`/`AttenuatorChanged` events feed the sliders/toggles).
- **Honest note (unchanged from part 1):** the level/function frames are byte-correct per the
  IC-705 CI-V reference but are **not yet confirmed knob-for-knob on real hardware** — noted
  in the drawer and in User Manual ch. 2.9. ALC stays a read-only meter.
- Wires `MainWindowViewModel.BuildControls()`, the `NudgeFrequency`/`SetTuningStep`/
  `ToggleControlsExpanded` commands, the rotary-dial pointer handlers, and the
  `TuningStepConverter`. Full suite 719 green; no new NuGet deps. User Manual ch. 2 rewritten
  to document the panel.

### Radio control API — the groundwork for the new front-panel controls (part 1 of 2)

First half of the **radio controls** work the user asked for (volume, squelch, RF gain, RF
power, mic gain, a tuning dial, and the rest of the radio's settable functions — there was
nothing on screen to adjust them before). This part is the **CI-V plumbing**; the visible
front-panel UI follows in part 2.

- **Grounded, not guessed (standing rule):** every command-14 (level) and command-16
  (function) sub-command byte and value range was verified against the official **IC-705
  CI-V Reference Guide** (extracted with `pdftotext -table`, each entry cross-checked by its
  value range). The existing byte constants checked out correct.
- **Levels (command 14, 0–255):** `BcdCodec.EncodeLevel`/`DecodeLevel` (the exact inverse of
  the meter decoder) plus `CivFrameBuilder.SetLevel`/`ReadLevel`. Covers AF/volume, RF gain,
  squelch, RF power, mic gain, NR, NB, comp, CW pitch/speed, notch, monitor, VOX/anti-VOX, PBT.
- **Functions (command 16):** `SetFunction`/`ReadFunction` (on/off and stepped) for preamp,
  AGC, NB, NR, auto-notch, comp, monitor, VOX, break-in, manual notch, twin-peak filter, dial
  lock; plus attenuator (`SetAttenuator`/`ReadAttenuator`, command 11).
- **`Transceiver` API:** `SetLevelAsync`/`SetFunctionAsync`/`SetAttenuatorAsync` (+ read
  variants and `RefreshControlsAsync`), with `Levels`/`Functions`/`AttenuatorOn` state and
  `LevelChanged`/`FunctionChanged`/`AttenuatorChanged` events, so a slider/toggle both drives
  the radio and reflects its real state (including front-panel changes).
- **Honest note:** ALC stays a **read-only meter** (15 13) — you tune drive to a target ALC,
  you don't set ALC. Auto-drive to a near-zero ALC for digital modes is on the roadmap.
- 29 new tests (frame bytes, level BCD round-trip, set/read + reply parse); full suite 719 green.
  No new NuGet deps. No user-visible change yet — the panel UI is part 2.

### Digital Modes Operating Guide — a new fourth guide (documentation only)

Added a standalone **Digital Modes Operating Guide** under `docs/digital-modes-guide/`,
built on the same house pipeline as the other three guides (per-chapter JSON → the shared
navy+gold `docs_generators/style.py`; Markdown is the living source of truth; `.docx` + PDF
land in `docs/published/`). It documents every in-app digital mode, with a worked on-air
operating example in each mode chapter so a beginner can follow a real contact start to finish.

- **Ten chapters:** Introduction; **Setup** (the shared, one-time station prep every mode
  needs — USB sideband, routing the USB sound card both ways, setting drive so ALC barely
  moves, and the TX-Inhibit / SWR safety switches); then one chapter each for **CW** (decode,
  Zero Beat, CW Auto, and the keyer), **RTTY** (decode, Reverse, Auto, Send/Live TX), the
  **PSK family** (PSK31/63/125/QPSK31), **MT63**, **Feld-Hell**, and **FT8 & other data modes
  via the Rig Server** (pointing WSJT-X/N1MM+/JTDX/fldigi at IcomRigControl); and two reference
  chapters, a cross-mode **Troubleshooting & FAQ** and a **Glossary**.
- **Grounded in the real app:** every window title, button caption, field, and behavior was
  read from the actual ViewModels/Views and the authoritative feature notes, and the accurate
  prose from the User Manual's digital-mode chapters was adapted (not copied) for consistency.
- **Screenshot placeholders:** 11 named figure slots across the chapters (each mode window, the
  Keyer, the DECODE & KEYER dashboard group, the ALC meter, the Rig Server and Companion Programs
  windows, and WSJT-X's Radio settings), wired as `{"image"}` blocks that render as the dashed
  "SCREENSHOT" placeholder until a real file is dropped into `docs/digital-modes-guide/images/`.
  `images/README.md` lists every expected file, its chapter, and what it should show — the same
  convention as the Installation Guide.
- No application code changed — documentation only.

### Feld-Hell transmit — the classic dot-raster mode, no extra software

Added in-app **Feld-Hell transmit**. A new **Feld-Hell Transmit** button in the DECODE &
KEYER group opens a keyboard-transmit window: type and **Send**. Feld-Hell (Hellschreiber)
doesn't encode characters — it *paints* them as a 7×7 dot raster, scanned one column at a
time, on-off-keying a single audio tone, so the receiving operator reads the letters as
little pictures. That's why it stays legible in noise. IcomRigControl paints the audio
itself — no external modem, radio-agnostic (7300/MK2/705).

- **Transmit first (by design).** Ships the font + modulator, verified by an exact
  text→paint→envelope-demodulate→raster round-trip at 44.1k/48k. The live receive side needs a
  scrolling raster display and is a separate later phase (its known-timing demodulator core is
  already here).
- **Grounded, not guessed (standing rule):** the timing (245 baud = 14 rows × 17.5 columns/sec,
  ~4 ms raised-cosine pixel edges) and the `tx_char` framing (blank column around each char,
  space = 4 blank columns, bottom-to-top column scan) are taken from fldigi's `feld.cxx`; the
  default glyph font is transcribed **verbatim** from fldigi's `Feld7x7-14.cxx` (95 glyphs,
  mechanically diffed against the source — zero mismatches).
- Transmit honors **TX-Inhibit** and the **SWR guard** (routed through `AudioTransmitter`).
  Tone persists (`FeldHellCenterHz`, load-then-modify).
- New files: CivEngine `FeldHellFont`, `FeldHellProfile`, `FeldHellModulator`,
  `FeldHellDemodulator`; UI `FeldHellTransmitViewModel` + `FeldHellTransmitWindow`. 8 Feld-Hell
  tests (font column extraction, space framing, raster round-trip ×3, timing). No new NuGet deps.
- Docs: User Manual new Chapter 17; CLAUDE.md feature entry.

### MT63 transmit — the rugged 64-tone EMCOMM text mode, no extra software

Added in-app **MT63 transmit**. A new **MT63 Transmit** button in the DECODE & KEYER
group on the dashboard opens a keyboard-transmit window: pick **Bandwidth**
(500/1000/2000 Hz) and **Interleave** (Short/Long) to match the net, type, and **Send**.
IcomRigControl encodes and modulates the audio itself and keys the radio — no external
modem, radio-agnostic (7300/MK2/705). MT63 spreads each character across 64 differential-BPSK
tones with Walsh-code forward error correction and time interleaving, so it keeps copying
through noise and fading that narrower modes can't survive — which is why EMCOMM nets favor it.

- **Transmit first (by design).** This ships the encoder + modulator, verified by an offline
  encode→modulate→demodulate→decode round-trip at all three bandwidths, both interleaves, and
  44.1k/48k. Receiving MT63 off the air (carrier + timing acquisition) is a separate later phase.
- **Grounded, not guessed (standing rule):** the Walsh FEC transform, both interleave patterns,
  the 512-point symbol-shaping pulse, and the timing constants are transcribed verbatim from
  Pawel Jałocha SP9VRC's MT63 code as carried in fldigi, so other MT63 software decodes it. The
  modulator synthesizes the 64 physical tones directly (lowest at center − BW/2, spaced BW/64),
  with the even/odd half-symbol offset (OQAM) and the triangular starting-phase scramble.
- Transmit honors **TX-Inhibit** and the **SWR guard** (routed through `AudioTransmitter`).
  Bandwidth + interleave persist (`Mt63BandwidthHz`, `Mt63LongInterleave`, load-then-modify).
- New files: CivEngine `Mt63Data`, `Mt63Dsp`, `Mt63Encoder`, `Mt63Decoder`, `Mt63Profile`,
  `Mt63Modulator`, `Mt63Demodulator`, `Mt63Transmit`; UI `Mt63TransmitViewModel` +
  `Mt63TransmitWindow`. 12 MT63 tests (Walsh round-trip, FEC round-trip short/long, audio
  round-trip ×5, transmit-helper round-trip, carrier layout). No new NuGet dependencies.
- Docs: User Manual new Chapter 16; CLAUDE.md MT63 feature entry.

### QPSK31 — PSK31 with error correction, in the same window

Added **QPSK31** to the PSK mode picker (the selector, formerly "Speed", is now "Mode").
QPSK31 runs at the same 31.25 baud and the same width as PSK31, but carries the data on a
rate-1/2 convolutional code decoded with a Viterbi decoder, so it fixes errors noise would
otherwise cause and often copies better on a rough band. The trade-off: it is
sideband-sensitive — both stations must be on USB and on QPSK31.

- Grounded, not guessed (standing rule): the convolutional code is the ARRL PSK31
  specification's 32-entry phase table, transcribed verbatim with its worked-example sign
  typo flagged in the source comment. The FEC was verified at the bit level first (encode →
  Viterbi round-trip, plus an error-correction test that recovers text after scattered
  symbols are rotated 90°), before any audio path was built.
- The audio decoder needed a real fix QPSK exposed: a full-symbol boxcar matched filter —
  fine for BPSK — smears QPSK's ±90° phase steps to the halfway angle. Measured the recovered
  symbol angles, confirmed the smear, and switched the QPSK path to a short centered boxcar
  that samples the pulse's stationary center (BPSK is left byte-for-byte unchanged). QPSK's
  AFC uses a 4th-power discriminator; its pull-in was **measured** (clean lock to ±3.5 Hz,
  aliases at 4.0 Hz — matching the ~3.9 Hz theoretical limit), not assumed.
- 9 new tests (table/idle/trellis, bit-level Viterbi round-trip + error correction, audio
  round-trip at 44.1/48 kHz, ±3 Hz AFC both signs). Full suite 670 green; no new packages.
  Persisted as `AppSettings.PskQpsk`. Docs: User Manual Chapter 15.

### PSK63 and PSK125 — faster PSK speeds in the same window

Added a **Speed** picker (PSK31 / PSK63 / PSK125) to the PSK window. PSK63 and PSK125 are
the same mode at 2x and 4x the symbol rate — faster typing when the band is strong, at the
cost of more width and needing a cleaner signal. Both stations must be on the same speed.

- The PSK engine was already baud-parameterized, so this needed **no DSP changes** — only a
  selector wired through the view-model and persisted (`AppSettings.PskBaud`). Confirmed
  (not assumed): a round-trip test at 31.25, 62.5, and 125 baud passes at both 44.1 and 48
  kHz. Decode and transmit both honor the selected speed.
- The Speed is locked while receiving (set it before Start), saved as your default, and TX
  goes out at the same speed.
- 3 new test cases; full suite 661 green; no new packages. Docs: User Manual Chapter 15.
- QPSK (PSK31's error-corrected variant) is **not** included here — it's a different
  modulation (2 bits/symbol with convolutional coding + a Viterbi decoder), real new work
  rather than a speed change, so it stays a separate follow-on.

### PSK31 — read and send PSK31 in the app, no extra software

A new **PSK31 Decode** button (dashboard DECODE & KEYER group) opens a non-modal
reader/terminal that decodes and transmits PSK31 straight off the radio's audio — no
external program, no hardware modem. PSK31 is the narrow keyboard-to-keyboard chat mode;
the app decodes the receive audio and generates the transmit audio itself, exactly like
the existing CW and RTTY readers, so it works on the IC-7300, IC-7300MK2, and IC-705 over
the USB sound card.

- **Receive:** tune a PSK31 signal on USB, set the **Center** tone, click **Start**, and
  the text scrolls. A built-in AFC (Automatic Frequency Control) fine-tracks a signal
  within ~6 Hz of Center, and a live tuning hint shows how far off you are.
- **Transmit:** type and click **Send** — the app keys the radio, sends your text as
  PSK31, and unkeys, always honoring TX-Inhibit and the SWR guard. **Save…** writes the
  decoded text to a timestamped file you can print.
- **Verified DSP, not guessed:** the Varicode character table was taken verbatim from the
  `psk31lx` data file and cross-checked character-for-character against Wikipedia for ASCII
  0–127 (they agreed on every entry) — PSK31's whole point is interoperating with other
  software, so the table has to match exactly. The decoder (downconvert → matched filter →
  Gardner symbol-timing recovery → differential detection → AFC → Varicode) is proven by a
  modulate→decode round-trip at 44.1 and 48 kHz, with mixed case and numbers, and a
  carrier-offset case that was *measured* to confirm the AFC's ~±6 Hz pull-in and its sign
  in both directions (no hardware needed).
- **New (CivEngine):** `PskVaricode`, `PskProfile` (baud-parameterized so PSK63/125/QPSK
  come cheaply later), `PskModulator` (differential BPSK with raised-cosine shaping),
  `PskDecoder`. **Services:** `PskDecodeService` (live reader). **UI:** `PskDecodeWindow` +
  view-model; `AppSettings.PskCenterHz`. TX reuses the existing safe `AudioTransmitter`.
  17 new tests; full suite 658 green; no new packages.
- **Docs:** User Manual Chapter 15.
- First of the planned in-app digital modes; PSK63/PSK125/QPSK, then MT63 and Feld Hell,
  are the baud-parameterized follow-ons. FT8/FT4 stay in WSJT-X (reachable via the new rig
  server).

### Companion Programs — launch WSJT-X / N1MM+ / HRD and auto-point WSJT-X at the rig server

A new **Companion Programs** button (dashboard REMOTE group) puts the other ham programs
in one place: it finds WSJT-X, N1MM Logger+, and Ham Radio Deluxe on the computer,
launches them, and — for WSJT-X — writes its config so its radio is the rig server, in
one click. The follow-on to the rig server: the rig server is what they connect to, this
is the easy button for pointing them at it.

- **WSJT-X is auto-configured, safely.** We write only the two plain-text keys WSJT-X
  stores as strings (`Rig=Hamlib NET rigctl` and `CATNetworkPort=127.0.0.1:<port>`),
  verified against WSJT-X's own `Configuration.cpp`. We **do not** touch `PTTMethod` or
  `SplitMode` — WSJT-X stores those as Qt `@Variant(...)` binary blobs that differ across
  versions and are unsafe to hand-edit — so the user sets "PTT Method = CAT" once in the
  WSJT-X GUI (it persists). The original `WSJT-X.ini` is **backed up first** (timestamped),
  only the two rig lines change, every other line and the file's line endings are kept
  byte-for-byte, and the edit is refused while WSJT-X is open (it rewrites its settings on
  exit).
- **N1MM+ and HRD are launch-and-guide:** the window starts them and shows the exact rig
  address and the option to pick (and, for HRD, the reminder that DM780/Satellite need
  HRD's own second CAT path — see User Manual 13.8). Their configs are left untouched.
- **Detection is honest:** it probes the common install locations, and if it misses you
  paste the program's path (persisted) — it never asserts a guessed path as fact.
- **New (Services):** `WsjtxConfigurator` (pure, unit-tested in-place INI editor + safe
  backup/atomic write) and `CompanionLauncher` (detect/launch). UI: `CompanionLauncherWindow`.
  Settings persist the exe paths. 14 new tests; full suite 641 green; no new packages.
- **Docs:** User Manual §14.5 and new Chapter 14 troubleshooting rows.

### Rig Server — use this radio from WSJT-X, N1MM+, and other ham programs (Hamlib rigctl)

IcomRigControl can now act as a **Hamlib NET rigctl server**: it becomes the one program
that owns the radio's control cable and serves the radio over the network in the standard
language WSJT-X, N1MM Logger+, JTDX, fldigi, and most loggers already speak. Point the other
program's rig at IcomRigControl (choose "Hamlib NET rigctl", enter the host and port) and it
tunes, changes mode, and keys through IcomRigControl — while the waterfall, logging, meters,
and decoders keep running. This is the recommended way to run FT8 or a contest alongside the
app without virtual ports or a splitter. (Promoted off the Version 2 list; approved as the
next phase 2026-12-04.)

- **New (Services):** `RigctldProtocol` (pure/testable — mode mapping, RPRT/mode/VFO/PTT
  constants, and the `dump_state` capability block built from our own `BandPlan`) and
  `RigctldServer` (the TCP accept loop + per-line command dispatch). The protocol was grounded
  against the real Hamlib source — protocol version 1, the `dump_state` field order, the
  64-bit `RIG_MODE_*` bits, `chk_vfo` returning a bare `0`/`1` — not guessed.
- **Safety:** the server consumes only the `Transceiver`, so **Receive-Only / TX-Inhibit** and
  the **SWR guard** still refuse keying from a connected program (keying while inhibited returns
  the Hamlib "not available" code and never keys the radio).
- **Security:** rigctl has no password, so the server **binds to this computer only
  (127.0.0.1) by default**; an explicit "Allow other computers on my network" toggle opens it
  to the LAN for trusted networks only.
- **Desktop:** a new **Rig Server** button in the dashboard REMOTE group opens a window with
  the port, the LAN toggle, Start/Stop, a live connected-program count, and the exact address
  to enter in the other program. Settings persist (`RigServerEnabled` / `RigServerPort` 4532 /
  `RigServerAllowLan`).
- **Headless (Raspberry Pi):** `--rigctldport <port> [--rigctldlan]`; it owns the serial port
  (replaces the raw CI-V relay) and can run together with `--webport` on one shared connection.
- **Tests:** 24 new (protocol mode-mapping and `dump_state` format; a real-socket WSJT-X-style
  handshake; TX-Inhibit blocks keying; binds localhost). Full suite 627 green. No new packages.
- **Docs:** User Manual chapter 14 (step-by-step for WSJT-X and N1MM+, the Pi option, the
  security note, and that transmit safety still applies) and section 13.8 (using HRD's DM780,
  Satellite, and Logbook alongside — Logbook needs no control cable; DM780/Satellite need HRD's
  own second CAT path via the MK2's dual ports or com0com + a splitter).
- **Still to confirm on real hardware:** whether a given client's NET backend expects a
  trailing `RPRT 0` after `dump_state` (implemented without one, per Hamlib source), and whether
  real hardware split is ever needed beyond WSJT-X "Fake It" (the follow-up if so).

### Documentation — corrected a stale "doc debt" note (sections were already restored)

Went to restore the root `UserManual.md` sections 6-8 / 9.1-9.2 that a CLAUDE.md note
still listed as missing from an old truncation — and found they were **already there**.
PR #20 had restored them; the note just never got updated.

- Verified the real file: 440 lines, all 15 top-level sections present and in order, with
  §6 (EMMCOM, retired-note), §7.1-7.4, §8.1-8.4, and §9.1-9.4 all carrying real content
  (not stubs).
- Updated the CLAUDE.md note from "missing… restore in a separate pass" to "RESOLVED
  2026-12-04 (already fixed by PR #20)", so the status matches the source. No change to the
  manual itself — it was already complete.

### Tests — cleared the four build warnings in the test project

Housekeeping, no production-code change. The test project built clean except for four
analyzer warnings; all are now gone (0 warnings).

- **CwDecodeServiceTests / RadioInfoUdpBroadcasterTests** (xUnit1031): replaced the
  blocking `Task.Result` reads — used after a `WhenAny` had already settled — with
  `await` on the already-completed task. Same behavior, no blocking call.
- **CivTcpServerTests** (CA2022, inexact read): the auth-handshake response was read
  into a 64-byte buffer with the byte count ignored. Now reads exactly
  `AuthSuccessResponse.Length` bytes via `ReadExactlyAsync` and asserts the handshake
  actually returned `AUTH_OK` — silences the warning *and* tightens the test.
- All three affected classes still pass (12/12).

---

## 2026-12-03

### Performance — trimmed allocations/overhead in the real-time hot paths

Targeted, behavior-preserving optimizations in the continuously-running audio/DSP
paths (the non-hot code — contest/logging/settings/UI — was deliberately left alone;
optimizing it would only cost readability).

- **FrameAccumulator** (live audio TX path, runs per capture buffer): array-backed with
  a running count instead of a List doing per-frame `GetRange`+`ToArray` (~3 allocations
  each) and per-frame `RemoveRange` (O(n) front shift). Now allocates only the frame
  arrays it must return and compacts the remainder once per `Add`.
- **CwToneDetector** (live CW decode): the per-window Goertzel runs over a
  `ReadOnlySpan<float>` on an array instead of indexing a `List<float>`; consumed prefix
  dropped with one `Array.Copy`.
- **AprsReceiveService**: reserve `List` capacity before the per-sample float conversion
  so the capture callback doesn't repeatedly regrow its buffer.
- Full suite **603 passing** (CW/RTTY/APRS round-trip + RemoteAudioLink end-to-end cover
  these paths).

**Deferred, on purpose:** `AprsReceiver.DecodePackets` finds HF-APRS packets by brute force
(~147 full demod passes, one per bit-phase). The real fix is a single-pass DPLL bit-sync,
but HF-APRS receive has never been validated on real off-air audio — so the rewrite waits
for the hardware session, where the speedup *and* the decode-quality win can be proven
against real packets rather than synthetic ones (see CLAUDE.md "PERF BACKLOG").

### Contesting — expanded to nine contests, with an editable rules catalog and honest scoring

The QSO Logger's Contest Mode went from two contests to **nine**, each with its rules
taken from the official source (not guessed), and the whole scoring model was
generalized so new contests are data, not code.

- **Seven contests added:** ARRL 10-Meter, ARRL VHF (Jan/Jun/Sep), and Winter Field Day
  (Tier 1); ARRL International DX and the Illinois QSO Party (Tier 2, the home-state party
  for an Illinois station); CQ WW DX and CQ WPX (Tier 3). Joins the existing Field Day and
  RTTY Roundup. Each entry's exchange, points, bands, and multipliers were verified against
  the official rules PDF/site and carry an `OfficialRulesUrl` + `RulesVerifiedOn` date.
- **Generalized scorer.** `ContestScoreCalculator` now supports multiplier strategies
  (`ExchangeToken`, `Grid`, `ZoneAndCountry`, `Country`, `Prefix`) and scopes (`Total`,
  `PerBand`, `PerMode`), plus a per-mode dupe option. New `WpxPrefix` helper computes CQ
  WPX prefixes (K5ZD→K5, 2E0ABC→2E0, W1AW/4→W4, PA/K5ZD→PA0, RAEM→RA0), unit-tested
  against the canonical examples.
- **Honest scoring (never guess).** A `ClaimedScoreValid` flag means a claimed *points ×
  multipliers* total is shown only where that is genuinely the formula and both are
  computable (RTTY Roundup, 10-Meter, International DX, Illinois QSO Party). For contests
  whose score adds a power/objective multiplier (Field Day, Winter Field Day) or whose
  per-QSO points depend on continent/band geography the app doesn't resolve (VHF, CQ WW,
  CQ WPX), the score line shows the true QSO + multiplier tallies plus a note instead of a
  fabricated number.
- **Editable catalog.** All nine live in `Documents\IcomRigControl\contests.json` (seeded
  from the built-ins on first run, with a `contests.README.txt`). Edit a value and restart
  to pick it up; an invalid or missing file falls back to the built-in copy, so a bad edit
  can't break the logger. A **View official rules** button + "Rules verified <date>" line
  sit beside the contest picker.
- **My Station.** New Settings → My Station section (State / ARRL-RAC Section / Grid),
  stored in `AppSettings`. The logger pre-fills the **Exch Sent** box from it, so you don't
  retype your own exchange. Set explicitly (not inferred from the callsign — KE4CON is a
  4-call but the station is in Illinois).
- Tests: `WpxPrefixTests`, `ContestCatalogExpandedTests` (per-mode/per-band multipliers,
  Country strategy, grid, zone+country, prefix, catalog seed + fallback, dupe rules), plus
  updated existing contest tests. Full suite **603 passing**. *(PR pending)*

### Logging — Import ADIF button wired into the QSO Logger

The ADIF import service added earlier today is now in the UI: an **Import ADIF…** button
in the QSO Logger opens a file picker, imports the chosen `.adi`/`.adif` through the
backup-of-record commit path, and reports found/imported/duplicate counts. Completes the
"next step" noted in the ADIF import entry below. *(PR pending)*

### Logging — ADIF import, so external logs flow back into the backup of record

Added the **import** half of ADIF (we already exported). This lets contacts
logged in N1MM+, Ham Radio Deluxe, WSJT-X, or any ADIF-exporting program be
pulled into this program's own local log — so it stays the backup/master record
even for contacts made elsewhere, and closes the gap where the live N1MM/WSJT-X
UDP mirror only captures contacts made while this app is running.

- **`AdifReader`** — the exact inverse of `AdifWriter`. Reads each field by its
  declared UTF-8 **byte** length (matching how the writer emits lengths), so
  values round-trip exactly, non-ASCII included. Maps every tag the writer emits,
  falls back to `COMMENT` for notes, skips the header and any record with no
  callsign, and never throws on malformed input.
- **`QsoLogger.ImportFromAdif(path)`** — imports through the same commit path as
  any other QSO (so imported contacts also reach the durable session file),
  de-duplicating by callsign + band + mode within one minute (which also collapses
  repeats inside a single file). Returns `AdifImportResult(Found, Imported,
  Duplicates, Error)`.
- 14 new tests (reader round-trip + edge cases; importer add / dedupe / partial
  overlap / same-call-different-band / write-through / missing-file), all passing.
- **Next step:** an "Import ADIF" button in the QSO Logger window (the service is
  not yet wired to the UI). *(PR pending)*

### QSO Logger — contesting de-emphasized so it reads as a plain logger

**Reported by the owner:** opening the QSO Logger, the first thing at the top
said "Contest," which was misleading — it made a general logging window look like
a contest tool.

- **Everyday logging now comes first:** callsign + Lookup, RST/Name/Grid/State,
  Notes, and Log QSO / Export ADIF are at the top of the window.
- **Contesting moved into a secondary "Contesting (optional)" box at the bottom,**
  collapsed by default — only a "Contest Mode: OFF" toggle shows until you turn it
  on, at which point the contest picker, exchange fields, and live score appear.
  So the window reads as a normal logger unless you opt into contesting.
- Added a quiet hint (shown only in contest mode) that N1MM+ is the mature choice
  for serious contests, and that Settings → N1MM Receive mirrors its logged
  contacts back into this log. No behavior change to logging or scoring; layout
  and one tooltip/hint only. *(PR pending)*

### Documentation — restored the truncated root User Manual sections

The root `UserManual.md` (the concise reference at the repo root, separate from
the `docs/user-manual/` pipeline) had silently lost sections 6 through 9.2 to an
old truncation — section 5.3 was spliced straight onto the dangling tail of 9.2
(`"…runs until you press Ctrl+C."`). Restored them:

- **Fixed the splice** so section 5.3 (Click-to-Tune) ends cleanly.
- **Section 6 (EMMCOM Field Comms Server Integration)** restored as a short,
  honest note that this integration was **retired 2026-08-15** (program drift) —
  documenting it as live would contradict the code. The section number is kept so
  cross-references stay stable.
- **Section 7 (QSO Logging and Contest Mode)**, **8 (External Program
  Integration)**, and **9.1–9.2 (Remote/Network Mode overview + starting the
  headless server)** rewritten from the current app and source — UI labels taken
  from the real QSO Logger window, and the headless-server command line
  (`--headless-server --port … --tcpport … --token … [--model …]`) taken verbatim
  from `HeadlessServer.cs`, not guessed.
- Verified the whole file afterward: all 15 top-level sections present and in
  order, 7.1–7.4 / 8.1–8.4 / 9.1–9.4 all present, no splice remnant, first and
  last lines intact (346 → 431 lines). Revision-history note updated. *(PR #20)*

### Documentation — all three guides updated for the UI work

Brought the three house-pipeline guides in line with the recent UI changes
(source = `chapters/*.json`; `.md`, `.docx`, and `.pdf` regenerated).

- **Installation Guide** (ch. 5, First Launch): added an optional "Changing how
  the app looks" step — Settings → Appearance (theme style, Light/Dark, accent,
  and the custom Light-mode background wheel), with the Retro-scanline and
  Night-red "intentional, not a fault" note. The IC-705 radio model / `0xA4`
  address was already covered there.
- **Programming Guide:** ch. 15 (UI) gained a "theme system and a ColorPicker
  gotcha" section (centralized `DynamicResource` brushes + `ThemeManager`, the
  custom-background override, and the one-line `StyleInclude` the ColorView wheel
  needs or it renders nothing) and its `LoggingButtonTextConverter` excerpt was
  corrected to the current "Start/Stop Activity Log" labels; ch. 3 (Never Guess a
  Value) gained a "band edges" example covering RigModel's `BandPlan` (US/ARRL
  edges, 60 m channelized center) and the coverage-checked `FrequencyEntry` parser.
- **User Manual** (`docs/user-manual/`, 36 chapters) folded the UI changes into
  the chapters that describe them: **ch. 2 (Dashboard Tour)** — the clock now reads
  day/date/time on a readable panel, the frequency box is described as forgiving
  (MHz-with-a-decimal, trailing zeros don't matter), the new one-click band buttons
  are listed, and the logging row is renamed **Start/Stop Activity Log** with its
  CSV-vs-QSO-log-vs-DVR distinction spelled out; **ch. 4 (Tuning)** — reworked from
  "three ways / type in hertz / a band reference table" to "four ways," a forgiving
  **Typing a Frequency** section, and a **One-click band buttons** section with a
  radio-aware band/center table (60 m → its real middle channel 5.3570 MHz; IC-705
  adds 2 m / 70 cm); **ch. 8 (Clock)** — local readout now shows the date and sits
  on its own theme-colored panel so it stays legible over a custom background;
  **ch. 31 (Settings Reference)** — a new **Appearance** section (theme style,
  Light/Dark, accent, custom Light-mode background wheel) with the Retro-scanline /
  Night-red "intentional, not a fault" note.
- Regenerated all three `docs/published/` PDFs from the rebuilt `.docx` files. All
  three core guides (Installation, User Manual, Programming) are now consistent with
  the shipped UI. *(PR #20)*

### Clearer button — "Start Logging" is now "Start Activity Log"

**Reported by the owner:** "Start Logging" read like "start logging contacts,"
and was easy to confuse with the QSO Logger (contacts) and the Band DVR (audio).

- The dashboard button now reads **"Start Activity Log" / "Stop Activity Log,"**
  with a tooltip explaining it records a CSV of the radio's activity over time
  (frequency, mode, S-meter, power, SWR, etc.) to `Documents\IcomRigControl\Logs`
  — and that it is **not** the contact log or audio recording.
- Status text updated to "Activity log off" / "Activity log: <filename>".
- Labels/tooltip only; no behavior change. *(PR #19 — merged)*

### Clock — now shows the date, on a readable panel

**Reported while testing the custom background:** after picking a background
color, the clock became hard to read.

- The local readout now includes the **date**: `ddd yyyy-MM-dd  HH:mm:ss` (day +
  date + time), alongside UTC.
- The day/date/time now sit on a small **non-interactive LCD-style panel** whose
  colors come from the chosen theme (not the custom page background), so the
  readout stays legible whatever background you pick. The `⟳` sync button and
  status text stay outside the panel. *(PR #18 — merged)*

### Fixed — the custom-background color wheel now actually appears

**Reported by the owner:** turning on "Use my own background color" in Settings
showed no color wheel — nothing happened.

- **Cause:** the color wheel (`ColorView`) comes from the
  `Avalonia.Controls.ColorPicker` package, whose control theme was never
  registered in the app, so the control had no template and drew nothing.
- **Fix:** registered the package's Fluent theme (one line in `App.axaml`; the
  resource path was verified against the package itself, not guessed). The wheel
  now renders and works. *(PR #17 — merged)*

### Housekeeping — cleared the obsolete "Watermark" build warnings

- Renamed every `TextBox`/`AutoCompleteBox` `Watermark` to `PlaceholderText`
  across 7 view files (Avalonia 12 deprecated `Watermark`). Pure attribute
  rename, no behavior change; clears 14 build warnings. *(PR #16 — merged)*

### Theme system, printable PDFs, and backlog notes landed

- The **selectable theme system** (styles / Light-Dark modes / accents, warm-sand
  "Soft raised" Light default, and the custom Light-mode background) was merged to
  `main`. *(PR #13 — merged)* See the "UI modernization" entry below for the
  design that this implements.
- The one-click **band buttons / forgiving frequency entry / radio-aware band
  list** were merged to `main`. *(PR #14 — merged; feature detail below.)*
- Added the finished, printable **PDFs** for all three core guides under
  `docs/published/`, and parked three digital-mode ideas (PSK31, SSTV, RTTY
  contesting) on the "Possible Future Features" backlog in `CLAUDE.md`. *(PR #15
  — merged)*

### Frequency entry — one-click band buttons, forgiving typing, and a radio-aware display

**Requested by the owner:** the frequency box was awkward to type into (a wrong
number of trailing zeros caused an error), and there was no quick way to jump to a
band. Also, since the IC-705 does VHF/UHF, the display should reflect the selected
radio's capabilities.

- **Band buttons in the frequency panel.** A row of buttons — one per amateur band
  the selected radio covers — now sits under the mode buttons. Click one and it
  tunes straight to the **center of that band** (e.g. 20 m → 14.175 MHz). 60 m,
  which is channelized, tunes to its middle channel (5.3570 MHz), a real usable
  frequency.
- **The band list is radio-aware.** The IC-7300 / IC-7300MK2 show HF through 6 m
  (160, 80, 60, 40, 30, 20, 17, 15, 12, 10, 6 m). The **IC-705 additionally shows
  2 m and 70 cm**, because it has that hardware. The header above the buttons names
  the radio ("Bands — IC-705"). The list follows whichever radio is chosen in
  Settings. Band edges are the US (ARRL) amateur allocations.
- **Forgiving frequency typing — trailing zeros no longer matter.** Type megahertz
  with a decimal, e.g. `14.074`; `14.0740` and `14.074000` mean the same thing. A
  full Hz number (`14074000`) or kHz (`14074`) still work too. A number with a
  decimal is always read as MHz, so a VHF frequency typed on an HF-only radio
  (`146.52` on an IC-7300) is clearly rejected with a helpful message instead of
  tuning somewhere wrong. The box placeholder and tooltip now say "14.074 (MHz)".
- New `BandPlan` and `FrequencyEntry` in the RigModel layer (radio-capability
  knowledge), fully unit-tested. **37 new tests; 564 total, all passing.**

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

> Status: **SHIPPED** (PR #13, merged 2026-12-03) — the theme system centralizes
> colors so every window re-skins together. Follow-up fixes landed too: the
> custom-background color wheel now renders (PR #17) and the clock reads clearly
> on any background (PR #18). See the dated entries at the top of this log.

---

## Still planned

- *(nothing outstanding right now)*

---

*This log is maintained by hand as work lands. For the complete, authoritative
history see the git commit log (`git log`).*
