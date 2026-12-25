using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;

public static class Campaign
{
    private sealed class Supply
    {
        public readonly Dictionary<LandTile, int> Distance = new Dictionary<LandTile, int>();
        public bool Dirty = true;
        public int LastRefresh = -1;
    }

    private static readonly ConditionalWeakTable<Nation, Supply> Routes = new ConditionalWeakTable<Nation, Supply>();
    private static int supplyTick = -1;
    public static void UpdateClock(float gameTime)
    {
        supplyTick = (int)(gameTime * 4);
        FrontEffects.Tick(gameTime);
        Demography.Tick(gameTime);
        Economy.UpdateEra();
        Prestige.Tick(gameTime);
    }

    public static int Capacity(Nation n)
    {
        return (int)Math.Min(int.MaxValue, Population.Total(n) / 25);
    }

    public static int Available(Nation n)
    {
        return Math.Max(0, Capacity(n) - Math.Max(0, MilitaryState.For(n).losses));
    }

    public static int Mobilized(Nation n)
    {
        if (!n.IsAtWar())
            return 0;
        return (int)((long)Available(n) * Math.Max(40, Math.Min(100, MilitaryState.For(n).mobilization)) / 100);
    }

    public static double Readiness(Nation n)
    {
        if (!n.IsAtWar())
            return 0.35 + 0.65 * Available(n) / Math.Max(1, Capacity(n));
        return 0.35 + 0.65 * Mobilized(n) / Math.Max(1, Capacity(n));
    }

    public static void Invalidate(Nation n)
    {
        Supply map;
        if (n != null && Routes.TryGetValue(n, out map))
            map.Dirty = true;
    }

    private static void Visit(LandTile next, Nation n, Supply map, Queue<LandTile> queue, int distance)
    {
        if (next == null || next.owner != n || map.Distance.ContainsKey(next))
            return;
        map.Distance.Add(next, distance);
        queue.Enqueue(next);
    }

    private static void Rebuild(Nation n, Supply map)
    {
        map.Distance.Clear();
        var queue = new Queue<LandTile>();
        foreach (City city in n.cities)
            if (city != null)
                Visit(city.tile, n, map, queue, 0);
        while (queue.Count > 0)
        {
            LandTile tile = queue.Dequeue();
            int distance = map.Distance[tile] + 1;
            Visit(tile.pleft, n, map, queue, distance);
            Visit(tile.pright, n, map, queue, distance);
            Visit(tile.pup, n, map, queue, distance);
            Visit(tile.pdown, n, map, queue, distance);
        }

        map.Dirty = false;
        map.LastRefresh = supplyTick;
    }

    public static int Distance(Nation n, LandTile tile)
    {
        if (tile == null || tile.owner != n)
            return -1;
        Supply map = Routes.GetOrCreateValue(n);
        if (map.Dirty && (supplyTick < 0 || map.LastRefresh != supplyTick))
            Rebuild(n, map);
        int distance;
        if (map.Distance.TryGetValue(tile, out distance))
            return distance;
        if (!map.Dirty)
            return -1;
        int best = int.MaxValue;
        foreach (LandTile adjacent in tile.GetNeighbours())
            if (adjacent != null && adjacent.owner == n && map.Distance.TryGetValue(adjacent, out distance))
                best = Math.Min(best, distance + 1);
        return best == int.MaxValue ? -1 : best;
    }

    public static void Transfer(LandTile tile, Nation next)
    {
        Nation old = tile.owner;
        Invalidate(old);
        Invalidate(next);
        if (old == null || next == null || !tile.isLand)
            return;
        foreach (War war in next.wars)
        {
            bool attack = war.attackersLeft.Contains(next.id) && war.defendersLeft.Contains(old.id);
            bool defense = war.defendersLeft.Contains(next.id) && war.attackersLeft.Contains(old.id);
            if (!attack && !defense)
                continue;
            MilitaryState.For(war).stalemate = -1;
            MilitaryState.For(war).gains += attack ? 1 : -1;
        }
    }

    public static void Attempt(LandTile from, LandTile target, Nation attacker)
    {
        Nation defender = target.owner;
        if (defender != null && attacker.IsWarEnemyOf(defender))
        {
            int distance = Distance(attacker, from);
            if (distance < 0)
            {
                if (Delays.Next(4) != 0)
                    return;
            }
            else if (distance > 12)
            {
                MilitaryState.For(attacker).pendingSupply = Math.Max(MilitaryState.For(attacker).pendingSupply, Math.Min(4, distance / 12));
            }

            if (Mobilized(attacker) == 0 && Delays.Next(4) != 0)
                return;
            FrontEffects.Hit(from, target);
        }

        target.AttemptToTakeTile(attacker);
    }

    private static readonly Random Delays = new Random();
    public static int Damage(Nation attacker, Nation defender, LandTile target, int health)
    {
        int distance = int.MaxValue;
        LandTile origin = null;
        foreach (LandTile source in target.GetNeighbours())
        {
            if (source == null || source.owner != attacker)
                continue;
            int path = Distance(attacker, source);
            if (origin == null || (path >= 0 && path < distance))
                origin = source;
            if (path >= 0)
                distance = Math.Min(distance, path);
        }

        double ratio = ConflictBalance.Strength(attacker) / ConflictBalance.Strength(defender);
        if (distance == int.MaxValue)
            ratio *= 0.4;
        else if (distance > 12)
            ratio *= Math.Max(0.55, 12.0 / distance);
        int damage = ratio >= 4 ? 4 : ratio >= 2 ? 3 : ratio >= 1.35 ? 2 : 1;
        int casualties = 1 + Population.Residents(target) / 2000;
        int attackingLosses = Math.Min(Available(attacker), casualties);
        int defendingLosses = Math.Min(Available(defender), casualties * damage);
        MilitaryState.For(attacker).losses += attackingLosses;
        MilitaryState.For(defender).losses += defendingLosses;
        Demography.Casualties(origin, attackingLosses, false);
        Demography.Casualties(target, defendingLosses, true);
        Economy.MarkDamage(target);
        if (health <= 0 && ratio < 1.35 && Delays.NextDouble() >= Math.Max(0.08, ratio / 1.35))
            return 0;
        return damage;
    }

    public static int NetIncome(Nation n)
    {
        int people = Population.Revenue(n);
        if (!n.IsAtWar())
            return people;
        int payroll = (int)Math.Ceiling(people * Math.Max(40, MilitaryState.For(n).mobilization) / 400.0);
        return people - payroll - MilitaryState.For(n).supplyCost;
    }

    public static int Settle(int baseIncome, Nation n)
    {
        baseIncome = Economy.StripDomestic(baseIncome, n, false);
        Population.Recount(n);
        if (n.IsAtWar())
        {
            MilitaryState.For(n).mobilization = Math.Min(100, Math.Max(40, MilitaryState.For(n).mobilization) + 20);
            MilitaryState.For(n).supplyCost = MilitaryState.For(n).pendingSupply;
        }
        else
        {
            MilitaryState.For(n).mobilization = 0;
            MilitaryState.For(n).supplyCost = 0;
            MilitaryState.For(n).losses = Math.Max(0, MilitaryState.For(n).losses - Math.Max(1, Capacity(n) / 10));
        }

        int net = NetIncome(n);
        MilitaryState.For(n).pendingSupply = 0;
        return baseIncome + net;
    }

    private static bool Exhausted(List<int> side)
    {
        foreach (int id in side)
        {
            Nation n = Events.GetN(id);
            if (n.aiDisabled)
                return false;
            if (n.StoredBns > 30 && Available(n) > Capacity(n) / 4)
                return false;
        }

        return true;
    }

    public static bool CanEndBankruptcy(bool broke, War war)
    {
        return broke && war.targetLength < 10000;
    }

    public static bool ShouldEnd(float elapsed, War war)
    {
        if (war.targetLength >= 10000)
            return elapsed > war.targetLength;
        if (elapsed > Math.Max(30, war.targetLength))
            return true;
        if (war.attackersLeft.Count == 0 || war.defendersLeft.Count == 0)
            return true;
        int tick = (int)(elapsed / 5);
        if (tick <= MilitaryState.For(war).lastTick)
            return false;
        MilitaryState.For(war).lastTick = tick;
        MilitaryState.For(war).stalemate = Math.Max(0, MilitaryState.For(war).stalemate + 1);
        int goal = Math.Max(1, (int)Math.Ceiling(war.dIntiArea * 0.10));
        bool exhausted = Exhausted(war.attackersLeft) && Exhausted(war.defendersLeft);
        if (tick >= 2 && MilitaryState.For(war).gains >= goal)
            return true;
        if (tick >= 2 && (MilitaryState.For(war).stalemate >= 3 || exhausted))
            return true;
        MilitaryState.For(war).peace = MilitaryState.For(war).stalemate >= 2 || exhausted ? 1 : 0;
        return false;
    }

    public static string Status(Nation n, LandTile tile)
    {
        string label = ModLoc.T("兵员 ") + Available(n).ToString("N0", ModLoc.Culture) + "/" + Capacity(n).ToString("N0", ModLoc.Culture);
        if (!n.IsAtWar())
            return label + (MilitaryState.For(n).losses > 0 ? ModLoc.T("  补员中") : ModLoc.T("  和平"));
        int distance = tile == null ? 0 : Distance(n, tile);
        label += ModLoc.T("  已动员 ") + Mobilized(n).ToString("N0", ModLoc.Culture);
        if (Available(n) <= Capacity(n) / 4)
            label += ModLoc.T("  兵员不足");
        if (distance < 0)
            label += ModLoc.T("  补给中断");
        else if (distance > 12)
            label += ModLoc.T("  补给线过长");
        else if (tile != null)
            label += ModLoc.T("  补给距离 ") + distance;
        if (MilitaryState.For(n).supplyCost > 0)
            label += ModLoc.T("  补给费 ") + MilitaryState.For(n).supplyCost;
        foreach (War war in n.wars)
            if (MilitaryState.For(war).peace != 0)
                return label + ModLoc.T("  正在求和");
        return label;
    }
}

