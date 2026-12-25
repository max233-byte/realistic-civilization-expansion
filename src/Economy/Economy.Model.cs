using System;

public static partial class Economy
{
    private const double MinDevelopment = .35;
    private const double MaxDevelopment = 3.5;
    private const double MaxWarDamage = .8;
    private const double TaxReferenceGdp = 30000000.0;
    private const int MaxCycleTax = 100000;

    static double Clamp(double value, double minimum, double maximum)
    {
        return double.IsNaN(value) || double.IsInfinity(value) ? minimum : Math.Max(minimum, Math.Min(maximum, value));
    }

    public static double AdvanceDevelopment(double level, double years, double urban, bool war, bool occupied, bool poor)
    {
        level = Clamp(level, MinDevelopment, MaxDevelopment);
        years = Clamp(years, 0, 100);
        urban = Clamp(urban, 0, 1);
        double growth = .012 + .018 * urban - (poor ? .006 : 0) - (war ? .024 : 0) - (occupied ? .025 : 0);
        double eraCeiling = Math.Max(PowerModel.DevelopmentCeiling(eraYear), level);
        return Clamp(level * Math.Exp(growth * years * (.60 + .40 * PowerModel.EraProgress(eraYear))), MinDevelopment, eraCeiling);
    }

    public static double RecoverDamage(double harm, double years, bool war, bool occupied)
    {
        return Clamp(harm, 0, MaxWarDamage) * Math.Exp(-(!war && !occupied ? .20 : occupied ? .015 : .035) * Clamp(years, 0, 100));
    }

    public static Report Model(Terrain terrain, int people, bool city, double proximity, double capital, double harm, bool war, bool occupied)
    {
        var output = new Report();
        if (people <= 0)
            return output;
        double agriculturalYield = 0, resourceYield = 0;
        switch (terrain)
        {
            case Terrain.Grassland:
                agriculturalYield = 620;
                resourceYield = 40;
                break;
            case Terrain.Land:
                agriculturalYield = 510;
                resourceYield = 55;
                break;
            case Terrain.Forest:
                agriculturalYield = 300;
                resourceYield = 105;
                break;
            case Terrain.Hill:
                agriculturalYield = 210;
                resourceYield = 160;
                break;
            case Terrain.Desert:
                agriculturalYield = 75;
                resourceYield = 80;
                break;
            case Terrain.Tundra:
                agriculturalYield = 60;
                resourceYield = 65;
                break;
            default:
                return output;
        }

        proximity = city ? 1 : Clamp(proximity, 0, 1);
        capital = Clamp(capital, MinDevelopment, MaxDevelopment);
        harm = Clamp(harm, 0, MaxWarDamage);
        double outputMultiplier = capital * (1 - harm) * (war ? .86 : 1) * (occupied ? .76 : 1);
        output.People = people;
        output.WeightedDevelopment = capital * people;
        output.WeightedDamage = harm * people;
        output.Agriculture = people * agriculturalYield * (city ? .20 : 1) * outputMultiplier;
        output.Industry = people * (city ? 1050 + resourceYield : 90 + resourceYield + 260 * proximity) * outputMultiplier;
        output.Services = people * (city ? 1550 : 100 + 350 * proximity) * outputMultiplier;
        return output;
    }

    static double Proximity(LandTile tile)
    {
        if (tile.city != null)
            return 1;
        if (tile.nearestCity == null || tile.nearestCity.owner != tile.owner || tile.distanceToNearestCity < 0)
            return 0;
        return Math.Max(0, 1 - tile.distanceToNearestCity / 12.0);
    }

    public static int TaxFromGdp(double gdp)
    {
        if (gdp <= 0 || double.IsNaN(gdp))
            return 0;
        return (int)Math.Min(MaxCycleTax, Math.Ceiling(5.0 * Math.Pow(gdp / TaxReferenceGdp, .34)));
    }
}
