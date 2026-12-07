using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12 (Phase 4): the result page opens with a short visual summary: the melting (or boiling) point in large
/// type, whether it falls in the expected range, a temperature strip with each trial drawn against the expected band,
/// and the one technique point that matters most. The full written record stays below for reference.
/// </summary>
public partial class PracticalUIController
{
    RectTransform resultSummary;
    Text summaryHeadline, summaryVerdict, summaryTechnique, summaryLow, summaryHigh, summaryBand;
    SalLineDiagram summaryStrip;

    void BuildResultSummary()
    {
        resultSummary = Card("Result summary", results, new Vector2(.10f, .60f), new Vector2(.90f, .95f), SalTheme.Get(SalTheme.Role.Inset));
        summaryHeadline = Label(resultSummary, "", new Vector2(.03f, .64f), new Vector2(.56f, .95f), 38);
        summaryHeadline.resizeTextForBestFit = true; summaryHeadline.resizeTextMinSize = 24; summaryHeadline.resizeTextMaxSize = 38;
        summaryHeadline.fontStyle = FontStyle.Bold;
        summaryVerdict = Label(resultSummary, "", new Vector2(.03f, .40f), new Vector2(.56f, .64f), 23);
        summaryTechnique = Label(resultSummary, "", new Vector2(.03f, .05f), new Vector2(.56f, .40f), 21);
        summaryTechnique.color = SalTheme.Get(SalTheme.Role.Muted);
        foreach (var text in new[] { summaryVerdict, summaryTechnique }) { text.resizeTextForBestFit = true; text.resizeTextMinSize = 15; text.resizeTextMaxSize = text.fontSize; }
        var stripArea = Rect("Temperature strip", resultSummary, new Vector2(.58f, .22f), new Vector2(.98f, .95f));
        summaryStrip = stripArea.gameObject.AddComponent<SalLineDiagram>();
        summaryStrip.raycastTarget = false;
        summaryLow = Label(resultSummary, "", new Vector2(.58f, .05f), new Vector2(.70f, .22f), 19);
        summaryHigh = Label(resultSummary, "", new Vector2(.86f, .05f), new Vector2(.98f, .22f), 19);
        summaryHigh.alignment = TextAnchor.MiddleRight;
        summaryBand = Label(resultSummary, "", new Vector2(.70f, .05f), new Vector2(.86f, .22f), 17);
        summaryBand.alignment = TextAnchor.MiddleCenter;
        summaryBand.color = SalTheme.Get(SalTheme.Role.Muted);
        var scroll = results.Find("ResultScroll") as RectTransform;
        if (scroll != null) scroll.anchorMax = new Vector2(.90f, .57f);
    }

    void RefreshResultSummary(PracticalNotebook result)
    {
        if (resultSummary == null) BuildResultSummary();
        var thermal = session.Definition.thermal;
        bool boiling = result.workflow == PracticalWorkflow.Boiling;
        var bars = new List<Vector2>();
        if (result.trials != null)
            foreach (var trial in result.trials)
            {
                if (!PracticalTrialStatistics.Reading(trial.enteredOnset, out float first)) continue;
                float second = first;
                if (!boiling) PracticalTrialStatistics.Reading(trial.enteredCompletion, out second);
                bars.Add(new Vector2(first, Mathf.Max(first, second)));
            }
        string point = boiling ? "Boiling point" : "Melting point";
        float value = result.meanPoint;
        if (bars.Count == 1) value = boiling ? bars[0].x : (bars[0].x + bars[0].y) * .5f;
        summaryHeadline.text = bars.Count == 0 ? point + " · not recorded" : $"{point} · {value:F1} °C";
        string expected = $"{thermal.referenceMinimum:0.#}–{thermal.referenceMaximum:0.#} °C";
        summaryVerdict.text = bars.Count == 0 ? "Record the readings to see your result."
            : value > thermal.referenceMaximum + .3f ? $"Above the expected {expected}. Fast heating lets the thermometer run ahead of the sample."
            : value < thermal.referenceMinimum - .3f ? $"Below the expected {expected}. An impure sample or an early reading gives a low value."
            : $"✓  Within the expected {expected}." + (bars.Count > 1 ? $" Mean of {bars.Count} trials." : "");
        string feedback = result.feedback ?? "";
        int cut = feedback.IndexOf('\n');
        string headlineFeedback = cut > 0 ? feedback.Substring(0, cut) : feedback;
        summaryTechnique.text = headlineFeedback.StartsWith("Careful technique") ? "✓  " + headlineFeedback : "Technique to improve: " + headlineFeedback;

        float low = thermal.referenceMinimum, high = thermal.referenceMaximum;
        foreach (var bar in bars) { low = Mathf.Min(low, bar.x); high = Mathf.Max(high, bar.y); }
        low = Mathf.Floor(low - 1);
        high = Mathf.Ceil(high + 1);
        summaryLow.text = $"{low:0} °C";
        summaryHigh.text = $"{high:0} °C";
        summaryBand.text = "expected";
        float X(float t) => .04f + .92f * Mathf.InverseLerp(low, high, t);
        var refMin = thermal.referenceMinimum;
        var refMax = thermal.referenceMaximum;
        var drawn = bars.ToArray();
        summaryStrip.Show((d, t) =>
        {
            d.Fill(X(refMin), .08f, X(refMax), .95f, SalLineDiagram.Ink.Fill);
            d.Line(new Vector2(.04f, .08f), new Vector2(.96f, .08f), .01f);
            for (int i = 0; i <= 4; i++) d.Line(new Vector2(.04f + .23f * i, .05f), new Vector2(.04f + .23f * i, .11f), .006f, SalLineDiagram.Ink.Muted);
            for (int i = 0; i < drawn.Length; i++)
            {
                float y = .35f + .4f * i / Mathf.Max(1, drawn.Length - 1);
                if (drawn.Length == 1) y = .5f;
                var a = new Vector2(X(drawn[i].x), y);
                var b = new Vector2(X(drawn[i].y), y);
                d.Dot(a, .018f, SalLineDiagram.Ink.Accent);
                if (b.x - a.x > .005f) { d.Line(a, b, .03f, SalLineDiagram.Ink.Accent); d.Dot(b, .018f, SalLineDiagram.Ink.Accent); }
            }
        });
    }
}
