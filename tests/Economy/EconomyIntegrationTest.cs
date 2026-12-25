using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;

class EconomyIntegrationTest
{
    static Nation Make(int id)
    {
        var n = (Nation)FormatterServices.GetUninitializedObject(typeof(Nation));
        n.id = id;
        n.storedBns = 100;
        n.tiles = new HashSet<LandTile>();
        n.cities = new List<City>();
        n.wars = new List<War>();
        n.incomeHistory = new List<int>();
        n.staticBonuses = new List<BonusHit>();
        n.temporaryBonuses = new List<BonusHit>();
        n.neighbours = new List<Nation>();
        return n;
    }

    static void Need(bool yes, string msg)
    {
        if (!yes)
            throw new Exception(msg);
    }

    static void Main()
    {
        Map.grid = (SimpleGrid<LandTile>)FormatterServices.GetUninitializedObject(typeof(SimpleGrid<LandTile>));
        typeof(SimpleGrid<LandTile>).GetField("width").SetValue(Map.grid, 40);
        typeof(SimpleGrid<LandTile>).GetField("height").SetValue(Map.grid, 20);
        var a = Make(1);
        var b = Make(2);
        var data = new GameData
        {
            width = 40,
            height = 20,
            nations = new List<NationBase>
            {
                a,
                b
            },
            wars = new List<War>()
        };
        var owner = typeof(LandTile).GetField("_owner", BindingFlags.NonPublic | BindingFlags.Instance);
        var tile = new LandTile(0, 0);
        typeof(LandTile).GetProperty("type").SetValue(tile, Terrain.Grassland);
        typeof(LandTile).GetField("<isLand>k__BackingField", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(tile, true);
        owner.SetValue(tile, a);
        a.tiles.Add(tile);
        Demography.Load(data);
        Demography.Tick(0);
        Settings.timeScale = TimeScale.Months;
        Population.Recount(a);
        var initial = Economy.Get(a);
        Demography.Tick(6);
        Population.Recount(a);
        var peace = Economy.Get(a);
        Need(peace.Total > initial.Total && peace.Development > initial.Development, "peace growth");
        Economy.MarkDamage(tile);
        var wounded = Economy.Get(a);
        Need(wounded.Total < peace.Total && wounded.Damage > 0, "local destruction");
        Population.Transfer(tile, b);
        owner.SetValue(tile, b);
        a.tiles.Remove(tile);
        b.tiles.Add(tile);
        Need(Economy.Get(a).Total == 0 && Math.Abs(Economy.Get(b).Total - wounded.Total) < .1, "capital follows captured tile");
        Demography.Capture(data);
        var json = MilitaryState.Write("{\"width\":40,\"height\":20}", data);
        var copy = new GameData
        {
            width = 40,
            height = 20,
            nations = new List<NationBase>(),
            wars = new List<War>()
        };
        MilitaryState.Read(copy, json);
        Demography.Load(copy);
        var restored = Economy.Get(b);
        Need(Math.Abs(restored.Total - wounded.Total) < .5 && Math.Abs(restored.Damage - wounded.Damage) < .0001, "GDP save-load");
        var old = new GameData
        {
            width = 40,
            height = 20,
            nations = new List<NationBase>(),
            wars = new List<War>()
        };
        Demography.Load(old);
        Need(Economy.Get(b).Damage == 0, "old save fallback");
        int level;
        int tx = ((Bonus_Land)FormatterServices.GetUninitializedObject(typeof(Bonus_Land))).Points(b, out level);
        Need(tx == Economy.Tax(b) && tx > 0 && level == 0, "native GDP tax");
        Need(!((Bonus_Cores)FormatterServices.GetUninitializedObject(typeof(Bonus_Cores))).RequirementMent(b), "obsolete core bonus removed");
        b.staticBonuses.Add(new BonusHit { bonus = ((Bonus_Land)FormatterServices.GetUninitializedObject(typeof(Bonus_Land))), points = 10 });
        b.staticBonuses.Add(new BonusHit { bonus = ((Bonus_Cores)FormatterServices.GetUninitializedObject(typeof(Bonus_Cores))), points = 8 });
        b.staticBonuses.Add(new BonusHit { points = 4 });
        b.customBns = 20;
        int fiscal = Campaign.Settle(42, b);
        Need(fiscal == 24 + Economy.Tax(b), "GDP tax only once");
        int gross, net;
        NationCard.Income(b, out gross, out net);
        Need(gross == 24 + Economy.Tax(b) && net == gross, "card income aligned");
        var enc = Economy.Encode(new[] { 1.25f, 0f }, new[] { .2f, 0f });
        float[] dv = new float[2], dm = new float[2];
        Need(Economy.Decode(enc, dv, dm) && Math.Abs(dv[0] - 1.25f) < .001 && Math.Abs(dm[0] - .2f) < .001, "codec");
        Need(!Economy.Decode("bad", dv, dm), "invalid snapshot safe");
        Console.WriteLine("PASS fiscal, territorial GDP transfer, war damage, growth, save/load, old-save compatibility, tax " + tx);
    }
}
