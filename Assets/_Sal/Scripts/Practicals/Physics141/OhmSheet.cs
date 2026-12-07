using UnityEngine;
using UnityEngine.UI;

namespace VirtualLab.Physics141
{
    /// <summary>
    /// Shared page style for both practicals (Ohm's law pages and the chemistry Study / Workbook / Readings pages).
    /// HCI 2026-12: a clean rounded sheet with a thin edge in the student's Light or Dark theme (was cream paper
    /// pinned to a brown board). Colours are theme roles, read at the moment they are used.
    /// </summary>
    internal static class OhmSheet
    {
        internal static Color Ink => SalTheme.Get(SalTheme.Role.Ink);
        internal static Color Accent => SalTheme.Get(SalTheme.Role.Accent);
        internal static Color OnAccent => SalTheme.Get(SalTheme.Role.OnAccent);
        internal static Color Paper => SalTheme.Get(SalTheme.Role.Sheet);
        internal static Color GraphPaper => SalTheme.Get(SalTheme.Role.Inset);
        internal static Color Note => SalTheme.Get(SalTheme.Role.Inset);
        internal static Color Neutral => SalTheme.Get(SalTheme.Role.Secondary);
        internal static Color Rule => SalTheme.Get(SalTheme.Role.CardEdge);
        internal static Color Selected => SalTheme.Get(SalTheme.Role.Highlight);
        internal static Color Muted => SalTheme.Get(SalTheme.Role.Muted);

        internal static RectTransform PinnedPaper(RectTransform board, string name)
        {
            var shadow = OhmUi.Rect(board, "Sheet shadow", .013f, .022f, .985f, .978f);
            Surface(shadow, new Color(0, 0, 0, .16f));
            var edge = OhmUi.Rect(board, "Sheet edge", .011f, .029f, .983f, .984f);
            Surface(edge, Rule);
            var sheet = OhmUi.Rect(edge, name, 0, 0, 1, 1);
            sheet.offsetMin = new Vector2(1.5f, 1.5f);
            sheet.offsetMax = new Vector2(-1.5f, -1.5f);
            Surface(sheet, Paper);
            board.gameObject.AddComponent<SalThemeRoot>();
            return sheet;
        }

        internal static void Surface(RectTransform rect, Color color)
        {
            var image = OhmUi.Paint(rect, color, false);
            image.sprite = PracticalUIController.RoundedSprite();
            image.type = Image.Type.Sliced;
        }

        internal static Button PaperButton(Button button, Color surface, Color ink)
        {
            button.image.color = surface;
            var gloss = button.transform.Find("Glass highlight");
            if (gloss != null) gloss.gameObject.SetActive(false);
            button.GetComponentInChildren<Text>().color = ink;
            var colors = button.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(.93f, .95f, 1f);
            colors.pressedColor = new Color(.82f, .87f, .94f);
            colors.selectedColor = Color.white;
            colors.disabledColor = new Color(1f, 1f, 1f, .45f);
            button.colors = colors;
            return button;
        }
    }
}
