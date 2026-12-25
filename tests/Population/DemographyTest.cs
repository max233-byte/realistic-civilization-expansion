using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;

class DemographyTest
{
    static Nation NationWith(int id, int money)
    {
        var n = (Nation)FormatterServices.GetUninitializedObject(typeof(Nation));
        n.id = id;
        n.storedBns = money;
        n.tiles = new HashSet<LandTile>();
        n.cities = new List<City>();
        n.wars = new List<War>();
        n.incomeHistory = new List<int>();
        n.neighbours = new List<Nation>();
        return n;
    }

    static void Main()
    {
        Map.grid = (SimpleGrid<LandTile>)FormatterServices.GetUninitializedObject(typeof(SimpleGrid<LandTile>));
        typeof(SimpleGrid<LandTile>).GetField("width").SetValue(Map.grid, 40);
        typeof(SimpleGrid<LandTile>).GetField("height").SetValue(Map.grid, 20);
        var data = new GameData
        {
            width = 40,
            height = 20,
            nations = new List<NationBase>(),
            wars = new List<War>()
        };
        var a = NationWith(1, 100);
        var b = NationWith(2, 100);
        data.nations.Add(a);
        data.nations.Add(b);
        var owner = typeof(LandTile).GetField("_owner", BindingFlags.Instance | BindingFlags.NonPublic);
        var type = typeof(LandTile).GetProperty("type");
        var tile = new LandTile(0, 0);
        type.SetValue(tile, Terrain.Grassland);
        owner.SetValue(tile, a);
        a.tiles.Add(tile);
        Demography.Load(data);
        Demography.Tick(0);
        Settings.timeScale = TimeScale.Months;
        long initial = Population.Recount(a);
        Demography.Tick(6);
        long next = Population.Recount(a);
        Console.WriteLine("Peace, 1 year: " + initial + " -> " + next);
        if (initial != 1350 || next != 1366 || Population.Growth(a) != 16)
            throw new Exception("Peace");
        if (Population.Recount(a) != next)
            throw new Exception("Duplicate growth");
        long before = Population.Total(a);
        Demography.Casualties(tile, 10, true);
        if (Population.Total(a) != before - 2 || Population.Total(a) != Population.Residents(tile))
            throw new Exception("Losses");
        long remaining = Population.Total(a);
        Population.Transfer(tile, b);
        owner.SetValue(tile, b);
        a.tiles.Remove(tile);
        b.tiles.Add(tile);
        if (Population.Total(a) != 0 || Population.Total(b) != remaining)
            throw new Exception("Ownership transfer");
        Population.SetCity(tile, (City)FormatterServices.GetUninitializedObject(typeof(City)));
        if (Population.Total(b) != remaining)
            throw new Exception("City creation");
        Population.SetCity(tile, null);
        if (Population.Total(b) != remaining)
            throw new Exception("City destruction");
        Demography.Capture(data);
        string json = MilitaryState.Write("{\"width\":40,\"height\":20}", data);
        var copy = new GameData
        {
            width = 40,
            height = 20,
            nations = new List<NationBase>(),
            wars = new List<War>()
        };
        MilitaryState.Read(copy, json);
        Demography.Load(copy);
        if (Population.Residents(tile) != remaining)
            throw new Exception("Restore");
        Console.WriteLine("Round trip " + remaining + ", stored length " + json.Length);
        Settings.timeScale = TimeScale.Days;
        Demography.Tick(0);
        Demography.Tick(5);
        Console.WriteLine("Calendar years in 5 seconds: " + Demography.Years(0));
        if (Math.Abs(Demography.Years(0) - 35.0 / 365) > 0.000001)
            throw new Exception("Days");
        Console.WriteLine("Rates peaceful " + Demography.Rate(1350, 1350, false, false, false) + " war " + Demography.Rate(1350, 1350, true, false, false) + " occupied poor " + Demography.Rate(1350, 1350, true, true, true));
    }
}
