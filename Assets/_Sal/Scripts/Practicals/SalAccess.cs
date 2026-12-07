using UnityEngine;
using VirtualLab.Azm.Core;

/// <summary>HCI 2026-12. Reads the app's accessibility settings (Settings screen) for Saleha's practicals.</summary>
public static class SalAccess
{
    /// <summary>Camera glides, intros and placement animations become instant.</summary>
    public static bool ReduceMotion => SettingsManager_Azm.Instance != null
        ? SettingsManager_Azm.Instance.ReduceMotion
        : PlayerPrefs.GetInt(SettingsManager_Azm.ReduceMotionKey, 0) == 1;

    /// <summary>Reading text (coach line, board, labels) is drawn larger.</summary>
    public static bool LargeText => SettingsManager_Azm.Instance != null
        ? SettingsManager_Azm.Instance.LargeText
        : PlayerPrefs.GetInt(SettingsManager_Azm.LargeTextKey, 0) == 1;

    /// <summary>Scales a reading font size when Large text is on.</summary>
    public static int Text(int size) => LargeText ? Mathf.RoundToInt(size * 1.2f) : size;

    /// <summary>Animation length, or zero when Reduce motion is on.</summary>
    public static float Duration(float seconds) => ReduceMotion ? 0f : seconds;
}
