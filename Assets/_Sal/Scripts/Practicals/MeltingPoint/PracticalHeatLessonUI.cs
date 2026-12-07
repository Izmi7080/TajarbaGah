using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12 (feedback round 2): the heating step is taught one action at a time instead of being left to exploration.
/// Guided, first trial: look at the thermometer, zoom in, zoom out, look along the scale, look at the sample, go back to
/// the whole bench. Then the heat control is taught with explicit targets: open Heat (bottom right), set 4 °C/min,
/// stir and heat until the thermometer reads 75 °C, then slow to 1 °C/min. From the second trial only the heating part
/// is repeated. Each on-screen control is circled like apparatus. Assessment is not changed.
/// </summary>
public partial class PracticalUIController
{
    enum HeatLesson { Thermometer, ZoomIn, ZoomOut, LookAlong, Sample, Bench, OpenHeat, SetFast, WarmUp, SetSlow, Done }

    HeatLesson heatLesson = HeatLesson.Done;
    bool wasHeating;
    Button benchViewButton;
    Vector2 lessonLookStart;

    /// <summary>Starts the lesson when the heat step begins and moves it on when the learner has done each action.</summary>
    void UpdateHeatLesson()
    {
        bool heating = session.At("heat") && session.preparation.stirrer;
        if (heating && !wasHeating)
            heatLesson = !session.steps.ShowHints ? HeatLesson.Done
                : session.TrialNumber > 1 ? HeatLesson.OpenHeat : HeatLesson.Thermometer;
        wasHeating = heating;
        if (!heating) { heatLesson = HeatLesson.Done; return; }

        var camera = session.cameraDirector;
        var s = session.Simulation;
        switch (heatLesson)
        {
            case HeatLesson.Thermometer:
                if (camera.CurrentAnchorName == "Thermometer" && !camera.IsMoving) Advance(HeatLesson.ZoomIn);
                break;
            case HeatLesson.ZoomIn:
                if (camera.ZoomFactor < .99f) Advance(HeatLesson.ZoomOut);
                break;
            case HeatLesson.ZoomOut:
                if (camera.ZoomFactor > .99f) { lessonLookStart = camera.ViewAngle; Advance(HeatLesson.LookAlong); }
                break;
            case HeatLesson.LookAlong:
                if (Vector2.Distance(camera.ViewAngle, lessonLookStart) > 4f) Advance(HeatLesson.Sample);
                break;
            case HeatLesson.Sample:
                if (camera.CurrentAnchorName == "Sample" && !camera.IsMoving) Advance(HeatLesson.Bench);
                break;
            case HeatLesson.Bench:
                if (!camera.IsInspection && !camera.IsMoving) Advance(HeatLesson.OpenHeat);
                break;
            case HeatLesson.OpenHeat:
                if (heatPopup.gameObject.activeSelf) Advance(HeatLesson.SetFast);
                break;
            case HeatLesson.SetFast:
                if (s.Rate >= FastRate - .4f) Advance(session.IsBoiling ? HeatLesson.Done : HeatLesson.WarmUp);
                break;
            case HeatLesson.WarmUp:
                if (s.bath >= s.settings.slowHeatingTemperature) Advance(HeatLesson.SetSlow);
                break;
            case HeatLesson.SetSlow:
                if (s.Rate <= s.settings.gentleRate + .2f) Advance(HeatLesson.Done);
                break;
        }
    }

    float FastRate => Mathf.Min(4f, session.Simulation.settings.maximumHeatingRate);

    void Advance(HeatLesson next)
    {
        heatLesson = next;
        session.PlayUiSound();
    }

    void SkipLessonPart()
    {
        switch (heatLesson)
        {
            case HeatLesson.ZoomIn: case HeatLesson.ZoomOut: heatLesson = HeatLesson.LookAlong; lessonLookStart = session.cameraDirector.ViewAngle; break;
            case HeatLesson.LookAlong: heatLesson = HeatLesson.Sample; break;
            case HeatLesson.Sample: heatLesson = HeatLesson.Bench; break;
            case HeatLesson.Bench: heatLesson = HeatLesson.OpenHeat; break;
        }
        session.PlayUiSound();
    }

    bool InHeatLesson => heatLesson != HeatLesson.Done && session.At("heat") && session.preparation.stirrer;

    /// <summary>The coach line for the current part of the lesson: instruction, reason, and whether it can be skipped.</summary>
    (string Instruction, string Why, bool Skippable, int Done, int Total) HeatLessonText()
    {
        string sample = session.IsBoiling ? "Fusion tube" : "Sample";
        string slow = session.Simulation.settings.slowHeatingTemperature.ToString("0");
        string gentle = session.Simulation.settings.gentleRate.ToString("0.#");
        string fast = FastRate.ToString("0.#");
        int done = (int)heatLesson, total = (int)HeatLesson.Done;
        switch (heatLesson)
        {
            case HeatLesson.Thermometer:
                return ("Tap Thermometer on the right side to look closely at the thermometer.",
                    "In a real lab you lean in to read a thermometer. This close view does the same.", false, done, total);
            case HeatLesson.ZoomIn:
                return (viewOptionsOpen ? "Tap + to zoom in on the scale." : "Tap View at the bottom left to open the view tools.",
                    "Zoom in to read the small marks. The red line rises as the water gets hotter.", true, done, total);
            case HeatLesson.ZoomOut:
                return (viewOptionsOpen ? "Tap − to zoom back out." : "Tap View at the bottom left, then tap − to zoom out.",
                    "+ brings the view closer. − moves it back.", true, done, total);
            case HeatLesson.LookAlong:
                return ("Drag the round View pad up or down to look along the scale.",
                    "Read the number at the top of the red line. That is the temperature.", true, done, total);
            case HeatLesson.Sample:
                return ($"Tap {sample} on the right side to look at the sample.",
                    "The sample is tied beside the thermometer bulb, so both are at the same temperature.", true, done, total);
            case HeatLesson.Bench:
                return (viewOptionsOpen ? "Tap Bench at the bottom left to see the whole bench."
                        : "Tap View at the bottom left, then tap Bench to see the whole bench.",
                    "You can switch between these views at any time while you heat.", true, done, total);
            case HeatLesson.OpenHeat:
                return ("Now heat the water. Tap the orange Heat button at the bottom right.",
                    "Heat opens a slider. Right gives a stronger flame. Left gives a gentler flame.", false, done, total);
            case HeatLesson.SetFast:
                return ($"Drag the Heat slider to the right until it shows {fast} °C/min.",
                    session.IsBoiling ? "Warm the liquid steadily, then watch the fusion tube for a stream of bubbles."
                        : $"{fast} °C each minute warms the water quickly while it is still far below {slow} °C.", false, done, total);
            case HeatLesson.WarmUp:
                return ($"Hold Stir on the left. Keep heating until the thermometer reads {slow} °C.",
                    "Stirring mixes the water so the bulb and the sample stay at the same temperature. Check the Thermometer view.",
                    false, done, total);
            case HeatLesson.SetSlow:
                return ($"The water is at {slow} °C. Open Heat and drag the slider left to {gentle} °C/min.",
                    "Near the melting point, heat slowly. Fast heating gives a reading that is too high.", false, done, total);
            default:
                return ("", "", false, total, total);
        }
    }

    /// <summary>Circles the on-screen control the lesson is asking for (null when nothing on screen needs pointing at).</summary>
    RectTransform HeatLessonControl()
    {
        switch (heatLesson)
        {
            case HeatLesson.Thermometer: return (RectTransform)thermometerView.transform;
            case HeatLesson.ZoomIn: return (RectTransform)(viewOptionsOpen ? zoomIn : viewOptions).transform;
            case HeatLesson.ZoomOut: return (RectTransform)(viewOptionsOpen ? zoomOut : viewOptions).transform;
            case HeatLesson.LookAlong: return viewOptionsOpen ? viewJoystick : (RectTransform)viewOptions.transform;
            case HeatLesson.Sample: return (RectTransform)sampleView.transform;
            case HeatLesson.Bench: return viewOptionsOpen && benchViewButton != null ? (RectTransform)benchViewButton.transform : (RectTransform)viewOptions.transform;
            case HeatLesson.OpenHeat: return (RectTransform)inspectionHeat.transform;
            case HeatLesson.SetFast: return heatPopup.gameObject.activeSelf ? heat.handleRect : (RectTransform)inspectionHeat.transform;
            case HeatLesson.WarmUp: return stirring.gameObject.activeSelf ? (RectTransform)stirring.transform : null;
            case HeatLesson.SetSlow: return heatPopup.gameObject.activeSelf ? heat.handleRect : (RectTransform)inspectionHeat.transform;
            default: return null;
        }
    }
}
