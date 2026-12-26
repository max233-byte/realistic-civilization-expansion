using System;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class WorldRankShortcut : MonoBehaviour
{
    static WorldRankShortcut live;
    static readonly FieldInfo Dropdown = typeof(StatsManager).GetField("dropdown", BindingFlags.Instance | BindingFlags.NonPublic);
    static readonly FieldInfo PauseField = typeof(BottomCanvas).GetField("pause", BindingFlags.Instance | BindingFlags.NonPublic);
    static float retryAt;
    RectTransform pauseRect, buttonRect;
    Canvas pauseCanvas;
    CanvasGroup toolbarGroup;
    readonly Vector3[] pauseCorners = new Vector3[4];
    StatsManager manager;
    Session session;
    SimpleGrid<LandTile> world;
    Button button;
    TMP_Text caption;
    int language = -1;

    public static bool ShouldShow(bool hasSession, bool editor, bool menu, bool hasWorld, bool hasStats)
    {
        return hasSession && !editor && !menu && hasWorld && hasStats;
    }

    public static Vector2 AbovePause(float toolbarCenterX, float toolbarTopY, float canvasCenterX, float canvasBottomY)
    {
        return new Vector2(toolbarCenterX - canvasCenterX, toolbarTopY - canvasBottomY + 8f);
    }

    static bool CanShow(Session s, StatsManager stats)
    {
        return ShouldShow(s != null, s != null && s.isEditor, s != null && s.showMenu,
                          Map.grid != null && Events.activeNations != null && Events.activeNations.Count > 0, stats != null);
    }

    public static void Ensure()
    {
        if (live != null || Time.unscaledTime < retryAt)
            return;
        var s = Session.Instance;
        var stats = StatsManager.Instance;
        if (!CanShow(s, stats)) return;
        var menu = Dropdown == null ? null : Dropdown.GetValue(stats) as TMP_Dropdown;
        if (menu == null || menu.captionText == null) return;
        var toolbar = BottomCanvas.Instance;
        var pause = toolbar == null || PauseField == null ? null : PauseField.GetValue(toolbar) as Button;
        if (pause == null) return;
        GameObject root = null;
        try
        {
            root = new GameObject("WorldRankShortcut", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            live = root.AddComponent<WorldRankShortcut>();
            live.session = s;
            live.manager = stats;
            live.world = Map.grid;
            live.pauseRect = pause.transform as RectTransform;
            live.pauseCanvas = pause.GetComponentInParent<Canvas>();
            live.toolbarGroup = toolbar.GetComponent<CanvasGroup>();
            live.Build(menu.captionText);
        }
        catch (Exception e)
        {
            retryAt = Time.unscaledTime + 5f;
            live = null;
            if (root != null) Destroy(root);
            Debug.LogWarning("World ranking shortcut: " + e.Message);
        }
    }

    void Build(TMP_Text template)
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 120;
        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

        var go = new GameObject("World ranking button", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)go.transform;
        rect.SetParent(transform, false);
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0);
        rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(0, 60);
        rect.sizeDelta = new Vector2(244, 46);
        buttonRect = rect;

        var frame = go.GetComponent<Image>();
        frame.sprite = WorldRankPanel.Frame();
        frame.type = Image.Type.Sliced;
        frame.pixelsPerUnitMultiplier = .75f;
        frame.color = Color.white;
        button = go.GetComponent<Button>();
        button.targetGraphic = frame;
        var nav = button.navigation;
        nav.mode = Navigation.Mode.None;
        button.navigation = nav;
        var colors = button.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color32(255, 230, 190, 255);
        colors.pressedColor = new Color32(205, 174, 135, 255);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.onClick.AddListener(() => WorldRankPanel.Open(manager));

        var glyph = new GameObject("Ranking bar icon", typeof(RectTransform));
        var gr = (RectTransform)glyph.transform;
        gr.SetParent(rect, false);
        gr.anchorMin = gr.anchorMax = new Vector2(0, .5f);
        gr.pivot = new Vector2(0, .5f);
        gr.anchoredPosition = new Vector2(14, 0);
        gr.sizeDelta = new Vector2(27, 30);
        for (int i = 0; i < 3; i++)
        {
            var bar = new GameObject("Bar " + i, typeof(RectTransform), typeof(Image));
            var br = (RectTransform)bar.transform;
            br.SetParent(gr, false);
            br.anchorMin = br.anchorMax = Vector2.zero;
            br.pivot = Vector2.zero;
            br.anchoredPosition = new Vector2(9 * i, 2);
            br.sizeDelta = new Vector2(7, 11 + i * 7);
            var ink = bar.GetComponent<Image>();
            ink.color = new Color32(218, 176, 112, 255);
            ink.raycastTarget = false;
        }

        var label = new GameObject("Localized label", typeof(RectTransform), typeof(TextMeshProUGUI));
        var lr = (RectTransform)label.transform;
        lr.SetParent(rect, false);
        lr.anchorMin = Vector2.zero;
        lr.anchorMax = Vector2.one;
        lr.offsetMin = new Vector2(45, 4);
        lr.offsetMax = new Vector2(-12, -4);
        caption = label.GetComponent<TextMeshProUGUI>();
        caption.font = template.font;
        caption.fontSharedMaterial = template.fontSharedMaterial;
        caption.fontStyle = FontStyles.Bold;
        caption.color = new Color32(252, 237, 209, 255);
        caption.alignment = TextAlignmentOptions.Center;
        caption.enableAutoSizing = true;
        caption.fontSizeMin = 12;
        caption.fontSizeMax = 22;
        caption.textWrappingMode = TextWrappingModes.NoWrap;
        caption.overflowMode = TextOverflowModes.Ellipsis;
        caption.raycastTarget = false;
        RefreshLabel();
        PositionAbovePause();
    }

    void RefreshLabel()
    {
        language = ModLoc.Language;
        caption.text = ModLoc.T("世界综合国力排名");
    }

    void Update()
    {
        if (session == null || manager == null || session != Session.Instance || world != Map.grid)
        {
            Destroy(gameObject);
            return;
        }
        bool toolbarVisible = pauseRect != null && pauseRect.gameObject.activeInHierarchy &&
                              (toolbarGroup == null || toolbarGroup.alpha > .15f);
        button.gameObject.SetActive(CanShow(session, manager) && toolbarVisible && !WorldRankPanel.IsOpen());
        if (language != ModLoc.Language) RefreshLabel();
    }

    void LateUpdate()
    {
        if (button != null && button.gameObject.activeInHierarchy) PositionAbovePause();
    }

    void PositionAbovePause()
    {
        if (pauseRect == null || buttonRect == null) return;
        pauseRect.GetWorldCorners(pauseCorners);
        var top = (pauseCorners[1] + pauseCorners[2]) * .5f;
        var camera = pauseCanvas != null && pauseCanvas.renderMode != RenderMode.ScreenSpaceOverlay ? pauseCanvas.worldCamera : null;
        var screen = RectTransformUtility.WorldToScreenPoint(camera, top);
        var root = (RectTransform)transform;
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(root, screen, null, out local))
            buttonRect.anchoredPosition = AbovePause(local.x, local.y, root.rect.center.x, root.rect.yMin);
    }

    void OnDestroy()
    {
        if (live == this) live = null;
    }
}
