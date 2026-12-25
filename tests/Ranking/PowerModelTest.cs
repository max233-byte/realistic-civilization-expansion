using System;
using System.Reflection;
class PowerModelTest
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new Exception(message);
    }
    static double Call(Type model, string name, params object[] args)
    {
        return (double)model.GetMethod(name).Invoke(null, args);
    }
    static void Main(string[] args)
    {
        Type model = typeof(PowerModel);
        Require(model != null, "No universal productivity and power model exists");
        double modernUrban = Call(model, "InitialProductivity", 2026, .85, .6, .7, 0);
        double modernRural = Call(model, "InitialProductivity", 2026, .35, .6, .7, 0);
        double historicalUrban = Call(model, "InitialProductivity", 908, .85, .6, .7, 0);
        double historicalRural = Call(model, "InitialProductivity", 908, .35, .6, .7, 0);
        Require(modernUrban > modernRural * 2.5, "Productivity must create substantial independent economic variation");
        Require(historicalUrban / historicalRural < modernUrban / modernRural, "Early era limits productivity divergence");
        double army = Call(model, "MilitaryPower", 100000, 0, 30, 100, 1200.0, 1.0, 1.0);
        double quadruple = Call(model, "MilitaryPower", 400000, 0, 30, 100, 1200.0, 1.0, 1.0);
        Require(quadruple > army && quadruple < army * 2.5, "Manpower contribution must diminish");
        double wealthy = Call(model, "MilitaryPower", 120000, 0, 45, 150, 3400.0, 1.0, 1.0);
        double populous = Call(model, "MilitaryPower", 400000, 0, 20, 60, 700.0, 1.0, 1.0);
        Require(wealthy > populous, "Better supported forces can outrank larger reserves");
        double modest = Call(model, "TerritoryPower", 5000, 2, .7);
        double vast = Call(model, "TerritoryPower", 500000, 2, .7);
        Require(vast > modest && vast < modest * 2, "Territory has bounded contribution");
        Require(Call(model, "MilitaryPower", 0, 0, 0, 0, 0.0, 1.0, 1.0) == 0, "Empty nation has no forces");
        double[] compressed = new double[100];
        for (int i = 0; i < compressed.Length; i++) compressed[i] = 150 - i * .5;
        double adaptive = Call(model, "AdaptiveThreshold", compressed, 75.0, 3);
        int great = 0;
        foreach (double score in compressed) if (score >= adaptive) great++;
        Require(great >= 3 && great <= 8, "Compressed maps must not turn almost every state into a great power");
        Require(Call(model,"SubjectContribution",100.0,1000.0)<=45,"Subject contribution must not exceed the ruler's own power");
        Console.WriteLine("PASS: productivity, era effect, diminishing returns, fiscal strength, bounded territory, adaptive tiers, subject cap.");
    }
}
