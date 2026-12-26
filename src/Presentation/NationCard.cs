using System;
using UnityEngine;
using UnityEngine.InputSystem;

public static class NationCard
{
    private const float Width = 360;
    private const float Height = 348;
    private static readonly Color Paper = new Color32(55, 38, 33, 251);
    private static readonly Color Header = new Color32(79, 51, 37, 255);
    private static readonly Color White = new Color32(255, 244, 221, 255);
    private static readonly Color Muted = new Color32(220, 191, 161, 255);
    private static readonly Color Money = new Color32(255, 215, 112, 255);
    private static readonly Color People = new Color32(161, 220, 240, 255);
    private static readonly Color Peace = new Color32(167, 224, 144, 255);
    private static readonly Color WarColor = new Color32(255, 155, 126, 255);
    private static Texture2D frame;
    private static Texture2D CreateFrame()
    {
        // One texel covers two layout units, as on the game's wooden toolbar.
        const int w = 180, h = 174;
        var px = new Color32[w * h];
        Color32 ink = new Color32(31, 23, 22, 255);
        Color32 shadow = new Color32(65, 42, 32, 255);
        Color32 wood = new Color32(111, 72, 49, 255);
        Color32 light = new Color32(167, 115, 73, 255);
        Color32 gold = new Color32(204, 153, 92, 255);
        Color32[] grain =
        {
            wood,
            wood,
            light,
            wood,
            shadow,
            wood,
            wood,
            light
        };
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                int dx = Math.Min(x, w - 1 - x);
                int dy = Math.Min(y, h - 1 - y);
                int edge = Math.Min(dx, dy);
                Color32 pixel = (y < 31 || y >= 157) ? Header : Paper;
                if (edge == 0 || edge == 4)
                    pixel = ink;
                else if (edge == 1)
                    pixel = y < h - 2 && x < w - 2 ? light : shadow;
                else if (edge == 2)
                    pixel = grain[((dx < dy ? y : x) / 5 + (dx < dy ? x : y)) % grain.Length];
                else if (edge == 3)
                    pixel = shadow;
                else if (y == 31 || y == 157)
                    pixel = ink;
                else if (y == 32 || y == 158)
                    pixel = wood;
                else if (y == 68)
                    pixel = shadow;
                else if (y == 69)
                    pixel = light;
                else if (x == 89 && y >= 36 && y < 152)
                    pixel = shadow;
                if (dx >= 1 && dx <= 4 && dy >= 1 && dy <= 4)
                    pixel = dx == 2 && dy == 2 ? gold : dx == 3 || dy == 3 ? shadow : wood;
                px[(h - 1 - y) * w + x] = pixel;
            }
        }

        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(px);
        texture.Apply(false, true);
        return texture;
    }

    private static Font GameFont()
    {
        if (FontManager.Instance != null)
        {
            var family = FontManager.Instance.GetFontFamily();
            if (family != null)
            {
                var asset = Settings.usePixelFont ? family.pixelTextAsset : family.basicTextAsset;
                if (asset != null && asset.sourceFontFile != null && asset.sourceFontFile.dynamic)
                    return asset.sourceFontFile;
            }
        }

        return Font.CreateDynamicFontFromOSFont(ModLoc.FontNames(), 18);
    }

    private static bool visible = true;
    private static int lastToggle = -1;
    private static GUIStyle text;
    private static Font font;
    private static int fontLanguage = -1;
    private static readonly GUIContent content = new GUIContent();
    private static float scale;
    private static Rect bounds;
    public static Rect Place(Vector2 cursor, float width, float height, float screenWidth, float screenHeight)
    {
        const float margin = 8;
        const float gap = 20;
        float bottom = screenHeight - Math.Min(screenHeight * 0.10f, Math.Max(48f, screenHeight * 0.06f));
        float x = cursor.x + gap;
        float y = cursor.y + gap;
        if (x + width > screenWidth - margin)
            x = cursor.x - width - gap;
        if (y + height > bottom - margin)
            y = cursor.y - height - gap;
        x = Math.Max(margin, Math.Min(x, screenWidth - width - margin));
        y = Math.Max(margin, Math.Min(y, bottom - height - margin));
        return new Rect(x, y, width, height);
    }

    private static Rect Area(float x, float y, float w, float h)
    {
        return new Rect(bounds.x + x * scale, bounds.y + y * scale, w * scale, h * scale);
    }

    private static void Fill(float x, float y, float w, float h, Color color)
    {
        GUI.color = color;
        GUI.DrawTexture(Area(x, y, w, h), Texture2D.whiteTexture);
    }

    private static void Text(float x, float y, float w, float h, string value, int size, Color color, bool strong = false, bool right = false)
    {
        if (text == null)
        {
            text = new GUIStyle(GUI.skin.label);
            text.padding = new RectOffset();
            text.clipping = TextClipping.Clip;
            text.richText = false;
            text.wordWrap = false;
            font = GameFont();
        }

        if (fontLanguage != ModLoc.Language)
        {
            font = GameFont();
            fontLanguage = ModLoc.Language;
        }

        if (font != null)
            text.font = font;
        text.fontStyle = strong ? FontStyle.Bold : FontStyle.Normal;
        text.fontSize = Math.Max(9, (int)Math.Round(size * scale));
        text.normal.textColor = color;
        text.alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft;
        content.text = value ?? "";
        Rect rect = Area(x, y, w, h);
        while (text.fontSize > 11 && text.CalcSize(content).x > rect.width)
            text.fontSize--;
        if (text.CalcSize(content).x > rect.width)
        {
            string full = content.text;
            int end = full.Length;
            while (end > 0 && text.CalcSize(content).x > rect.width)
                content.text = full.Substring(0, --end) + "…";
        }

        GUI.color = Color.white;
        if (strong)
        {
            text.normal.textColor = new Color32(31, 20, 16, 255);
            GUI.Label(new Rect(rect.x + scale, rect.y + scale, rect.width, rect.height), content, text);
            text.normal.textColor = color;
        }

        GUI.Label(rect, content, text);
    }

    public static void Income(Nation n, out int total, out int net)
    {
        total = Math.Max(0, n.customBns) + Population.Revenue(n);
        net = n.customBns + Campaign.NetIncome(n);
        foreach (BonusHit bonus in n.staticBonuses)
        {
            if (Economy.IsDomestic(bonus))
                continue;
            total += Math.Max(0, bonus.points);
            net += bonus.points;
        }

        foreach (BonusHit bonus in n.temporaryBonuses)
        {
            total += Math.Max(0, bonus.points);
            net += bonus.points;
        }
    }

    private static string Diplomacy(Nation n)
    {
        string status = n.IsAtWar() ? ModLoc.T("交战中 · ") + n.GetWarEnemies().Count + ModLoc.T(" 个敌国") : ModLoc.T("和平");
        if (n.IsPuppet())
        {
            Nation master = n.liegeId < Events.allNations.Count ? n.GetLiege() : null;
            status += ModLoc.T("  /  附庸") + (master == null ? "" : " · " + master.name);
        }
        else if (n.alliance != null)
        {
            status += n.alliance.inUnion ? ModLoc.T("  /  联邦") : ModLoc.T("  /  同盟");
            if (!string.IsNullOrEmpty(n.alliance.name))
                status += " · " + n.alliance.name;
        }
        else
            status += ModLoc.T("  /  独立");
        if (n.puppetIds != null && n.puppetIds.Count > 0)
            status += ModLoc.T("  /  属国 ") + n.puppetIds.Count;
        return status;
    }

    private static string Detail(Nation n, LandTile tile)
    {
        if (!n.IsAtWar())
        {
            if (MilitaryState.For(n).losses > 0)
                return ModLoc.T("战后补员中");
            if (n.truces != null && Events.Instance != null)
            {
                int count = 0;
                foreach (Truce truce in n.truces)
                    if (truce.endDate > Events.Instance.inGameTime)
                        count++;
                if (count > 0)
                    return ModLoc.T("停战协定  ·  ") + count + ModLoc.T(" 国");
            }

            return ModLoc.T("未动员");
        }

        int distance = Campaign.Distance(n, tile);
        string state = distance < 0 ? ModLoc.T("补给中断") : distance > 12 ? ModLoc.T("补给线过长") : ModLoc.T("补给距离 ") + distance + ModLoc.T(" 格");
        if (Campaign.Available(n) <= Campaign.Capacity(n) / 4)
            state += ModLoc.T("   兵员不足");
        foreach (War war in n.wars)
            if (MilitaryState.For(war).peace != 0)
                return state + ModLoc.T("   正在求和");
        return state;
    }

    private static string Signed(int amount)
    {
        return amount.ToString("+#,##0;-#,##0;0", ModLoc.Culture);
    }

    private static void Cell(float x, float y, string title, string value, Color color)
    {
        Text(x, y, 154, 19, title, 13, Muted);
        Text(x, y + 18, 154, 25, value, 18, color, true);
    }

    private static void DrawCountry(Nation n, LandTile tile)
    {
        Fill(3, 4, Width, Height, new Color32(0, 0, 0, 85));
        if (frame == null)
            frame = CreateFrame();
        GUI.color = Color.white;
        GUI.DrawTexture(bounds, frame);
        Fill(14, 12, 54, 40, new Color32(31, 23, 22, 255));
        Fill(16, 14, 50, 36, n.DisplayColor);
        if (n.flag != null)
        {
            GUI.color = Color.white;
            GUI.DrawTexture(Area(16, 14, 50, 36), n.flag, ScaleMode.ScaleToFit, true);
        }
        else
        {
            Text(21, 14, 38, 36, "—", 18, White);
        }

        Text(79, 9, 262, 26, n.name, 19, White, true);
        Text(79, 34, 262, 20, Diplomacy(n), 13, n.IsAtWar() ? WarColor : Peace);
        int gross, net;
        Income(n, out gross, out net);
        Cell(18, 69, ModLoc.T("总收入 / 每轮"), Signed(gross), Money);
        Cell(190, 69, ModLoc.T("GDP税收 / 每轮"), Signed(Population.Revenue(n)), Money);
        Text(18, 111, 156, 20, ModLoc.T("净收支  ") + Signed(net), 13, net < 0 ? WarColor : Muted);
        Text(190, 111, 156, 20, ModLoc.T("税后净收入  ") + Signed(Campaign.NetIncome(n)), 13, Muted);
        Cell(14, 144, ModLoc.T("地块人口"), Population.Residents(tile).ToString("N0", ModLoc.Culture), People);
        long people = Population.Total(n);
        long growth = Population.Growth(n);
        string change = growth.ToString("+#,##0;-#,##0;0", ModLoc.Culture);
        Cell(190, 144, ModLoc.T("全国人口"), people.ToString("N0", ModLoc.Culture), People);
        Text(190, 184, 154, 17, ModLoc.T("自然 ") + change, 12, growth < 0 ? WarColor : Peace, false, true);
        Cell(14, 211, ModLoc.T("可用兵员 / 上限"), Campaign.Available(n).ToString("N0", ModLoc.Culture) + " / " + Campaign.Capacity(n).ToString("N0", ModLoc.Culture), White);
        Cell(190, 211, ModLoc.T("已动员"), Campaign.Mobilized(n).ToString("N0", ModLoc.Culture), White);
        var gdp = Economy.Get(n);
        Cell(14, 260, ModLoc.T("年度 GDP"), Economy.Compact(gdp.Total), Money);
        Cell(190, 260, ModLoc.T("人均 GDP"), gdp.PerCapita.ToString("N0", ModLoc.Culture), Money);
        Text(18, 318, 324, 21, Detail(n, tile), 14, n.IsAtWar() ? WarColor : Muted);
    }

    public static void Draw(Inputs inputs, MapUtils.ClickTarget target)
    {
        if (Event.current.type == EventType.Repaint) WorldRankShortcut.Ensure();
        var keyboard = Keyboard.current;
        if (keyboard != null && keyboard.pKey.wasPressedThisFrame && lastToggle != Time.frameCount)
        {
            lastToggle = Time.frameCount;
            visible = !visible;
        }

        if (!visible || target != MapUtils.ClickTarget.Map || Event.current.type != EventType.Repaint)
            return;
        if (Session.Instance == null || Session.Instance.showMenu || Map.grid == null)
            return;
        LandTile tile = Map.grid.GetValue(inputs.mouseWorldPosition);
        if (tile == null || !tile.isOwnable)
            return;
        Nation n = tile.owner;
        if (n != null && n.destroyed)
            return;
        float width = n == null ? 180 : Width;
        float height = n == null ? 40 : Height;
        scale = Math.Min(1.3f, Math.Max(0.85f, Screen.height / 900f + Settings.uiScale * 0.08f));
        scale = Math.Min(scale, Math.Min((Screen.width - 16f) / width, (Screen.height * 0.90f - 16f) / height));
        bounds = Place(Event.current.mousePosition, width * scale, height * scale, Screen.width, Screen.height);
        Color previous = GUI.color;
        try
        {
            if (n == null)
            {
                Fill(0, 0, width, height, Header);
                Fill(3, 3, width - 6, height - 6, Paper);
                Text(12, 0, 156, height, ModLoc.T("地块人口  ") + Population.Residents(tile).ToString("N0", ModLoc.Culture), 15, People);
            }
            else
                DrawCountry(n, tile);
        }
        finally
        {
            GUI.color = previous;
        }
    }
}
