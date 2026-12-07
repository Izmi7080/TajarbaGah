# HCI plan — Physics 14.1 (Ohm's law) and Chemistry 5.1 (melting point)

Written 7 Dec 2026 for the integrated Tajarbagah project (`Assets/_Sal`, branch `sal/integrate2.0`).
Status: **proposal — nothing in either practical changes until Saleha approves a phase.**

Physics 14.2 is kept out of this project for now (integration-ready copy: `fyp/Physics142_integration_version`).

## Where this comes from

- Saleha's feedback on 14.2: *"I learned nothing, I just performed the motions; the instruction panel on the left adds nothing."* The same pattern exists in 14.1 and chemistry, so the fix is shared.
- `PRACTICAL_ISSUES.md` (chemistry backlog, 19 Oct) and the agreed list from the 14.2 planning (workbook auto-fill, 2 d.p., labelled icons, larger framing; chemistry sample and thermometer side by side, fewer controls, no re-entry of captured temperatures).
- Review of 29 Unity captures of both practicals (Nov–Dec) and a current capture in the integrated project.
- Team guide rules (back button, 16:9 / 20:9 / 4:3, no shared-file edits).
- Saleha's feedback (7 Dec, 2nd): pastel colours look childish; Guided must **teach without stopping** the experiment — no pop-up predict cards or quizzes in Guided; quiz-type questions belong only in Assessment.
- Saleha's feedback (7 Dec): the UI is not pretty — colours are dull and blend into the background; panels should always have rounded corners and a fresher palette; instructions need a better display; apparatus is too close together and looks poor when wires are in focus; on the phone the finger covers the whole post, so you can't see where you are dragging a wire.

## What the review found

### Both practicals
1. **Instructions do the thinking.** Rings and "drag X to the mint circle" make every step a matching task. Nothing asks the learner to predict, decide or notice.
2. **Learning checks interrupt instead of teach.** 14.1 has nine pop-up quizzes over the bench; they test words, not what just happened on the bench.
3. **Mistakes are refused, not shown.** Wrong posts and wrong drops bounce back with a sentence, so the learner never sees *why* the method matters.
4. **The instruction box moves around and is small.** In 14.1 it sits top-left, top-right or bottom-centre depending on the step; in chemistry it is a small card at the top-left with more boxes stacking under it. Body text is roughly 13–15 px at 1080p, small on a phone.
5. **Unlabelled top icons** (book, grid, pause, notebook). A beginner cannot tell Study from Readings from All practicals.
6. **Android back leaves the practical in one press**, even with a page open (team guide says step back first).
7. **Dull, low-contrast look.** Dark teal panels on a grey lab blend into the background; several panels have square corners; there is no clear colour meaning beyond gold/mint rings.
8. **Fat-finger wiring.** Posts are about the size of a fingertip or smaller; while dragging, the finger hides both the lead end and the target post, and apparatus is packed close together so neighbouring posts compete.
9. **4:3 not designed for.** Both use a 1600×900 reference with match 0.5; the team guide asks to test 4:3. Needs checking on every screen.

### Physics 14.1
10. Meter readings are copied into the table by choosing an "observation", so the learner never reads an LCD or thinks about units.
11. "Set the rheostat to 50 Ω" — real rheostats have no ohm markings; the learner copies a number instead of deciding how to change the current.
12. Mean resistance shows 3 decimals (15.066); the board notebook works to 2.
13. "Meet the equipment" is seven passive taps before anything happens.

### Chemistry 5.1
14. **Too many controls at once during heating:** left stack (card, Hold Stir, Hands-free, status line) and right column (Sample, Thermometer, Replace reading, Fully liquid, heat slider, Heat), plus View, Options and Move.
15. **Sample and thermometer can't be seen together**, so "watch the sample, then read the thermometer" is two screens and a switch — the hardest moment of the practical.
16. **Captured temperatures must be typed again** in Readings (agreed to remove).
17. From the backlog, still to verify or fix: scrolling in Study/Workbook/Results, overlapping text layers, Trial 2 hard to find, flame offset, packing visibility, guided writing prompts beside each field.
18. Results page is a dark wall of text; the technique review doesn't point at what to do better.
19. Long Study/Workbook pages (12-step procedure, five workbook tabs incl. a "Details" page with name/date) before and after the real work.

## Principles for every change

- **Guided teaches, never interrupts:** explanations appear alongside the action (labels on the apparatus, a one-line narration, notes written into the notebook as readings are taken). No pop-up questions in Guided.
- **Assessment asks:** prediction and viva-style questions, using the learner's own readings, live only in Assessment (and its end-of-practical viva).
- **Show consequences, then help.** Guided offers "Show me the fix"; Assessment lets them find it.
- **Fade the help.** Full guidance the first time, hints on request after that.
- **The learner reads the instruments.**
- **One place for instructions.** A goal line that never moves, the current action next to the object it concerns, "Why?" and "Hint" on demand.
- Keep: the existing look (pinned paper, teal UI), saves/resume, Assessment mode, Punjab method and numbers, no shared-file edits.

## Phases

Each phase ends with Unity checks (16:9, 20:9, 4:3; Guided and Assessment; leave and return through `Splash_Azm`; second run) and a list of what still needs the phone. No phase starts without approval.

### Phase 0 — Test tools and baseline (no visible change)
- Bring the 14.1 and chemistry editor tools (flow tests, bench checks) into `_Sal/Editor` under an Editor-only `VirtualLab.Sal.Editor` assembly, pointed at the integrated scenes and writing to `Logs/`.
- Capture every step of both practicals at 16:9 / 20:9 / 4:3 as the baseline.
- Output: baseline screenshots and a defect list with screenshots.

### Phase 1 — App-level fixes (both)
- Android back: close page → leave close-up → "Leave this practical? Your work is saved." → menu.
- Label the top icons (icon + word: Study, Readings, Workbook, Practicals, Pause).
- Fix anything Phase 0 finds at 4:3 or in the safe area.
- Minimum text size for instructions and buttons (target ≥ 22 pt at the 1600×900 reference).
- Calculator prefab's missing font.

### Phase 2 — New look and one instruction system (both)
**Visual style (shared by both practicals, one style file)**
- **Chosen 7 Dec: Instrument graphite.** Dark, slightly see-through graphite panels (about #16191D at 94 %, 1 px #444441 edge), off-white text (#F1EFE8), digital-style numbers for readings.
- **Accent: ice blue #85B7EB** for "do this" (target rings, step number, label edge). Amber only for caution, muted red only for mistakes. No pastel fills; every colour paired with an icon or word.
- **Buttons:** dark rounded pills with icon + word (e.g. "Study", "Pause"), same style everywhere.
- Rounded corners everywhere (one radius for panels, one for buttons), soft shadow so panels lift off the 3D scene, never blend into it.
- Contrast checked (text at least 4.5:1 against its panel); larger type; consistent spacing.
- Approved on a mock-up before it is applied in Unity.

**Instruction display**
- A fixed **goal line** at the top ("Goal: set the supply to 6.0 V").
- The **current action** as a short label beside the object it concerns, with an arrow; disappears when done.
- **Why?** and **Hint** buttons in one fixed place; the full procedure stays one tap away in Study.
- Chemistry: replace the left stack and right column with this layout and a context bar that shows only the controls for the current step (e.g. during heating: Stir (hold), Heat, Mark observation).

### Phase 3 — Learning, not motions (both)
*Revised 7 Dec: in Guided the "Predict" examples below become narrated explanations shown while the learner acts (e.g. "Sliding right adds wire, so the current falls — watch the ammeter"); the questions themselves move to Assessment.*
**14.1 examples**
- *Predict:* before the first reading — "If you double the voltage, what happens to the current?" Before moving the rheostat — "Sliding right adds wire to the circuit. Will the ammeter go up or down?"
- *Consequence:* ammeter wired across the nichrome → reading spikes and the meter beeps "overload"; voltmeter in series → current near zero; key left closed → wire visibly warms and the readings drift; dial on AC → reads nonsense.
- *Notice:* after three readings — "Divide V by I for each row. What do you notice?" before the conclusion is offered.
- Replace "Set to 50 Ω" with goals: "Make the current smaller than your first reading."
- Fade the rings after the first two wires; Hint shows the next wire on the diagram.

**Chemistry examples**
- *Predict:* "Will naphthalene melt at one exact temperature or over a small range?" before heating; "What happens if you heat fast?" before the heat slider.
- *Consequence:* heating fast → the thermometer lags and the recorded melting point comes out high, shown on a small graph of bath vs sample temperature; no stirring → uneven bath, readings jump; loosely packed sample → melting looks smeared; sample above water → never melts.
- *Notice:* after Trial 1 — "Your first-liquid and fully-liquid readings are 1 °C apart. Is that a pure sample?"
- Learning checks move into these moments; the separate quiz pop-ups go.

### Phase 4 — Reading instruments and the workbook (both)
- 14.1: the learner reads each meter and types the value; feedback explains units and decimals. The table fills from what they typed. Mean and R to 2 d.p.
- Chemistry: the learner reads the thermometer scale at the moment they mark an observation (zoomed scale, type the value); the captured value is kept for checking and never typed twice.
- Workbook auto-fills copy-work (name, date, aim, apparatus) and keeps only thinking questions; guided prompts beside each written field.
- Results become a short visual summary: readings vs reference, one "what went well", one "do this better next time" that points at the step.

### Phase 5 — Chemistry bench fixes
- **Sample and thermometer side by side** during heating (split view or picture-in-picture), so first liquid and temperature are seen together.
- Trial 2 offered immediately after Trial 1 with a clear summary.
- From the backlog, verified one by one with screenshots: scrolling, page layers, flame at the burner mouth, visible packing, white crystalline sample before grinding.

### Phase 6 — Bench layout and touch (14.1 first, then chemistry tools)
- **Spread the apparatus out** in a logical circuit order with clear gaps, so leads have room and views with wires look tidy.
- **Wiring for real fingers:**
  - a magnifier bubble above the finger while dragging, showing the lead end and the nearby posts;
  - the lead end is drawn a little above the fingertip, not under it;
  - the nearest valid post highlights and the lead snaps to it when the finger is close; a generous invisible touch area round each post;
  - the camera moves in automatically to the two pieces of apparatus being joined;
  - tap-then-tap stays as an alternative to dragging.
- Larger framing of meters and posts at every aspect.
- Shorter equipment introduction: learn each item the first time it is used instead of seven taps up front.

### Phase 7 — Full verification and phone build
- Full Guided and Assessment runs of both, all aspects, save/resume, back button, second run.
- `Logs/` report and screenshots for each check.
- A test APK for Saleha's phone with a checklist; results recorded as user-reported.
- Optional: a short think-aloud session with one or two beginners (what they understood, where they got stuck).

## What stays the same
Punjab method, numbers and two-trial rule; Assessment scoring; save files (old saves keep loading or are migrated); the existing visual style; integration hooks marked `INTEGRATION (Tajarbagah)`; nothing outside `Assets/_Sal`.

## Progress log

### 7 Dec 2026 — Phase 0 done, Phase 1 mostly done, style prototype
**Files (all in `Assets/_Sal`):**
- New `Editor/` (Editor-only `VirtualLab.Sal.Editor`): `OhmBenchSmoke`, `OhmFlowSmoke`, `NaphthaleneUsabilityValidation` (+ its `Snapshot`), `AllPracticalValidation` — ported from the stand-alone project; open scenes directly, return through `MainMenu_Azm`, wait for the app's scene fade, write to `Logs/SalValidation` (not committed). `SalGameViewSize` selects 16:9 / 20:9 / 4:3 and makes Play render in the Game view (the Device Simulator had been squashing captures to 2658×960).
- `PracticalUiStyle.Navigation`: graphite top bar with rounded icon + word buttons; hidden buttons collapse. New `TopBarReserve` keeps the 3D view below the bar. Graphite panel/button helpers.
- Back button: `OhmBench.Back()` and `NaphthalenePracticalSession.Back()` (close page → leave close-up → pause; pause has Resume and a saved exit). Ohm pause page gained "Leave practical (saved)". `TajarbagahBackButton` calls them.
- Prototype: `OhmGuideHud` (instruction box, step badge, rings — shared by both practicals) in graphite + ice blue; ring meaning white = touch here, ice blue = put it here; "mint circle" wording changed to "blue circle" (Ohm and chemistry).

**Checks (Unity 6000.3.24f1, Game view, integrated project):**
| Check | Result |
|---|---|
| Baseline before changes | Ohm flow PASS at 16:9, 20:9, 4:3; chemistry full 441/441 at 16:9; chemistry bench 136/136 at 20:9 and 4:3 |
| Ohm bench check | PASS |
| Ohm full flow after top bar + prototype (16:9) | PASS |
| Chemistry bench after top bar (16:9) | PASS 136/136 on rerun. One earlier run stopped at "Empty lets students recover from overfilling" (button not yet shown that frame); not reproduced — watch for it. The rule "lab renders across the full display" was updated to "below the top bar". |
| Back button, Ohm (manual in Play) | Bench → Pause (Leave shown) → Resume; closes Procedure; close-up → bench overview |
| Back button, chemistry (manual in Play) | Closes Study; pauses (time scale 0) and resumes; closes Workbook |
| Phone | Not run |

**Left in Phase 1:** 4:3 close-ups crop the plug key / nichrome board (moved to Phase 6 bench layout); calculator prefab font (prefab not used at runtime). **Next:** Saleha's verdict on the prototype, then Phase 2 roll-out (all buttons and panels, chemistry right-hand controls, 3D green placement ghosts → ice blue with matching wording).

### 7 Dec 2026 — Design decisions (Saleha, after the prototype)
Feedback on the prototype: the two practicals and their screens (start screen, Study/Workbook pages, bench) use completely different styles; the instruction panels overload students, who skip them; the dark top strip is not good.

Chosen:
- **Instructions:** A one-line coach at the bottom **plus** B short labels on the apparatus, with a highlight or pointer arrow on the apparatus in use. No instruction box. "Why?" on demand (ⓘ on the line).
- **Placing apparatus:** bring the object near its place; when it enters the trigger area it is taken over and an animation places / moves it into position (no exact dropping needed).
- **Steps:** automatic within a stage (short tick confirmation); a ~2-second stage intro (name + one-line reason) between stages, then it shrinks into the progress bar. Nothing pauses the experiment.
- **Top bar:** removed. One round menu button in the corner (Study, Workbook, Pause, All practicals, Appearance). Slim progress bar at the top.
- **Theme:** one style for every screen of both practicals, offered in **Light** (white frosted cards, deep-blue accent) and **Dark** (graphite cards, ice-blue accent); the student chooses in the menu (saved under a `Sal.` key; default Light). Respect the app's existing settings: Reduce motion (placement animations become instant) and Large text.
- **Teaching board (added 7 Dec):** an in-world board on the lab's back wall, always in view in the bench view with the apparatus in front of it, showing the current stage's instruction and a **2D line diagram** animating the step (textbook style, drawn once per stage, light on phones). If it looks too cluttered in Unity, fall back to an on-screen board that opens at each stage start and then docks as a small thumbnail (tap to replay). In close-ups, where the wall is out of view, the docked thumbnail is shown.
- **Camera (added 7 Dec), both practicals:** square to the bench (no yaw offset; chemistry Step 1 view was 2.5° off), gentler downward angle (about 15–20°) for bench views, slightly further back with a narrower view so verticals stay upright; steep angles only for top-down close-ups (e.g. mortar). Diagnosis: no camera roll in the scene; the "tilt" came from the 2.5° yaw plus a 26.5° pitch from about 0.9 m with a 44° field of view.

**Build order (revised):** 1) shared style kit (Light/Dark, menu button, progress bar) → 2) start screens and pages → 3) camera rules → 4) teaching board with 2D diagrams + coach line + apparatus labels/arrows + stage intros (remove old instruction box) → 5) trigger-area placement with animation → 6) full checks, both themes, test APK.

### 7 Dec — Step 1 (shared style kit) done
- Added `SalTheme` (Light/Dark palettes, saved in PlayerPrefs `Sal.Appearance`, Light default) and `SalThemed` (live recolour on switch).
- `PracticalUiStyle.Navigation` is now one round menu button (top right) opening a card: the practical's pages, All practicals, Pause, and "Dark mode: on/off". Tap outside closes it. Item names unchanged (`CornerNavigation/<name>`).
- Removed the dark top strip and `TopBarReserve`; the camera uses the full screen again.
- Step badge + progress marks, coach card, Why button and the chemistry View button follow the theme. Menu icons are tinted in the theme's ink.
- Tests open the menu before clicking a menu item; the chemistry "Empty" step now waits for the button (was flaky).
- Checks (Editor, Play Mode): Ohm full flow PASS (Light 16:9, Dark 20:9); chemistry bench 136/136 PASS (Light and Dark, 16:9).
- Not yet done: 4:3 runs, device/APK check, the other chemistry buttons (Use sample, heating) still old teal — moved to step 2 with the pages.

### 7 Dec — Step 2 (start screens and pages) done
- `SalTheme` gained Sheet, Inset, Page, Highlight and Warning roles, and `SalThemeRoot`: switching Light/Dark recolours every open screen live.
- Shared colours now come from the theme: `PracticalUiStyle` (Panel, Document, ButtonFace, Selected, Entry, EntryHighlight, Ink), `OhmSheet` (Paper, Note, Neutral, Rule, Accent, Ink) and the chemistry Navy/Teal/White.
- Pages (Study, Workbook, Readings, Ohm workbook, circuit diagram, procedure, quiz, pause, results, start screens): pinned cream paper on brown board → one rounded sheet with a thin edge; no pins, no glass sheen.
- Buttons: quiet grey by default; main action (Begin guided, Resume, Start at the bench, Assign result, Continue, Submit) and the selected tab/view in accent blue. Bench actions (Use sample, Confirm…) are accent; Light/Heat/Switch off keep a flame orange with white text.
- Circuit diagram: main loop = ink, voltage branch = accent, "start here" = amber.
- Checks (Editor Play Mode, 16:9): Ohm full flow PASS in Light and Dark; chemistry full experience 441/441 PASS (Light); live switch Light→Dark on the chemistry start screen and Study page checked by screenshot.
- Open: Results page layout (still a long text list), "green destinations" wording and green ghosts, 4:3 and device check.

### 7 Dec — Steps 3–6 and Phases 3–7
**Step 3 · Camera rules.** All chemistry shots square to the bench (no yaw, no roll). Bench-wide shots: camera 22° above the
work, looking down a gentle 15° (`CameraDirector.Square/Lift/SameWidth`), narrower lens from further back; top-down
close-ups (mortar, capillary) stay steep. Ohm bench: 18°, 40° lens, square, 12% closer (Phase 6). Reduce motion = no glides.
**Step 4 · One instruction system (Phase 2).** Badge = step + fixed goal line + progress; coach line at the bottom (one
action, "i" for why, the step's action button); short verb labels on the touch/target circles; 2-second stage intro
with a tick for the finished stage; teaching board on the back wall (title, why/think note, animated 2D line diagram per
step, `SalStepDiagrams`), drawn only when readable, otherwise a docked copy under the badge. Old instruction box removed.
**Step 5 · Placement.** Guided: bringing an item near its outline hands over and it settles with a lift-and-set animation
(chemistry `DragController.CaptureZone`; Ohm leads seat on the highlighted post). Assessment keeps precise drops.
Outlines are ice blue; "green destinations" wording replaced.
**Phase 3 · Learning.** Ohm checks are asked in Assessment only (10, incl. a prediction before the first reading);
Guided shows them on the board ("Predict:", "You saw it:", "Think:"). Wrong Guided leads explain the consequence
(ammeter across the wire → supply trips; voltmeter in the loop → no current; + to − → short). Chemistry: Guided board
asks for a prediction at heating and shows what was seen; Assessment shows a prediction card beside the bench (does not
stop heating) and the result page compares it. Help fades: after 3 of a repeated task (and in Trial 2) labels and arrows
step back; rings stay.
**Phase 4 · Readings and results.** Chemistry readings typed once (readings sheet); the workbook shows them read-only.
Result page opens with a visual summary (point in large type, verdict against the expected range, temperature strip
with each trial over the expected band, the key technique line). Ohm calculator results to 2 dp (mean 15.07).
**Phase 5 · Chemistry bench.** Live thermometer close-up beside the sample during heating (student reads the scale);
Trial 2 offered straight away (coach line, readings sheet button, workbook button) once both readings are in.
**Phase 6 · Ohm bench.** Closer framing, larger post/socket touch areas (tap 3.8%, drop 5.2% of screen height), Step 1
tour can be skipped, and each item is introduced on the board when first used if the tour was skipped.
**Checks (Editor Play Mode):** Ohm full flow PASS (16:9); chemistry full experience 441/441 (16:9); chemistry bench
136/136 at 16:9, 20:9 and 4:3; screenshots in Light and Dark at 16:9, 20:9, 4:3. Ohm full flow also PASS at 4:3 and 20:9. Not run: real phone (APK), novice sessions.

## Feedback round 2 (2026-12-07)

User feedback from the full-project APK test, and what changed:

| Feedback | Change |
|---|---|
| 14.1: everything close together; hard to move a lead end with larger fingers | Guided: the camera moves in on the two posts of each lead (`OhmBench.WireView`), so posts are several times larger. Both modes: while a lead is held, its end jumps to the nearest post within 10% of screen height and that post is circled with "Let go to connect" (`OhmWiring.HoverTarget`); release connects there. Tap area 3.8% → 5%, drop area 5.2% → 7.5%, guided capture 7% → 10%. |
| Lead cleaning too fast, hidden, runs in the background as the next step starts | Top-down close-up of the tray (`CleanView`). The learner rubs the tip back and forth (4 rubs counted, tip turns from dull to shiny, scrape sound); releasing on the paper finishes the rubs slowly (0.55 s each). The shiny tip is held for 1.4 s before the step moves on. |
| Completion pop-up between steps; little is retained | No pop-up. The board is now a wall chalkboard (wood frame, ledge, chalk) with a checklist of all steps (done / current / to come) and a "Step N done · name" line plus what to remember, which stays up during the next step. The screen step badge was removed; the docked copy shows the step, progress dots, diagram and the done line. Both practicals. |
| Circuit diagram should be available again and again | "Circuit diagram" button beside the menu once the diagram is complete; opens view-only (no undo/edits). |
| Chemistry: say where the heat control is and to what temperature | Guided heating lesson (`PracticalHeatLessonUI`): open Heat (bottom right), set 4 °C/min, hold Stir and heat until the thermometer reads 75 °C, then slow to 1 °C/min. Each screen control is circled in blue with a Tap/Drag label beside it. |
| No separate thermometer close-up | Live thermometer inset removed. |
| Teach the zoom/view options explicitly, slowly | First trial: Thermometer view → View → + → − → View pad → Sample → Bench, one action at a time, with a reason for each; parts 2–6 can be skipped with Next. Trial 2 repeats only the heating part. Assessment unchanged. |

Checks run in the Editor (Play Mode): Physics 14.1 complete flow PASS at 16:9, 20:9 and 4:3; 14.1 bench PASS; chemistry full experience 441/441; chemistry bench and tap 136/136. Test edits: wait for the slower lead cleaning; "Why?" is optional during the heating lesson (reason shown inline); wait up to 10 frames for the refill button (was intermittently checked one frame early). Not verified: phone/APK, real fingers on a phone, novice users.
