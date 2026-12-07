using System;
using UnityEngine;
using UnityEngine.UI;

namespace VirtualLab.Physics141
{
    internal sealed class OhmGuideHud
    {
        // HCI 2026-12: white ring = touch here, ice-blue ring = put it here (same in Light and Dark).
        // Panels and text follow SalTheme; progress marks use the theme's accent and ink.
        static readonly Color Gold = SalTheme.TouchRing;
        static readonly Color Mint = SalTheme.TargetRing;
        static Color Done => SalTheme.Get(SalTheme.Role.Accent);
        static Color Current => SalTheme.Get(SalTheme.Role.Ink);
        static Color Unfilled { get { var c = SalTheme.Get(SalTheme.Role.Muted); c.a = .35f; return c; } }
        readonly RectTransform safe, card, ringLayer, badge, summary, explanationRow, footer, promptDock;
        readonly RectTransform[] directionStrokes = new RectTransform[3];
        readonly Text step, title, cue, detail, count, actionLabel, whyLabel;
        readonly Button action, why;
        readonly Image[] milestones;
        readonly OhmGuideRing[] rings = new OhmGuideRing[8];
        readonly Bounds[] apparatus;
        readonly Rect[] occupied;
        Action onAction;
        int visibleRings, previousStage;
        float flashUntil;
        bool hasFocus, showWhy, inlineExplanation, showDirection, layoutDirty = true;
        Vector2 focus;
        Vector3 previousPosition;
        Quaternion previousRotation;
        Rect previousSafe;
        float previousFov;

        internal OhmGuideHud(RectTransform safe, Bounds[] apparatus, int stages = 8, RectTransform promptDock = null)
        {
            // HCI 2026-12 (step 4): one instruction system for both practicals.
            //  • Badge (top left): "Step n of N", the step's goal as a fixed line, and progress marks.
            //  • Coach line (bottom): the one current action, an "i" button for why, and the step's action button.
            //  • Short labels on the touch and target circles; an arrow shows drag direction.
            //  • A 2-second stage intro (non-blocking) with a tick for the stage just finished.
            // promptDock is no longer used for layout (kept so callers compile).
            this.safe = safe;
            this.promptDock = null;
            this.apparatus = apparatus;
            milestones = new Image[stages];
            occupied = new Rect[apparatus.Length];
            ringLayer = OhmUi.Rect(safe, "Guided highlights", 0, 0, 1, 1);
            for (int i = 0; i < directionStrokes.Length; i++)
            {
                var stroke = OhmUi.Rect(ringLayer, "Drag direction", .5f, .5f, .5f, .5f);
                OhmUi.Paint(stroke, Mint, false);
                directionStrokes[i] = stroke;
            }
            for (int i = 0; i < rings.Length; i++)
            {
                var rect = OhmUi.Rect(ringLayer, "Guide ring " + (i + 1), .5f, .5f, .5f, .5f);
                rings[i] = rect.gameObject.AddComponent<OhmGuideRing>();
                rings[i].Configure();
                rect.gameObject.SetActive(false);
            }
            for (int i = 0; i < ringLabels.Length; i++)
            {
                var pill = OhmUi.Rect(ringLayer, i == 0 ? "Touch label" : "Target label", .5f, .5f, .5f, .5f);
                PaintCard(pill);
                ringLabels[i] = SalTheme.Apply(Label(pill, i == 0 ? "Touch label text" : "Target label text", 0, 0, 1, 1, SalAccess.Text(19), Color.white),
                    i == 0 ? SalTheme.Role.Ink : SalTheme.Role.Accent);
                ringLabels[i].alignment = TextAnchor.MiddleCenter;
                ringLabels[i].fontStyle = FontStyle.Bold;
                pill.gameObject.SetActive(false);
            }

            badge = OhmUi.Rect(safe, "Experiment progress badge", 0, 1, 0, 1);
            badge.pivot = new Vector2(0, 1);
            badge.anchoredPosition = new Vector2(24, -18);
            badge.sizeDelta = new Vector2(330, 86);
            PaintCard(badge);
            step = SalTheme.Apply(Label(badge, "Stage", .06f, .66f, .94f, .95f, 18, Color.white), SalTheme.Role.Muted);
            title = SalTheme.Apply(Label(badge, "Current task title", .06f, .27f, .94f, .68f, SalAccess.Text(23), Color.white), SalTheme.Role.Ink);
            title.fontStyle = FontStyle.Bold;
            for (int i = 0; i < milestones.Length; i++)
            {
                float x = .06f + .88f / stages * i;
                milestones[i] = OhmUi.Paint(OhmUi.Rect(badge, "Experiment step " + (i + 1), x, .11f, x + .88f / stages - .012f, .17f),
                    Unfilled, false);
            }

            card = OhmUi.Rect(safe, "Current task", .5f, 0, .5f, 0);
            card.pivot = new Vector2(.5f, 0);
            PaintCard(card);
            summary = OhmUi.Rect(card, "Prompt summary", 0, 0, 1, 0);
            cue = SalTheme.Apply(Label(summary, "Current instruction", 0, 0, 1, 1, SalAccess.Text(25), Color.white), SalTheme.Role.Ink);
            cue.alignment = TextAnchor.MiddleLeft;
            count = SalTheme.Apply(Label(summary, "Task count", 0, 0, 1, 1, 18, Color.white), SalTheme.Role.Muted);
            count.alignment = TextAnchor.MiddleRight;

            explanationRow = OhmUi.Rect(card, "Prompt explanation", 0, 1, 1, 1);
            detail = SalTheme.Apply(Label(explanationRow, "Why this connection", 0, 0, 1, 1, SalAccess.Text(21), Color.white), SalTheme.Role.Muted);
            detail.alignment = TextAnchor.UpperLeft;
            footer = OhmUi.Rect(card, "Prompt controls", 1, 0, 1, 0);
            footer.pivot = new Vector2(1, 0);
            why = OhmUi.Button(footer, "Why?", 0, 0, 0, 1, ToggleExplanation);
            whyLabel = why.GetComponentInChildren<Text>();
            action = OhmUi.Button(footer, "Task action", 0, 0, 1, 1, () => onAction?.Invoke());
            actionLabel = action.GetComponentInChildren<Text>();
            PracticalUiStyle.StyleGraphiteButton(why, false);
            PracticalUiStyle.StyleGraphiteButton(action, true);
            whyLabel.fontStyle = FontStyle.Bold;
            whyLabel.resizeTextForBestFit = false;
            whyLabel.fontSize = 24;

            intro = OhmUi.Rect(safe, "Stage intro", .5f, 1, .5f, 1);
            intro.pivot = new Vector2(.5f, 1);
            intro.anchoredPosition = new Vector2(0, -120);
            intro.sizeDelta = new Vector2(560, 118);
            PaintCard(intro);
            introGroup = intro.gameObject.AddComponent<CanvasGroup>();
            introGroup.blocksRaycasts = introGroup.interactable = false;
            introDone = SalTheme.Apply(Label(intro, "Stage intro done", .05f, .70f, .95f, .94f, 18, Color.white), SalTheme.Role.Accent);
            introDone.alignment = TextAnchor.MiddleCenter;
            introStep = SalTheme.Apply(Label(intro, "Stage intro step", .05f, .48f, .95f, .70f, 18, Color.white), SalTheme.Role.Muted);
            introStep.alignment = TextAnchor.MiddleCenter;
            introTitle = SalTheme.Apply(Label(intro, "Stage intro title", .05f, .08f, .95f, .48f, SalAccess.Text(30), Color.white), SalTheme.Role.Ink);
            introTitle.alignment = TextAnchor.MiddleCenter;
            introTitle.fontStyle = FontStyle.Bold;
            intro.gameObject.SetActive(false);

            void PaintCard(RectTransform rect)
            {
                PracticalUiStyle.StyleGraphitePanel(OhmUi.Paint(rect, Color.white, false));
            }
        }

        // ---- HCI 2026-12 step 4 additions ----
        readonly Text[] ringLabels = new Text[2];
        readonly RectTransform intro;
        readonly CanvasGroup introGroup;
        readonly Text introDone, introStep, introTitle;
        float introUntil;
        string touchLabel, targetLabel;

        /// <summary>A "Think" or "Predict" note shown on the board instead of the reason (Guided teaching moments).</summary>
        internal string BoardNote;
        /// <summary>Help fades: after the first attempts of a repeated task the labels and arrows step back.</summary>
        internal bool FadeHelp;
        bool fadedByProgress;

        /// <summary>Teaching board (in-world, with a docked copy). It carries the step, the checklist of all steps and
        /// the "step done" line, so the screen keeps only the coach line.</summary>
        internal SalTeachingBoard Board;
        /// <summary>Short names of every step, in order, for the board's checklist.</summary>
        internal string[] StageNames;
        /// <summary>What to remember from a finished step (shown on the board during the next step); null = last reason.</summary>
        internal Func<int, string> Takeaway;
        /// <summary>Optional left/right limits (0–1 of the safe width) for the coach line, e.g. between side button columns.</summary>
        internal Vector2? CoachSpan;
        /// <summary>Keeps circle labels while a lesson is being taught (no fading by progress).</summary>
        internal bool KeepHelp;
        bool boardSteps;
        string stageReason;
        /// <summary>Picks the board's line diagram for a step heading.</summary>
        internal Func<string, Action<SalLineDiagram, float>> DiagramFor = SalStepDiagrams.ForOhm;
        /// <summary>Optional short labels for the touch and target circles; null = derived from the instruction.</summary>
        internal void SetRingLabels(string touch, string target) { touchLabel = touch; targetLabel = target; }

        static readonly string[] Verbs = { "Drag", "Tap", "Turn", "Press", "Hold", "Move", "Put", "Open", "Read", "Slide", "Touch", "Choose", "Wait" };

        string DefaultTouchLabel()
        {
            // The action verb that starts a sentence of the instruction ("The tripod is on the table. Drag it…" → Drag).
            foreach (var sentence in (cue.text ?? "").Split('.', '!', '?'))
            {
                string first = sentence.Trim().Split(' ')[0].Trim(',', ':');
                foreach (var verb in Verbs) if (string.Equals(first, verb, StringComparison.OrdinalIgnoreCase)) return verb;
            }
            return "Here";
        }

        void ShowIntro(int stage, string heading, bool finishedPrevious)
        {
            introDone.text = finishedPrevious ? $"✓  Step {stage - 1} done" : "";
            introStep.text = $"Step {stage} of {milestones.Length}";
            introTitle.text = heading;
            introUntil = Time.unscaledTime + 2f;
            intro.gameObject.SetActive(true);
            intro.SetAsLastSibling();
            introGroup.alpha = 1;
        }

        void UpdateIntro()
        {
            if (!intro.gameObject.activeSelf) return;
            float left = introUntil - Time.unscaledTime;
            if (left <= 0) { intro.gameObject.SetActive(false); return; }
            if (!SalAccess.ReduceMotion) introGroup.alpha = Mathf.Clamp01(left / .35f);
        }

        static Text Label(Transform parent, string name, float l, float b, float r, float t, int size, Color color)
        {
            var text = OhmUi.Label(parent, "", l, b, r, t, size);
            text.name = name;
            text.color = color;
            text.alignment = TextAnchor.MiddleLeft;
            return text;
        }

        internal void Show(bool visible)
        {
            card.gameObject.SetActive(visible);
            // HCI 2026-12 (feedback round 2): with a board, the step badge and its progress marks live on the board.
            badge.gameObject.SetActive(visible && Board == null);
            ringLayer.gameObject.SetActive(visible);
            if (!visible) intro.gameObject.SetActive(false);
            Board?.SetHidden(!visible);
            layoutDirty = true;
        }

        internal void ShowPrompt(bool visible)
        {
            if (card.gameObject.activeSelf == visible) return;
            card.gameObject.SetActive(visible);
            layoutDirty = true;
        }

        internal void Present(int stage, string heading, string instruction, int done, int total,
            string units, string button = null, Action callback = null, string context = "", bool showContext = false)
        {
            if (detail.text != context || previousStage != stage) showWhy = false;
            inlineExplanation = showContext && context.Length > 0;
            bool finished = stage == milestones.Length && total > 0 && done == total;
            if (Board != null && !boardSteps && StageNames != null)
            {
                Board.SetSteps(StageNames);
                boardSteps = true;
            }
            if (stage != previousStage)
            {
                flashUntil = Time.unscaledTime + .5f;
                // No pop-up between steps: the finished step is ticked on the board and what it taught stays written there.
                if (Board == null && stage > 0) ShowIntro(stage, heading, stage > 1 && stage > previousStage);
                else if (Board != null && stage > previousStage && previousStage > 0)
                {
                    string name = StageNames != null && previousStage <= StageNames.Length ? StageNames[previousStage - 1] : "";
                    Board.ShowDone($"Step {previousStage} done · {name}", Takeaway?.Invoke(previousStage) ?? stageReason);
                }
                else if (Board != null && stage < previousStage) Board.ShowDone(null, null);
                stageReason = null;
            }
            if (context.Length > 0) stageReason = context;
            previousStage = stage;
            step.text = stage == 0 ? "PHYSICS 14.1" : $"Step {stage} of {milestones.Length}";
            // The coach line says what to do; the board shows the step, why it matters and a diagram of the action.
            Board?.Present(stage, milestones.Length, heading,
                !string.IsNullOrEmpty(BoardNote) ? BoardNote : context.Length > 0 ? context : instruction, DiagramFor(heading), finished);
            // After three of a repeated task (wires, readings), the circle labels and drag arrow step back; rings stay.
            fadedByProgress = !KeepHelp && total >= 4 && done >= 3;
            title.text = heading;
            cue.text = instruction;
            detail.text = context;
            count.text = total > 0 ? $"{done} of {total} {units}" : "";
            why.gameObject.SetActive(context.Length > 0 && !inlineExplanation);
            onAction = callback;
            action.gameObject.SetActive(button != null);
            if (button != null)
            {
                action.name = button;
                actionLabel.text = button;
            }
            for (int i = 0; i < milestones.Length; i++)
            {
                milestones[i].gameObject.SetActive(stage > 0);
                milestones[i].color = i + 1 < stage || stage == milestones.Length && done == total ? Done
                    : i + 1 == stage ? Current : Unfilled;
            }
            ApplyExplanation();
        }

        void ToggleExplanation()
        {
            showWhy = !showWhy;
            ApplyExplanation();
        }

        void ApplyExplanation()
        {
            explanationRow.gameObject.SetActive(inlineExplanation || showWhy && why.gameObject.activeSelf);
            whyLabel.text = showWhy ? "×" : "i";
            LayoutCoach();
            layoutDirty = true;
        }

        // Coach line: [instruction ........ count] [i] [action]
        void LayoutCoach()
        {
            bool hasWhy = why.gameObject.activeSelf, hasAction = action.gameObject.activeSelf;
            float actionWidth = hasAction ? Mathf.Clamp(actionLabel.preferredWidth + 44, 150, 300) : 0;
            var whyRect = (RectTransform)why.transform;
            var actionRect = (RectTransform)action.transform;
            whyRect.anchorMin = whyRect.anchorMax = new Vector2(0, .5f);
            whyRect.pivot = new Vector2(0, .5f);
            whyRect.sizeDelta = new Vector2(48, 48);
            whyRect.anchoredPosition = Vector2.zero;
            actionRect.anchorMin = actionRect.anchorMax = new Vector2(1, .5f);
            actionRect.pivot = new Vector2(1, .5f);
            actionRect.sizeDelta = new Vector2(actionWidth, 50);
            actionRect.anchoredPosition = Vector2.zero;
            float footerWidth = (hasWhy ? 48 : 0) + (hasWhy && hasAction ? 10 : 0) + actionWidth;
            footer.gameObject.SetActive(hasWhy || hasAction);
            footer.sizeDelta = new Vector2(footerWidth, CoachHeight);
            footer.anchoredPosition = new Vector2(-12, 0);
            summary.offsetMin = new Vector2(18, 0);
            summary.offsetMax = new Vector2(-(footerWidth + 24), CoachHeight);
            float countWidth = string.IsNullOrEmpty(count.text) ? 0 : Mathf.Min(170, count.preferredWidth + 8);
            count.rectTransform.anchorMin = new Vector2(1, 0);
            count.rectTransform.anchorMax = Vector2.one;
            count.rectTransform.offsetMin = new Vector2(-countWidth, 0);
            count.rectTransform.offsetMax = Vector2.zero;
            cue.rectTransform.offsetMax = new Vector2(-countWidth - 8, 0);
            cue.resizeTextForBestFit = true;
            cue.resizeTextMinSize = 17;
            cue.resizeTextMaxSize = SalAccess.Text(25);
            explanationRow.offsetMin = new Vector2(18, -(ExplanationHeight - 4));
            explanationRow.offsetMax = new Vector2(-18, -8);
            float width = card.sizeDelta.x > 1 ? card.sizeDelta.x : CoachWidth(safe.rect);
            card.sizeDelta = new Vector2(width, PromptHeight());
            if (card.anchoredPosition.y < 16) card.anchoredPosition = new Vector2(card.anchoredPosition.x, 16);
        }

        const float CoachHeight = 70, ExplanationHeight = 74;

        internal void BeginRings()
        {
            visibleRings = 0;
            hasFocus = false;
            showDirection = false;
        }

        internal void EndRings(Camera camera, bool atBench, bool holdPosition)
        {
            bool fading = FadeHelp || fadedByProgress;
            foreach (var stroke in directionStrokes)
                if (stroke.gameObject.activeSelf != (showDirection && !fading)) stroke.gameObject.SetActive(showDirection && !fading);
            for (int i = 0; i < rings.Length; i++)
            {
                bool visible = (visibleRings & 1 << i) != 0;
                if (rings[i].gameObject.activeSelf != visible) rings[i].gameObject.SetActive(visible);
            }
            UpdateRingLabels();
            UpdateIntro();
            if (!card.gameObject.activeInHierarchy) return;
            if (badge.gameObject.activeInHierarchy && previousStage > 0 && milestones[previousStage - 1].color != Done)
            {
                float flash = Mathf.Clamp01((flashUntil - Time.unscaledTime) / .5f);
                milestones[previousStage - 1].color = Color.Lerp(Current, Done, flash * .7f);
            }
            if (holdPosition) return;
            var view = camera.transform;
            if (!layoutDirty && safe.rect == previousSafe && view.position == previousPosition
                && view.rotation == previousRotation && camera.fieldOfView == previousFov) return;
            previousSafe = safe.rect;
            previousPosition = view.position;
            previousRotation = view.rotation;
            previousFov = camera.fieldOfView;
            layoutDirty = false;
            PlacePrompt(camera, atBench);
        }

        internal void Ring(int index, Camera camera, Vector3 world, float diameter, bool destination = false, bool draw = true)
        {
            var screen = camera.WorldToScreenPoint(world);
            if (promptDock != null && !camera.pixelRect.Contains(screen)) return;
            RingAt(index, screen, diameter, destination, draw);
        }

        /// <summary>A ring around an on-screen control (e.g. the Heat button), so screen buttons are taught like apparatus.</summary>
        internal void RingOnScreen(int index, RectTransform control, float diameter, bool destination = false)
        {
            if (control == null || !control.gameObject.activeInHierarchy) return;
            // Drawn above the screen buttons and pop-ups it points at.
            if (ringLayer.GetSiblingIndex() != ringLayer.parent.childCount - 1) ringLayer.SetAsLastSibling();
            var centre = control.TransformPoint(control.rect.center);
            RingAt(index, (Vector3)RectTransformUtility.WorldToScreenPoint(null, centre) + Vector3.forward, diameter, destination, true);
            // Blue reads against the light buttons; the label still says Tap or Drag.
            rings[index].color = Mint;
            // The label goes beside the control (towards the screen centre) so it never hides the control's own text.
            if (index < 2 && (visibleRings & 1 << index) != 0)
            {
                var point = rings[index].rectTransform.anchoredPosition;
                float side = point.x > safe.rect.center.x ? -1 : 1;
                labelAt[index] = point + new Vector2(side * (diameter * .5f + 56), 0);
            }
        }

        void RingAt(int index, Vector3 screen, float diameter, bool destination, bool draw)
        {
            if (!Project(screen, out var point) || !safe.rect.Contains(point)) return;
            if (!hasFocus || index == 0)
            {
                focus = point;
                hasFocus = true;
            }
            if (!draw) return;
            var ring = rings[index];
            ring.rectTransform.anchoredPosition = point;
            float pulse = 1 + Mathf.Sin(Time.unscaledTime * 5) * .045f;
            ring.rectTransform.sizeDelta = Vector2.one * diameter * pulse;
            ring.color = destination ? Mint : Gold;
            visibleRings |= 1 << index;
            if (index < 2) { labelAt[index] = point + Vector2.up * (diameter * .5f + 22); labelDestination[index] = destination; }
        }

        readonly Vector2[] labelAt = new Vector2[2];
        readonly bool[] labelDestination = new bool[2];

        void UpdateRingLabels()
        {
            for (int i = 0; i < ringLabels.Length; i++)
            {
                bool visible = (visibleRings & 1 << i) != 0 && !(FadeHelp || fadedByProgress);
                var pill = (RectTransform)ringLabels[i].transform.parent;
                if (pill.gameObject.activeSelf != visible) pill.gameObject.SetActive(visible);
                if (!visible) continue;
                string text = labelDestination[i] ? targetLabel ?? "Put here" : touchLabel ?? DefaultTouchLabel();
                if (ringLabels[i].text != text) ringLabels[i].text = text;
                pill.sizeDelta = new Vector2(ringLabels[i].preferredWidth + 26, 34);
                pill.anchoredPosition = labelAt[i];
            }
        }

        internal void DragDirection(Camera camera, Vector3 from, Vector3 to)
        {
            if (!Project(camera.WorldToScreenPoint(from), out var start) ||
                !Project(camera.WorldToScreenPoint(to), out var end)) return;
            if (Vector2.Distance(start, end) < 52) return;
            var direction = (end - start).normalized;
            var edge = new Vector2(-direction.y, direction.x) * 6;
            var tip = end - direction * 24 + Vector2.up * 20;
            var tail = tip - direction * 14;
            Stroke(directionStrokes[0], start + direction * 24 + Vector2.up * 20, tip);
            Stroke(directionStrokes[1], tail + edge, tip);
            Stroke(directionStrokes[2], tail - edge, tip);
            showDirection = true;

            static void Stroke(RectTransform line, Vector2 a, Vector2 b)
            {
                var delta = b - a;
                line.anchoredPosition = (a + b) * .5f;
                line.sizeDelta = new Vector2(delta.magnitude + 2, 2.5f);
                line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg);
            }
        }

        void PlacePrompt(Camera camera, bool atBench)
        {
            var area = safe.rect;
            if (area.width <= 0 || area.height <= 0) return;
            float width = CoachWidth(area);
            float height = PromptHeight();
            var preferred = new Vector2(area.center.x, area.yMin);
            float minX = area.xMin + 20 + width * .5f;
            float maxX = area.xMax - 20 - width * .5f;
            if (CoachSpan is Vector2 span) minX = maxX = preferred.x = area.xMin + area.width * (span.x + span.y) * .5f;
            float minY = area.yMin + 16 + height * .5f;
            float maxY = minY + Mathf.Min(140, area.height * .14f);
            if (atBench)
                for (int i = 0; i < occupied.Length; i++) occupied[i] = ProjectBounds(camera, apparatus[i]);

            var best = new Vector2(0, minY);
            float bestScore = float.PositiveInfinity;
            for (int row = 0; row <= 2; row++)
            for (int col = 0; col <= 10; col++)
            {
                var center = new Vector2(Mathf.Lerp(minX, maxX, col / 10f), Mathf.Lerp(minY, maxY, row / 2f));
                var candidate = new Rect(center.x - width / 2, center.y - height / 2, width, height);
                float score = Mathf.Abs(center.x - preferred.x) + Mathf.Abs(center.y - minY) * 3;
                if (hasFocus && candidate.Contains(focus)) score += 20000;
                if (atBench)
                {
                    foreach (var obstacle in occupied)
                    {
                        if (!candidate.Overlaps(obstacle)) continue;
                        float overlapWidth = Mathf.Min(obstacle.xMax, candidate.xMax) - Mathf.Max(obstacle.xMin, candidate.xMin);
                        float overlapHeight = Mathf.Min(obstacle.yMax, candidate.yMax) - Mathf.Max(obstacle.yMin, candidate.yMin);
                        score += 10000 + overlapWidth * overlapHeight;
                    }
                }
                if (score >= bestScore) continue;
                bestScore = score;
                best = center;
            }
            card.sizeDelta = new Vector2(width, height);
            // The card is anchored at the bottom centre of the safe area with a bottom-centre pivot.
            card.anchoredPosition = new Vector2(best.x - area.center.x, best.y - height * .5f - area.yMin);
        }

        float CoachWidth(Rect area) => CoachSpan is Vector2 span ? area.width * (span.y - span.x) : Mathf.Min(980, area.width * .56f);

        float PromptHeight() => CoachHeight + (explanationRow.gameObject.activeSelf ? ExplanationHeight : 0);

        Rect ProjectBounds(Camera camera, Bounds world)
        {
            var min = new Vector2(float.PositiveInfinity, float.PositiveInfinity);
            var max = new Vector2(float.NegativeInfinity, float.NegativeInfinity);
            for (int i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) == 0 ? world.min.x : world.max.x,
                    (i & 2) == 0 ? world.min.y : world.max.y, (i & 4) == 0 ? world.min.z : world.max.z);
                if (!Project(camera.WorldToScreenPoint(corner), out var point)) continue;
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
            return float.IsPositiveInfinity(min.x) ? Rect.zero :
                Rect.MinMaxRect(min.x - 20, min.y - 20, max.x + 20, max.y + 20);
        }

        bool Project(Vector3 screen, out Vector2 point)
        {
            point = default;
            return screen.z > 0 && RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, screen, null, out point);
        }
    }
}
