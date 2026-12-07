using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Editor-only helper for the Saleha practical checks. Selects a Game view size by label ("Phone 16:9",
/// "Phone 20:9", "Tablet 4:3"), adding the three sizes if missing, and makes the Game view (not the Device
/// Simulator) the view that Play renders into, so captures are taken at the intended resolution.
/// </summary>
[InitializeOnLoad]
public static class SalGameViewSize
{
    const string Requested = "Sal.GameViewSize";

    static SalGameViewSize()
    {
        // Entering Play can hand rendering back to the Device Simulator; re-apply the requested size each time.
        EditorApplication.playModeStateChanged += state =>
        {
            string label = SessionState.GetString(Requested, "");
            if (state == PlayModeStateChange.EnteredPlayMode && label.Length > 0) EditorApplication.delayCall += () => Use(label);
        };
    }

    /// <summary>Remembers the size for the rest of this editor session and applies it now.</summary>
    public static void Request(string label)
    {
        SessionState.SetString(Requested, label);
        Use(label);
    }

    static readonly (string Label, int Width, int Height)[] Sizes =
        { ("Phone 16:9", 1920, 1080), ("Phone 20:9", 2400, 1080), ("Tablet 4:3", 2048, 1536) };

    const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

    public static void Use(string label)
    {
        var editor = typeof(Editor).Assembly;
        var sizesType = editor.GetType("UnityEditor.GameViewSizes");
        var sizes = typeof(ScriptableSingleton<>).MakeGenericType(sizesType).GetProperty("instance").GetValue(null);
        var group = sizesType.GetMethod("GetGroup").Invoke(sizes, new object[] { (int)GameViewSizeGroupType.Android });
        var sizeType = editor.GetType("UnityEditor.GameViewSize");
        var kind = editor.GetType("UnityEditor.GameViewSizeType");
        foreach (var (name, width, height) in Sizes)
        {
            var existing = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
            if (Array.Exists(existing, text => text.StartsWith(name))) continue;
            var size = sizeType.GetConstructor(new[] { kind, typeof(int), typeof(int), typeof(string) })
                .Invoke(new object[] { Enum.Parse(kind, "FixedResolution"), width, height, name });
            group.GetType().GetMethod("AddCustomSize").Invoke(group, new[] { size });
        }
        sizesType.GetMethod("SaveToHDD").Invoke(sizes, null);
        var texts = (string[])group.GetType().GetMethod("GetDisplayTexts").Invoke(group, null);
        int index = Array.FindIndex(texts, text => text.StartsWith(label));
        if (index < 0) throw new ArgumentException("Unknown Game view size: " + label);

        var gameViewType = editor.GetType("UnityEditor.GameView");
        var found = Resources.FindObjectsOfTypeAll(gameViewType);
        var gameView = found.Length > 0 ? (EditorWindow)found[0] : EditorWindow.GetWindow(gameViewType);
        gameViewType.GetProperty("selectedSizeIndex", Any).SetValue(gameView, index);
        gameView.Show();
        gameView.Focus();
        editor.GetType("UnityEditor.PlayModeView").GetMethod("SetFocus", Any)?.Invoke(gameView, new object[] { true });
        gameView.Repaint();
    }
}
