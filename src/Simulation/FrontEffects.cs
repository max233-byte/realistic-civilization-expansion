using System;
using System.Collections.Generic;
using UnityEngine;

// A site is a short-lived visual, not a new unit or an object in the save.
public static class FrontEffects
{
    private const int Limit = 72;
    private const int Size = 32;
    private const int Frames = 32;
    private const int Variants = 3;
    private const float Duration = 2.4f;
    private const float Interval = 0.52f;
    private static readonly System.Random Random = new System.Random();
    private static readonly HashSet<War> Seen = new HashSet<War>();
    private static readonly List<Site> Sites = new List<Site>(Limit);
    private static SimpleGrid<LandTile> grid;
    private static float now;
    private static Camera camera;
    private static Texture2D atlas;
    private static readonly Rect[] UV = new Rect[Frames * Variants];
    private struct Site
    {
        public LandTile Target;
        public Nation Attacker, Defender;
        public float Started, LastImpact;
        public int Variant;
    }

    private static bool Enabled()
    {
        return Map.grid != null && Settings.displayMapAnimations && Session.Instance != null && Session.Instance.activeStateOn;
    }

    public static void Tick(float time)
    {
        if (grid != Map.grid || time < now || !Enabled())
        {
            grid = Map.grid;
            Sites.Clear();
            Seen.Clear();
            camera = null;
        }

        now = time;
        if (!Enabled())
            return;
        for (int i = Sites.Count - 1; i >= 0; i--)
        {
            Site site = Sites[i];
            if (now - site.Started >= Duration || !site.Attacker.IsWarEnemyOf(site.Defender))
                Sites.RemoveAt(i);
        }

        if (Events.activeWars == null)
            return;
        Seen.RemoveWhere(war => !Events.activeWars.Contains(war));
        foreach (War war in Events.activeWars)
            if (Seen.Add(war) && now - war.startTime <= 1f)
                Opening(war);
    }

    private static void Opening(War war)
    {
        int count = 0;
        foreach (int id in war.attackersLeft)
        {
            Nation attacker = Events.GetN(id);
            if (attacker == null || attacker.destroyed)
                continue;
            foreach (int enemyId in war.defendersLeft)
            {
                Nation defender = Events.GetN(enemyId);
                if (defender == null || defender.destroyed)
                    continue;
                Nation smaller = attacker.tiles.Count <= defender.tiles.Count ? attacker : defender;
                Nation other = smaller == attacker ? defender : attacker;
                if (!smaller.neighbours.Contains(other))
                    continue;
                int scanned = 0;
                foreach (LandTile tile in smaller.tiles)
                {
                    if (++scanned > 16000 || count >= 6)
                        break;
                    if (tile.owner != smaller || !tile.isOwnable)
                        continue;
                    LandTile contact = Adjacent(tile, other);
                    if (contact == null)
                        continue;
                    if (Impact(tile, contact, true))
                        count++;
                }

                if (count >= 6)
                    return;
            }
        }
    }

    private static LandTile Adjacent(LandTile tile, Nation enemy)
    {
        if (tile.pleft != null && tile.pleft.owner == enemy)
            return tile.pleft;
        if (tile.pright != null && tile.pright.owner == enemy)
            return tile.pright;
        if (tile.pup != null && tile.pup.owner == enemy)
            return tile.pup;
        if (tile.pdown != null && tile.pdown.owner == enemy)
            return tile.pdown;
        return null;
    }

    public static void Hit(LandTile from, LandTile target)
    {
        if (!Enabled() || from == null || target == null || !target.isOwnable)
            return;
        if (Random.Next(5) != 0)
            return;
        Impact(from, target, false);
    }

    private static bool Impact(LandTile from, LandTile target, bool opening)
    {
        if (from.owner == null || target.owner == null || from.owner == target.owner || !target.isOwnable || Sites.Count >= Limit)
            return false;
        int nearby = 0;
        for (int i = 0; i < Sites.Count; i++)
        {
            Site old = Sites[i];
            int dx = Math.Abs(target.x - old.Target.x);
            int dy = Math.Abs(target.y - old.Target.y);
            if (dx + dy < 3)
                return false;
            if (dx + dy < 14 && ++nearby >= 3)
                return false;
            if (old.Attacker == from.owner && old.Defender == target.owner && now - old.LastImpact < Interval && !opening)
                return false;
        }

        Sites.Add(new Site { Target = target, Attacker = from.owner, Defender = target.owner, Started = now + (opening ? (float)Random.NextDouble() * 0.65f : 0), LastImpact = now, Variant = Random.Next(Variants) });
        return true;
    }

    private static void Pixel(Color32[] pixels, int x, int y, Color32 color)
    {
        if (x >= 0 && y >= 0 && x < Size && y < Size)
            pixels[y * Size + x] = color;
    }

    private static void Puff(Color32[] pixels, int x, int y, int radius, Color32 dark, Color32 light)
    {
        for (int j = -radius; j <= radius; j++)
            for (int i = -radius; i <= radius; i++)
            {
                if (i * i + j * j > radius * radius + radius / 2)
                    continue;
                Pixel(pixels, x + i, y + j, j > 0 && i <= 0 ? light : dark);
            }
    }

    private static void Paint(Color32[] pixels, int frame, int variant)
    {
        float t = frame / (float)Frames;
        int wind = variant == 1 ? -1 : 1;
        int baseY = 7;
        var dark = new Color32(49, 39, 37, 235);
        var orange = new Color32(252, 107, 23, 255);
        var amber = new Color32(255, 185, 48, 255);
        var yellow = new Color32(255, 238, 151, 255);
        int smokeAlpha = (int)(232 * Math.Min(1, (1 - t) * 3.3f));
        for (int i = 0; i < 5; i++)
        {
            float age = t - i * 0.105f;
            if (age < 0 || age > 0.78f)
                continue;
            int y = 12 + (int)(age * 22);
            int x = 16 + wind * (int)(age * 7) + ((i * 7 + variant) % 5 - 2);
            int radius = 2 + (int)(age * 5);
            byte alpha = (byte)(smokeAlpha * Math.Min(1, (0.78f - age) * 4));
            Puff(pixels, x, y, radius, new Color32(54, 46, 44, alpha), new Color32(128, 115, 105, alpha));
            Puff(pixels, x - 1, y + 1, Math.Max(1, radius - 1), new Color32(107, 96, 90, alpha), new Color32(184, 172, 153, alpha));
        }

        if (frame < 25)
        {
            int flame = Math.Min(6, (25 - frame) / 2 + 1);
            for (int i = -4; i <= 4; i++)
            {
                int height = Math.Max(1, flame + (i * i + frame * 3 + variant * 7) % 4 - Math.Abs(i));
                for (int j = 0; j < height; j++)
                {
                    int x = 16 + i + (j > 4 ? wind : 0);
                    Color32 shade = j == height - 1 ? dark : j > height / 2 ? orange : j > 0 ? amber : dark;
                    if (Math.Abs(i) <= 1 && j > 0 && j < height / 2)
                        shade = yellow;
                    Pixel(pixels, x, baseY + j, shade);
                }
            }
        }

        if (frame < 8)
        {
            int radius = frame < 3 ? 3 + frame * 2 : 8 - (frame - 3);
            for (int i = 0; i < 7; i++)
            {
                double angle = (i + variant * 0.3) * 0.85;
                int x = 16 + (int)(Math.Cos(angle) * radius * 0.68);
                int y = 10 + (int)(Math.Sin(angle) * radius * 0.58);
                Puff(pixels, x, y, Math.Max(1, radius / 3), orange, amber);
            }

            Puff(pixels, 16, 10, Math.Max(1, radius / 2), amber, frame < 4 ? new Color32(255, 252, 218, 255) : orange);
        }

        if (frame < 12)
        {
            for (int i = 0; i < 11; i++)
            {
                float step = frame * 0.1f;
                float dx = (i % 2 == 0 ? -1 : 1) * (4 + (i * 7 + variant) % 10);
                float dy = 8 + (i * 3 + variant) % 13;
                int x = 16 + (int)(dx * step);
                int y = 10 + (int)(dy * step - 14 * step * step);
                if (y <= baseY)
                    continue;
                Pixel(pixels, x, y, frame < 6 ? yellow : orange);
                if (frame < 6)
                    Pixel(pixels, x, y - 1, amber);
            }
        }
    }

    private static void BuildAtlas()
    {
        const int cols = 12;
        const int rows = Frames * Variants / cols;
        atlas = new Texture2D(Size * cols, Size * rows, TextureFormat.RGBA32, false);
        atlas.filterMode = FilterMode.Point;
        atlas.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color32[Size * Size];
        for (int index = 0; index < UV.Length; index++)
        {
            Array.Clear(pixels, 0, pixels.Length);
            Paint(pixels, index % Frames, index / Frames);
            int x = index % cols, y = index / cols;
            atlas.SetPixels32(x * Size, y * Size, Size, Size, pixels);
            UV[index] = new Rect(x / (float)cols, y / (float)rows, 1f / cols, 1f / rows);
        }

        atlas.Apply(false, true);
    }

    public static void Draw()
    {
        if (Sites.Count == 0 || Event.current.type != EventType.Repaint || !Enabled() || Session.Instance.showMenu || grid != Map.grid || Map.Instance == null)
            return;
        var mode = Map.Instance.TrueMapMode;
        if (mode != MapMode.Normal && mode != MapMode.Wars)
            return;
        if (camera == null)
        {
            var follow = UnityEngine.Object.FindFirstObjectByType<CameraFollowZoom>();
            camera = follow == null ? Camera.main : follow.mainCamera;
        }

        if (camera == null || !camera.orthographic)
            return;
        float tilePx = grid.cellSize * camera.pixelHeight / (2f * camera.orthographicSize);
        float size = Math.Max(30, Math.Min(96, tilePx * 5.7f));
        Color previous = GUI.color;
        GUI.color = Color.white;
        for (int i = 0; i < Sites.Count; i++)
        {
            Site site = Sites[i];
            float age = now - site.Started;
            if (age < 0 || age >= Duration)
                continue;
            Vector3 p = camera.WorldToScreenPoint(grid.GetWorldPosition(site.Target, true));
            if (p.z <= 0 || p.x < 0 || p.x > Screen.width || p.y < 0 || p.y > Screen.height)
                continue;
            if (atlas == null)
                BuildAtlas();
            int frame = Math.Min(Frames - 1, (int)(Frames * age / Duration));
            Rect r = new Rect(Mathf.Round(p.x - size / 2f), Mathf.Round(Screen.height - p.y - size * 0.78f), size, size);
            GUI.DrawTextureWithTexCoords(r, atlas, UV[site.Variant * Frames + frame], true);
        }

        GUI.color = previous;
    }
}
