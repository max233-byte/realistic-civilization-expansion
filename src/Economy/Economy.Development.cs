using System;
using System.Collections.Generic;

public static partial class Economy
{
    static int eraYear = 2026;

    sealed class DevelopmentSeed
    {
        public Nation Nation;
        public long People;
        public long NearCityPeople;
        public double Raw;
    }

    // Set development only for a fresh scenario. Existing saves retain their stored economy.
    public static void SeedDevelopment(GameData data, Demography.Snapshot state)
    {
        eraYear = data != null && data.startingYear > 0 ? data.startingYear : 2026;
        if (data == null || data.currentGameTime > .01f || state != null ||
            grid == null || development == null || grid.GetMatrix() == null)
            return;

        var profiles = new Dictionary<int, DevelopmentSeed>();
        foreach (var tile in grid.GetMatrix())
        {
            if (tile == null || tile.owner == null || tile.owner.id <= 0)
                continue;
            int population = Population.Baseline(tile);
            if (population <= 0)
                continue;

            DevelopmentSeed profile;
            if (!profiles.TryGetValue(tile.owner.id, out profile))
            {
                profile = new DevelopmentSeed { Nation = tile.owner };
                profiles.Add(tile.owner.id, profile);
            }
            profile.People += population;
            if (tile.city != null || (tile.nearestCity != null && tile.nearestCity.owner == tile.owner && tile.distanceToNearestCity <= 2))
                profile.NearCityPeople += population;
        }

        double sum = 0;
        long total = 0;
        foreach (var profile in profiles.Values)
        {
            var nation = profile.Nation;
            double access = (double)profile.NearCityPeople / Math.Max(1, profile.People);
            double urban;
            if (!Geography.TryInitialUrbanShare(nation.id, out urban))
            {
                urban = PowerModel.EstimatedUrbanShare(access, nation.cities.Count, nation.area);
                access = .35 + .30 * (access - .5);
            }

            double landQuality = Math.Max(0, Math.Min(1, nation.LandValue() / Math.Max(1.0, 10.0 * nation.area)));
            profile.Raw = PowerModel.InitialProductivity(eraYear, urban, access, landQuality, nation.customBns);
            sum += profile.Raw * profile.People;
            total += profile.People;
        }

        // Keep the global starting productivity near the original game's economic scale.
        double mean = total > 0 ? sum / total : 1;
        if (mean <= 0) return;

        foreach (var tile in grid.GetMatrix())
        {
            if (tile == null || tile.owner == null || Population.Baseline(tile) <= 0)
                continue;
            DevelopmentSeed profile;
            if (!profiles.TryGetValue(tile.owner.id, out profile))
                continue;
            int index = Index(tile);
            if (index < 0) continue;

            double local = 1 + .15 * Proximity(tile);
            development[index] = (float)Clamp(profile.Raw / mean * local, MinDevelopment, PowerModel.DevelopmentCeiling(eraYear));
        }
    }

    public static void UpdateEra()
    {
        if (Events.Instance != null)
            eraYear = TimeFunctions.GetCurrentYear();
    }
}
