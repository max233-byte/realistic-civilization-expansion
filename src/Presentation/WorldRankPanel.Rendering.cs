using System;
using UnityEngine;

public sealed partial class WorldRankPanel
{
    double MetricValue(Nation n)
    {
        if (mode == 0)
            return Prestige.Get(n).Score;
        var r = Economy.Get(n);
        return mode == 1 ? r.Total : r.PerCapita;
    }

    int WorldPosition(Nation n)
    {
        int value;
        return positions.TryGetValue(n, out value) ? value : 0;
    }

    void Refresh(bool reset)
    {
        nextRefresh = Time.unscaledTime + 1;
        ordered = Economy.Sort(Prestige.Rank(), mode);
        positions.Clear();
        for (int i = 0; i < ordered.Count; i++)
            positions[ordered[i]] = i + 1;
        titleLabel.text = mode == 0 ? ModLoc.T("世界综合国力排名") : mode == 1 ? ModLoc.T("世界 GDP 总量排名") : ModLoc.T("世界人均 GDP 排名");
        columnScore.text = mode == 0 ? ModLoc.T("威望") : mode == 1 ? ModLoc.T("年度 GDP") : ModLoc.T("人均 GDP");
        footerLabel.text = mode == 0 ? ModLoc.T("综合威望按实际国力排序 · 筛选不会改变世界名次 · ESC 返回地图") : ModLoc.T("GDP 为游戏内年度经济单位 · 不等同于现实货币 · ESC 返回地图");
        for (int i = 0; i < 3; i++)
        {
            modeImages[i].color = mode == i ? Wood : Dark;
            modeLabels[i].color = mode == i ? Brass : Muted;
        }

        int[] n = new int[4];
        foreach (var country in ordered)
        {
            var item = Prestige.Get(country);
            if (item != null)
                n[Mathf.Clamp(item.Tier, 0, 3)]++;
        }

        totalLabel.text = ordered.Count + ModLoc.T(" 个国家  ·  ") + n[3] + ModLoc.T(" 个列强  ·  ") + ModLoc.T(Geography.Source);
        for (int i = 0; i < 4; i++)
            counts[i].text = n[i].ToString();
        RefreshRows(reset);
    }

    void RefreshRows(bool reset)
    {
        visible = Prestige.FilterRanked(ordered, filter);
        if (selected == null || !visible.Contains(selected))
            selected = visible.Count > 0 ? visible[0] : null;
        float old = scroll.verticalNormalizedPosition;
        content.sizeDelta = new Vector2(771, Mathf.Max(501, visible.Count * RowH));
        while (pool.Count < 15 && pool.Count < visible.Count)
            pool.Add(MakeRow(pool.Count));
        double max = ordered.Count > 0 ? MetricValue(ordered[0]) : 0;
        for (int i = 0; i < 5; i++)
        {
            bool active = filter == (i == 0 ? -1 : 4 - i);
            filterImages[i].color = active ? Wood : Dark;
            filterLabels[i].color = active ? Brass : Muted;
        }

        noRows.gameObject.SetActive(visible.Count == 0);
        scroll.verticalNormalizedPosition = reset ? 1 : (float.IsNaN(old) ? 1 : Mathf.Clamp01(old));
        BindRows(true);
        RenderDetails(max);
    }

    void BindRows(bool force)
    {
        if (content == null)
            return;
        int first = Mathf.Clamp(Mathf.FloorToInt(content.anchoredPosition.y / RowH), 0, Mathf.Max(0, visible.Count - 1));
        if (!force && first == lastFirst)
            return;
        lastFirst = first;
        double max = ordered.Count > 0 ? MetricValue(ordered[0]) : 0;
        for (int i = 0; i < pool.Count; i++)
        {
            Row r = pool[i];
            int index = first + i;
            bool enabled = index < visible.Count;
            r.Background.gameObject.SetActive(enabled);
            if (!enabled)
            {
                r.nation = null;
                continue;
            }

            r.Background.rectTransform.anchoredPosition = new Vector2(0, -index * RowH);
            Nation n = visible[index];
            var e = Prestige.Get(n);
            r.nation = n;
            var tier = TierColors[e.Tier];
            bool active = n == selected;
            r.Background.color = active ? new Color32(101, 70, 47, 255) : (index % 2 == 0 ? new Color32(67, 46, 42, 255) : new Color32(55, 39, 38, 255));
            r.stripe.color = active ? Brass : n.color;
            r.pos.text = WorldPosition(n).ToString("00");
            r.pos.color = WorldPosition(n) <= 3 ? Brass : Cream;
            r.name.text = n.name;
            SetFlag(r.flag, n);
            r.score.text = mode == 0 ? e.Score.ToString("N1", ModLoc.Culture) : mode == 1 ? Economy.Compact(Economy.Get(n).Total) : Economy.Get(n).PerCapita.ToString("N0", ModLoc.Culture);
            r.bar.rectTransform.sizeDelta = new Vector2(max > 0 ? (float)(133 * MetricValue(n) / max) : 0, 4);
            r.badge.color = Color.Lerp(Ink, tier, .25f);
            r.tier.color = tier;
            r.tier.text = ModLoc.T(Titles[e.Tier]);
        }
    }

    void RenderDetails(double max)
    {
        if (mode != 0)
        {
            RenderEconomy(max);
            return;
        }

        dossierTitle.text = ModLoc.T("国家国力档案");
        scoreCaption.text = ModLoc.T("综合威望");
        breakdownTitle.text = ModLoc.T("威望构成");
        thresholdTitle.text = ModLoc.T("国家等级门槛");
        for (int i = 0; i < 4; i++)
            metricNames[i].text = ModLoc.T(MetricNames[i]);
        var e = selected == null ? null : Prestige.Get(selected);
        SetFlag(detailFlag, selected);
        nameLabel.text = e == null ? ModLoc.T("暂无国家") : selected.name;
        rankLabel.text = e == null ? "" : ModLoc.RankLine(e.Position, ordered.Count, true);
        tierLabel.text = e == null ? "—" : ModLoc.T(Titles[e.Tier]);
        tierLabel.color = e == null ? Muted : TierColors[e.Tier];
        scoreLabel.text = e == null ? "—" : e.Score.ToString("N1", ModLoc.Culture);
        compareLabel.text = e == null ? "" : (ModLoc.T("相对世界第一  ") + (max > 0 ? 100 * e.Score / max : 0).ToString("0.0", ModLoc.Culture) + "%");
        double[] v = e == null ? new double[4] : new[]
        {
            e.Economy,
            e.Army,
            e.Territory,
            e.Subjects
        };
        for (int i = 0; i < 4; i++)
        {
            double fraction = e != null && e.Score > 0 ? Math.Max(0, v[i] / e.Score) : 0;
            metrics[i].text = v[i].ToString("N1", ModLoc.Culture);
            metricPercent[i].text = (fraction * 100).ToString("0.0", ModLoc.Culture) + "%";
            fills[i].rectTransform.sizeDelta = new Vector2((float)(414 * fraction), 10);
        }

        for (int i = 0; i < 3; i++)
        {
            int t = 3 - i;
            thresholdNames[i].text = ModLoc.T(Titles[t]);
            thresholdLabels[i].text = Prestige.TierThreshold(t).ToString("N1", ModLoc.Culture);
            tierMarks[i].color = e != null && e.Tier >= t ? Color.Lerp(Paper, TierColors[t], .2f) : Paper;
        }

        noteLabel.text = e == null ? "" : selected.liegeId > 0 ? ModLoc.T("属国等级受宗主国限制") : MilitaryState.For(selected).belowDays > 0 ? ModLoc.T("降级宽限期剩余 ") + Math.Ceiling(180 - MilitaryState.For(selected).belowDays) + ModLoc.T(" 天") : e.Tier < 3 ? ModLoc.T("距下一等级 ") + Math.Max(0, Prestige.TierThreshold(e.Tier + 1) - e.Score).ToString("N1", ModLoc.Culture) + ModLoc.T(" 威望") : ModLoc.T("已达到最高国家等级");
    }

    void RenderEconomy(double max)
    {
        var e = selected == null ? null : Prestige.Get(selected);
        var g = Economy.Get(selected);
        SetFlag(detailFlag, selected);
        dossierTitle.text = ModLoc.T("国家经济档案");
        scoreCaption.text = mode == 1 ? ModLoc.T("年度 GDP") : ModLoc.T("人均 GDP");
        nameLabel.text = e == null ? ModLoc.T("暂无国家") : selected.name;
        rankLabel.text = e == null ? "" : ModLoc.RankLine(WorldPosition(selected), ordered.Count, false);
        tierLabel.text = e == null ? "—" : ModLoc.T(Titles[e.Tier]);
        tierLabel.color = e == null ? Muted : TierColors[e.Tier];
        scoreLabel.text = e == null ? "—" : mode == 1 ? Economy.Compact(g.Total) : g.PerCapita.ToString("N0", ModLoc.Culture);
        compareLabel.text = e == null ? "" : (mode == 1 ? ModLoc.T("人均 GDP ") + g.PerCapita.ToString("N0", ModLoc.Culture) : ModLoc.T("年度 GDP ") + Economy.Compact(g.Total)) + ModLoc.T(" · 国内税收 ") + Economy.Tax(selected) + ModLoc.T("/轮");
        breakdownTitle.text = ModLoc.T("GDP 产业构成");
        thresholdTitle.text = ModLoc.T("经济状态");
        string[] labels =
        {
            ModLoc.T("农业"),
            ModLoc.T("工业"),
            ModLoc.T("服务业"),
            ModLoc.T("经济战损")
        };
        double[] parts =
        {
            g.Agriculture,
            g.Industry,
            g.Services,
            g.Damage
        };
        for (int i = 0; i < 4; i++)
        {
            metricNames[i].text = labels[i];
            double frac = i == 3 ? g.Damage : g.Total > 0 ? parts[i] / g.Total : 0;
            metrics[i].text = i == 3 ? (g.Damage * 100).ToString("0.0", ModLoc.Culture) + "%" : Economy.Compact(parts[i]);
            metricPercent[i].text = i == 3 ? "" : (frac * 100).ToString("0.0", ModLoc.Culture) + "%";
            fills[i].rectTransform.sizeDelta = new Vector2((float)(414 * Math.Max(0, Math.Min(1, frac))), 10);
        }

        thresholdNames[0].text = ModLoc.T("人口");
        thresholdLabels[0].text = Economy.Compact(g.People);
        thresholdNames[1].text = ModLoc.T("发展");
        thresholdLabels[1].text = g.Development.ToString("0.00", ModLoc.Culture) + "×";
        thresholdNames[2].text = ModLoc.T("税收");
        thresholdLabels[2].text = Economy.Tax(selected) + ModLoc.T("/轮");
        for (int i = 0; i < 3; i++)
            tierMarks[i].color = Paper;
        noteLabel.text = e == null ? "" : (selected.IsAtWar() ? ModLoc.T("战时经济") : ModLoc.T("和平发展")) + ModLoc.T(" · 较上轮 ") + g.Growth.ToString("+0.0;-0.0;0.0", ModLoc.Culture) + "%";
    }
}
