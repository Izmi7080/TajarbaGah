using UnityEngine;
using UnityEngine.InputSystem;

/// INTEGRATION (Tajarbagah, added during Stage 4 import - see INTEGRATION_GUIDE.md).
/// Layer: Interaction. The Android back button (arrives as Escape) in the Chemistry and Physics 14.1
/// scenes, which had no back handling. Since the HCI pass (Dec 2026) each press goes back one level through the
/// practical's own Back(): close the open page, leave a close-up, then pause; the pause page offers the saving
/// exit, so a back press never loses work and never quits the app. Physics 8.1 handles Escape itself.
public sealed class TajarbagahBackButton : MonoBehaviour
{
    NaphthalenePracticalSession chemistry;
    VirtualLab.Physics141.OhmBench ohm;

    void Start()
    {
        chemistry = FindFirstObjectByType<NaphthalenePracticalSession>();
        ohm = FindFirstObjectByType<VirtualLab.Physics141.OhmBench>();
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
        // HCI 2026-12: each practical steps back one level (close page, leave close-up, pause) instead of leaving at once.
        if (chemistry != null) chemistry.Back();
        else if (ohm != null) ohm.Back();
    }
}
