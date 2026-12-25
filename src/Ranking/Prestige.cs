using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public static class Prestige
{
    public const int Graph = 10;
    private static readonly string[] Titles =
    {
        "弱小政权",
        "次要政权",
        "主要政权",
        "列强"
    };
    private static readonly double[] AverageFactor =
    {
        0,
        0.6,
        2.5,
        5
    };
    private static readonly double[] HighestFactor =
    {
        0,
        0.15,
        0.30,
        0.50
    };
    private static readonly ConditionalWeakTable<GameObject, RowView> Rows = new ConditionalWeakTable<GameObject, RowView>();
    public sealed class Entry
    {
        public Nation Nation;
        public int Position, Tier;
        public double Economy, Army, Territory, Subjects;
        public double Score
        {
            get
            {
                return Economy + Army + Territory + Subjects;
            }
        }
    }

    private static readonly Dictionary<Nation, Entry> Entries = new Dictionary<Nation, Entry>();
    private static readonly double[] Thresholds = new double[4];
    private static double maximum;
    private static float lastTick = -1;
    private static SimpleGrid<LandTile> world;
    public static void Tick(float time)
    {
        if (Map.grid == null || Events.activeNations == null)
            return;
        if (world != Map.grid || time < lastTick)
        {
            world = Map.grid;
            lastTick = -1;
        }

        if (lastTick >= 0 && time - lastTick < 1)
            return;
        double days = Demography.Years(lastTick) * 365;
        lastTick = time;
        if (Session.Instance != null)
            Calculate(Events.activeNations, Session.Instance.kingdomRank, Session.Instance.empireRank, days);
    }

    public static List<Nation> Rank()
    {
        var session = Session.Instance;
        if (session == null || Events.activeNations == null)
            return new List<Nation>();
        return Calculate(Events.activeNations, session.kingdomRank, session.empireRank, 0);
    }

    public static List<Nation> Calculate(IEnumerable<Nation> nations, int kingdom, int empire, double days)
    {
        Entries.Clear();
        var list = new List<Nation>();
        var byId = new Dictionary<int, Entry>();
        foreach (Nation n in nations)
        {
            if (n == null || n.destroyed || n.id <= 0 || byId.ContainsKey(n.id))
                continue;
            int income, balance;
            NationCard.Income(n, out income, out balance);
            double efficiency = 1.5 - 0.75 * Math.Max(0, Math.Min(1, n.getCE01()));
            var output = Economy.Get(n);
            int landValue = n.LandValue();
            double landQuality = landValue / Math.Max(1.0, 10.0 * n.area);
            var entry = new Entry
            {
                Nation = n,
                Economy = PowerModel.EconomyPower(income, output.Total),
                Army = PowerModel.MilitaryPower(Campaign.Available(n), Campaign.Mobilized(n), income, n.StoredBns, output.PerCapita, efficiency, Campaign.Readiness(n)),
                Territory = PowerModel.TerritoryPower(landValue, n.cities.Count, landQuality)
            };
            Entries.Add(n, entry);
            byId.Add(n.id, entry);
            list.Add(n);
        }

        double sum = 0;
        maximum = 0;
        foreach (Entry item in Entries.Values)
        {
            Entry master;
            if (item.Nation.liegeId > 0 && byId.TryGetValue(item.Nation.liegeId, out master) && master != item)
                master.Subjects += item.Economy * 0.5 + item.Army / 60;
        }

        foreach (Entry item in Entries.Values)
        {
            item.Subjects = PowerModel.SubjectContribution(item.Economy + item.Army + item.Territory, item.Subjects);
            sum += item.Score;
            maximum = Math.Max(maximum, item.Score);
        }

        int filler = Math.Max(0, 100 - list.Count);
        double mean = (sum + filler * 15) / (list.Count + filler);
        var scores = new List<double>();
        foreach (var entry in Entries.Values) scores.Add(entry.Score);
        scores.Sort((left, right) => right.CompareTo(left));
        var distribution = scores.ToArray();
        for (int tier = 1; tier <= 3; tier++)
        {
            double relativeGate = Math.Min(mean * AverageFactor[tier], maximum * HighestFactor[tier]);
            Thresholds[tier] = PowerModel.AdaptiveThreshold(distribution, relativeGate, tier);
        }
        Thresholds[2] = Math.Min(Thresholds[2], Thresholds[3]);
        Thresholds[1] = Math.Min(Thresholds[1], Thresholds[2]);
        foreach (Entry item in Entries.Values)
            UpdateTier(item, days);
        foreach (Entry item in Entries.Values)
        {
            Entry master;
            if (item.Nation.liegeId > 0 && byId.TryGetValue(item.Nation.liegeId, out master) && master != item)
                item.Tier = Math.Min(item.Tier, Math.Max(0, master.Tier - 1));
        }

        list.Sort((a, b) =>
        {
            int comparison = Entries[b].Score.CompareTo(Entries[a].Score);
            return comparison != 0 ? comparison : a.id.CompareTo(b.id);
        });
        for (int i = 0; i < list.Count; i++)
            Entries[list[i]].Position = i + 1;
        return list;
    }

    private static void UpdateTier(Entry item, double days)
    {
        var state = MilitaryState.For(item.Nation);
        int target = 0;
        if (item.Score > 0)
            for (int tier = 1; tier <= 3; tier++)
                if (item.Score >= Thresholds[tier])
                    target = tier;
        if (state.rank <= target || state.rank > 3 || item.Score <= 0)
        {
            state.rank = target;
            state.belowDays = 0;
        }
        else if (item.Score < Thresholds[state.rank] * 0.9)
        {
            state.belowDays += days;
            if (state.belowDays >= 180)
            {
                state.rank = target;
                state.belowDays = 0;
            }
        }
        else
            state.belowDays = 0;
        item.Tier = state.rank;
    }

    public static Entry Get(Nation n)
    {
        Entry result;
        return Entries.TryGetValue(n, out result) ? result : null;
    }

    public static List<Nation> FilterRanked(IEnumerable<Nation> ranked, int tier)
    {
        var result = new List<Nation>();
        if (ranked != null)
            foreach (var n in ranked)
            {
                Entry e;
                if (n != null && Entries.TryGetValue(n, out e) && (tier < 0 || e.Tier == tier))
                    result.Add(n);
            }

        return result;
    }

    public static double TierThreshold(int tier)
    {
        return tier >= 0 && tier < Thresholds.Length ? Thresholds[tier] : 0;
    }

    private static string Points(double value)
    {
        return value.ToString("N1", ModLoc.Culture);
    }

    private sealed class RowView
    {
        public TextMeshProUGUI Label, Position, Name, Score, Tier;
        public TooltipTrigger Tip;
        public RowView(GameObject row)
        {
            Label = row.GetComponentInChildren<TextMeshProUGUI>();
            Tip = row.AddComponent<TooltipTrigger>();
            var parent = row.transform.GetChild(1);
            Position = Column(parent, 0.00f, 0.13f, TextAlignmentOptions.Center);
            Name = Column(parent, 0.13f, 0.54f, TextAlignmentOptions.MidlineLeft);
            Score = Column(parent, 0.54f, 0.75f, TextAlignmentOptions.MidlineRight);
            Tier = Column(parent, 0.75f, 1.00f, TextAlignmentOptions.Center);
        }

        private TextMeshProUGUI Column(Transform parent, float left, float right, TextAlignmentOptions alignment)
        {
            var node = new GameObject("Prestige", typeof(RectTransform), typeof(TextMeshProUGUI));
            node.transform.SetParent(parent, false);
            var text = node.GetComponent<TextMeshProUGUI>();
            text.font = Label.font;
            text.fontSharedMaterial = Label.fontSharedMaterial;
            text.raycastTarget = false;
            text.richText = false;
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.overflowMode = TextOverflowModes.Ellipsis;
            text.alignment = alignment;
            text.fontSize = Label.fontSize * 0.87f;
            text.fontSizeMax = text.fontSize;
            text.fontSizeMin = text.fontSize * 0.78f;
            text.enableAutoSizing = true;
            var rect = text.rectTransform;
            rect.anchorMin = new Vector2(left, 0);
            rect.anchorMax = new Vector2(right, 1);
            rect.offsetMin = new Vector2(1, 0);
            rect.offsetMax = new Vector2(-1, 0);
            return text;
        }

        public void SetVisible(bool visible)
        {
            Label.enabled = !visible;
            Position.enabled = Name.enabled = Score.enabled = Tier.enabled = visible;
            Tip.enabled = visible;
        }
    }

    public static void Row(Nation n, GameObject row, int graph)
    {
        RowView view;
        if (graph != Graph)
        {
            if (Rows.TryGetValue(row, out view))
                view.SetVisible(false);
            return;
        }

        Entry entry = Get(n);
        if (entry == null)
            return;
        if (!Rows.TryGetValue(row, out view))
        {
            view = new RowView(row);
            Rows.Add(row, view);
        }

        view.SetVisible(true);
        var bar = row.transform.GetChild(1).GetComponent<Image>();
        bar.fillAmount = maximum > 0 ? (float)(entry.Score / maximum) : 0;
        bar.color = Color.Lerp(new Color32(34, 23, 21, 255), n.color, 0.52f);
        view.Position.text = entry.Position.ToString();
        view.Position.color = entry.Position <= 3 ? new Color32(255, 213, 115, 255) : new Color32(229, 213, 193, 255);
        view.Name.text = n.name;
        view.Name.color = new Color32(255, 247, 226, 255);
        view.Score.text = Points(entry.Score);
        view.Score.color = new Color32(255, 220, 140, 255);
        view.Tier.text = ModLoc.T(Titles[entry.Tier]);
        view.Tier.color = entry.Tier == 3 ? new Color32(255, 213, 115, 255) : new Color32(235, 219, 200, 255);
        var tip = view.Tip;
        tip.header = n.name + "  ·  " + ModLoc.T(Titles[entry.Tier]);
        tip.content = ModLoc.T("世界排名  ") + entry.Position + " / " + Entries.Count + ModLoc.T("\n综合威望  ") + Points(entry.Score) + ModLoc.T("\n经济  ") + Points(entry.Economy) + ModLoc.T("    军力  ") + Points(entry.Army) + ModLoc.T("\n国土与城市  ") + Points(entry.Territory) + ModLoc.T("    属国  ") + Points(entry.Subjects) + ModLoc.T("\n列强门槛  ") + Points(Thresholds[3]) + ModLoc.T("\n主要政权  ") + Points(Thresholds[2]) + ModLoc.T("    次要政权  ") + Points(Thresholds[1]);
        if (n.liegeId > 0)
            tip.content += ModLoc.T("\n属国等级受宗主国限制");
        if (MilitaryState.For(n).belowDays > 0)
            tip.content += ModLoc.T("\n降级宽限期剩余 ") + Math.Ceiling(180 - MilitaryState.For(n).belowDays) + ModLoc.T(" 天");
    }
}


