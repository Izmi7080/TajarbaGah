// INTEGRATION (Tajarbagah): ported from the stand-alone project. Opens the practical scene directly (the shared
// menu replaces the old launcher), returns through MainMenu_Azm, and writes reports to Logs/SalValidation (not committed).
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VirtualLab.Physics141;

[InitializeOnLoad]
public static class OhmBenchSmoke
{
    const string Active = "Physics141.BenchSmoke";
    const string Report = "Logs/SalValidation/Physics141BenchSmoke.txt";
    static int step;
    static bool previousBackground;
    static double started, next;
    static Keyboard keyboard;

    static OhmBenchSmoke()
    {
        EditorApplication.update += Tick;
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(Active, false)) return;
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            step = 0;
            previousBackground = Application.runInBackground;
            Application.runInBackground = true;
            started = EditorApplication.timeSinceStartup;
            next = started + .8;
        };
    }

    [MenuItem("Practicals/Physics 14.1/Test bench in Play Mode")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode first.");
        Directory.CreateDirectory("Logs/SalValidation");
        EditorSceneManager.OpenScene("Assets/_Sal/Scenes/Physics_14_1_Ohms_Law.unity");
        File.WriteAllText(Report, "RUNNING");
        SessionState.SetBool(Active, true);
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || !SessionState.GetBool(Active, false)) return;
        EditorApplication.QueuePlayerLoopUpdate();
        double now = EditorApplication.timeSinceStartup;
        if (now - started > 35) { Finish("FAIL: Bench smoke timed out at step " + step); return; }
        if (now < next) return;
        try
        {
            var bench = UnityEngine.Object.FindFirstObjectByType<OhmBench>();
            switch (step)
            {
                case 0:
                    Advance(now);
                    break;
                case 1:
                    if (bench == null || Button("Begin Guided") == null) return;
                    Click("Begin Guided");
                    Require(Button("Use bench") == null, "Walk action should start out of reach.");
                    Click("Go to bench");
                    Advance(now);
                    break;
                case 2:
                    CheckView(bench, bench.Overview, bench.Sockets);
                    bench.Rig.Inspect(bench.CurrentView);
                    Advance(now);
                    break;
                case 3:
                    CheckView(bench, bench.CurrentView, new[] { bench.CurrentDisplay.transform, bench.CurrentSelector });
                    bench.Rig.Inspect(bench.VoltageView);
                    Advance(now);
                    break;
                case 4:
                    CheckView(bench, bench.VoltageView, new[] { bench.VoltageDisplay.transform, bench.VoltageSelector });
                    bench.Rig.Inspect(bench.RheostatView);
                    Advance(now);
                    break;
                case 5:
                    CheckView(bench, bench.RheostatView, new[] { bench.Wiper, bench.Sockets[4], bench.Sockets[5] });
                    bench.Rig.Inspect(bench.ReadingView);
                    Advance(now);
                    break;
                case 6:
                    CheckView(bench, bench.ReadingView, new[] { bench.CurrentDisplay.transform, bench.VoltageDisplay.transform });
                    bench.Rig.Inspect(bench.Overview);
                    Advance(now);
                    break;
                case 7:
                    CheckView(bench, bench.Overview, bench.Sockets);
                    bench.Rig.LockMovement(true);
                    var pose = bench.Rig.ViewCamera.transform.position;
                    bench.Rig.Inspect(bench.ReadingView);
                    Require(bench.Rig.IsViewing(bench.Overview) && bench.Rig.ViewCamera.transform.position == pose,
                        "View changed while a gesture had the camera locked.");
                    bench.Rig.LockMovement(false);
                    Click("All practicals");
                    Advance(now);
                    break;
                case 8:
                    if (SceneManager.GetActiveScene().name != "MainMenu_Azm") return;
                    SceneManager.LoadScene("Physics_14_1_Ohms_Law");
                    Advance(now);
                    break;
                case 9:
                    if (bench == null || Button("Begin Guided") == null) return;
                    Click("Begin Guided");
                    keyboard = InputSystem.AddDevice<Keyboard>();
                    Advance(now, .02);
                    break;
                case 10:
                    if (Button("Use bench") == null)
                    {
                        InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.W));
                        return;
                    }
                    InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                    Click("Use bench");
                    Advance(now);
                    break;
                case 11:
                    CheckView(bench, bench.Overview, bench.Sockets);
                    Finish("PASS: App menu return, shortcut, walking input, all inspection views, return, gesture lock. " +
                        "Viewport target checks passed at 16:9 and 20:9.");
                    break;
            }
        }
        catch (Exception exception) { Finish("FAIL " + step + ": " + exception.Message); }
    }

    static void CheckView(OhmBench bench, Transform view, Transform[] targets)
    {
        Require(bench.Rig.IsViewing(view), view.name + " failed to settle.");
        var camera = bench.Rig.ViewCamera;
        float original = camera.aspect;
        try
        {
            foreach (float aspect in new[] { 16f / 9, 20f / 9 })
            {
                camera.aspect = aspect;
                foreach (var target in targets)
                {
                    var p = camera.WorldToViewportPoint(target.position);
                    Require(p.z > 0 && p.x > .07f && p.x < .93f && p.y > .14f && p.y < .87f,
                        view.name + " clips " + target.name + " at aspect " + aspect + ": " + p);
                }
            }
        }
        finally { camera.aspect = original; }
    }

    static void Advance(double now, double delay = .65) { step++; next = now + delay; }
    static Button Button(string name) => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
        .FirstOrDefault(b => b.name == name && b.isActiveAndEnabled);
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
        var button = Button(name);
        Require(button != null && button.interactable, name + " is unavailable.");
        button.onClick.Invoke();
    }
    static void Require(bool value, string message) { if (!value) throw new InvalidOperationException(message); }

    static void Finish(string result)
    {
        SessionState.SetBool(Active, false);
        Application.runInBackground = previousBackground;
        if (keyboard != null && keyboard.added) InputSystem.RemoveDevice(keyboard);
        File.WriteAllText(Report, result + Environment.NewLine);
        Debug.Log(result);
        EditorApplication.ExitPlaymode();
    }
}
