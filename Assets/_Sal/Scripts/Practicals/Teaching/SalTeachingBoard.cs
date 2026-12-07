using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12. The teaching board: an in-world board on the back wall behind the apparatus that shows the current
/// step (title, one short instruction) beside a small animated line diagram of the action. When the camera moves in for
/// a close-up and the board is out of view or too small to read, a docked copy appears on screen under the step badge.
/// Both copies follow Light/Dark.
/// </summary>
public sealed class SalTeachingBoard : MonoBehaviour
{
    const float PixelWidth = 1500, PixelHeight = 620;
    Canvas worldCanvas;
    RectTransform dock;
    Text worldTitle, worldCue, dockTitle;
    SalLineDiagram worldDiagram, dockDiagram;
    Camera viewCamera;
    bool hidden;

    public bool BoardVisible { get; private set; }
    /// <summary>Keeps the docked copy hidden while something else uses its corner (e.g. a prediction card).</summary>
    public bool SuppressDock;
    public RectTransform Dock => dock;

    /// <summary>Builds the board at the given centre, facing along the camera's view direction.</summary>
    public static SalTeachingBoard Create(Transform owner, Vector3 centre, float yaw, float width, RectTransform screenParent, Camera camera)
    {
        var root = new GameObject("Teaching board");
        root.transform.SetParent(owner, true);
        root.transform.SetPositionAndRotation(centre, Quaternion.Euler(0, yaw, 0));
        var board = root.AddComponent<SalTeachingBoard>();
        board.viewCamera = camera;
        board.Build(width, screenParent);
        return board;
    }

    /// <summary>
    /// Places the board just behind the bench (the back wall side), centred in the upper part of a typical bench view.
    /// viewPosition/viewRotation/fov describe that view; the board fills about widthFraction of the screen width.
    /// </summary>
    public static SalTeachingBoard CreateBehind(Transform owner, Bounds bench, Vector3 viewPosition, Quaternion viewRotation,
        float fov, float aspect, RectTransform screenParent, Camera camera, float viewportY = .78f, float widthFraction = .5f)
    {
        var flat = viewRotation * Vector3.forward;
        flat.y = 0;
        flat.Normalize();
        float back = float.MinValue;
        for (int i = 0; i < 8; i++)
        {
            var corner = new Vector3((i & 1) == 0 ? bench.min.x : bench.max.x, (i & 2) == 0 ? bench.min.y : bench.max.y,
                (i & 4) == 0 ? bench.min.z : bench.max.z);
            back = Mathf.Max(back, Vector3.Dot(corner - viewPosition, flat));
        }
        back += .14f;
        float tan = Mathf.Tan(fov * .5f * Mathf.Deg2Rad);
        var ray = viewRotation * new Vector3(0, (viewportY - .5f) * 2 * tan, 1);
        float along = back / Mathf.Max(.05f, Vector3.Dot(ray, flat));
        var centre = viewPosition + ray * along;
        float width = 2 * back * tan * aspect * widthFraction;
        float yaw = Quaternion.LookRotation(flat).eulerAngles.y;
        return Create(owner, centre, yaw, width, screenParent, camera);
    }

    void Build(float width, RectTransform screenParent)
    {
        worldCanvas = gameObject.AddComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = -5;
        gameObject.AddComponent<SalThemeRoot>();
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(PixelWidth, PixelHeight);
        float scale = width / PixelWidth;
        rect.localScale = Vector3.one * scale;

        var frame = Panel("Board frame", rect, Vector2.zero, Vector2.one, SalTheme.Role.CardEdge);
        var face = Panel("Board face", frame, Vector2.zero, Vector2.one, SalTheme.Role.Sheet);
        face.offsetMin = new Vector2(8, 8);
        face.offsetMax = new Vector2(-8, -8);
        worldTitle = Label(face, "Board step", .04f, .74f, .52f, .94f, 50, SalTheme.Role.Accent, FontStyle.Bold);
        worldCue = Label(face, "Board instruction", .04f, .08f, .52f, .72f, 44, SalTheme.Role.Ink, FontStyle.Normal);
        worldCue.alignment = TextAnchor.UpperLeft;
        var picture = Panel("Board diagram area", face, new Vector2(.55f, .06f), new Vector2(.97f, .94f), SalTheme.Role.Inset);
        worldDiagram = Diagram(picture);

        dock = new GameObject("Docked teaching board", typeof(RectTransform)).GetComponent<RectTransform>();
        dock.SetParent(screenParent, false);
        dock.anchorMin = dock.anchorMax = new Vector2(0, 1);
        dock.pivot = new Vector2(0, 1);
        dock.anchoredPosition = new Vector2(24, -104);
        dock.sizeDelta = new Vector2(250, 176);
        var dockFace = Panel("Docked board face", dock, Vector2.zero, Vector2.one, SalTheme.Role.Card);
        PracticalUiStyle.Edge(dockFace.GetComponent<Image>());
        dockTitle = Label(dockFace, "Docked board step", .06f, .78f, .94f, .97f, 18, SalTheme.Role.Accent, FontStyle.Bold);
        dockTitle.resizeTextForBestFit = true;
        dockTitle.resizeTextMinSize = 12;
        dockTitle.resizeTextMaxSize = 18;
        var dockPicture = Panel("Docked board diagram", dockFace, new Vector2(.05f, .05f), new Vector2(.95f, .78f), SalTheme.Role.Inset);
        dockDiagram = Diagram(dockPicture);
        dock.gameObject.SetActive(false);
    }

    static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, SalTheme.Role role)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = PracticalUIController.RoundedSprite();
        image.type = Image.Type.Sliced;
        image.color = SalTheme.Get(role);
        image.raycastTarget = false;
        return rect;
    }

    static Text Label(Transform parent, string name, float l, float b, float r, float t, int size, SalTheme.Role role, FontStyle style)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(l, b);
        rect.anchorMax = new Vector2(r, t);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var text = rect.gameObject.AddComponent<Text>();
        text.font = PracticalUiStyle.UiFont;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = SalTheme.Get(role);
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(10, size / 2);
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        return text;
    }

    static SalLineDiagram Diagram(RectTransform parent)
    {
        var rect = new GameObject("Line diagram", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(.05f, .06f);
        rect.anchorMax = new Vector2(.95f, .94f);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        var diagram = rect.gameObject.AddComponent<SalLineDiagram>();
        diagram.raycastTarget = false;
        return diagram;
    }

    string shownTitle, shownCue;
    Action<SalLineDiagram, float> shownDrawer;

    public void Present(string title, string cue, Action<SalLineDiagram, float> drawer)
    {
        if (title == shownTitle && cue == shownCue && drawer == shownDrawer) return;
        worldTitle.text = dockTitle.text = title;
        worldCue.text = cue;
        if (drawer != shownDrawer)
        {
            worldDiagram.Show(drawer);
            dockDiagram.Show(drawer);
        }
        shownTitle = title;
        shownCue = cue;
        shownDrawer = drawer;
    }

    /// <summary>Hide both copies (pages open, menus, results).</summary>
    public void SetHidden(bool value)
    {
        hidden = value;
        worldCanvas.enabled = !value;
        if (value) dock.gameObject.SetActive(false);
    }

    void LateUpdate()
    {
        if (hidden || viewCamera == null) return;
        BoardVisible = Readable();
        // In close-ups the board would only be a bright shape behind the apparatus (e.g. behind a white sample),
        // so it is drawn only when it can be read; the docked copy covers the other moments.
        if (worldCanvas.enabled != BoardVisible) worldCanvas.enabled = BoardVisible;
        bool showDock = !BoardVisible && !SuppressDock;
        if (dock.gameObject.activeSelf != showDock) dock.gameObject.SetActive(showDock);
    }

    // Readable = all four corners on screen, facing the camera, and at least 14% of the screen tall.
    bool Readable()
    {
        var rect = (RectTransform)transform;
        var corners = new Vector3[4];
        rect.GetWorldCorners(corners);
        float minY = float.MaxValue, maxY = float.MinValue;
        foreach (var corner in corners)
        {
            var p = viewCamera.WorldToViewportPoint(corner);
            if (p.z <= 0 || p.x < -.02f || p.x > 1.02f || p.y < -.02f || p.y > 1.02f) return false;
            minY = Mathf.Min(minY, p.y);
            maxY = Mathf.Max(maxY, p.y);
        }
        return maxY - minY > .14f && Vector3.Dot(transform.forward, viewCamera.transform.forward) > .5f;
    }
}
