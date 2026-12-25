using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;

class TierBalanceTest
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
        var a = Make(1, 20);
        var b = Make(2, 11);
        var c = Make(3, 8);
        var d = Make(4, 5);
        Prestige.Calculate(new[] { a, b, c, d }, 100, 500, 0);
        if (Math.Abs(Prestige.TierThreshold(3) - 30) > 0.001)
            throw new Exception("Great power gate must be 50% of first");
        if (Math.Abs(Prestige.TierThreshold(2) - 18) > 0.001)
            throw new Exception("Major threshold must stay below great");
        if (Prestige.Get(a).Tier != 3 || Prestige.Get(b).Tier != 3 || Prestige.Get(c).Tier != 2 || Prestige.Get(d).Tier != 1)
            throw new Exception("Expected 2 great, 1 major, 1 minor");
        if (Prestige.Get(a).Score != 60 || Prestige.Get(b).Score != 33 || Prestige.Get(c).Score != 24 || Prestige.Get(d).Score != 15)
            throw new Exception("Power score changed");
        Console.WriteLine("PASS: 50/30/15 percent maximum-based gate, distinct levels and unchanged points.");
    }
}
