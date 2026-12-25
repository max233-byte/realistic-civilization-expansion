using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.CompilerServices;

public static class Demography
{
    // Milliperson units preserve fractions in small settlements and on the day calendar.
    private const int Unit = 1000;
    private const int MaxCells = 16000000;
    private const int Uninitialized = -1;
    private static SimpleGrid<LandTile> grid;
    private static int[] residents;
    private static float currentTime;
    private static bool running;
    private static readonly ConditionalWeakTable<GameData, Snapshot> Saved = new ConditionalWeakTable<GameData, Snapshot>();
    public sealed class Snapshot
    {
        public int width, height;
        public string population;
        public string economy;
        public string geoBaseline, geoSource;
        public int geoMapped;
    }

    public static void Copy(GameData target, GameData source)
    {
        Snapshot state;
        if (Saved.TryGetValue(source, out state))
            Saved.Add(target, state);
    }

    public static Snapshot Get(GameData data)
    {
        Snapshot state;
        return Saved.TryGetValue(data, out state) ? state : null;
    }

    public static void Attach(GameData data, Snapshot state)
    {
        if (state == null || state.width != data.width || state.height != data.height)
            return;
        Saved.Remove(data);
        Saved.Add(data, state);
    }

    public static void Load(GameData data)
    {
        grid = Map.grid;
        running = false;
        currentTime = data == null ? 0 : data.currentGameTime;
        residents = null;
        Snapshot economicState = data == null ? null : Get(data);
        Economy.Load(grid, economicState == null ? null : economicState.economy);
        Geography.Initialize(grid, data, economicState);
        Economy.SeedDevelopment(data, economicState);
        if (grid == null || grid.width <= 0 || grid.height <= 0 || (long)grid.width * grid.height > MaxCells)
            return;
        residents = new int[grid.width * grid.height];
        for (int i = 0; i < residents.Length; i++)
            residents[i] = Uninitialized;
        Snapshot state = data == null ? null : Get(data);
        if (state == null || state.width != grid.width || state.height != grid.height || string.IsNullOrEmpty(state.population))
            return;
        try
        {
            byte[] bytes = new byte[residents.Length * sizeof(int)];
            using (var stream = new MemoryStream(Convert.FromBase64String(state.population)))
            using (var zip = new DeflateStream(stream, CompressionMode.Decompress))
            {
                int read = 0;
                while (read < bytes.Length)
                {
                    int count = zip.Read(bytes, read, bytes.Length - read);
                    if (count == 0)
                        return;
                    read += count;
                }

                if (zip.ReadByte() != -1)
                    return;
            }

            Buffer.BlockCopy(bytes, 0, residents, 0, bytes.Length);
            for (int i = 0; i < residents.Length; i++)
                if (residents[i] < Uninitialized || residents[i] > 1800000000)
                    residents[i] = Uninitialized;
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
    }

    public static void Capture(GameData data)
    {
        if (grid != Map.grid || residents == null || data.width != grid.width || data.height != grid.height)
            return;
        byte[] bytes = new byte[residents.Length * sizeof(int)];
        Buffer.BlockCopy(residents, 0, bytes, 0, bytes.Length);
        using (var stream = new MemoryStream())
        {
            using (var zip = new DeflateStream(stream, CompressionMode.Compress, true))
                zip.Write(bytes, 0, bytes.Length);
            Attach(data, new Snapshot { width = grid.width, height = grid.height, population = Convert.ToBase64String(stream.ToArray()), economy = Economy.Save(), geoBaseline = Geography.Save(), geoSource = Geography.Source, geoMapped = Geography.MappedCountries });
        }
    }

    public static void Tick(float time)
    {
        if (grid != Map.grid)
            Load(null);
        currentTime = time;
        running = residents != null;
    }

    private static int Index(LandTile tile)
    {
        if (residents == null || grid != Map.grid || tile.x < 0 || tile.y < 0 || tile.x >= grid.width || tile.y >= grid.height)
            return -1;
        return tile.y * grid.width + tile.x;
    }

    public static int People(LandTile tile, int baseline)
    {
        int index = Index(tile);
        if (index < 0 || residents[index] < 0)
            return baseline;
        return residents[index] / Unit;
    }

    public static void BeforeCityChange(LandTile tile)
    {
        int index = Index(tile);
        if (running && index >= 0 && residents[index] == Uninitialized)
            residents[index] = Population.Baseline(tile) * Unit;
    }

    public static void TerrainChanged(LandTile tile)
    {
        int index = Index(tile);
        if (index >= 0 && Population.Baseline(tile) == 0)
            residents[index] = 0;
    }

    public static float Time
    {
        get
        {
            return currentTime;
        }
    }

    public static double Years(float lastTime)
    {
        if (!running || lastTime < 0 || currentTime <= lastTime)
            return 0;
        double seconds = currentTime - lastTime;
        return Settings.timeScale == TimeScale.Months ? seconds * Constants.MONTHS_PER_SECOND / 12.0 : seconds * Constants.DAYS_PER_SECOND / 365.0;
    }

    public static double Rate(double residents, int baseline, bool war, bool occupied, bool poor)
    {
        if (baseline <= 0 || residents <= 0)
            return 0;
        double annual = 0.018 * (1 - residents / (baseline * 3.0));
        if (war)
            annual -= 0.009;
        if (occupied)
            annual -= 0.008;
        if (poor)
            annual -= 0.006;
        return Math.Max(-0.03, Math.Min(0.018, annual));
    }

    public static int Grow(LandTile tile, double years, bool war, bool poor)
    {
        int baseline = Population.Baseline(tile);
        int index = Index(tile);
        if (index < 0 || baseline == 0)
            return baseline;
        if (residents[index] < 0)
            residents[index] = baseline * Unit;
        if (years > 0)
        {
            bool occupied = tile.rightfulOwner != null && tile.rightfulOwner != tile.owner;
            double annual = Rate(residents[index] / (double)Unit, baseline, war, occupied, poor);
            residents[index] = (int)Math.Round(residents[index] * Math.Exp(annual * years));
        }

        return residents[index] / Unit;
    }

    public static void Casualties(LandTile tile, int military, bool civilian)
    {
        if (!running || tile == null || military < 0)
            return;
        int index = Index(tile);
        if (index < 0)
            return;
        if (residents[index] < 0)
            residents[index] = Population.Baseline(tile) * Unit;
        int before = residents[index];
        int deaths = military * (Unit / 5) + (civilian ? before / 10000 : 0);
        residents[index] = Math.Max(0, before - deaths);
        Population.Adjust(tile.owner, residents[index] / Unit - before / Unit);
    }
}

