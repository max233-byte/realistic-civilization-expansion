using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Newtonsoft.Json;

public static class MilitaryState
{
    public sealed class Army
    {
        public int losses, mobilization, supplyCost, pendingSupply;
        public int rank;
        public double belowDays;
    }

    public sealed class Negotiations
    {
        public int lastTick, stalemate, gains, peace;
    }

    private static readonly ConditionalWeakTable<NationBase, Army> Armies = new ConditionalWeakTable<NationBase, Army>();
    private static readonly ConditionalWeakTable<War, Negotiations> Talks = new ConditionalWeakTable<War, Negotiations>();
    public static Army For(NationBase nation)
    {
        return Armies.GetOrCreateValue(nation);
    }

    public static Negotiations For(War war)
    {
        return Talks.GetOrCreateValue(war);
    }

    public static void CopyArmy(NationBase target, NationBase source)
    {
        Army original;
        if (!Armies.TryGetValue(source, out original))
            return;
        Army copy = For(target);
        copy.rank = original.rank;
        copy.belowDays = original.belowDays;
        copy.losses = original.losses;
        copy.mobilization = original.mobilization;
        copy.supplyCost = original.supplyCost;
        copy.pendingSupply = original.pendingSupply;
    }

    public static void CopyWar(War target, War source)
    {
        Negotiations original;
        if (!Talks.TryGetValue(source, out original))
            return;
        Negotiations copy = For(target);
        copy.lastTick = original.lastTick;
        copy.stalemate = original.stalemate;
        copy.gains = original.gains;
        copy.peace = original.peace;
    }

    private sealed class Snapshot
    {
        public Demography.Snapshot population;
        public Dictionary<int, Army> armies = new Dictionary<int, Army>();
        public List<Negotiations> wars = new List<Negotiations>();
    }

    private const string Key = ",\"conflictBalance\":";
    public static string Write(string original, GameData data)
    {
        if (data == null || data.nations == null || data.wars == null || !original.EndsWith("}"))
            return original;
        var state = new Snapshot
        {
            population = Demography.Get(data)
        };
        foreach (NationBase n in data.nations)
        {
            Army army;
            if (n != null && Armies.TryGetValue(n, out army))
                state.armies[n.id] = army;
        }

        foreach (War war in data.wars)
            state.wars.Add(war == null ? null : For(war));
        return original.Substring(0, original.Length - 1) + Key + JsonConvert.SerializeObject(state) + "}";
    }

    public static GameData Read(GameData data, string json)
    {
        if (data == null || data.nations == null || data.wars == null)
            return data;
        int start = json.LastIndexOf(Key, StringComparison.Ordinal);
        if (start < 0)
            return data;
        try
        {
            start += Key.Length;
            var state = JsonConvert.DeserializeObject<Snapshot>(json.Substring(start, json.LastIndexOf('}') - start));
            if (state == null || state.armies == null || state.wars == null)
                return data;
            Demography.Attach(data, state.population);
            foreach (NationBase n in data.nations)
            {
                Army a;
                if (n == null || !state.armies.TryGetValue(n.id, out a) || a == null)
                    continue;
                a.rank = Math.Max(0, Math.Min(3, a.rank));
                a.belowDays = Math.Max(0, Math.Min(180, a.belowDays));
                a.losses = Math.Max(0, a.losses);
                a.mobilization = Math.Max(0, Math.Min(100, a.mobilization));
                a.supplyCost = Math.Max(0, Math.Min(4, a.supplyCost));
                a.pendingSupply = Math.Max(0, Math.Min(4, a.pendingSupply));
                Armies.Add(n, a);
            }

            if (data.wars.Count == state.wars.Count)
                for (int i = 0; i < data.wars.Count; i++)
                    if (data.wars[i] != null && state.wars[i] != null)
                        Talks.Add(data.wars[i], state.wars[i]);
        }
        catch (JsonException)
        {
        // A damaged optional section must not prevent loading the original world.
        }

        return data;
    }
}
