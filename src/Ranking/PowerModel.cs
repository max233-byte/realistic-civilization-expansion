using System;

public static class PowerModel
{
    static double Clamp(double value, double min, double max)
    {
        if (double.IsNaN(value) || double.IsInfinity(value))
            return min;
        return Math.Max(min, Math.Min(max, value));
    }

    public static double EraProgress(int year)
    {
        return Clamp((year - 900.0) / 1126.0, 0, 1);
    }

    public static double DevelopmentCeiling(int year)
    {
        return 1.35 + 2.15 * EraProgress(year);
    }

    // Estimate urbanisation from the map only when the scenario has no measured share.
    public static double EstimatedUrbanShare(double access, int cities, int area)
    {
        double network = Math.Min(1, Math.Max(0, cities) / Math.Max(1, Math.Sqrt(Math.Max(1, area) / 20.0)));
        return Clamp(.30 + .16 * Clamp(access, 0, 1) + .04 * network, .25, .52);
    }

    public static double InitialProductivity(int year, double urban, double access, double landQuality, int startingInvestment)
    {
        urban = Clamp(urban, 0, 1);
        access = Clamp(access, 0, 1);
        landQuality = Clamp(landQuality, 0, 1);
        double investment = Math.Log(1 + Math.Max(0, startingInvestment));
        double modernPotential = .28 + 3.8 * Math.Pow(urban, 2.7) + .30 * access + .15 * landQuality + .08 * investment;
        double differentiation = .35 + .65 * EraProgress(year);
        return 1 + (modernPotential - 1) * differentiation;
    }

    public static double EconomyPower(int income, double output)
    {
        return 3.0 * Math.Max(0, income) + 24 * Math.Pow(Math.Max(0, output) / 1000000000.0, .52);
    }

    public static double MilitaryPower(int available, int mobilized, int income, int reserves, double outputPerPerson, double efficiency, double readiness)
    {
        int potential = Math.Max(0, available);
        double supportedPersonnel = potential * .65 + Math.Min(potential, Math.Max(0, mobilized)) * .35;
        double quality = Clamp(Math.Sqrt(Math.Max(0, outputPerPerson) / 1200.0), .45, 2.0);
        double finance = Clamp(.65 + .35 * Math.Sqrt(Math.Max(0, income) / 20.0) + .04 * Math.Log(1 + Math.Max(0, reserves) / 100.0), .5, 1.5);
        return 45 * Math.Sqrt(supportedPersonnel / 100000.0) * quality * finance *
               Clamp(efficiency, .5, 1.5) * Clamp(readiness, 0, 1);
    }

    public static double TerritoryPower(int landValue, int cityCount, double landQuality)
    {
        double land = Math.Max(0, landValue);
        double cities = Math.Max(0, cityCount);
        return 20 * Math.Pow(land / (land + 1500), .75) * (.55 + .45 * Clamp(landQuality, 0, 1)) +
               12 * cities / (cities + 4);
    }
    public static double SubjectContribution(double ownPower, double contribution)
    {
        return Math.Min(Math.Max(0, contribution), .45 * Math.Max(0, ownPower));
    }

    // Keep the relative score gate, but prevent compressed maps from giving every country the same rank.
    // Small scenarios retain the original relative thresholds.
    public static double AdaptiveThreshold(double[] descendingScores, double relativeGate, int tier)
    {
        if (descendingScores == null || descendingScores.Length < 20)
            return relativeGate;

        int count = descendingScores.Length;
        double share = tier == 3 ? .07 : tier == 2 ? .23 : .70;
        int limit = Math.Max(1, Math.Min(count, (int)Math.Ceiling(count * share)));
        double floor = descendingScores[limit - 1];
        double threshold = Math.Max(relativeGate, floor);
        if (tier == 3)
        {
            int minimum = Math.Min(count, Math.Max(2, Math.Min(3, (int)Math.Ceiling(count * .025))));
            threshold = Math.Min(threshold, descendingScores[minimum - 1]);
        }
        return threshold;
    }
}
