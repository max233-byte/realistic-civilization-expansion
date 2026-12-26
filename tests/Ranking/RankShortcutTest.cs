using System;
using System.Reflection;

class RankShortcutTest
{
    static void Main()
    {
        var type = typeof(WorldRankPanel).Assembly.GetType("WorldRankShortcut");
        if (type == null) throw new Exception("Dedicated ranking entry is missing");
        var show = type.GetMethod("ShouldShow", BindingFlags.Public | BindingFlags.Static);
        if (show == null) throw new Exception("Ranking button visibility rules missing");
        for (int i = 0; i < 32; i++)
        {
            bool session = (i & 1) != 0, editor = (i & 2) != 0, menu = (i & 4) != 0, world = (i & 8) != 0, stats = (i & 16) != 0;
            bool expected = session && !editor && !menu && world && stats;
            bool actual = (bool)show.Invoke(null, new object[] { session, editor, menu, world, stats });
            if (actual != expected) throw new Exception("Ranking entry visibility invalid for state " + i);
        }
        if (typeof(WorldRankPanel).GetMethod("Open", new[] { typeof(StatsManager) }) == null)
            throw new Exception("Independent ranking panel opening API missing");
        var place = type.GetMethod("AbovePause", BindingFlags.Public | BindingFlags.Static);
        if (place == null) throw new Exception("Pause toolbar alignment missing");
        var point = (UnityEngine.Vector2)place.Invoke(null, new object[] { 70f, -470f, 100f, -540f });
        if (Math.Abs(point.x + 30f) > .01f || Math.Abs(point.y - 78f) > .01f)
            throw new Exception("Dedicated button must center above the pause control with an 8-unit gap");
        Console.WriteLine("PASS: dedicated ranking button visibility, independent panel entry, toolbar alignment.");
    }
}
