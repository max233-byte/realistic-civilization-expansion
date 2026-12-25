using System;
using System.Collections.Generic;
using System.Runtime.Serialization;
using System.Reflection;

class RankTest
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
        var b = Make(2, 50);
        var c = Make(3, 50);
        var d = Make(4, 200);
        d.destroyed = true;
        var all = new List<Nation>
        {
            c,
            d,
            b,
            a
        };
        var result = Prestige.Calculate(all, 100, 500, 0);
        if (result.Count != 3 || result[0] != a || result[1] != b || result[2] != c)
            throw new Exception("Order");
        if (Prestige.Get(a).Tier != 3)
            throw new Exception("Great power");
        b.liegeId = 1;
        Prestige.Calculate(all, 100, 500, 0);
        if (Prestige.Get(a).Subjects != 75 || Prestige.Get(b).Tier > 2)
            throw new Exception("Subject");
        a.customBns = 1;
        b.liegeId = 0;
        Prestige.Calculate(all, 100, 500, 179);
        if (Prestige.Get(a).Tier != 3)
            throw new Exception("Delay");
        Prestige.Calculate(all, 100, 500, 1);
        if (Prestige.Get(a).Tier != 0)
            throw new Exception("Loss");
        Console.WriteLine("Stable sort, live nations, subject contribution, 180-day grace passed");
        foreach (var n in all)
            if (!n.destroyed)
                Console.WriteLine(n.id + " " + Prestige.Get(n).Score + " " + Prestige.Get(n).Tier);
        foreach (var m in typeof(Prestige).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static))
            System.Runtime.CompilerServices.RuntimeHelpers.PrepareMethod(m.MethodHandle);
    }
}
