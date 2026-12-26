using System;
using System.Runtime.CompilerServices;

public static class Population
{
    private sealed class Census
    {
        public long People;
        public float LastTime = -1;
        public long LastChange;
    }

    private static readonly ConditionalWeakTable<Nation, Census> Totals = new ConditionalWeakTable<Nation, Census>();
    public static int Baseline(LandTile tile)
    {
        int seeded = Geography.GetBaseline(tile);
        return seeded >= 0 ? seeded : LegacyBaseline(tile);
    }

    public static int LegacyBaseline(LandTile tile)
    {
        int density;
        switch (tile.type)
        {
            case Terrain.Grassland:
                density = 1800;
                break;
            case Terrain.Land:
                density = 1200;
                break;
            case Terrain.Forest:
                density = 700;
                break;
            case Terrain.Hill:
                density = 500;
                break;
            case Terrain.Desert:
                density = 160;
                break;
            case Terrain.Tundra:
                density = 100;
                break;
            default:
                return 0;
        }

        uint seed = unchecked((uint)(tile.x * 73856093 ^ tile.y * 19349663));
        int rural = density * (75 + (int)(seed % 51)) / 100;
        return rural + (tile.city == null ? 0 : 25000);
    }

    public static int Residents(LandTile tile)
    {
        return Demography.People(tile, Baseline(tile));
    }

    public static long Recount(Nation nation)
    {
        Census data = Totals.GetOrCreateValue(nation);
        double years = Demography.Years(data.LastTime);
        bool war = nation.IsAtWar();
        bool poor = nation.StoredBns < 30;
        long total = 0;
        var economicOutput = new Economy.Report();
        foreach (LandTile tile in nation.tiles)
            if (tile.owner == nation)
            {
                int residents = Demography.Grow(tile, years, war, poor);
                total += residents;
                economicOutput.Add(Economy.Tile(tile, residents, years, war, poor));
            }

        Economy.Commit(nation, economicOutput, years);
        if (years > 0)
            data.LastChange = total - data.People;
        data.LastTime = Demography.Time;
        data.People = total;
        return total;
    }

    public static long Total(Nation nation)
    {
        Census data;
        return Totals.TryGetValue(nation, out data) ? data.People : Recount(nation);
    }

    public static long Growth(Nation nation)
    {
        Census data;
        return Totals.TryGetValue(nation, out data) ? data.LastChange : 0;
    }

    public static void Adjust(Nation nation, int delta)
    {
        Economy.Invalidate(nation);
        Census data;
        if (nation != null && Totals.TryGetValue(nation, out data))
            data.People = Math.Max(0, data.People + delta);
    }

    public static void Transfer(LandTile tile, Nation newOwner)
    {
        Campaign.Transfer(tile, newOwner);
        int people = Residents(tile);
        Adjust(tile.owner, -people);
        Adjust(newOwner, people);
    }

    public static void SetCity(LandTile tile, City city)
    {
        Demography.BeforeCityChange(tile);
        int before = Residents(tile);
        tile.city = city;
        Campaign.Invalidate(tile.owner);
        Adjust(tile.owner, Residents(tile) - before);
    }

    public static void TerrainChanged(LandTile tile)
    {
        Campaign.Invalidate(tile.owner);
        Economy.Invalidate(tile.owner);
        Geography.TerrainChanged(tile);
        Demography.TerrainChanged(tile);
        if (tile.owner != null)
            Totals.Remove(tile.owner);
    }

    public static int Revenue(Nation nation)
    {
        if (nation.destroyed)
            return 0;
        return Economy.Tax(nation);
    }

    public static int Collect(int baseIncome, Nation nation)
    {
        return Campaign.Settle(baseIncome, nation);
    }

    public static int Report(int baseIncome, Nation nation)
    {
        return Economy.StripDomestic(baseIncome, nation, true) + Campaign.NetIncome(nation);
    }

    public static void Draw(Inputs inputs, MapUtils.ClickTarget target)
    {
        if (WorldRankPanel.IsOpen())
            return;
        FrontEffects.Draw();
        NationCard.Draw(inputs, target);
    }
}
