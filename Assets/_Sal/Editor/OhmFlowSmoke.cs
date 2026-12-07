// INTEGRATION (Tajarbagah): ported from the stand-alone project. Opens the practical scene directly (the shared
// menu replaces the old launcher), returns through MainMenu_Azm, and writes reports to Logs/SalValidation (not committed).
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VirtualLab.Physics141;

[InitializeOnLoad]
public static class OhmFlowSmoke
{
    const string Active = "Physics141.FlowSmoke";
    const string Report = "Logs/SalValidation/Physics141FlowSmoke.txt";
    static readonly (int from, int to)[] Diagram = { (1, 2), (3, 4), (5, 6), (7, 9), (8, 0), (9, 11), (8, 10) };
    static readonly (string current, string voltage)[] Expected =
        { ("0.15", "2.25"), ("0.09", "1.38"), ("0.12", "1.80"), ("0.20", "3.00"), ("0.30", "4.50") };
    static readonly float[] Positions = { 25, 50, 35, 15, 5 };
    static readonly Queue<Action> Actions = new();
    static double next, deadline;
    static bool previousBackground, guided;

    static OhmFlowSmoke()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Active, false)) return;
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            Actions.Clear();
            leftPractical = false;
            EnqueueResumeAndRemoveCheck();
            EnqueueRun(true);
            Add(() => { Click("All practicals"); });
            Add(() => { OpenOhm(); });
            Add(() =>
            {
                if (Find<RectTransform>("Opening procedure") == null) throw new Loading();
                Click("Resume saved run");
            });
            Add(() => Click("Go to bench"));
            Add(() =>
            {
                Need(Bench().SupplyDisplay.text == "OFF", "Loaded with supply on");
                string save = Path.Combine(Application.persistentDataPath, "physics-14-1-smoke.json");
                var progress = JsonUtility.FromJson<OhmProgress>(File.ReadAllText(save));
                Need(progress.reviewedChecks == 0, "Guided should not stop the experiment for learning checks.");
                Click("Open workbook");
                Need(Field("Row 1 V (V)").text == "2.25", "Saved reading entry lost");
                Click("Graph");
                Need(Find<RectTransform>("Plotted point 5") != null, "Graph was not restored");
                Click("Close workbook");
                Click("All practicals");
            });
            EnqueueRun(false);
            next = EditorApplication.timeSinceStartup + 1;
            deadline = next + 210;
        };
    }

    [MenuItem("Practicals/Physics 14.1/Test complete student flow")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        for (int i = 0; i < Expected.Length; i++)
        {
            var reading = OhmCircuit.Read(OhmWiring.Reference, MeterRange.Dc10A, MeterRange.Dc20V, true, true, 6, Positions[i]);
            Need((reading.CurrentText, reading.VoltageText) == Expected[i], "Numerical checkpoint changed.");
        }
        string save = Path.Combine(Application.persistentDataPath, "physics-14-1-smoke.json");
        foreach (var suffix in new[] { "", ".bak", ".tmp" })
            if (File.Exists(save + suffix)) File.Delete(save + suffix);
        var pending = new OhmProgress
        {
            circuitTiles = 63, inspectedApparatus = 127, prepared = true,
            currentRange = MeterRange.Dc10A, voltageRange = MeterRange.Dc20V,
            diagram = Diagram.Select(link => new Lead((Terminal)link.from, (Terminal)link.to)).ToList(),
            leads = new List<Lead> { new(Terminal.SupplyPlus, Terminal.SupplyMinus) }
        };
        File.WriteAllText(save, JsonUtility.ToJson(pending));
        Directory.CreateDirectory("Logs/SalValidation");
        EditorSceneManager.OpenScene("Assets/_Sal/Scenes/Physics_14_1_Ohms_Law.unity");
        File.WriteAllText(Report, "RUNNING");
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    static void EnqueueResumeAndRemoveCheck()
    {
        Add(() => { guided = true; OpenOhm(); });
        Add(() =>
        {
            if (Find<RectTransform>("Opening procedure") == null) throw new Loading();
            Need(Wiring(FindObjectsInactive.Include).Leads.Count == 0, "Saved wires were placed before choosing Resume.");
            Click("Resume saved run");
        });
        Add(() => Click("Go to bench"));
        Add(() =>
        {
            Need(Wiring().SampleMounted && Wiring().Leads.Count == 1 && Rings() == 1,
                "Resume should restore the sample and blocked socket from the saved circuit.");
            Tap(Socket(Terminal.SupplyPlus));
        });
        Add(() =>
        {
            Need(Find<Text>("Current instruction").text.Contains("Lead selected"), "Selection instruction did not appear.");
            Click("Wiring tools");
        });
        Add(() => Click("Remove selected"));
        Add(() =>
        {
            Need(Wiring().Leads.Count == 0 && Rings() == 1, "Removing the wrong lead should highlight the cap to open.");
            Need(Find<Text>("Current instruction").text.StartsWith("Tap the cap"), "Removal prompt stayed after the lead was removed.");
            Tap(Cap(Terminal.KeyIn).position);
        });
        Add(() => Tap(Socket(Terminal.SupplyPlus)));
        Add(() =>
        {
            Need(Find<Text>("Current instruction").text.StartsWith("Tap the left key post"), "Tap guidance did not update for the other end.");
            Tap(Cap(Terminal.KeyIn).position);
            Need(Wiring().Leads.Count == 0, "An unclamped wire should not count as secured.");
        });
        Add(() => Tap(Cap(Terminal.KeyIn).position));
        Add(() => Need(Wiring().Leads.Count == 1, "The replacement lead was not secured."));
        Add(() => Click("All practicals"));
    }

    static void EnqueueRun(bool useGuide)
    {
        Add(() => { guided = useGuide; OpenOhm(); });
        Add(() =>
        {
            Need(Find<RectTransform>("Opening procedure") != null, "Procedure is not the first page");
            Need(Find<Text>("V = I × R") != null && Find<RectTransform>("Ohm’s law theory") != null,
                "The opening procedure should show the law and equation.");
            Need(Find<Button>("Capture pair") == null, "Capture leaked onto the opening");
        });
        if (useGuide) Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141ProcedureReview.png"));
        Add(() =>
        {
            Click(useGuide ? "Begin Guided" : "Begin Assessment");
        });
        Add(() => Click("Go to bench"));
        Add(() => Need(Wiring(FindObjectsInactive.Include).Leads.Count == 0, "A new run opened with saved leads."));
        if (useGuide)
        {
            Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141ApparatusReview.png"));
            int[] apparatusOrder = { 0, 1, 2, 3, 4, 6, 5 };
            string[] equipmentUses = { "all five readings", "same current", "voltage drop", "complete loop", "supply stays at 6.0 V", "good electrical contact" };
            for (int i = 0; i < apparatusOrder.Length; i++)
            {
                int item = i;
                Add(() =>
                {
                    Need(Find<Text>("Stage").text == "Step 1 of 8" && Find<Text>("Task count").text == $"{item} of 7 items",
                        "A new Guided run must start with the apparatus at Step 1.");
                    Need(Rings() == 7 - item, "Wrong set of apparatus rings");
                    if (item > 0)
                        Need(Find<Text>("Why this connection").text.Contains(equipmentUses[item - 1]),
                            "The equipment card needs to explain how the item is used in this practical.");
                    Tap(Apparatus(apparatusOrder[item]));
                });
            }
            Add(() =>
            {
                Need(Find<Text>("Task count").text == "7 of 7 items", "Final apparatus step is missing");
                Need(Find<Text>("Current instruction").text.Contains("nickel and chromium") &&
                    Find<Text>("Why this connection").text.Contains("find this wire’s resistance"),
                    "The nichrome card needs to define the material and explain its role in the practical.");
                ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141NichromeReview.png");
            });
            Add(() => Click("Continue"));
        }
        EnqueueCheck(useGuide, 1, 2, "ammeter measures current");
        Add(() =>
        {
            Click("Open diagram");
        });
        Add(() =>
        {
            var key = Find<RectTransform>("Equipment key");
            Need(key != null && key.GetComponentsInChildren<Image>().Count(image => image.name.EndsWith(" symbol")) == 6,
                "The side key must show all six schematic symbols.");
            foreach (var label in new[] { "Supply", "Key", "Rheostat", "Ammeter", "Nichrome", "Voltmeter" }) Click("Place " + label);
        });
        if (useGuide) Add(() =>
        {
            Need(Find<Text>("Connection heading").text == "Supply + to Key In" &&
                Find<Text>("Connection reason").text.Contains("higher voltage"), "The first wire needs correct polarity and a reason.");
            DiagramDrag(1, 6);
            Need(Count<RectTransform>("Circuit wire") == 0, "A wrong Guided diagram drop was accepted.");
        });
        for (int i = 0; i < Diagram.Length; i++)
        {
            int index = i;
            if (useGuide && index == 2)
            {
                Add(() =>
                {
                    Click("Circuit hint");
                    Need(Find<RectTransform>("Temporary circuit hint") != null && Count<RectTransform>("Hint dash") > 2,
                        "The diagram hint needs a visible dashed route.");
                    Need(Count<RectTransform>("Circuit wire") == 2, "The diagram hint added a permanent wire.");
                });
                Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141DiagramHint.png"));
                Add(() =>
                {
                    if (Find<RectTransform>("Temporary circuit hint") != null) throw new Loading();
                    Need(Count<RectTransform>("Circuit wire") == 2, "Hint expiration changed the diagram.");
                    Click("Circuit hint");
                });
            }
            Add(() =>
            {
                var (from, to) = Diagram[index];
                if (useGuide && index == 2)
                    Need(Find<Text>("Connection reason").text.Contains("moving contact"), "The explanation did not advance.");
                if (useGuide && index == 6)
                    Need(Find<Text>("Connection reason").text.Contains("parallel"), "The voltage branch should explain parallel wiring.");
                if (index == 1)
                {
                    Click("Diagram terminal " + from);
                    Click("Diagram terminal " + to);
                }
                else if (index == 2 && !useGuide) TapRheostatLink(from, to);
                else DiagramDrag(from, to, index == 2 ? 32f : 0);
                Need(Count<RectTransform>("Circuit wire") == index + 1, "Diagram wire did not attach.");
                if (useGuide && index == 2)
                    Need(Find<RectTransform>("Temporary circuit hint") == null, "The hint remained after drawing its wire.");
            });
        }
        if (useGuide) Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141DiagramReview.png"));
        Add(() => Click("Close diagram"));
        EnqueueCheck(useGuide, 2, 3, "open key breaks the loop");
        Add(() =>
        {
            Need(Rings() == (useGuide ? 2 : 0), "Preparation rings are incorrect");
            var tray = Bench().Overview.parent.Find("Lead preparation tray");
            Drag(tray.Find("Probe grip").position, tray.Find("Sandpaper").position);
        });
        if (useGuide) Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141CleaningReview.png"));
        // Feedback round 2: the rub is shown slowly in a close-up; the step moves on only after it finishes.
        Add(() => { if (!Wiring().Prepared) throw new Loading(); });
        foreach (var terminal in new[] { Terminal.WireLeft, Terminal.WireRight })
        {
            Add(() =>
            {
                Need(!Wiring().SampleMounted, "The sample must start loose.");
                Tap(Cap(terminal).position);
            });
            Add(() =>
            {
                Need(Cap(terminal).localPosition.y > .035f, "The cap did not lift to expose the stem.");
                Drag(Wiring().LooseSampleTip, Cap(terminal).position);
                Need(!Wiring().SampleMounted, "The sample was marked installed before tightening.");
            });
            if (useGuide && terminal == Terminal.WireLeft)
                Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141NichromeMount.png"));
            Add(() => Tap(Cap(terminal).position));
        }
        EnqueueCheck(useGuide, 3, 0, "");
        Add(() =>
        {
            Need(Wiring().Prepared, "Probe did not reach the sandpaper");
            Need(Wiring().SampleMounted && Count<LineRenderer>("Wrapped nichrome end") == 2,
                "Both ends of the nichrome sample must wrap around their posts.");
            Tap(Bench().CurrentSelector.position);
        });
        Add(() =>
        {
            Need(Bench().Rig.IsViewing(Bench().CurrentView) && Find<Button>("10 A DC") == null, "Meter range must be set on the physical knob.");
            if (useGuide) ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141DialReview.png");
        });
        Add(() => Turn(Bench().CurrentSelector, MeterRange.Dc10A));
        EnqueueCheck(useGuide, 4, 3, "same polarity");
        Add(() => Tap(Bench().VoltageSelector.position));
        Add(() => Turn(Bench().VoltageSelector, MeterRange.Dc20V));
        Add(() =>
        {
            Need(Find<Button>("Wiring tools") == null, "Empty bench should not have wiring tools");
            if (!useGuide) return;
            Need(Rings() == 1, "The first screw cap should be highlighted.");
        });
        if (useGuide)
        {
            Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141WiringReview.png"));
            Add(() =>
            {
                Need(Find<Text>("Why this connection") == null, "Wiring explanation should start collapsed.");
                Click("Why?");
            });
            Add(() =>
            {
                Need(Find<Text>("Why this connection").text.Contains("higher-voltage"), "Expected polarity explanation.");
                Click("Why?");
            });
        }
        Add(() =>
        {
            if (!useGuide) return;
            Drag(Socket(Terminal.SupplyPlus), Socket(Terminal.SupplyMinus));
            Need(Wiring().Leads.Count == 0, "Guided accepted an unhighlighted destination");
            Drag(Socket(Terminal.SupplyPlus), Cap(Terminal.KeyIn).position);
            Need(Wiring().Leads.Count == 0, "Guided accepted a drop on a closed cap.");
        });
        for (int i = 0; i < 7; i++)
        {
            int index = i;
            var route = OhmWiring.Reference[index];
            var terminals = new[] { route.from, route.to };
            foreach (var terminal in terminals)
                Add(() => { if (Cap(terminal) is Transform cap) Tap(cap.position); });
            if (useGuide && (index == 0 || index == 4))
                Add(() => ScreenCapture.CaptureScreenshot($"Logs/SalValidation/Physics141WireCloseup{index}.png"));
            Add(() =>
            {
                Need(Find<Text>("Task count").text == $"{index} of 7 wires", "Wiring progress is wrong");
                Gesture(ConnectionPoint(route.from), ConnectionPoint(route.to), true,
                    index == 2 ? Vector2.down * (Bench().Rig.ViewCamera.pixelHeight * .035f) : Vector2.zero);
                Need(Wiring().Leads.Count == index, "A wrapped lead should only count once its caps are tightened.");
            });
            foreach (var terminal in terminals)
                Add(() => { if (Cap(terminal) is Transform cap) Tap(cap.position); });
            Add(() => Need(Wiring(FindObjectsInactive.Include).Leads.Count == index + 1, $"Wire {index + 1} was not secured."));
        }
        EnqueueCheck(useGuide, 5, 2, "compares the two ends");
        Add(() =>
        {
            Need(Bench().CurrentDisplay.text == "0.00" && Bench().VoltageDisplay.text == "0.00", "Meters did not start at zero");
            Tap(Bench().CurrentDisplay.transform.position);
        });
        Add(() => Tap(Bench().VoltageDisplay.transform.position));
        EnqueueCheck(useGuide, 6, 1, "no voltage drop");
        Add(() =>
        {
            Tap(Bench().SupplyDisplay.transform.position);
            Need(Bench().SupplyDisplay.text == "OFF", "The supply screen should only display readings.");
            Tap(Bench().SupplyPower.position);
            Need(Bench().SupplyDisplay.text == "0.0", "The physical power switch did not turn on the supply.");
        });
        Add(() =>
        {
            Tap(Bench().SupplyKnob.position);
            Need(Bench().SupplyDisplay.text == "0.0" && Find<Slider>("Supply voltage") == null,
                "Tapping the knob should leave the voltage unchanged and the bench unobstructed.");
            if (useGuide) ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141SupplyReview.png");
        });
        Add(() =>
        {
            TurnSupply(0, 8);
            Need(Bench().SupplyDisplay.text == "8.0", "Clockwise rotation did not raise the supply voltage.");
        });
        Add(() =>
        {
            TurnSupply(8, 6);
            Need(Bench().SupplyDisplay.text == "6.0" && Mathf.Abs(Mathf.DeltaAngle(Bench().SupplyKnob.localEulerAngles.z, -114)) < .1f,
                "Counterclockwise rotation did not align the knob and set the supply to 6.0 V.");
        });
        Add(() => Tap(Key()));
        EnqueueCheck(useGuide, 7, 2, "less current flows");
        for (int i = 0; i < 5; i++)
        {
            int row = i;
            if (row == 1 && useGuide)
            {
                Add(() =>
                {
                    Need(Find<Text>("Current instruction").text.Contains("handle right") &&
                        Find<Text>("Why this connection").text.Contains("50 Ω gives the lowest current"),
                        "The rightward rheostat move needs a visible explanation.");
                    ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141RheostatGuide.png");
                });
                Add(() => MoveWiper(35));
                Add(() =>
                {
                    Need(Find<Button>("Capture pair") == null && Bench().Rig.IsViewing(Bench().RheostatView),
                        "An off-target rheostat move advanced the Guided reading.");
                });
            }
            if (row > 0) Add(() =>
            {
                Need(Bench().Rig.IsViewing(Bench().RheostatView), "Rheostat view did not open");
                if (row == 2 && useGuide)
                    Need(Find<Text>("Current instruction").text.Contains("handle left") &&
                        Find<Text>("Why this connection").text.Contains("35 Ω fills the gap between the first two currents"),
                        "The leftward rheostat move needs a visible explanation.");
                MoveWiper(row == 1 && useGuide ? 49 : Positions[row]);
            });
            Add(() =>
            {
                Need(Bench().Rig.IsViewing(Bench().ReadingView), "Reading view did not open");
                Need(Find<Text>("Task count").text == $"{row} of 5 readings", "Reading progress is wrong");
                Need((Bench().CurrentDisplay.text, Bench().VoltageDisplay.text) == Expected[row], "LCDs do not match the expected circuit readings");
                Click("Capture pair");
            });
            if (row == 0) EnqueueCheck(useGuide, 8, 1, "rheostat slider changes the current");
            if (row == 2) EnqueueCheck(useGuide, 9, 3, "2.25 V by 0.15 A gives 15 Ω");
        }
        Add(() => Tap(Key()));
        Add(() => Tap(Bench().SupplyPower.position));
        EnqueueCheck(useGuide, 10, 3, "horizontal axis");
        Add(() => Click("Open workbook"));
        Add(() =>
        {
            Need(Find<RectTransform>("Workbook paper") != null, "The workbook must use pinned paper.");
            Click("2");
            Need(Find<Image>("Observation row 1").color != Find<Image>("Observation row 2").color,
                "The selected meter reading should highlight its matching table row.");
            double total = 0;
            for (int i = 0; i < 5; i++)
            {
                var pair = Expected[i];
                double resistance = double.Parse(pair.voltage, CultureInfo.InvariantCulture) / double.Parse(pair.current, CultureInfo.InvariantCulture);
                Field($"Row {i + 1} V (V)").text = pair.voltage;
                Field($"Row {i + 1} I (A)").text = pair.current;
                Field($"Row {i + 1} R (Ω)").text = resistance.ToString("0.00", CultureInfo.InvariantCulture);
                total += resistance;
            }
            Field("Mean resistance").text = (total / 5).ToString("0.00", CultureInfo.InvariantCulture);
        });
        Add(() =>
        {
            if (Find<Button>("Enter Row 1 R (Ω)") != null)
            {
                Click("Enter Row 1 R (Ω)");
                Need(!Field("Row 1 R (Ω)").interactable, "The phone number field should bypass the system keyboard.");
            }
            else Click("Calculator");
            var panel = Find<RectTransform>("Calculator panel");
            Need(panel != null && Find<RectTransform>("Observation table") != null,
                "Calculator should open beside the observation table.");
            Need(!Find<Button>("btnAssign").interactable, "An empty result should not be assigned.");
        });
        Add(() =>
        {
            var panel = Find<RectTransform>("Calculator panel");
            SelectNumber("Row 1 R (Ω)");
            Need(panel.GetComponentsInChildren<Text>().Any(t => t.text.Contains("2.25 V") && t.text.Contains("0.15 A")),
                "Selecting the resistance cell should keep that row's readings visible.");
            foreach (string key in new[] { "2", ".", "2", "5", "÷", "0", "=" }) Click("Calculator key " + key);
            Need(!Find<Button>("btnAssign").interactable, "Division by zero should not be written to the sheet.");
            Click("Calculator key C");
            foreach (string key in new[] { "2", ".", "2", "5", "÷", "0", ".", "1", "5" }) Click("Calculator key " + key);
            Need(!Find<Button>("btnAssign").interactable, "A pending operation should not be assigned.");
            Click("Calculator key =");
            Click("btnAssign");
            Need(Field("Row 1 R (Ω)").text == "15", "The calculator must write 2.25 ÷ 0.15 to the selected resistance cell.");
            SelectNumber("Mean resistance");
            Click("Calculator key C");
            foreach (string key in new[] { "7", "5", ".", "3", "3", "÷", "5", "=" }) Click("Calculator key " + key);
            Click("btnAssign");
            Need(Field("Mean resistance").text == "15.07",
                "The calculator must write the calculated mean to the mean field.");
        });
        if (useGuide) Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141WorkbookCalculator.png"));
        Add(() => Click("Calculator"));
        if (useGuide) Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141WorkbookObservations.png"));
        Add(() => Click("Graph"));
        Add(() =>
        {
            for (int i = 0; i < 5; i++)
            {
                var pair = Expected[i];
                Graph(float.Parse(pair.current, CultureInfo.InvariantCulture) / .4f,
                    float.Parse(pair.voltage, CultureInfo.InvariantCulture) / 6);
                if (i < 4) Click("Next point");
            }
            Click("Draw / adjust line");
            Graph(0, 0);
            Graph(.88f, .88f);
            const string answer = "Voltage is directly proportional to current at constant temperature.";
            if (Find<Button>("Enter Conclusion") != null)
            {
                Click("Enter Conclusion");
                var draft = Field("Conclusion draft");
                var corners = new Vector3[4];
                draft.GetComponent<RectTransform>().GetWorldCorners(corners);
                float lowest = RectTransformUtility.WorldToScreenPoint(null, corners[0]).y;
                Need(lowest > Screen.safeArea.yMin + Screen.safeArea.height * .59f,
                    "The phone conclusion field must sit above the lower half of the screen.");
                draft.text = answer;
                Click("Done typing");
                Need(Find<RectTransform>("Conclusion editor") == null && Field("Conclusion").text == answer,
                    "Closing the phone editor should keep the written conclusion.");
            }
            else Field("Conclusion").text = answer;
            Click("Submit workbook");
            Need(UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Any(t => t.text == "Workbook complete."),
                "Workbook submission did not pass");
        });
        if (useGuide) Add(() => ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141WorkbookGraph.png"));
        Add(() => Click("Close workbook"));
        Add(() => Need(Find<Text>("Current task title").text == "Practical complete", "Missing completion state"));
    }

    // HCI 2026-12 (Phase 3): learning checks are asked in Assessment only. Guided shows them on the teaching board.
    static void EnqueueCheck(bool useGuide, int number, int answer, string explanation)
    {
        bool asks = !useGuide;
        Add(() =>
        {
            var page = Find<RectTransform>("Learning check");
            Need(asks == (page != null), "Learning check appeared at the wrong time or in the wrong mode.");
            if (!asks)
            {
                if (number == 7) Need(Find<Text>("Board instruction").text.StartsWith("Predict:"), "Guided board did not ask for a prediction.");
                return;
            }
            Need(page.GetComponentsInChildren<Text>().Any(t => t.text == $"Question {number} of 10"), "Wrong learning check.");
            if (answer == 0) Click("Skip check");
            if (number == 1) Click("Check answer 1");
        });
        if (!asks || answer == 0) return;
        Add(() =>
        {
            if (number == 1) Need(Find<Text>("Check feedback").text.StartsWith("Try again."), "Wrong answer did not show a retry hint.");
            Click("Check answer " + answer);
        });
        Add(() =>
        {
            Need(Find<Text>("Check feedback").text.Contains(explanation), "Correct answer did not explain the concept.");
            if (number == 1) ScreenCapture.CaptureScreenshot("Logs/SalValidation/Physics141QuizReview.png");
        });
        Add(() => Click("Continue practical"));
    }

    static void Add(Action action) => Actions.Enqueue(action);

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Active, false)) return;
        EditorApplication.QueuePlayerLoopUpdate();
        double now = EditorApplication.timeSinceStartup;
        if (now < next) return;
        if (now > deadline) { Finish("FAIL: timed out"); return; }
        if (Actions.Count == 0)
        {
            Finish("PASS: Ten learning checks in Assessment (including a prediction before the first reading) with retry, explanation, continue and skip; Guided stays uninterrupted and shows the checks on the teaching board. " +
                "Fresh runs start unwired, explicit resume restores wires, removal advances the rings and prompt, " +
                "opening procedure, seven apparatus rings and incremental progress, six circuit symbols and equipment key, diagram drag and tap with a reason for each connection, temporary diagram hint, probe drag, rotary meter dial, compact prompts and optional wiring explanations, " +
                "Ohm’s law theory, nichrome mounting, plug insertion and screw-cap wiring, wrong and closed-cap drops, two zero checks, physical power switch and voltage knob, key actions, five rheostat readings with explained Guided targets, " +
                "workbook and graph, restoration, and an Assessment run with no coaching rings.");
            return;
        }
        try
        {
            Actions.Peek().Invoke();
            Actions.Dequeue();
            File.WriteAllText(Report, "RUNNING: " + Actions.Count + " actions left");
            next = now + .61;
        }
        catch (Loading) { next = now + .2; }
        catch (Exception error) { Finish($"FAIL ({(guided ? "Guided" : "Assessment")}, {Actions.Count} actions left): {error}"); }
    }

    static void Finish(string message)
    {
        SessionState.SetBool(Active, false);
        Application.runInBackground = previousBackground;
        File.WriteAllText(Report, message + Environment.NewLine);
        Debug.Log(message);
        EditorApplication.ExitPlaymode();
    }

    static T Find<T>(string name) where T : Component =>
        UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None).FirstOrDefault(component => component.name == name);
    static int Count<T>(string name) where T : Component =>
        UnityEngine.Object.FindObjectsByType<T>(FindObjectsSortMode.None).Count(component => component.name == name);
    static int Rings() => UnityEngine.Object.FindObjectsByType<OhmGuideRing>(FindObjectsSortMode.None).Length;
    static OhmBench Bench() => UnityEngine.Object.FindFirstObjectByType<OhmBench>();
    static OhmWiring Wiring(FindObjectsInactive inactive = FindObjectsInactive.Exclude) =>
        UnityEngine.Object.FindFirstObjectByType<OhmWiring>(inactive);
    static InputField Field(string name) => Find<InputField>(name) ?? throw new Exception("Missing field: " + name);
    static void SelectNumber(string name)
    {
        if (Find<Button>("Enter " + name) != null) Click("Enter " + name);
        else EventSystem.current.SetSelectedGameObject(Field(name).gameObject);
    }
    static Vector3 Socket(Terminal terminal) => Bench().Sockets[(int)terminal].position;
    static Transform Cap(Terminal terminal) => Bench().Sockets[(int)terminal].Find("Screw cap");
    static Vector3 ConnectionPoint(Terminal terminal) => Cap(terminal)?.position ?? Socket(terminal);
    static Vector3 Key() => Bench().Key.TransformPoint(new Vector3(.045f, .018f, 0));
    static Vector3 Apparatus(int item) => item switch
    {
        0 => Bench().SupplyDisplay.transform.position,
        1 => Bench().CurrentSelector.position,
        2 => Bench().VoltageSelector.position,
        3 => Key(),
        4 => Bench().Wiper.position,
        5 => Bench().Overview.parent.Find("Nichrome board/Nichrome sample").position,
        _ => Bench().Overview.parent.Find("Lead preparation tray/Sandpaper").position
    };

    static PointerEventData Pointer(Vector2 point) =>
        new(EventSystem.current) { position = point, pointerId = -1, button = PointerEventData.InputButton.Left };

    static GameObject Front(PointerEventData pointer)
    {
        var hits = new List<RaycastResult>();
        EventSystem.current.RaycastAll(pointer, hits);
        return hits.Count > 0 ? hits[0].gameObject : null;
    }

    static bool leftPractical;

    // INTEGRATION (Tajarbagah): after "All practicals" the app loads MainMenu_Azm; wait for it, then reopen the practical.
    static void OpenOhm()
    {
        if (!leftPractical) return;
        if (SceneManager.GetActiveScene().name != "MainMenu_Azm") throw new Loading();
        leftPractical = false;
        SceneManager.LoadScene("Physics_14_1_Ohms_Law");
    }

    // HCI 2026-12: page, Pause and All practicals buttons live in the corner menu; open it first when needed.
    static void OpenMenuFor(string name)
    {
        var item = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None)
            .FirstOrDefault(b => b.name == name && b.transform.parent != null && b.transform.parent.name == "CornerNavigation");
        if (item == null || item.gameObject.activeInHierarchy || !item.gameObject.activeSelf) return;
        var menu = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == "Menu");
        if (menu == null) return;
        menu.onClick.Invoke();
        Canvas.ForceUpdateCanvases();
    }

    static void Click(string name)
    {
        OpenMenuFor(name);
        if (name == "All practicals") leftPractical = true;
        var button = Find<Button>(name);
        if (button == null && (name == "Physics 14.1" || name.StartsWith("Begin "))) throw new Loading();
        Need(button != null && button.interactable, "Unavailable button: " + name);
        Canvas.ForceUpdateCanvases();
        var pointer = Pointer(RectTransformUtility.WorldToScreenPoint(null, button.transform.position));
        var target = Front(pointer);
        // INTEGRATION (Tajarbagah): wait while the app's scene fade (ScreenFader_Azm "Black") still covers the screen.
        var app = VirtualLab.Azm.Core.AppManager_Azm.Instance;
        if ((app != null && app.IsLoading) || (target != null && target.name == "Black")) throw new Loading();
        if (button.image.depth == -1)
        {
            ExecuteEvents.Execute(button.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            return;
        }
        Need(target && (target == button.gameObject || target.transform.IsChildOf(button.transform)),
            $"Button '{name}' is covered by '{target?.name}' at {pointer.position}.");
        ExecuteEvents.ExecuteHierarchy(target, pointer, ExecuteEvents.pointerClickHandler);
    }

    static void Tap(Vector3 point) => Gesture(point, point, false);
    static void Drag(Vector3 from, Vector3 to) => Gesture(from, to, true);
    static void MoveWiper(float resistance)
    {
        var wiper = Bench().Wiper;
        float x = Mathf.Lerp(-.107f, .107f, resistance / 50);
        Drag(wiper.position, wiper.parent.TransformPoint(new Vector3(x, wiper.localPosition.y, wiper.localPosition.z)));
    }
    static void TurnSupply(float from, float to)
    {
        var knob = Bench().SupplyKnob;
        Vector3 Position(float volts) => knob.position + knob.parent.TransformVector(
            Quaternion.Euler(0, 0, -volts * 19) * (Vector3.up * .019f));
        Drag(Position(from), Position(to));
    }
    static void Turn(Transform knob, MeterRange range)
    {
        Vector3 position(float angle) => knob.position +
            knob.parent.TransformVector(Quaternion.Euler(0, 0, angle) * (Vector3.up * .033f));
        Drag(position(0), position(OhmWiring.Angle(range)));
    }
    static void Gesture(Vector3 from, Vector3 to, bool drag, Vector2 releaseOffset = default)
    {
        var camera = Bench().Rig.ViewCamera;
        var pointer = Pointer(camera.WorldToScreenPoint(from));
        CheckPromptClear(pointer.position);
        var target = Front(pointer);
        Need(target && target == Wiring().gameObject,
            $"Bench point {pointer.position} is covered by '{target?.name}' (screen {Screen.width}×{Screen.height}, safe area {Screen.safeArea}, " +
            $"wiring active {Wiring(FindObjectsInactive.Include).gameObject.activeInHierarchy}, rig busy {Bench().Rig.IsTransitioning}, z {camera.WorldToScreenPoint(from).z:0.00}, task '{Find<Text>("Current instruction")?.text}').");
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerDownHandler);
        if (drag)
        {
            pointer.position = (Vector2)camera.WorldToScreenPoint(to) + releaseOffset;
            CheckPromptClear(pointer.position);
            ExecuteEvents.Execute(target, pointer, ExecuteEvents.dragHandler);
        }
        ExecuteEvents.Execute(target, pointer, ExecuteEvents.pointerUpHandler);
    }

    static void DiagramDrag(int from, int to, float offset = 0)
    {
        var start = Find<RectTransform>("Diagram terminal " + from);
        var end = Find<RectTransform>("Diagram terminal " + to);
        var pointer = Pointer(RectTransformUtility.WorldToScreenPoint(null, start.TransformPoint(Vector3.down * offset)));
        Need(Front(pointer) == start.gameObject, "The diagram source terminal is covered.");
        pointer.pressPosition = pointer.position;
        var release = RectTransformUtility.WorldToScreenPoint(null, end.TransformPoint(Vector3.up * offset));
        pointer.position = Vector2.Lerp(pointer.position, release, .5f);
        ExecuteEvents.Execute(start.gameObject, pointer, ExecuteEvents.beginDragHandler);
        Need(Find<RectTransform>("Diagram wire preview") != null, "No visible wire follows the diagram drag.");
        pointer.position = release;
        ExecuteEvents.Execute(start.gameObject, pointer, ExecuteEvents.dragHandler);
        if (offset > 0)
        {
            var preview = Find<RectTransform>("Diagram wire preview");
            Vector3 tip = preview.TransformPoint(Vector3.right * (preview.rect.width - 3f) * .5f);
            Need(Vector3.Distance(tip, end.position) < 2f, "The off-centre wire should snap its preview to the socket.");
        }
        ExecuteEvents.Execute(start.gameObject, pointer, ExecuteEvents.endDragHandler);
        Need(Find<RectTransform>("Diagram wire preview") == null, "Diagram preview survived the drop.");
    }

    static void TapRheostatLink(int from, int to)
    {
        var start = Find<RectTransform>("Diagram terminal " + from);
        var end = Find<RectTransform>("Diagram terminal " + to);
        var press = Pointer(RectTransformUtility.WorldToScreenPoint(null, start.position));
        press.pressPosition = press.position;
        press.position = RectTransformUtility.WorldToScreenPoint(null, start.TransformPoint(Vector3.right * 8f));
        ExecuteEvents.Execute(start.gameObject, press, ExecuteEvents.beginDragHandler);
        Need(Find<RectTransform>("Diagram wire preview") == null, "A slight finger movement should still count as a tap.");
        ExecuteEvents.Execute(start.gameObject, press, ExecuteEvents.endDragHandler);
        var tap = Pointer(RectTransformUtility.WorldToScreenPoint(null, end.TransformPoint(Vector3.up * 32f)));
        Need(Front(tap) == end.gameObject, "Off-centre ammeter tap was not picked up by the larger touch area.");
        ExecuteEvents.Execute(end.gameObject, tap, ExecuteEvents.pointerClickHandler);
    }

    static void CheckPromptClear(Vector2 point)
    {
        var prompt = Find<RectTransform>("Current task");
        Need(prompt == null || !RectTransformUtility.RectangleContainsScreenPoint(prompt, point),
            $"The floating instruction covers an apparatus target at {point}.");
    }

    static void Graph(float x, float y)
    {
        var chart = Find<RectTransform>("Voltage versus current");
        var world = chart.TransformPoint(new Vector2(Mathf.Lerp(chart.rect.xMin, chart.rect.xMax, x),
            Mathf.Lerp(chart.rect.yMin, chart.rect.yMax, y)));
        var pointer = Pointer(RectTransformUtility.WorldToScreenPoint(null, world));
        ExecuteEvents.Execute(chart.gameObject, pointer, ExecuteEvents.pointerClickHandler);
    }

    static void Need(bool condition, string failure) { if (!condition) throw new InvalidOperationException(failure); }
    sealed class Loading : Exception { }
}
