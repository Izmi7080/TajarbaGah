using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// HCI 2026-12. The teaching board: a wall chalkboard behind the apparatus. It keeps everything about progress in one
/// place so the screen stays clear:
///  • the step number and the step's goal;
///  • a checklist of every step (done, current, still to come);
///  • a short note on why the current action matters, beside a small animated chalk diagram of it;
///  • a "Step done" line that stays up during the next step, so what was just learned is still there to read.
/// When the camera moves in for a close-up and the board cannot be read, a small docked copy (goal, progress dots and
/// diagram) appears in the top-left corner of the screen. The board keeps its chalkboard colours in Light and Dark.
/// </summary>
public sealed class SalTeachingBoard : MonoBehaviour
{
    const float PixelWidth = 1600, PixelHeight = 840;
    static readonly Color Wood = new Color(.40f, .26f, .15f, 1f);
    static readonly Color WoodDark = new Color(.29f, .18f, .10f, 1f);
    static readonly Color Slate = new Color(.15f, .27f, .22f, 1f);
    static readonly Color ChalkWhite = new Color(.95f, .95f, .91f, 1f);
    static readonly Color ChalkYellow = new Color(1f, .86f, .42f, 1f);
    static readonly Color ChalkGreen = new Color(.62f, .90f, .62f, 1f);
    static readonly Color ChalkDim = new Color(.70f, .78f, .74f, .62f);

    Canvas worldCanvas;
    RectTransform dock, checklist, doneStrip;
    Text stage, title, note, done, dockTitle, dockDone;
    RectTransform[] rows = System.Array.Empty<RectTransform>();
    const int VisibleRows = 7;
    SalLineDiagram worldDiagram, dockDiagram;
    Image[] rowMarks = Array.Empty<Image>(), rowFaces = Array.Empty<Image>(), dockDots = Array.Empty<Image>();
    Text[] rowNumbers = Array.Empty<Text>(), rowNames = Array.Empty<Text>();
    RectTransform dockDotRow;
    Camera viewCamera;
    bool hidden;

    public bool BoardVisible { get; private set; }
    /// <summary>Keeps the docked copy hidden while something else uses its corner (e.g. a prediction card).</summary>
    public bool SuppressDock;
    public RectTransform Dock => dock;
    /// <summary>The board is drawn only when it covers at least this share of the screen height (else the dock shows).</summary>
    public float MinReadableHeight = .14f;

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
        var rect = (RectTransform)transform;
        rect.sizeDelta = new Vector2(PixelWidth, PixelHeight);
        rect.localScale = Vector3.one * (width / PixelWidth);

        // Wooden frame, slate face, chalk ledge with two sticks of chalk and a duster.
        var frame = Panel("Board frame", rect, new Vector2(0, .06f), Vector2.one, Wood, 10);
        var face = Panel("Board face", frame, Vector2.zero, Vector2.one, Slate, 4);
        face.offsetMin = new Vector2(26, 26);
        face.offsetMax = new Vector2(-26, -26);
        var ledge = Panel("Chalk ledge", rect, new Vector2(-.012f, .022f), new Vector2(1.012f, .072f), WoodDark, 6);
        Panel("Chalk stick", ledge, new Vector2(.70f, .62f), new Vector2(.745f, .98f), ChalkWhite, 3);
        Panel("Chalk stick yellow", ledge, new Vector2(.76f, .62f), new Vector2(.795f, .98f), ChalkYellow, 3);
        var duster = Panel("Board duster", ledge, new Vector2(.83f, .55f), new Vector2(.93f, 1.6f), new Color(.30f, .30f, .32f, 1f), 6);
        Panel("Duster top", duster, new Vector2(0, .62f), Vector2.one, new Color(.55f, .40f, .25f, 1f), 4);
        // Names "Stage" and "Current task title" are what the smoke tests read.
        stage = Label(face, "Stage", .03f, .89f, .60f, .975f, 32, ChalkDim, FontStyle.Normal);
        title = Label(face, "Current task title", .03f, .765f, .97f, .895f, 58, ChalkYellow, FontStyle.Bold);
        Panel("Title underline", face, new Vector2(.03f, .752f), new Vector2(.42f, .757f), new Color(1f, .86f, .42f, .55f), 0);
        checklist = Rect("Step checklist", face, .03f, .05f, .33f, .72f);
        Panel("Checklist divider", face, new Vector2(.346f, .07f), new Vector2(.348f, .71f), new Color(1, 1, 1, .16f), 0);
        note = Label(face, "Board instruction", .37f, .28f, .645f, .72f, 42, ChalkWhite, FontStyle.Normal);
        note.alignment = TextAnchor.UpperLeft;
        var picture = Rect("Board diagram area", face, .66f, .28f, .975f, .74f);
        worldDiagram = Diagram(picture);
        doneStrip = Panel("Step done strip", face, new Vector2(.37f, .05f), new Vector2(.975f, .245f), new Color(1, 1, 1, .06f), 8);
        done = Label(doneStrip, "Board done", .03f, .06f, .97f, .94f, 32, ChalkGreen, FontStyle.Normal);
        done.supportRichText = true;
        doneStrip.gameObject.SetActive(false);

        dock = new GameObject("Docked teaching board", typeof(RectTransform)).GetComponent<RectTransform>();
        dock.SetParent(screenParent, false);
        dock.anchorMin = dock.anchorMax = new Vector2(0, 1);
        dock.pivot = new Vector2(0, 1);
        dock.anchoredPosition = new Vector2(24, -18);
        dock.sizeDelta = new Vector2(300, 272);
        var dockFrame = Panel("Docked board frame", dock, Vector2.zero, Vector2.one, Wood, 10);
        var dockFace = Panel("Docked board face", dockFrame, Vector2.zero, Vector2.one, Slate, 6);
        dockFace.offsetMin = new Vector2(7, 7);
        dockFace.offsetMax = new Vector2(-7, -7);
        dockTitle = Label(dockFace, "Docked board step", .05f, .80f, .95f, .98f, 19, ChalkYellow, FontStyle.Bold);
        dockTitle.resizeTextMinSize = 13;
        dockDotRow = Rect("Docked progress", dockFace, .05f, .73f, .95f, .80f);
        var dockPicture = Rect("Docked board diagram", dockFace, .04f, .25f, .96f, .72f);
        dockDone = Label(dockFace, "Docked board done", .05f, .02f, .95f, .24f, 15, ChalkGreen, FontStyle.Normal);
        dockDone.supportRichText = true;
        dockDone.resizeTextMinSize = 11;
        dockDiagram = Diagram(dockPicture);
        dock.gameObject.SetActive(false);
    }

    static RectTransform Rect(string name, Transform parent, float l, float b, float r, float t)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = new Vector2(l, b);
        rect.anchorMax = new Vector2(r, t);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }

    static RectTransform Panel(string name, Transform parent, Vector2 min, Vector2 max, Color colour, int rounding)
    {
        var rect = Rect(name, parent, min.x, min.y, max.x, max.y);
        var image = rect.gameObject.AddComponent<Image>();
        if (rounding > 0)
        {
            image.sprite = PracticalUIController.RoundedSprite();
            image.type = Image.Type.Sliced;
        }
        image.color = colour;
        image.raycastTarget = false;
        return rect;
    }

    static Text Label(Transform parent, string name, float l, float b, float r, float t, int size, Color colour, FontStyle style)
    {
        var text = Rect(name, parent, l, b, r, t).gameObject.AddComponent<Text>();
        text.font = PracticalUiStyle.UiFont;
        text.fontSize = size;
        text.fontStyle = style;
        text.color = colour;
        text.alignment = TextAnchor.MiddleLeft;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Truncate;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = Mathf.Max(10, size * 3 / 5);
        text.resizeTextMaxSize = size;
        text.raycastTarget = false;
        return text;
    }

    static SalLineDiagram Diagram(RectTransform parent)
    {
        var rect = Rect("Line diagram", parent, .02f, .02f, .98f, .98f);
        var diagram = rect.gameObject.AddComponent<SalLineDiagram>();
        diagram.Chalk = true;
        diagram.raycastTarget = false;
        return diagram;
    }

    /// <summary>Names of every step, in order, for the checklist and the progress dots.</summary>
    public void SetSteps(string[] names)
    {
        foreach (Transform child in checklist) Destroy(child.gameObject);
        foreach (Transform child in dockDotRow) Destroy(child.gameObject);
        int count = names.Length;
        rowMarks = new Image[count];
        rowFaces = new Image[count];
        rowNumbers = new Text[count];
        rowNames = new Text[count];
        rows = new RectTransform[count];
        dockDots = new Image[count];
        var circle = PracticalUIController.CircleSprite();
        // Long lists show a window of seven rows around the current step, so each row stays large enough to read.
        float rowHeight = 1f / Mathf.Max(Mathf.Min(count, VisibleRows + 1), 6);
        if (count > VisibleRows + 1) rowHeight = 1f / VisibleRows;
        for (int i = 0; i < count; i++)
        {
            float top = 1 - rowHeight * i;
            var row = Rect("Checklist step " + (i + 1), checklist, 0, top - rowHeight, 1, top);
            var mark = Rect("Step mark", row, 0, .12f, 0, .88f);
            mark.anchorMax = new Vector2(0, .88f);
            var markImage = mark.gameObject.AddComponent<Image>();
            markImage.sprite = circle;
            markImage.raycastTarget = false;
            var faceRect = Rect("Step mark face", mark, .14f, .14f, .86f, .86f);
            var faceImage = faceRect.gameObject.AddComponent<Image>();
            faceImage.sprite = circle;
            faceImage.color = Slate;
            faceImage.raycastTarget = false;
            var number = Label(mark, "Step number", 0, 0, 1, 1, 28, ChalkWhite, FontStyle.Bold);
            number.alignment = TextAnchor.MiddleCenter;
            number.text = (i + 1).ToString();
            rows[i] = row;
            var name = Label(row, "Step name", 0, 0, 1, 1, 31, ChalkWhite, FontStyle.Normal);
            // Same size on every row (no shrink-to-fit), so the list reads evenly.
            name.resizeTextForBestFit = false;
            name.horizontalOverflow = HorizontalWrapMode.Overflow;
            name.text = names[i];
            rowMarks[i] = markImage;
            rowFaces[i] = faceImage;
            rowNumbers[i] = number;
            rowNames[i] = name;
            // Round mark as wide as the row is tall, with the step name beside it.
            float side = row.rect.height * .76f;
            mark.offsetMax = new Vector2(side, 0);
            name.rectTransform.offsetMin = new Vector2(side + 18, 0);

            float x = (i + .5f) / count;
            var dot = Rect("Progress dot", dockDotRow, x, .5f, x, .5f);
            dot.sizeDelta = Vector2.one * Mathf.Min(14, 230f / count - 4);
            dockDots[i] = dot.gameObject.AddComponent<Image>();
            dockDots[i].sprite = circle;
            dockDots[i].raycastTarget = false;
        }
        ShowProgress(shownStage, shownFinished);
    }

    string shownTitle, shownNote;
    int shownStage = -1, shownTotal;
    bool shownFinished;
    Action<SalLineDiagram, float> shownDrawer;

    /// <summary>The current step: number (0 = before the first step), its goal, a short note and a diagram.</summary>
    public void Present(int step, int total, string heading, string text, Action<SalLineDiagram, float> drawer, bool finished = false)
    {
        if (step != shownStage || total != shownTotal || finished != shownFinished)
        {
            stage.text = step == 0 ? "Before you start" : $"Step {step} of {total}";
            ShowProgress(step, finished);
            shownTotal = total;
        }
        if (heading != shownTitle)
        {
            title.text = heading;
            dockTitle.text = step == 0 ? heading : $"Step {step} · {heading}";
        }
        if (text != shownNote) note.text = text;
        if (drawer != shownDrawer)
        {
            worldDiagram.Show(drawer);
            dockDiagram.Show(drawer);
        }
        shownStage = step;
        shownFinished = finished;
        shownTitle = heading;
        shownNote = text;
        shownDrawer = drawer;
    }

    /// <summary>Writes what was just finished (and what to remember) at the bottom of the board. Null clears it.</summary>
    public void ShowDone(string heading, string remember)
    {
        doneStrip.gameObject.SetActive(!string.IsNullOrEmpty(heading));
        dockDone.text = string.IsNullOrEmpty(heading) ? "" : $"<b>{heading}</b>";
        if (string.IsNullOrEmpty(heading)) return;
        done.text = string.IsNullOrEmpty(remember) ? $"<b>{heading}</b>" : $"<b>{heading}</b>\n{remember}";
        if (!string.IsNullOrEmpty(remember)) dockDone.text += "\n" + remember;
    }

    void ShowProgress(int step, bool finished)
    {
        if (rows.Length > VisibleRows + 1)
        {
            int first = Mathf.Clamp(step - 3, 0, rows.Length - VisibleRows);
            float height = 1f / VisibleRows;
            for (int i = 0; i < rows.Length; i++)
            {
                bool shown = i >= first && i < first + VisibleRows;
                rows[i].gameObject.SetActive(shown);
                if (!shown) continue;
                float top = 1 - height * (i - first);
                rows[i].anchorMin = new Vector2(0, top - height);
                rows[i].anchorMax = new Vector2(1, top);
            }
        }
        for (int i = 0; i < rowMarks.Length; i++)
        {
            bool isDone = i + 1 < step || finished && i + 1 <= step;
            bool current = !isDone && i + 1 == step;
            rowMarks[i].color = isDone ? ChalkGreen : current ? ChalkYellow : ChalkDim;
            rowFaces[i].enabled = !isDone && !current;
            rowNumbers[i].color = isDone || current ? Slate : ChalkDim;
            rowNames[i].color = isDone ? ChalkGreen : current ? ChalkWhite : ChalkDim;
            rowNames[i].fontStyle = current ? FontStyle.Bold : FontStyle.Normal;
            dockDots[i].color = isDone ? ChalkGreen : current ? ChalkYellow : ChalkDim;
        }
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
        // In close-ups the board would only be a bright shape behind the apparatus, so it is drawn only when it can be
        // read; the docked copy covers the other moments.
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
        return maxY - minY > MinReadableHeight && Vector3.Dot(transform.forward, viewCamera.transform.forward) > .5f;
    }
}
