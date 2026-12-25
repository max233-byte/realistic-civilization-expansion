using System;
using System.Reflection;

class GeoModelTest
{
    static void Need(bool yes, string s)
    {
        if (!yes)
            throw new Exception(s);
    }

    static void Main()
    {
        var t = typeof(Prestige).Assembly.GetType("Geography");
        Need(t != null, "geography model missing");
        var weights = t.GetMethod("Weight");
        var allocate = t.GetMethod("Apportion");
        double near = (double)weights.Invoke(null, new object[] { 1200, false, 1 });
        double remote = (double)weights.Invoke(null, new object[] { 1200, false, 35 });
        double city = (double)weights.Invoke(null, new object[] { 26200, true, 0 });
        Need(city > near * 10 && remote < near * .12, "remote geography and settlement");
        var p = (int[])allocate.Invoke(null, new object[] { new double[] { 1, 4, 20 }, 1470295711L });
        long sum = 0;
        foreach (var v in p)
            sum += v;
        Need(sum == 1470295711L && p[2] > p[1] && p[1] > p[0], "exact population conservation");
        var data = typeof(Prestige).Assembly.GetType("GeoData");
        Need(data != null, "real data missing");
        var model = data.GetMethod("Find").Invoke(null, new object[] { 750, 400, 168 });
        Need(model != null, "classic scenario configured");
        Need(data.GetMethod("Find").Invoke(null, new object[] { 17, 29, 4 }) == null, "unknown scenario not hardcoded");
        Console.WriteLine("PASS geography weights, proportional headcounts, modern mapping and generic fallback");
    }
}
