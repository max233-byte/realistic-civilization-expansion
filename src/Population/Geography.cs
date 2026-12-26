using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;

public static class Geography
{
    const int MaxTile = 180000; // stays below the original save's per-tile validation bound
    static SimpleGrid<LandTile> grid;
    static int[] baseline;
    static bool premade;
    static readonly Dictionary<int,double> initialUrbanShares = new Dictionary<int,double>();

    public static bool TryInitialUrbanShare(int nationId, out double share) { return initialUrbanShares.TryGetValue(nationId,out share); }
    public static string Source { get; private set; } = "通用地理密度";
    public static int MappedCountries { get; private set; }

    public static void NoteScenario(DataCollection collection)
    {
        premade = collection != null && collection.dataSource == DataSource.Premade;
    }

    static int Index(LandTile tile)
    {
        if (tile == null || baseline == null || grid == null || tile.x < 0 || tile.y < 0 || tile.x >= grid.width || tile.y >= grid.height)
            return -1;
        return tile.y * grid.width + tile.x;
    }

    public static int GetBaseline(LandTile tile)
    {
        if (grid != Map.grid)
            return -1;
        int index = Index(tile);
        return index < 0 ? -1 : baseline[index];
    }

    public static double Weight(int legacy, bool city, int distance)
    {
        if (legacy <= 0)
            return 0;
        if (city)
            return legacy;
        double cityDistance = distance < 0 ? 40 : Math.Min(60, distance);
        return legacy * (.025 + .975 * Math.Exp(-cityDistance / 5.0));
    }

    public static int[] Apportion(double[] weights, long total)
    {
        var result = new int[weights.Length];
        if (total <= 0 || weights.Length == 0)
            return result;
        double sum = 0;
        foreach (var weight in weights)
            sum += Math.Max(0, weight);
        if (sum <= 0)
            return result;
        double cumulativeWeight = 0;
        long allocated = 0;
        for (int index = 0; index < weights.Length; index++)
        {
            cumulativeWeight += Math.Max(0, weights[index]);
            long target = index == weights.Length - 1 ? total : (long)Math.Round(total * cumulativeWeight / sum);
            result[index] = (int)Math.Max(0, Math.Min(int.MaxValue, target - allocated));
            allocated += result[index];
        }

        return result;
    }

    public static int[] AllocateCapped(double[] weights, long requested, int cap)
    {
        var result = new int[weights.Length];
        var available = (double[])weights.Clone();
        long remaining = Math.Min(requested, (long)cap * weights.Length);
        for (int iteration = 0; iteration < weights.Length + 1 && remaining > 0; iteration++)
        {
            var proposal = Apportion(available, remaining);
            bool hasCappedTile = false;
            for (int index = 0; index < proposal.Length; index++)
                if (available[index] > 0 && proposal[index] > cap)
                {
                    result[index] = cap;
                    remaining -= cap;
                    available[index] = 0;
                    hasCappedTile = true;
                }

            if (hasCappedTile)
                continue;
            for (int index = 0; index < result.Length; index++)
                if (available[index] > 0)
                    result[index] = proposal[index];
            break;
        }

        return result;
    }

    static int Dist(LandTile tile)
    {
        return tile.city != null ? 0 : tile.nearestCity == null || tile.distanceToNearestCity < 0 ? 40 : tile.distanceToNearestCity;
    }

    static bool Coast(LandTile tile)
    {
        return Water(tile.pleft) || Water(tile.pright) || Water(tile.pup) || Water(tile.pdown);
    }

    static bool Water(LandTile tile)
    {
        return tile != null && !tile.isLand && !tile.isOwnable;
    }

    static double TileWeight(LandTile tile)
    {
        return Weight(Population.LegacyBaseline(tile), tile.city != null, Dist(tile)) * (Coast(tile) ? 1.18 : 1);
    }

    sealed class Group
    {
        public readonly List<LandTile> tiles = new List<LandTile>();
        public long oldPeople;
        public double weight, real;
        public GeoData.Seed seed;
        public bool edge;
    }

    public static void Initialize(SimpleGrid<LandTile> current, GameData data, Demography.Snapshot state)
    {
        initialUrbanShares.Clear();
        grid = current;
        baseline = null;
        Source = "通用地理密度";
        MappedCountries = 0;
        bool usePremade = premade;
        premade = false;
        if (grid == null || grid.width <= 0 || grid.height <= 0 || (long)grid.width * grid.height > 16000000)
            return;
        int count = grid.width * grid.height;
        if (state != null && !string.IsNullOrEmpty(state.geoBaseline))
        {
            var recovered = new int[count];
            if (Decode(state.geoBaseline, recovered))
            {
                baseline = recovered;
                Source = string.IsNullOrEmpty(state.geoSource) ? "存档地理密度" : state.geoSource;
                MappedCountries = state.geoMapped;
                return;
            }
        }

        if (state != null && !string.IsNullOrEmpty(state.population))
        {
            Source = "旧存档人口（保留）";
            return;
        }

        var cells = grid.GetMatrix();
        if (cells == null)
            return;
        baseline = new int[count];
        bool expandedWorld = grid.width == 3800 && grid.height == 1492 && data != null &&
            data.nations != null && data.nations.Count == 247 &&
            data.nations.Exists(n => n.id == 1 && n.originalPos.x == 1086 && n.originalPos.y == 1010) &&
            data.nations.Exists(n => n.id == 193 && n.originalPos.x == 3134 && n.originalPos.y == 1022);
        bool freshModern = data != null && data.nations != null && data.currentGameTime <= .01f &&
            (data.startingYear == 2026 || data.startingYear == 2027);
        GeoData.Scenario modern = null;
        if (freshModern && (usePremade || expandedWorld))
            modern = expandedWorld ? GeoData.Find(950, 373, data.nations.Count) :
                GeoData.Find(grid.width, grid.height, data.nations.Count);
        bool regional = modern != null && modern.Region;
        if (modern != null)
            Source = modern.Name.StartsWith("US") ? "美国真实人口比例 2025" : regional ? "UN人口比例・区域估计" : "UN 2026人口比例";
        var groups = new Dictionary<int, Group>();
        foreach (var tile in cells)
        {
            if (tile == null)
                continue;
            int index = Index(tile);
            if (index < 0)
                continue;
            int legacyPopulation = Population.LegacyBaseline(tile);
            if (legacyPopulation == 0)
                continue;
            double tileWeight = TileWeight(tile);
            baseline[index] = (int)Math.Max(1, Math.Round(tileWeight));
            Nation nation = tile.owner;
            if (nation == null || nation.id <= 0)
                continue;
            Group group;
            if (!groups.TryGetValue(nation.id, out group))
            {
                group = new Group();
                groups.Add(nation.id, group);
            }

            group.tiles.Add(tile);
            group.oldPeople += legacyPopulation;
            group.weight += tileWeight;
            if (tile.x == 0 || tile.y == 0 || tile.x == grid.width - 1 || tile.y == grid.height - 1)
                group.edge = true;
        }

        double mappedReal = 0, mappedOld = 0, allWeight = 0, allOld = 0;
        foreach (var pair in groups)
        {
            var group = pair.Value;
            allWeight += group.weight;
            allOld += group.oldPeople;
            if (modern != null && modern.Seeds.TryGetValue(pair.Key, out group.seed))
            {
                group.real = group.seed.People * (regional && group.edge ? group.seed.Partial : 1);
                mappedReal += group.real;
                mappedOld += group.oldPeople;
            }
        }

        double realScale = mappedReal > 0 ? mappedOld / mappedReal : 1, genericScale = allWeight > 0 ? allOld / allWeight : 1;
        if (expandedWorld)
        {
            realScale /= 16;
            genericScale /= 16;
        }
        foreach (var pair in groups)
        {
            var group = pair.Value;
            if (group.seed == null)
            {
                Allocate(group.tiles, (long)Math.Round(group.weight * genericScale));
                continue;
            }

            long population = Math.Min((long)MaxTile * group.tiles.Count, (long)Math.Round(group.real * realScale));
            var urban = new List<LandTile>();
            var rural = new List<LandTile>();
            foreach (var tile in group.tiles)
                if (tile.city != null || Dist(tile) <= 2)
                    urban.Add(tile);
                else
                    rural.Add(tile);
            long desiredUrbanPopulation = (long)Math.Round(population * group.seed.Urban);
            long urbanPopulation = Math.Max(population - (long)MaxTile * rural.Count, Math.Min((long)MaxTile * urban.Count, desiredUrbanPopulation));
            urbanPopulation = Math.Max(0, Math.Min(population, urbanPopulation));
            Allocate(urban, urbanPopulation);
            Allocate(rural, population - urbanPopulation);
            initialUrbanShares[pair.Key] = group.seed.Urban;
            MappedCountries++;
        }
    }

    static void Allocate(List<LandTile> tiles, long population)
    {
        if (tiles.Count == 0)
            return;
        double[] weights = new double[tiles.Count];
        for (int index = 0; index < tiles.Count; index++)
            weights[index] = Math.Max(.001, TileWeight(tiles[index]));
        var allocation = AllocateCapped(weights, population, MaxTile);
        for (int index = 0; index < tiles.Count; index++)
            baseline[Index(tiles[index])] = allocation[index];
    }

    public static void TerrainChanged(LandTile tile)
    {
        int index = Index(tile);
        if (index < 0)
            return;
        if (Population.LegacyBaseline(tile) <= 0)
            baseline[index] = 0;
        else if (baseline[index] <= 0)
            baseline[index] = (int)Math.Max(1, Math.Round(TileWeight(tile)));
    }

    public static string Save()
    {
        return grid == Map.grid && baseline != null ? Encode(baseline) : null;
    }

    static string Encode(int[] src)
    {
        var bytes = new byte[src.Length * 4];
        Buffer.BlockCopy(src, 0, bytes, 0, bytes.Length);
        using (var s = new MemoryStream())
        {
            using (var z = new DeflateStream(s, CompressionMode.Compress, true))
                z.Write(bytes, 0, bytes.Length);
            return Convert.ToBase64String(s.ToArray());
        }
    }

    static bool Decode(string encoded, int[] result)
    {
        try
        {
            var bytes = new byte[result.Length * 4];
            using (var s = new MemoryStream(Convert.FromBase64String(encoded)))
            using (var z = new DeflateStream(s, CompressionMode.Decompress))
            {
                int r = 0;
                while (r < bytes.Length)
                {
                    int n = z.Read(bytes, r, bytes.Length - r);
                    if (n == 0)
                        return false;
                    r += n;
                }

                if (z.ReadByte() != -1)
                    return false;
            }

            Buffer.BlockCopy(bytes, 0, result, 0, bytes.Length);
            for (int i = 0; i < result.Length; i++)
                if (result[i] < 0 || result[i] > MaxTile)
                    return false;
            return true;
        }
        catch (FormatException)
        {
        }
        catch (InvalidDataException)
        {
        }
        catch (IOException)
        {
        }

        return false;
    }
}
