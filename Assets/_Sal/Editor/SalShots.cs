using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12 review helper: plays a practical scene and runs a short script of steps, saving screenshots to
/// Logs/SalValidation. Steps: "click:Button name", "wait:seconds", "shot:FileName", "dark", "light",
/// "call:Type.Method" (static, no arguments). Progress and errors go to Logs/SalValidation/SalShots.txt.
/// </summary>
[InitializeOnLoad]
public static class SalShots
{
    const string Key = "Sal.Shots.Script";
    static Queue<string> steps;
    static double resumeAt;
    static string log;

    // Entering Play reloads scripts: the remaining steps live in SessionState and resume afterwards.
    static SalShots()
    {
        string saved = SessionState.GetString(Key, "");
        if (saved.Length == 0) return;
        steps = new Queue<string>(saved.Split('\n'));
        log = SessionState.GetString(Key + ".Log", "");
        resumeAt = EditorApplication.timeSinceStartup + 5;
        EditorApplication.update += Tick;
    }

    static void Save() => SessionState.SetString(Key, string.Join("\n", steps));

    public static void Run(string scene, params string[] script)
    {
        steps = new Queue<string>(script);
        log = "";
        Save();
        System.IO.Directory.CreateDirectory("Logs/SalValidation");
        if (EditorApplication.isPlaying) EditorApplication.isPlaying = false;
        EditorSceneManager.OpenScene(scene);
        resumeAt = EditorApplication.timeSinceStartup + 6;
        EditorApplication.isPlaying = true;
        EditorApplication.update -= Tick;
        EditorApplication.update += Tick;
        Write("RUNNING");
    }

    static void Tick()
    {
        if (!EditorApplication.isPlaying || EditorApplication.timeSinceStartup < resumeAt) return;
        if (steps.Count == 0) { Finish("DONE"); return; }
        string step = steps.Dequeue();
        Save();
        try
        {
            if (step.StartsWith("wait:")) { resumeAt = EditorApplication.timeSinceStartup + float.Parse(step.Substring(5)); return; }
            if (step == "dark" || step == "light") SalTheme.Dark = step == "dark";
            else if (step.StartsWith("click:"))
            {
                string name = step.Substring(6);
                var button = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                    .FirstOrDefault(b => b.name == name && b.isActiveAndEnabled && b.interactable);
                if (button == null)
                {
                    var menu = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == "Menu");
                    if (menu != null) { menu.onClick.Invoke(); button = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name && b.isActiveAndEnabled); }
                }
                if (button == null) throw new Exception("No active button " + name);
                button.onClick.Invoke();
            }
            else if (step.StartsWith("shot:")) ScreenCapture.CaptureScreenshot("Logs/SalValidation/" + step.Substring(5) + ".png");
            else if (step.StartsWith("call:"))
            {
                string path = step.Substring(5);
                int dot = path.LastIndexOf('.');
                var type = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(path.Substring(0, dot))).FirstOrDefault(t => t != null);
                type.GetMethod(path.Substring(dot + 1), System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic).Invoke(null, null);
            }
            Write("ok " + step);
            resumeAt = EditorApplication.timeSinceStartup + .6;
        }
        catch (Exception e) { Finish("FAIL at " + step + ": " + (e.InnerException ?? e).Message); }
    }

    static void Write(string line)
    {
        log += line + "\n";
        SessionState.SetString(Key + ".Log", log);
        System.IO.File.WriteAllText("Logs/SalValidation/SalShots.txt", log);
    }

    static void Finish(string result)
    {
        EditorApplication.update -= Tick;
        SessionState.EraseString(Key);
        Write(result);
        EditorApplication.isPlaying = false;
    }
}
