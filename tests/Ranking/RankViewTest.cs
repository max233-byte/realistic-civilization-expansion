using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;

class RankViewTest
{
    static Nation Make(int id, int economy)
    {
        var n = (Nation)FormatterServices.GetUninitializedObject(typeof(Nation));
        n.id = id;
        n.customBns = economy;
        n.wars = new List<War>();
        n.tiles = new HashSet<LandTile>();
        n.cities = new List<City>();
        n.staticBonuses = new List<BonusHit>();
        n.temporaryBonuses = new List<BonusHit>();
        n.incomeHistory = new List<int>();
        return n;
    }

    static void Main()
    {
        var a = Make(1, 200);
        var b = Make(2, 10);
        var c = Make(3, 10);
        var d = Make(4, 100);
        d.destroyed = true;
        var ordered = Prestige.Calculate(new[] { c, d, b, a }, 100, 500, 0);
        var filter = typeof(Prestige).GetMethod("FilterRanked", BindingFlags.Public | BindingFlags.Static);
        var threshold = typeof(Prestige).GetMethod("TierThreshold", BindingFlags.Public | BindingFlags.Static);
        if (filter == null || threshold == null)
            throw new Exception("View-only leaderboard APIs not implemented");
        var all = (List<Nation>)filter.Invoke(null, new object[] { ordered, -1 });
        var great = (List<Nation>)filter.Invoke(null, new object[] { ordered, 3 });
        if (all.Count != 3 || all[0] != a || all[1] != b || all[2] != c)
            throw new Exception("all filtering changed ranks");
        if (great.Count != 1 || great[0] != a || Prestige.Get(a).Position != 1)
            throw new Exception("tier filter / global position mismatch");
        if ((double)threshold.Invoke(null, new object[] { 3 }) <= 0 || (double)threshold.Invoke(null, new object[] { 0 }) != 0)
            throw new Exception("threshold invalid");
        if (((List<Nation>)filter.Invoke(null, new object[] { new List<Nation>(), 3 })).Count != 0)
            throw new Exception("empty view");
        Console.WriteLine("PASS: view filtering preserves rank, exact tier and thresholds, empty list.");
    }
}
