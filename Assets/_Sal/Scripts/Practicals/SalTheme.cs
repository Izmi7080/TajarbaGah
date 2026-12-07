using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12. One look for every screen of Saleha's practicals, in a Light and a Dark version that the student
/// picks from the menu (saved in PlayerPrefs under "Sal.Appearance"; Light by default).
/// Code asks for colours by role (SalTheme.Get) instead of fixed values. When the appearance changes, every canvas
/// with a SalThemeRoot swaps each UI colour that belongs to the old theme for the same role in the new theme, so open
/// pages, buttons and text follow immediately. SalThemed pins a single graphic to a role.
/// Light: white cards, navy ink, deep-blue accent. Dark: graphite cards, off-white ink, ice-blue accent.
/// </summary>
public static class SalTheme
{
    public enum Role
    {
        Card, CardEdge, Ink, Muted, Accent, OnAccent, Secondary, SecondaryEdge, Scrim, Track,
        Sheet,      // opaque page surface (Study, Workbook, start screens)
        Inset,      // quiet area inside a sheet: tables, side panels, graph area
        Page,       // full-screen background behind start, pause and result screens
        Highlight,  // selected row or active entry field
        Warning     // a gentle "not yet / check this" message
    }

    const string Key = "Sal.Appearance";
    static bool? dark;

    public static event Action Changed;

    public static bool Dark
    {
        get { dark ??= PlayerPrefs.GetInt(Key, 0) == 1; return dark.Value; }
        set
        {
            if (Dark == value) return;
            dark = value;
            PlayerPrefs.SetInt(Key, value ? 1 : 0);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    // Fixed highlight colours for things drawn over the 3D bench (rings, arrows): readable on the grey lab in both modes.
    public static readonly Color TouchRing = new(.945f, .937f, .910f, 1f);
    public static readonly Color TargetRing = new(.522f, .718f, .922f, 1f);

    public static Color Get(Role role) => Colour(role, Dark);

    static Color Colour(Role role, bool darkMode) => darkMode ? DarkColour(role) : LightColour(role);

    static Color LightColour(Role role) => role switch
    {
        Role.Card => new Color(1f, 1f, 1f, .96f),
        Role.CardEdge => new Color(.827f, .820f, .780f, 1f),
        Role.Ink => new Color(.016f, .173f, .325f, 1f),
        Role.Muted => new Color(.373f, .369f, .353f, 1f),
        Role.Accent => new Color(.094f, .373f, .647f, 1f),
        Role.OnAccent => Color.white,
        Role.Secondary => new Color(.945f, .937f, .910f, 1f),
        Role.SecondaryEdge => new Color(.827f, .820f, .780f, 1f),
        Role.Scrim => new Color(.02f, .03f, .05f, .35f),
        Role.Track => new Color(1f, 1f, 1f, .55f),
        Role.Sheet => new Color(1f, 1f, 1f, 1f),
        Role.Inset => new Color(.965f, .961f, .945f, 1f),
        Role.Page => new Color(.937f, .933f, .918f, .985f),
        Role.Highlight => new Color(.835f, .902f, .965f, 1f),
        Role.Warning => new Color(.600f, .260f, .040f, 1f),
        _ => Color.magenta
    };

    static Color DarkColour(Role role) => role switch
    {
        Role.Card => new Color(.086f, .098f, .114f, .95f),
        Role.CardEdge => new Color(.267f, .267f, .255f, 1f),
        Role.Ink => new Color(.945f, .937f, .910f, 1f),
        Role.Muted => new Color(.706f, .698f, .663f, 1f),
        Role.Accent => new Color(.522f, .718f, .922f, 1f),
        Role.OnAccent => new Color(.016f, .173f, .325f, 1f),
        Role.Secondary => new Color(.133f, .149f, .169f, 1f),
        Role.SecondaryEdge => new Color(.267f, .267f, .255f, 1f),
        Role.Scrim => new Color(0f, 0f, 0f, .5f),
        Role.Track => new Color(1f, 1f, 1f, .35f),
        Role.Sheet => new Color(.098f, .110f, .125f, 1f),
        Role.Inset => new Color(.122f, .137f, .157f, 1f),
        Role.Page => new Color(.055f, .063f, .075f, .985f),
        Role.Highlight => new Color(.157f, .255f, .369f, 1f),
        Role.Warning => new Color(1f, .800f, .550f, 1f),
        _ => Color.magenta
    };

    /// <summary>Colours a graphic now and whenever the appearance changes.</summary>
    public static T Apply<T>(T graphic, Role role) where T : Graphic
    {
        var themed = graphic.GetComponent<SalThemed>() ?? graphic.gameObject.AddComponent<SalThemed>();
        themed.Bind(graphic, role);
        return graphic;
    }

    // When two roles share a colour, the first listed wins (images and text are matched separately).
    static readonly Role[] ImageRoles =
        { Role.Sheet, Role.Card, Role.Page, Role.Inset, Role.Secondary, Role.Highlight, Role.Accent, Role.CardEdge,
          Role.Track, Role.Scrim, Role.Ink, Role.Muted, Role.Warning, Role.OnAccent };
    static readonly Role[] TextRoles = { Role.Ink, Role.Muted, Role.OnAccent, Role.Accent, Role.Warning };

    /// <summary>Swaps every UI colour under root that belongs to the other theme for the same role in the current theme.</summary>
    public static void Recolour(Transform root)
    {
        bool from = !Dark;
        foreach (var graphic in root.GetComponentsInChildren<Graphic>(true))
        {
            if (graphic is RawImage || graphic.GetComponent<SalThemed>() != null) continue;
            var roles = graphic is Text ? TextRoles : ImageRoles;
            foreach (var role in roles)
            {
                if (!Same(graphic.color, Colour(role, from))) continue;
                graphic.color = Colour(role, !from);
                break;
            }
        }
    }

    static bool Same(Color a, Color b) =>
        Mathf.Abs(a.r - b.r) < .004f && Mathf.Abs(a.g - b.g) < .004f && Mathf.Abs(a.b - b.b) < .004f && Mathf.Abs(a.a - b.a) < .004f;
}

/// <summary>Put on a practical's canvas: recolours everything under it when the student switches Light/Dark.</summary>
[DisallowMultipleComponent]
public sealed class SalThemeRoot : MonoBehaviour
{
    void Awake() => SalTheme.Changed += Swap;
    void OnDestroy() => SalTheme.Changed -= Swap;
    void Swap() { if (this != null) SalTheme.Recolour(transform); }
}
