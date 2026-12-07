using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

internal static class PracticalUiStyle
{
    // HCI 2026-12: the shared colours are theme roles (Light/Dark, chosen by the student), read when used.
    internal static Color Panel => SalTheme.Get(SalTheme.Role.Card);
    internal static Color Document => SalTheme.Get(SalTheme.Role.Sheet);
    internal static Color ButtonFace => SalTheme.Get(SalTheme.Role.Secondary);
    internal static Color Selected => SalTheme.Get(SalTheme.Role.Accent);
    internal static Color Entry => SalTheme.Get(SalTheme.Role.Inset);
    internal static Color EntryHighlight => SalTheme.Get(SalTheme.Role.Highlight);
    internal static Color Ink => SalTheme.Get(SalTheme.Role.Ink);
    internal static Color OnSelected => SalTheme.Get(SalTheme.Role.OnAccent);
    internal static readonly Vector2 ReferenceResolution = new(1600, 900);
    static Sprite roundedFace;

    internal static void StyleTextFace(Image face)
    {
        if(roundedFace==null)roundedFace=PracticalUIController.RoundedSprite();
        face.sprite=roundedFace;
        face.type=Image.Type.Sliced;
        face.color=ButtonFace;
        face.raycastPadding=new Vector4(-8,-6,-8,-6);
        Edge(face);
    }

    /// <summary>Thin neutral edge so cards and quiet buttons stand off the page in both themes.</summary>
    internal static void Edge(Graphic face)
    {
        var edge=face.GetComponent<Outline>()??face.gameObject.AddComponent<Outline>();
        edge.effectColor=new Color(.45f,.45f,.42f,.30f);
        edge.effectDistance=new Vector2(1.2f,-1.2f);
    }

    /// <summary>Main action on a screen: accent fill with on-accent text (follows Light/Dark).</summary>
    internal static Button Primary(Button button)
    {
        if(button==null)return null;
        button.targetGraphic.color=Selected;
        var edge=button.targetGraphic.GetComponent<Outline>();
        if(edge!=null)edge.enabled=false;
        foreach(var text in button.GetComponentsInChildren<Text>(true))text.color=OnSelected;
        return button;
    }

    /// <summary>Selected state for tabs and choices: accent with on-accent text, otherwise a quiet button.</summary>
    internal static void Select(Button button,bool selected)
    {
        button.targetGraphic.color=selected?Selected:ButtonFace;
        foreach(var text in button.GetComponentsInChildren<Text>(true))text.color=selected?OnSelected:Ink;
    }

    internal static void ApplyButtonStates(Button button)
    {
        var colors = button.colors;
        colors.highlightedColor = new Color(.93f, .95f, 1f);
        colors.pressedColor = new Color(.82f, .87f, .94f);
        colors.disabledColor = new Color(1f, 1f, 1f, .45f);
        button.colors = colors;
    }

    // HCI 2026-12: shared style kit. Colours come from SalTheme (Light/Dark, chosen by the student).
    internal const float MenuButtonSize = 66;
    static Font uiFont;

    internal static Font UiFont => uiFont != null ? uiFont : uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

    /// <summary>Rounded card with a thin edge, in the current theme (follows Light/Dark changes).</summary>
    internal static Image Card(RectTransform rect)
    {
        if (roundedFace == null) roundedFace = PracticalUIController.RoundedSprite();
        var edge = rect.gameObject.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
        edge.sprite = roundedFace;
        edge.type = Image.Type.Sliced;
        SalTheme.Apply(edge, SalTheme.Role.CardEdge);
        var face = Rect("Card face", rect, Vector2.zero, Vector2.one);
        face.offsetMin = new Vector2(1.5f, 1.5f);
        face.offsetMax = new Vector2(-1.5f, -1.5f);
        face.SetAsFirstSibling();
        var faceImage = face.gameObject.AddComponent<Image>();
        faceImage.sprite = roundedFace;
        faceImage.type = Image.Type.Sliced;
        faceImage.raycastTarget = false;
        SalTheme.Apply(faceImage, SalTheme.Role.Card);
        var ignore = face.gameObject.AddComponent<LayoutElement>();
        ignore.ignoreLayout = true;
        return edge;
    }

    /// <summary>Themed button: primary = accent fill; secondary = quiet fill with an edge. Text follows the theme.</summary>
    internal static void ThemeButton(Button button, bool primary)
    {
        if (roundedFace == null) roundedFace = PracticalUIController.RoundedSprite();
        var face = (Image)button.targetGraphic;
        var sheen = face.transform.Find("Glass highlight");
        if (sheen != null) sheen.gameObject.SetActive(false);
        face.sprite = roundedFace;
        face.type = Image.Type.Sliced;
        SalTheme.Apply(face, primary ? SalTheme.Role.Accent : SalTheme.Role.Secondary);
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(.93f, .95f, 1f);
        colors.pressedColor = new Color(.82f, .87f, .94f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(1, 1, 1, .45f);
        button.colors = colors;
        foreach (var text in button.GetComponentsInChildren<Text>(true))
            SalTheme.Apply(text, primary ? SalTheme.Role.OnAccent : SalTheme.Role.Ink);
    }

    /// <summary>
    /// Shared navigation: one round menu button in the top-right corner that opens a small card of icon + word items
    /// (the practical's pages, Pause, All practicals) and the Light/Dark switch. Tapping outside closes it.
    /// Items are children of "CornerNavigation", named by action (other code looks them up by path); hidden items collapse.
    /// </summary>
    internal static Button[] Navigation(Transform parent, Action clickSound, params (string name, string icon, UnityAction action)[] actions)
    {
        var scrim = Rect("Menu scrim", parent, Vector2.zero, Vector2.one);
        var scrimImage = scrim.gameObject.AddComponent<Image>();
        scrimImage.color = new Color(0, 0, 0, .001f);
        var scrimButton = scrim.gameObject.AddComponent<Button>();
        scrimButton.transition = Selectable.Transition.None;
        scrim.gameObject.SetActive(false);

        var menu = Rect("Menu", parent, new Vector2(1, 1), new Vector2(1, 1));
        menu.pivot = new Vector2(1, 1);
        menu.sizeDelta = new Vector2(MenuButtonSize, MenuButtonSize);
        menu.anchoredPosition = new Vector2(-18, -14);
        if (circleFace == null) circleFace = PracticalUIController.CircleSprite();
        var menuEdge = menu.gameObject.AddComponent<Image>();
        menuEdge.sprite = circleFace;
        SalTheme.Apply(menuEdge, SalTheme.Role.CardEdge);
        var menuFace = Rect("Menu face", menu, Vector2.zero, Vector2.one);
        menuFace.offsetMin = new Vector2(1.5f, 1.5f);
        menuFace.offsetMax = new Vector2(-1.5f, -1.5f);
        var menuFaceImage = menuFace.gameObject.AddComponent<Image>();
        menuFaceImage.sprite = circleFace;
        menuFaceImage.raycastTarget = false;
        SalTheme.Apply(menuFaceImage, SalTheme.Role.Card);
        for (int line = 0; line < 3; line++)
        {
            var bar = Rect("Menu line", menu, new Vector2(.30f, .33f + line * .15f), new Vector2(.70f, .37f + line * .15f));
            var barImage = bar.gameObject.AddComponent<Image>();
            barImage.raycastTarget = false;
            SalTheme.Apply(barImage, SalTheme.Role.Ink);
        }
        var menuButton = menu.gameObject.AddComponent<Button>();
        menuButton.targetGraphic = menuEdge;

        var card = Rect("CornerNavigation", parent, new Vector2(1, 1), new Vector2(1, 1));
        card.pivot = new Vector2(1, 1);
        card.anchoredPosition = new Vector2(-18, -14 - MenuButtonSize - 10);
        Card(card);
        var list = card.gameObject.AddComponent<VerticalLayoutGroup>();
        list.padding = new RectOffset(10, 10, 10, 10);
        list.spacing = 4;
        list.childControlWidth = list.childControlHeight = true;
        list.childForceExpandWidth = true;
        list.childForceExpandHeight = false;
        var fit = card.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        card.gameObject.SetActive(false);

        void Show(bool open)
        {
            card.gameObject.SetActive(open);
            scrim.gameObject.SetActive(open);
            if (open) { scrim.SetAsLastSibling(); menu.SetAsLastSibling(); card.SetAsLastSibling(); }
        }
        menuButton.onClick.AddListener(() => { clickSound?.Invoke(); Show(!card.gameObject.activeSelf); });
        scrimButton.onClick.AddListener(() => Show(false));

        var buttons = new Button[actions.Length];
        for (int i = 0; i < actions.Length; i++)
        {
            var action = actions[i];
            buttons[i] = MenuItem(card, action.name, action.icon, () => { Show(false); clickSound?.Invoke(); action.action(); });
        }
        Text appearanceLabel = null;
        var appearance = MenuItem(card, "Appearance", null, () =>
        {
            clickSound?.Invoke();
            SalTheme.Dark = !SalTheme.Dark;
            appearanceLabel.text = AppearanceText();
        });
        appearanceLabel = appearance.transform.Find("Label").GetComponent<Text>();
        appearanceLabel.text = AppearanceText();
        return buttons;

        static string AppearanceText() => SalTheme.Dark ? "Dark mode: on" : "Dark mode: off";
    }

    static Sprite circleFace;

    static Button MenuItem(Transform list, string name, string icon, UnityAction onClick)
    {
        var row = Rect(name, list, Vector2.zero, Vector2.one);
        var hit = row.gameObject.AddComponent<Image>();
        hit.color = new Color(0, 0, 0, 0);
        var size = row.gameObject.AddComponent<LayoutElement>();
        size.minHeight = size.preferredHeight = 58;
        size.minWidth = size.preferredWidth = 300;
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        layout.padding = new RectOffset(12, 12, 4, 4);
        layout.spacing = 14;
        layout.childAlignment = TextAnchor.MiddleLeft;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = layout.childForceExpandHeight = false;
        var iconRect = Rect("Icon", row, Vector2.zero, Vector2.one);
        var iconSize = iconRect.gameObject.AddComponent<LayoutElement>();
        iconSize.preferredWidth = iconSize.preferredHeight = 32;
        if (icon != null)
        {
            var image = iconRect.gameObject.AddComponent<Image>();
            image.sprite = PracticalUIController.EmojiSprite(icon);
            image.preserveAspect = true;
            image.raycastTarget = false;
            SalTheme.Apply(image, SalTheme.Role.Ink); // one-colour icons: readable on Light and Dark cards
        }
        var label = Rect("Label", row, Vector2.zero, Vector2.one).gameObject.AddComponent<Text>();
        label.font = UiFont;
        label.text = name;
        label.fontSize = 25;
        label.alignment = TextAnchor.MiddleLeft;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.raycastTarget = false;
        SalTheme.Apply(label, SalTheme.Role.Ink);
        var button = row.gameObject.AddComponent<Button>();
        button.targetGraphic = hit;
        var colors = button.colors;
        colors.normalColor = new Color(1, 1, 1, 0);
        colors.highlightedColor = new Color(.52f, .72f, .92f, .18f);
        colors.pressedColor = new Color(.52f, .72f, .92f, .32f);
        colors.selectedColor = new Color(1, 1, 1, 0);
        button.colors = colors;
        button.onClick.AddListener(onClick);
        return button;
    }

    /// <summary>Kept for callers written during the graphite prototype: now themed panels.</summary>
    internal static void StyleGraphitePanel(Image face)
    {
        if (roundedFace == null) roundedFace = PracticalUIController.RoundedSprite();
        face.sprite = roundedFace;
        face.type = Image.Type.Sliced;
        SalTheme.Apply(face, SalTheme.Role.Card);
        var edge = face.GetComponent<Outline>() ?? face.gameObject.AddComponent<Outline>();
        edge.effectColor = new Color(0, 0, 0, .18f);
        edge.effectDistance = new Vector2(1.5f, -1.5f);
    }

    internal static void StyleGraphiteButton(Button button, bool primary) => ThemeButton(button, primary);

    internal static ScrollRect VerticalScroll(RectTransform root, RectTransform viewport, RectTransform content)
    {
        var scroll = root.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 58f;
        viewport.offsetMax = new Vector2(-27, 0);
        var track = Rect("Scroll track", root, Vector2.right, Vector2.one);
        track.offsetMin = new Vector2(-19, 0);
        track.gameObject.AddComponent<Image>().color = Entry;
        var handle = Rect("Scroll thumb", track, Vector2.zero, Vector2.one);
        var bar = track.gameObject.AddComponent<Scrollbar>();
        bar.handleRect = handle;
        bar.targetGraphic = handle.gameObject.AddComponent<Image>();
        bar.targetGraphic.color = Selected;
        bar.direction = Scrollbar.Direction.BottomToTop;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return scroll;
    }

    internal static (Tajurbah_Gah.calc engine, Text result, Text operation, Text target, Button assign)
        Calculator(RectTransform parent, Action assignResult, Action refresh, Action clickSound=null)
    {
        var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var display=Rect("Calculator display",parent,new Vector2(0,.79f),Vector2.one);
        display.gameObject.AddComponent<Image>().color=Entry;
        var result=Caption(display,"Result","",new Vector2(.04f,0),new Vector2(.96f,.70f),36,TextAnchor.MiddleRight);
        result.resizeTextForBestFit=true;result.resizeTextMinSize=19;result.resizeTextMaxSize=36;
        var operand=Caption(display,"Pending operand","",new Vector2(.04f,.67f),new Vector2(.86f,1),20,TextAnchor.MiddleRight);
        var operation=Caption(display,"Pending operation","",new Vector2(.86f,.67f),new Vector2(.96f,1),20);
        result.color=operand.color=operation.color=Ink;
        var engine=parent.gameObject.AddComponent<Tajurbah_Gah.calc>();
        engine.BindDisplay(result,operand,operation);
        Key("C",0,4,2,()=>{engine.resetCalc();operand.text="";});
        Key("Delete",2,4,2,()=>engine.digitClick("<<<"));
        string[] keys={"7","8","9","÷","4","5","6","×","1","2","3","−",".","0","=","+"};
        for(int i=0;i<keys.Length;i++)
        {
            string key=keys[i];
            Key(key,i%4,3-i/4,1,()=>{
                switch(key)
                {
                    case "÷":engine.opClick("/");break;
                    case "×":engine.opClick("*");break;
                    case "−":engine.opClick("-");break;
                    case "+":
                    case "=":engine.opClick(key);break;
                    default:engine.digitClick(key);break;
                }
            });
        }
        var target=Caption(parent,"Assignment target","",new Vector2(0,.105f),new Vector2(1,.19f),20);
        target.resizeTextForBestFit=true;target.resizeTextMinSize=15;target.resizeTextMaxSize=20;
        var assign=Primary(MakeButton(Rect("btnAssign",parent,Vector2.zero,new Vector2(1,.10f)),"Assign result",assignResult));
        return (engine,result,operation,target,assign);

        void Key(string key,int column,int row,int span,Action action)
        {
            float y=.19f+row*.118f;
            var rect=Rect("Calculator key "+key,parent,new Vector2(column*.25f,y),new Vector2((column+span)*.25f,y+.118f));
            rect.offsetMin=new Vector2(2,2);rect.offsetMax=new Vector2(-2,-2);
            MakeButton(rect,key,()=>{action();refresh();});
        }
        Button MakeButton(RectTransform rect,string title,Action action)
        {
            var face=rect.gameObject.AddComponent<Image>();StyleTextFace(face);
            var button=rect.gameObject.AddComponent<Button>();button.targetGraphic=face;
            button.onClick.AddListener(()=>{clickSound?.Invoke();action();});ApplyButtonStates(button);
            Caption(rect,"Label",title,Vector2.zero,Vector2.one,26).fontStyle=FontStyle.Bold;
            return button;
        }
        Text Caption(Transform container,string name,string value,Vector2 min,Vector2 max,int size,TextAnchor alignment=TextAnchor.MiddleCenter)
        {
            var label=Rect(name,container,min,max).gameObject.AddComponent<Text>();
            label.font=font;label.text=value;label.fontSize=size;label.alignment=alignment;label.color=Ink;
            label.raycastTarget=false;
            return label;
        }
    }

    static RectTransform Rect(string name, Transform parent, Vector2 min, Vector2 max)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = min;
        rect.anchorMax = max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return rect;
    }
}
