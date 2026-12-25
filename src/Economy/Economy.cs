using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

public static partial class Economy
{
    public struct Report
    {
        public double Agriculture { get; set; }
        public double Industry { get; set; }
        public double Services { get; set; }
        public long People { get; set; }
        public double WeightedDevelopment { get; set; }
        public double WeightedDamage { get; set; }
        public double Growth { get; set; }

        public double Total
        {
            get
            {
                return Agriculture + Industry + Services;
            }
        }

        public double PerCapita
        {
            get
            {
                return People > 0 ? Total / People : 0;
            }
        }

        public double Development
        {
            get
            {
                return People > 0 ? WeightedDevelopment / People : 1;
            }
        }

        public double Damage
        {
            get
            {
                return People > 0 ? WeightedDamage / People : 0;
            }
        }

        public void Add(Report other)
        {
            Agriculture += other.Agriculture;
            Industry += other.Industry;
            Services += other.Services;
            People += other.People;
            WeightedDevelopment += other.WeightedDevelopment;
            WeightedDamage += other.WeightedDamage;
        }
    }

    sealed class Census
    {
        public Report value;
        public bool hasValue;
        public bool war;
        public bool dirty = true;
        public double previous;
        public bool hasPrevious;
        public double growth;
    }

    static ConditionalWeakTable<Nation, Census> nations = new ConditionalWeakTable<Nation, Census>();
    static SimpleGrid<LandTile> grid;
    static float[] development, damage;
    static void Ensure()
    {
        if (grid != Map.grid)
            Load(Map.grid, null);
    }

    static int Index(LandTile tile)
    {
        if (tile == null || development == null || grid == null || tile.x < 0 || tile.y < 0 || tile.x >= grid.width || tile.y >= grid.height)
            return -1;
        return tile.y * grid.width + tile.x;
    }

    static double Level(int index, double urban)
    {
        return index >= 0 && development[index] > 0 ? development[index] : 1 + .15 * urban;
    }

    public static Report Tile(LandTile tile, int people, double years, bool war, bool poor)
    {
        if (tile == null || people <= 0)
            return new Report();
        Ensure();
        double cityProximity = Proximity(tile);
        int index = Index(tile);
        bool occupied = tile.rightfulOwner != null && tile.rightfulOwner != tile.owner;
        double developmentLevel = Level(index, cityProximity), warDamage = index >= 0 ? damage[index] : 0;
        if (index >= 0 && years > 0)
        {
            developmentLevel = AdvanceDevelopment(developmentLevel, years, cityProximity, war, occupied, poor);
            warDamage = RecoverDamage(warDamage, years, war, occupied);
            development[index] = (float)developmentLevel;
            damage[index] = (float)warDamage;
        }

        return Model(tile.type, people, tile.city != null, cityProximity, developmentLevel, warDamage, war, occupied);
    }

    public static void MarkDamage(LandTile tile)
    {
        if (tile == null || !tile.isLand)
            return;
        Ensure();
        int index = Index(tile);
        if (index < 0)
            return;
        if (development[index] == 0)
            development[index] = (float)Level(index, Proximity(tile));
        damage[index] = (float)Math.Min(.8, damage[index] + (tile.city != null ? .012 : .006));
        Invalidate(tile.owner);
    }

    public static void Invalidate(Nation nation)
    {
        if (nation == null)
            return;
        Census census;
        if (nations.TryGetValue(nation, out census))
            census.dirty = true;
    }

    public static void Commit(Nation nation, Report current, double years)
    {
        if (nation == null)
            return;
        var census = nations.GetOrCreateValue(nation);
        if (years > 0 && census.hasPrevious && census.previous > 0)
            census.growth = 100 * (current.Total / census.previous - 1);
        if (!census.hasPrevious || years > 0)
        {
            census.previous = current.Total;
            census.hasPrevious = true;
        }

        current.Growth = census.growth;
        census.value = current;
        census.hasValue = true;
        census.war = nation.IsAtWar();
        census.dirty = false;
    }

    public static Report Get(Nation nation)
    {
        if (nation == null || nation.destroyed)
            return new Report();
        Ensure();
        var census = nations.GetOrCreateValue(nation);
        bool war = nation.IsAtWar();
        if (census.hasValue && !census.dirty && census.war == war)
            return census.value;
        var report = new Report();
        if (nation.tiles != null)
            foreach (var tile in nation.tiles)
                if (tile != null && tile.owner == nation)
                    report.Add(Tile(tile, Population.Residents(tile), 0, war, false));
        report.Growth = census.growth;
        census.value = report;
        census.hasValue = true;
        census.war = war;
        census.dirty = false;
        if (!census.hasPrevious)
        {
            census.previous = report.Total;
            census.hasPrevious = true;
        }

        return report;
    }

    public static List<Nation> Sort(List<Nation> source, int mode)
    {
        var list = new List<Nation>();
        if (source != null)
            list.AddRange(source);
        if (mode == 0)
            return list;
        list.Sort((left, right) =>
        {
            var leftReport = Get(left);
            var rightReport = Get(right);
            int comparison = (mode == 1 ? rightReport.Total : rightReport.PerCapita).CompareTo(mode == 1 ? leftReport.Total : leftReport.PerCapita);
            return comparison != 0 ? comparison : left.id.CompareTo(right.id);
        });
        return list;
    }

    public static string Compact(double value)
    {
        return ModLoc.Compact(value);
    }
}
