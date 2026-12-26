using System;
using System.Collections.Generic;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed partial class WorldRankPanel : MonoBehaviour
{
    const float W = 1340, H = 844, RowH = 42;
    static WorldRankPanel live;
    static readonly Color Ink = new Color32(29, 21, 23, 255), Paper = new Color32(57, 39, 38, 255), Dark = new Color32(42, 29, 30, 255), Wood = new Color32(103, 66, 45, 255), Brass = new Color32(218, 176, 112, 255), Cream = new Color32(252, 237, 209, 255), Muted = new Color32(192, 169, 151, 255), Green = new Color32(139, 194, 145, 255), Blue = new Color32(136, 180, 208, 255), Rust = new Color32(198, 132, 97, 255);
    static readonly Color[] TierColors =
    {
        new Color32(174, 154, 140, 255),
        Rust,
        Blue,
        Brass
    };
    static readonly Color[] MetricColors =
    {
        Brass,
        new Color32(206, 118, 95, 255),
        Green,
        Blue
    };
    static readonly string[] MetricNames =
    {
        "经济实力",
        "军事力量",
        "国土与城市",
        "属国贡献"
    };
    static readonly string[] Titles =
    {
        "弱小政权",
        "次要政权",
        "主要政权",
        "列强"
    };
    static Sprite frameSprite;
    TMP_FontAsset font;
    Material fontMaterial;
    RectTransform panel, content;
    ScrollRect scroll;
    TMP_Text footerLabel, titleLabel, columnScore, dossierTitle, scoreCaption, breakdownTitle, thresholdTitle;
    readonly TMP_Text[] metricNames = new TMP_Text[4], modeLabels = new TMP_Text[3];
    readonly Image[] modeImages = new Image[3];
    readonly Dictionary<Nation, int> positions = new Dictionary<Nation, int>();
    int mode = 0;
    int builtLanguage;
    TMP_Text totalLabel, nameLabel, rankLabel, tierLabel, scoreLabel, compareLabel, noteLabel, noRows;
    TMP_Text[] counts = new TMP_Text[4], metrics = new TMP_Text[4], metricPercent = new TMP_Text[4], thresholdLabels = new TMP_Text[3], thresholdNames = new TMP_Text[3];
    Image[] fills = new Image[4], tierMarks = new Image[3], filterImages = new Image[5];
    TMP_Text[] filterLabels = new TMP_Text[5];
    RawImage detailFlag;
    readonly List<Row> pool = new List<Row>();
    List<Nation> ordered = new List<Nation>(), visible = new List<Nation>();
    Nation selected;
    int filter = -1, lastFirst = -1;
    float nextRefresh;
    SimpleGrid<LandTile> currentWorld;
    Inputs inputOwner;
    public static bool IsOpen()
    {
        return live != null && live.gameObject.activeInHierarchy;
    }

    public static bool TryClose()
    {
        if (!IsOpen())
            return false;
        live.ClosePanel();
        return true;
    }

    public static bool HandleChoice(StatsManager manager, int choice)
    {
        if (choice != Prestige.Graph)
            return false;
        try
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            var dropdown = (TMP_Dropdown)typeof(StatsManager).GetField("dropdown", flags).GetValue(manager);
            int old = Convert.ToInt32(typeof(StatsManager).GetField("activeGraph", flags).GetValue(manager));
            dropdown.SetValueWithoutNotify(old >= 0 && old < Prestige.Graph ? old : 0);
            return Open(manager);
        }
        catch (Exception e)
        {
            Debug.LogError("WorldRank UI could not open: " + e);
            if (live != null)
                live.ClosePanel();
            var menu = manager.GetComponentInChildren<TMP_Dropdown>();
            if (menu != null)
                menu.SetValueWithoutNotify(choice);
            return false;
        }
    }

    public static bool Open(StatsManager manager)
    {
        if (IsOpen()) return true;
        if (manager == null || Map.grid == null || Session.Instance == null)
            return false;
        try
        {
            var menuField = typeof(StatsManager).GetField("dropdown", BindingFlags.Instance | BindingFlags.NonPublic);
            var menu = menuField == null ? null : menuField.GetValue(manager) as TMP_Dropdown;
            if (menu == null || menu.captionText == null) return false;
            var root = new GameObject("WorldRankModal", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            live = root.AddComponent<WorldRankPanel>();
            live.Build(menu.captionText);
            return true;
        }
        catch (Exception e)
        {
            Debug.LogError("WorldRank UI could not open: " + e);
            if (live != null) live.ClosePanel();
            return false;
        }
    }
    void ChangeFilter(int value)
    {
        filter = value;
        RefreshRows(true);
    }

    void ChangeMode(int value)
    {
        mode = value;
        Refresh(true);
    }

    void Update()
    {
        if (currentWorld != Map.grid || Session.Instance == null || builtLanguage != ModLoc.Language)
        {
            ClosePanel();
            return;
        }

        if (Time.unscaledTime >= nextRefresh)
            Refresh(false);
        else
            BindRows(false);
    }

    void Locate()
    {
        Nation n = selected;
        if (n == null || n.destroyed)
            return;
        ClosePanel();
        if (Inputs.Instance != null)
            Inputs.Instance.FocusNationCamera(n);
        if (Session.Instance != null)
            Session.Instance.SetSelectedNation(n);
    }

    void ClosePanel()
    {
        if (inputOwner != null)
            inputOwner.movementBlockers.Remove(this);
        if (live == this)
            live = null;
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (inputOwner != null)
            inputOwner.movementBlockers.Remove(this);
        if (live == this)
            live = null;
    }
}
