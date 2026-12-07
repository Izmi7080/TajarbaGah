using System;
using UnityEngine;
using Ink = SalLineDiagram.Ink;

/// <summary>
/// HCI 2026-12. One simple animated line diagram per step, shown on the teaching board beside the instruction.
/// Ohm's law steps are chosen from the step heading; chemistry steps from the step id.
/// Coordinates are 0–1 across and up. Accent = the thing to act on now.
/// </summary>
public static class SalStepDiagrams
{
    static Vector2 P(float x, float y) => new Vector2(x, y);
    static float E(float t) => SalLineDiagram.Ease(Mathf.Clamp01(t));

    public static Action<SalLineDiagram, float> ForOhm(string heading)
    {
        string h = (heading ?? "").ToLowerInvariant();
        if (h.Contains("meet")) return Equipment;
        if (h.Contains("draw")) return CircuitDrawing;
        if (h.Contains("clean")) return CleanLead;
        if (h.Contains("mount")) return MountWire;
        if (h.Contains("dial") || h.Contains("set the meters")) return MeterDial;
        if (h.Contains("connect") || h.Contains("rewiring")) return ConnectWire;
        if (h.Contains("check the meters")) return ZeroCheck;
        if (h.Contains("rheostat") || h.Contains("center")) return CentreSlider;
        if (h.Contains("6.0") || h.Contains("set the supply")) return SupplyKnob;
        if (h.Contains("turn on") || h.Contains("switch off the supply") || h.Contains("before rewiring")) return PowerButton;
        if (h.Contains("read") || h.Contains("wait")) return Readings;
        if (h.Contains("close the circuit") || h.Contains("check the circuit") || h.Contains("switch off")) return KeySwitch;
        if (h.Contains("workbook") || h.Contains("complete")) return Graph;
        return Equipment;
    }

    public static Action<SalLineDiagram, float> ForChemistry(string stepId, bool boiling) => stepId switch
    {
        "setup" => WaterBathAssembly,
        "water" => FillBeaker,
        "sample" => SampleToMortar,
        "grind" => Grind,
        "pack" => PackCapillary,
        "seal" => SealCapillary,
        "invert" => InvertCapillary,
        "attach" => AttachThread,
        "immerse" => Immerse,
        "ignite" => boiling ? HeaterOn : LightBurner,
        "heat" => boiling ? Bubbles : HeatAndWatch,
        "shutdown" => boiling ? HeaterOff : FlameOff,
        _ => Notebook
    };

    // ---------- Ohm's law ----------
    static void Supply(SalLineDiagram d, float x, float y) { d.Box(x, y, x + .16f, y + .16f); d.Dot(P(x + .045f, y + .03f), .01f, Ink.Warning); d.Dot(P(x + .115f, y + .03f), .01f); }
    static void Meter(SalLineDiagram d, float x, float y, string unit) { d.Box(x, y, x + .12f, y + .18f); d.Box(x + .02f, y + .11f, x + .10f, y + .16f, .006f, Ink.Muted); d.Ring(P(x + .06f, y + .06f), .025f, .008f); }
    static void Rheostat(SalLineDiagram d, float x, float y, float w, float slider)
    {
        d.Box(x, y, x + w, y + .06f);
        for (int i = 0; i < 12; i++) d.Line(P(x + .02f + i * (w - .04f) / 11, y), P(x + .02f + i * (w - .04f) / 11, y + .06f), .004f, Ink.Muted);
        d.Line(P(x, y + .09f), P(x + w, y + .09f), .008f);
        float sx = x + .02f + slider * (w - .04f);
        d.Fill(sx - .015f, y + .06f, sx + .015f, y + .12f, Ink.Accent);
    }

    static void Equipment(SalLineDiagram d, float t)
    {
        Supply(d, .06f, .55f); Meter(d, .32f, .55f, "A"); Meter(d, .52f, .55f, "V");
        d.Box(.06f, .18f, .22f, .28f); Rheostat(d, .32f, .18f, .30f, .5f); d.Box(.72f, .18f, .94f, .28f); d.Line(P(.75f, .25f), P(.91f, .25f), .006f, Ink.Muted);
        var spots = new[] { P(.14f, .63f), P(.38f, .64f), P(.58f, .64f), P(.14f, .23f), P(.47f, .27f), P(.83f, .23f) };
        int i = Mathf.Min(spots.Length - 1, Mathf.FloorToInt(t * spots.Length));
        d.Tap(spots[i], t * spots.Length);
    }

    static void Loop(SalLineDiagram d, float progress, Ink ink)
    {
        var path = new[] { P(.12f, .25f), P(.12f, .75f), P(.88f, .75f), P(.88f, .25f), P(.12f, .25f) };
        float total = 0; for (int i = 1; i < path.Length; i++) total += Vector2.Distance(path[i - 1], path[i]);
        float left = progress * total;
        for (int i = 1; i < path.Length && left > 0; i++)
        {
            float seg = Vector2.Distance(path[i - 1], path[i]);
            d.Line(path[i - 1], Vector2.Lerp(path[i - 1], path[i], Mathf.Clamp01(left / seg)), .01f, ink);
            left -= seg;
        }
    }

    static void CircuitDrawing(SalLineDiagram d, float t)
    {
        Loop(d, 1, Ink.Muted);
        Loop(d, E(t * 1.2f), Ink.Accent);
        d.Fill(.42f, .72f, .58f, .78f, Ink.Fill); d.Box(.42f, .72f, .58f, .78f, .008f);   // resistor (wire)
        d.Ring(P(.12f, .5f), .04f, .008f); d.Ring(P(.88f, .5f), .04f, .008f);              // meters
        d.Line(P(.40f, .25f), P(.48f, .32f), .01f); d.Line(P(.62f, .22f), P(.62f, .28f), .012f); d.Line(P(.66f, .20f), P(.66f, .30f), .006f); // key, cell
    }

    static void CleanLead(SalLineDiagram d, float t)
    {
        d.Fill(.25f, .30f, .75f, .45f, Ink.Fill); d.Box(.25f, .30f, .75f, .45f);
        float x = .35f + Mathf.PingPong(t * 4, 1) * .3f;
        d.Line(P(x, .40f), P(x + .2f, .75f), .016f, Ink.Warning);
        d.Arrow(P(.38f, .20f), P(.62f, .20f)); d.Arrow(P(.62f, .14f), P(.38f, .14f));
    }

    static void MountWire(SalLineDiagram d, float t)
    {
        d.Box(.15f, .25f, .85f, .40f);
        d.Ring(P(.25f, .45f), .03f); d.Ring(P(.75f, .45f), .03f);
        float drop = 1 - E(t * 1.4f);
        d.Line(P(.22f, .52f + drop * .25f), P(.78f, .52f + drop * .25f), .01f, Ink.Accent);
        if (drop > .05f) d.Arrow(P(.5f, .9f), P(.5f, .62f + drop * .2f));
    }

    static void MeterDial(SalLineDiagram d, float t)
    {
        d.Box(.36f, .12f, .64f, .88f); d.Box(.41f, .66f, .59f, .80f, .008f, Ink.Muted);
        d.Ring(P(.5f, .38f), .09f, .012f);
        float angle = Mathf.Lerp(90, -30, E(t * 1.3f)) * Mathf.Deg2Rad;
        d.Line(P(.5f, .38f), P(.5f + Mathf.Cos(angle) * .08f, .38f + Mathf.Sin(angle) * .08f * 1.6f), .014f, Ink.Accent);
        d.Ring(P(.5f, .38f), .13f, .008f, Ink.Accent, .9f, 1.15f);
    }

    static void ConnectWire(SalLineDiagram d, float t)
    {
        var a = P(.2f, .35f); var b = P(.8f, .35f);
        d.Ring(a, .045f, .012f); d.Ring(b, .045f, .012f, Ink.Accent);
        float k = E(t * 1.3f);
        Vector2 last = a;
        for (int i = 1; i <= 20; i++)
        {
            float s = i / 20f * k;
            var p = Vector2.Lerp(a, b, s) + Vector2.up * Mathf.Sin(s * Mathf.PI) * .35f;
            d.Line(last, p, .014f, Ink.Accent); last = p;
        }
        d.Dot(last, .02f, Ink.Warning);
    }

    static void ZeroCheck(SalLineDiagram d, float t)
    {
        Meter(d, .22f, .3f, "A"); Meter(d, .62f, .3f, "V");
        d.Line(P(.25f, .47f), P(.31f, .47f), .012f, Ink.Accent); d.Line(P(.65f, .47f), P(.71f, .47f), .012f, Ink.Accent);
        d.Tap(t < .5f ? P(.28f, .44f) : P(.68f, .44f), t * 2);
    }

    static void CentreSlider(SalLineDiagram d, float t)
    {
        Rheostat(d, .12f, .35f, .76f, Mathf.Lerp(.05f, .5f, E(t * 1.4f)));
        d.Ring(P(.5f, .52f), .03f, .008f, Ink.Accent);
        d.Arrow(P(.2f, .25f), P(.45f, .25f));
    }

    static void SupplyKnob(SalLineDiagram d, float t)
    {
        Supply(d, .30f, .18f);
        d.Box(.33f, .27f, .43f, .32f, .006f, Ink.Muted);
        d.Ring(P(.62f, .5f), .1f, .012f);
        float angle = Mathf.Lerp(120, -20, E(t * 1.3f)) * Mathf.Deg2Rad;
        d.Line(P(.62f, .5f), P(.62f + Mathf.Cos(angle) * .09f, .5f + Mathf.Sin(angle) * .09f * 1.6f), .014f, Ink.Accent);
        d.Ring(P(.62f, .5f), .14f, .008f, Ink.Accent, .95f, 1.2f);
    }

    static void PowerButton(SalLineDiagram d, float t)
    {
        Supply(d, .32f, .25f);
        d.Box(.36f, .36f, .52f, .45f, .008f, Ink.Muted);
        d.Tap(P(.43f, .30f), t);
    }

    static void KeySwitch(SalLineDiagram d, float t)
    {
        d.Box(.2f, .25f, .8f, .35f);
        d.Dot(P(.3f, .4f), .025f); d.Dot(P(.7f, .4f), .025f);
        float lift = Mathf.PingPong(t * 2, 1) * 25 * Mathf.Deg2Rad;
        d.Line(P(.3f, .42f), P(.3f + Mathf.Cos(lift) * .4f, .42f + Mathf.Sin(lift) * .4f * 1.6f), .02f, Ink.Accent);
    }

    static void Readings(SalLineDiagram d, float t)
    {
        Rheostat(d, .1f, .15f, .8f, .15f + Mathf.Floor(t * 5) / 5f * .8f);
        Meter(d, .25f, .45f, "A"); Meter(d, .63f, .45f, "V");
        float level = (.15f + Mathf.Floor(t * 5) / 5f * .8f);
        d.Fill(.27f, .56f, .27f + .08f * level, .61f, Ink.Accent); d.Fill(.65f, .56f, .65f + .08f * level, .61f, Ink.Accent);
    }

    static void Graph(SalLineDiagram d, float t)
    {
        d.Line(P(.15f, .15f), P(.15f, .9f), .01f); d.Line(P(.15f, .15f), P(.9f, .15f), .01f);
        for (int i = 1; i <= 5; i++) d.Dot(P(.15f + i * .13f, .15f + i * .14f), .012f);
        d.Line(P(.15f, .15f), Vector2.Lerp(P(.15f, .15f), P(.85f, .9f), E(t * 1.3f)), .01f, Ink.Accent);
    }

    // ---------- Chemistry ----------
    static void Tripod(SalLineDiagram d, float x, float y) { d.Line(P(x - .1f, y), P(x - .07f, y + .25f)); d.Line(P(x + .1f, y), P(x + .07f, y + .25f)); d.Line(P(x - .09f, y + .25f), P(x + .09f, y + .25f), .014f); }
    static void Beaker(SalLineDiagram d, float x, float y, float water, float w = .16f, float h = .3f)
    {
        if (water > 0) d.Fill(x - w * .5f + .006f, y + .006f, x + w * .5f - .006f, y + h * water, Ink.Water);
        d.Path(Ink.Line, .01f, P(x - w * .5f, y + h), P(x - w * .5f, y), P(x + w * .5f, y), P(x + w * .5f, y + h));
    }
    static void Thermometer(SalLineDiagram d, float x, float y0, float y1, float level)
    {
        d.Path(Ink.Line, .008f, P(x - .012f, y1), P(x - .012f, y0 + .02f)); d.Path(Ink.Line, .008f, P(x + .012f, y1), P(x + .012f, y0 + .02f));
        d.Dot(P(x, y0 + .01f), .02f, Ink.Warning);
        d.Line(P(x, y0 + .02f), P(x, Mathf.Lerp(y0 + .02f, y1 - .02f, level)), .008f, Ink.Warning);
    }
    static void Burner(SalLineDiagram d, float x, float y, float flame)
    {
        d.Box(x - .02f, y, x + .02f, y + .14f); d.Line(P(x - .06f, y), P(x + .06f, y), .014f);
        if (flame > 0) { d.Line(P(x - .015f, y + .15f), P(x, y + .15f + .1f * flame), .014f, Ink.Flame); d.Line(P(x + .015f, y + .15f), P(x, y + .15f + .1f * flame), .014f, Ink.Flame); }
    }
    static void Mortar(SalLineDiagram d, float x, float y) { d.Path(Ink.Line, .012f, P(x - .14f, y + .16f), P(x - .1f, y), P(x + .1f, y), P(x + .14f, y + .16f)); }
    static void Capillary(SalLineDiagram d, Vector2 bottom, Vector2 top, float fill, Ink ink = Ink.Line)
    {
        d.Line(bottom, top, .012f, ink);
        if (fill > 0) d.Line(bottom, Vector2.Lerp(bottom, top, fill), .02f, Ink.Fill);
    }

    static void WaterBathAssembly(SalLineDiagram d, float t)
    {
        Burner(d, .5f, .08f, 0);
        float a = E(t * 3), b = E(t * 3 - 1), c = E(t * 3 - 2);
        Tripod(d, .5f + (1 - a) * .32f, .08f);
        d.Line(P(.38f + (1 - b) * .3f, .34f), P(.62f + (1 - b) * .3f, .34f), .016f, b < 1 ? Ink.Accent : Ink.Line);
        Beaker(d, .5f + (1 - c) * .3f, .35f, 0);
        d.Arrow(P(.9f, .7f), P(.66f, .7f));
    }

    static void FillBeaker(SalLineDiagram d, float t)
    {
        d.Path(Ink.Line, .014f, P(.62f, .9f), P(.5f, .9f), P(.5f, .82f));
        float level = E(t * 1.2f) * .65f;
        d.Line(P(.5f, .8f), P(.5f, .22f + level * .4f), .01f, Ink.Water);
        Beaker(d, .5f, .2f, level, .24f, .42f);
        d.Line(P(.36f, .2f + .42f * .65f), P(.4f, .2f + .42f * .65f), .01f, Ink.Accent);
        d.Line(P(.6f, .2f + .42f * .65f), P(.64f, .2f + .42f * .65f), .01f, Ink.Accent);
    }

    static void SampleToMortar(SalLineDiagram d, float t)
    {
        Mortar(d, .65f, .2f); d.Box(.12f, .2f, .26f, .4f);
        var p = Vector2.Lerp(P(.19f, .45f), P(.65f, .3f), E(t * 1.3f)) + Vector2.up * Mathf.Sin(E(t * 1.3f) * Mathf.PI) * .25f;
        d.Dot(p, .02f, Ink.Accent); d.Dot(p + P(.02f, .01f), .015f, Ink.Accent);
    }

    static void Grind(SalLineDiagram d, float t)
    {
        Mortar(d, .5f, .2f);
        float a = t * Mathf.PI * 4;
        var tip = P(.5f + Mathf.Cos(a) * .05f, .26f);
        d.Line(tip, tip + P(.12f, .5f), .03f, Ink.Accent);
        for (int i = 0; i < 6; i++) d.Dot(P(.44f + i * .024f, .23f), .008f, Ink.Muted);
    }

    static void PackCapillary(SalLineDiagram d, float t)
    {
        float bounce = Mathf.Abs(Mathf.Sin(t * Mathf.PI * 4)) * .06f;
        Capillary(d, P(.5f, .18f + bounce), P(.5f, .8f + bounce), .08f + E(t) * .12f, Ink.Accent);
        d.Line(P(.35f, .17f), P(.65f, .17f), .014f);
        d.Arrow(P(.62f, .6f), P(.62f, .4f));
    }

    static void SealCapillary(SalLineDiagram d, float t)
    {
        Burner(d, .4f, .1f, 1);
        float k = E(t * 1.3f);
        Capillary(d, Vector2.Lerp(P(.75f, .4f), P(.42f, .36f), k), Vector2.Lerp(P(.95f, .7f), P(.62f, .66f), k), 0, Ink.Accent);
    }

    static void InvertCapillary(SalLineDiagram d, float t)
    {
        d.Path(Ink.Line, .01f, P(.44f, .7f), P(.44f, .15f), P(.56f, .15f), P(.56f, .7f));
        d.Fill(.446f, .156f, .554f, .35f, Ink.Water);
        float k = E(t * 1.3f);
        var top = Vector2.Lerp(P(.8f, .85f), P(.5f, .2f), k); var bottom = Vector2.Lerp(P(.8f, .5f), P(.5f, .6f), k);
        Capillary(d, bottom, top, 0, Ink.Accent);
    }

    static void AttachThread(SalLineDiagram d, float t)
    {
        Thermometer(d, .45f, .15f, .85f, .2f);
        Capillary(d, P(.49f, .18f), P(.49f, .5f), .12f);
        float k = E(t * 1.3f);
        d.Ring(P(.47f, .42f), .05f, .01f, Ink.Accent, 0, k);
    }

    static void Immerse(SalLineDiagram d, float t)
    {
        Beaker(d, .5f, .1f, .7f, .32f, .5f);
        float drop = (1 - E(t * 1.3f)) * .3f;
        Thermometer(d, .48f, .2f + drop, .95f + drop, .2f);
        Capillary(d, P(.52f, .22f + drop), P(.52f, .5f + drop), .12f);
        d.Line(P(.36f, .45f), P(.64f, .45f), .006f, Ink.Muted);
    }

    static void LightBurner(SalLineDiagram d, float t)
    {
        Burner(d, .5f, .15f, E(t * 1.5f));
        Tripod(d, .5f, .15f);
        d.Tap(P(.5f, .2f), t);
    }

    static void FlameOff(SalLineDiagram d, float t)
    {
        Burner(d, .5f, .15f, 1 - E(t * 1.5f));
        Tripod(d, .5f, .15f);
        d.Tap(P(.5f, .2f), t);
    }

    static void HeaterOn(SalLineDiagram d, float t) { d.Box(.3f, .12f, .7f, .22f); d.Fill(.32f, .14f, .32f + .36f * E(t * 1.3f), .2f, Ink.Flame); Beaker(d, .5f, .23f, .6f, .3f, .4f); }
    static void HeaterOff(SalLineDiagram d, float t) { d.Box(.3f, .12f, .7f, .22f); d.Fill(.32f, .14f, .32f + .36f * (1 - E(t * 1.3f)), .2f, Ink.Flame); Beaker(d, .5f, .23f, .6f, .3f, .4f); }

    static void HeatAndWatch(SalLineDiagram d, float t)
    {
        Burner(d, .3f, .05f, 1); Tripod(d, .3f, .05f);
        Beaker(d, .3f, .31f, .7f, .26f, .4f);
        Thermometer(d, .28f, .36f, .92f, .25f + t * .5f);
        Capillary(d, P(.32f, .38f), P(.32f, .62f), .12f);
        float stir = Mathf.PingPong(t * 4, 1) * .06f;
        d.Line(P(.38f, .36f + stir), P(.38f, .85f + stir), .008f, Ink.Muted);
        // Zoomed sample: solid becomes liquid.
        d.Box(.62f, .3f, .9f, .82f, .008f, Ink.Muted);
        d.Path(Ink.Line, .01f, P(.72f, .78f), P(.72f, .38f), P(.8f, .38f), P(.8f, .78f));
        float melt = E(t * 1.2f);
        d.Fill(.726f, .386f, .794f, .5f, melt < .5f ? Ink.Fill : Ink.Water);
        if (melt > .3f && melt < .9f) d.Dot(P(.76f, .46f), .012f, Ink.Accent);
    }

    static void Bubbles(SalLineDiagram d, float t)
    {
        d.Box(.3f, .08f, .7f, .16f); d.Fill(.32f, .1f, .68f, .14f, Ink.Flame);
        Beaker(d, .5f, .17f, .7f, .34f, .45f);
        d.Path(Ink.Line, .008f, P(.47f, .75f), P(.47f, .25f), P(.53f, .25f), P(.53f, .75f));
        Capillary(d, P(.5f, .3f), P(.5f, .55f), 0, Ink.Muted);
        for (int i = 0; i < 4; i++) d.Dot(P(.5f, .32f + Mathf.Repeat(t + i * .25f, 1) * .3f), .01f, Ink.Accent);
    }

    static void Notebook(SalLineDiagram d, float t)
    {
        d.Box(.25f, .1f, .75f, .9f);
        for (int i = 0; i < 6; i++) d.Line(P(.3f, .78f - i * .1f), P(.3f + .4f * Mathf.Clamp01(t * 6 - i), .78f - i * .1f), .008f, i == Mathf.FloorToInt(t * 6) ? Ink.Accent : Ink.Muted);
    }
}
