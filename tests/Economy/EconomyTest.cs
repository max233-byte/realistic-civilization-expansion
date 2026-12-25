using System;
using System.Reflection;
using System.Collections.Generic;

class EconomyTest
{
    static void Check(bool yes, string msg)
    {
        if (!yes)
            throw new Exception(msg);
    }

    static double Read(object r, string n)
    {
        return Convert.ToDouble(r.GetType().GetProperty(n).GetValue(r, null));
    }

    static void Main()
    {
        var t = typeof(Prestige).Assembly.GetType("Economy");
        Check(t != null, "GDP model not implemented");
        var model = t.GetMethod("Model");
        var tax = t.GetMethod("TaxFromGdp");
        var advance = t.GetMethod("AdvanceDevelopment");
        var recover = t.GetMethod("RecoverDamage");
        var rural = model.Invoke(null, new object[] { Terrain.Grassland, 1000, false, 0.0, 1.0, 0.0, false, false });
        var city = model.Invoke(null, new object[] { Terrain.Grassland, 1000, true, 1.0, 1.0, 0.0, false, false });
        var empty = model.Invoke(null, new object[] { Terrain.Grassland, 0, false, 0.0, 1.0, 0.0, false, false });
        var ruined = model.Invoke(null, new object[] { Terrain.Grassland, 1000, true, 1.0, 1.0, 0.5, true, true });
        Check(Read(empty, "Total") == 0, "zero population zero GDP");
        Check(Read(rural, "Agriculture") > Read(rural, "Industry"), "rural agriculture dominates");
        Check(Read(city, "Industry") + Read(city, "Services") > Read(city, "Agriculture"), "urban sector output");
        Check(Read(city, "PerCapita") > Read(rural, "PerCapita"), "city productivity higher");
        Check(Read(ruined, "Total") < Read(city, "Total") * .5, "damage and occupation reduce GDP");
        Check((double)advance.Invoke(null, new object[] { 1.0, 1.0, 1.0, false, false, false }) > 1.0, "peaceful development");
        Check((double)advance.Invoke(null, new object[] { 1.0, 1.0, 1.0, true, true, false }) < 1.0, "occupation recession");
        Check((double)recover.Invoke(null, new object[] { .5, 1.0, false, false }) < .5, "peace repairs damage");
        Check((int)tax.Invoke(null, new object[] { 0.0 }) == 0, "no output no tax");
        Check((int)tax.Invoke(null, new object[] { 1e9 }) > (int)tax.Invoke(null, new object[] { 1e8 }), "GDP drives tax monotonic");
        Console.WriteLine("GDP MODEL PASS: sector composition, GDPpc, damage, peace recovery, development, tax.");
    }
}
