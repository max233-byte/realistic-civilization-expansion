using System;
using System.Collections.Generic;

public static class ConflictBalance
{
    private static readonly Random Rolls = new Random();
    public static double Strength(Nation nation)
    {
        double income = 0;
        foreach (int value in nation.incomeHistory)
            income += value;
        income = Math.Max(0, income / Math.Max(1, nation.incomeHistory.Count));
        double territory = Math.Sqrt(1.0 + Math.Max(0, nation.area));
        double finances = 1 + Math.Log(1 + income) * 0.22 + Math.Log(1 + Math.Max(0, nation.StoredBns)) * 0.09;
        double efficiency = 0.75 + Math.Max(0, nation.getCE01()) * 0.5;
        double manpower = Math.Pow(1 + Population.Total(nation) / 30000.0, 0.32);
        return Campaign.Readiness(nation) * territory * manpower * finances * efficiency / Math.Sqrt(1 + nation.wars.Count);
    }

    private static double Coalition(Nation nation, out int members)
    {
        double total = Strength(nation);
        members = 1;
        if (nation.alliance == null)
            return total;
        foreach (int id in nation.alliance.ids)
        {
            if (id == nation.id || id < 0 || id >= Events.allNations.Count)
                continue;
            Nation ally = Events.GetN(id);
            if (ally == null || ally.destroyed)
                continue;
            members++;
            total += Strength(ally);
        }

        return total;
    }

    public static bool AllowWar(Nation attacker, Nation defender, double roll)
    {
        if (roll >= 0.25 || defender.IsAtWar() || attacker.IsAlliedTo(defender))
            return false;
        int attackers, defenders;
        double power = Coalition(attacker, out attackers);
        double opposition = Coalition(defender, out defenders);
        if (power < opposition * 1.2)
            return false;
        int participants = attackers + defenders;
        if (participants >= 6 && roll >= 0.05)
            return false;
        if (participants >= 10 && roll >= 0.01)
            return false;
        return true;
    }

    public static void TryWar(Events events, Nation attacker, Nation defender, bool option1, bool option2)
    {
        if (AllowWar(attacker, defender, Rolls.NextDouble()))
            events.TryWar(attacker, defender, option1, option2);
    }
}
