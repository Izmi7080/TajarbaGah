using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12. A small 2D line-drawing graphic for the teaching board: each frame a drawer callback adds lines,
/// rings, boxes and arrows in a 0–1 square, so a step can be shown as a simple animated diagram.
/// Colours are theme roles, so the drawing follows Light/Dark. Reduce motion shows the finished pose.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public sealed class SalLineDiagram : MaskableGraphic
{
    public enum Ink { Line, Accent, Muted, Warning, Fill, Flame, Water }

    struct Quad { public Vector2 a, b, c, d; public Ink ink; }

    readonly List<Quad> quads = new List<Quad>();
    Action<SalLineDiagram, float> drawer;
    float started;

    /// <summary>Drawer receives a looping time 0–1 (2.6 s per loop); with Reduce motion it always receives 1.</summary>
    public void Show(Action<SalLineDiagram, float> draw)
    {
        drawer = draw;
        started = Time.unscaledTime;
        SetVerticesDirty();
    }

    public float Loop => SalAccess.ReduceMotion ? 1f : Mathf.Repeat((Time.unscaledTime - started) / 2.6f, 1f);

    protected override void OnEnable() { base.OnEnable(); SalTheme.Changed += SetVerticesDirty; }
    protected override void OnDisable() { SalTheme.Changed -= SetVerticesDirty; base.OnDisable(); }

    void Update()
    {
        if (drawer != null && !SalAccess.ReduceMotion) SetVerticesDirty();
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        quads.Clear();
        if (drawer == null) return;
        drawer(this, Loop);
        var rect = rectTransform.rect;
        float side = Mathf.Min(rect.width, rect.height * 1.6f);
        var size = new Vector2(side, side / 1.6f);
        var origin = rect.center - size * .5f;
        foreach (var q in quads)
        {
            var c = Colour(q.ink);
            int i = vh.currentVertCount;
            vh.AddVert(origin + Vector2.Scale(q.a, size), c, Vector2.zero);
            vh.AddVert(origin + Vector2.Scale(q.b, size), c, Vector2.zero);
            vh.AddVert(origin + Vector2.Scale(q.c, size), c, Vector2.zero);
            vh.AddVert(origin + Vector2.Scale(q.d, size), c, Vector2.zero);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }

    /// <summary>Chalk colours for the board (fixed, so the board looks the same in Light and Dark).</summary>
    public bool Chalk;

    Color Colour(Ink ink) => Chalk ? ChalkColour(ink) : ThemeColour(ink);

    static Color ChalkColour(Ink ink) => ink switch
    {
        Ink.Accent => new Color(1f, .86f, .42f, 1f),
        Ink.Muted => new Color(.70f, .78f, .74f, .9f),
        Ink.Warning => new Color(1f, .62f, .62f, 1f),
        Ink.Fill => new Color(1f, 1f, 1f, .16f),
        Ink.Flame => new Color(1f, .60f, .25f, 1f),
        Ink.Water => new Color(.55f, .78f, 1f, .55f),
        _ => new Color(.95f, .95f, .91f, 1f)
    };

    static Color ThemeColour(Ink ink) => ink switch
    {
        Ink.Accent => SalTheme.Get(SalTheme.Role.Accent),
        Ink.Muted => SalTheme.Get(SalTheme.Role.Muted),
        Ink.Warning => SalTheme.Get(SalTheme.Role.Warning),
        Ink.Fill => SalTheme.Get(SalTheme.Role.Highlight),
        Ink.Flame => new Color(.95f, .50f, .12f, 1f),
        Ink.Water => new Color(.40f, .68f, .92f, .55f),
        _ => SalTheme.Get(SalTheme.Role.Ink)
    };

    // Coordinates: x 0–1 across, y 0–1 up, in a 16:10 box (y is scaled so circles stay round).
    static Vector2 P(float x, float y) => new Vector2(x, y);
    const float Aspect = 1.6f;

    public SalLineDiagram Line(Vector2 a, Vector2 b, float width = .012f, Ink ink = Ink.Line)
    {
        var dir = b - a;
        dir.y /= Aspect;
        if (dir.sqrMagnitude < 1e-8f) return this;
        var n = new Vector2(-dir.y, dir.x).normalized * width * .5f;
        n.y *= Aspect;
        quads.Add(new Quad { a = a - n, b = a + n, c = b + n, d = b - n, ink = ink });
        return this;
    }

    public SalLineDiagram Path(Ink ink, float width, params Vector2[] points)
    {
        for (int i = 1; i < points.Length; i++) Line(points[i - 1], points[i], width, ink);
        return this;
    }

    public SalLineDiagram Box(float x0, float y0, float x1, float y1, float width = .01f, Ink ink = Ink.Line) =>
        Path(ink, width, P(x0, y0), P(x1, y0), P(x1, y1), P(x0, y1), P(x0, y0 - width * .5f * Aspect));

    public SalLineDiagram Fill(float x0, float y0, float x1, float y1, Ink ink = Ink.Fill)
    {
        quads.Add(new Quad { a = P(x0, y0), b = P(x0, y1), c = P(x1, y1), d = P(x1, y0), ink = ink });
        return this;
    }

    public SalLineDiagram Ring(Vector2 centre, float radius, float width = .01f, Ink ink = Ink.Line, float from = 0, float to = 1)
    {
        int segments = Mathf.Max(6, Mathf.CeilToInt(28 * (to - from)));
        Vector2 last = default;
        for (int i = 0; i <= segments; i++)
        {
            float angle = Mathf.Lerp(from, to, i / (float)segments) * Mathf.PI * 2;
            var point = centre + new Vector2(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius * Aspect);
            if (i > 0) Line(last, point, width, ink);
            last = point;
        }
        return this;
    }

    public SalLineDiagram Dot(Vector2 centre, float radius, Ink ink = Ink.Line)
    {
        for (int i = 0; i < 10; i++)
        {
            float a0 = i / 10f * Mathf.PI * 2, a1 = (i + 1) / 10f * Mathf.PI * 2;
            var p0 = centre + new Vector2(Mathf.Cos(a0) * radius, Mathf.Sin(a0) * radius * Aspect);
            var p1 = centre + new Vector2(Mathf.Cos(a1) * radius, Mathf.Sin(a1) * radius * Aspect);
            quads.Add(new Quad { a = centre, b = p0, c = p1, d = p1, ink = ink });
        }
        return this;
    }

    public SalLineDiagram Arrow(Vector2 from, Vector2 to, Ink ink = Ink.Accent, float width = .012f)
    {
        Line(from, to, width, ink);
        var dir = to - from;
        dir.y /= Aspect;
        dir.Normalize();
        var side = new Vector2(-dir.y, dir.x);
        var back = to - new Vector2(dir.x, dir.y * Aspect) * .035f;
        Line(to, back + new Vector2(side.x, side.y * Aspect) * .022f, width, ink);
        Line(to, back - new Vector2(side.x, side.y * Aspect) * .022f, width, ink);
        return this;
    }

    /// <summary>A finger tip pressing: a ring that pulses at t.</summary>
    public SalLineDiagram Tap(Vector2 at, float t)
    {
        float pulse = Mathf.Repeat(t * 2, 1);
        Ring(at, .025f + pulse * .035f, .008f, Ink.Accent);
        return Dot(at, .014f, Ink.Accent);
    }

    public static float Ease(float t) => t * t * (3 - 2 * t);
}
