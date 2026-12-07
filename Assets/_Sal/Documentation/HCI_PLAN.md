# HCI plan — Physics 14.1 (Ohm's law) and Chemistry 5.1 (melting point)

Written 7 Dec 2026 for the integrated Tajarbagah project (`Assets/_Sal`, branch `sal/integrate2.0`).
Status: **proposal — nothing in either practical changes until Saleha approves a phase.**

Physics 14.2 is kept out of this project for now (integration-ready copy: `fyp/Physics142_integration_version`).

## Where this comes from

- Saleha's feedback on 14.2: *"I learned nothing, I just performed the motions; the instruction panel on the left adds nothing."* The same pattern exists in 14.1 and chemistry, so the fix is shared.
- `PRACTICAL_ISSUES.md` (chemistry backlog, 19 Oct) and the agreed list from the 14.2 planning (workbook auto-fill, 2 d.p., labelled icons, larger framing; chemistry sample and thermometer side by side, fewer controls, no re-entry of captured temperatures).
- Review of 29 Unity captures of both practicals (Nov–Dec) and a current capture in the integrated project.
- Team guide rules (back button, 16:9 / 20:9 / 4:3, no shared-file edits).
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

- **Predict → observe → explain** at the moments that matter, using the learner's own bench.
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
- A fresher palette with clear meaning: light, near-white cards with dark text for reading; one bright accent (teal-green) for "do this"; amber for "careful"; coral for "mistake"; violet for "think / predict". Every colour is paired with an icon or word.
- Rounded corners everywhere (one radius for panels, one for buttons), soft shadow so panels lift off the 3D scene, never blend into it.
- Contrast checked (text at least 4.5:1 against its panel); larger type; consistent spacing.
- Approved on a mock-up before it is applied in Unity.

**Instruction display**
- A fixed **goal line** at the top ("Goal: set the supply to 6.0 V").
- The **current action** as a short label beside the object it concerns, with an arrow; disappears when done.
- **Why?** and **Hint** buttons in one fixed place; the full procedure stays one tap away in Study.
- Chemistry: replace the left stack and right column with this layout and a context bar that shows only the controls for the current step (e.g. during heating: Stir (hold), Heat, Mark observation).

### Phase 3 — Learning, not motions (both)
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
