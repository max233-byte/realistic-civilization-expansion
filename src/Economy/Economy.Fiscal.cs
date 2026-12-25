using System;

public static partial class Economy
{
    public static int Tax(Nation n)
    {
        return TaxFromGdp(Get(n).Total);
    }

    public static bool IsDomestic(BonusHit b)
    {
        return b.bonus is Bonus_Land || b.bonus is Bonus_Cores;
    }

    public static int StripDomestic(int value, Nation n, bool positiveOnly)
    {
        if (n != null && n.staticBonuses != null)
            foreach (var b in n.staticBonuses)
                if (IsDomestic(b) && (!positiveOnly || b.points > 0))
                    value -= b.points;
        return value;
    }

    public static int LandTax(Nation n, out int level)
    {
        level = 0;
        return Tax(n);
    }

    public static int NetCosts(Nation n)
    {
        return Campaign.NetIncome(n) - Tax(n);
    }

    public static void TaxTooltip(TooltipTrigger tip, BonusHit hit)
    {
        if (tip == null || !(hit.bonus is Bonus_Land))
            return;
        tip.content_key = "";
        tip.content = ModLoc.T("GDP 税收 / GDP Tax\n各国年度经济产值折算为每轮财政金币；农业、工业和服务业共同影响税收。");
    }
}
