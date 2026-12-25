using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using TMPro;

public static class ModLoc
{
    static readonly string[] Cultures =
    {
        "en-US",
        "de-DE",
        "fr-FR",
        "it-IT",
        "pt-BR",
        "es-ES",
        "es-MX",
        "fi-FI",
        "tr-TR",
        "pl-PL",
        "ru-RU",
        "zh-CN",
        "uk-UA",
        "ja-JP",
        "ko-KR"
    };
    // The native game enum is the single source of language selection.
    public static int Language
    {
        get
        {
            int value = (int)LocalizationSystem.GetCurrentLanguage();
            return value >= 0 && value < Cultures.Length ? value : 0;
        }
    }

    public static CultureInfo Culture
    {
        get
        {
            try
            {
                return CultureInfo.GetCultureInfo(Cultures[Language]);
            }
            catch (CultureNotFoundException)
            {
                return CultureInfo.InvariantCulture;
            }
        }
    }

    static readonly int[] Columns =
    {
        0,
        1,
        2,
        3,
        4,
        5,
        5,
        6,
        7,
        8,
        9,
        -1,
        10,
        11,
        12
    };
    static readonly char[] Trim =
    {
        ' ',
        '\t',
        '\r',
        '\n',
        '·',
        '/'
    };
    public static string For(int language, string source)
    {
        if (source == null || source.Length == 0)
            return "";
        if (language < 0 || language >= Columns.Length)
            language = 0;
        int column = Columns[language];
        if (column < 0)
            return source;
        string direct = source.Trim(Trim);
        string[] row;
        if (!ModTranslationData.Rows.TryGetValue(direct, out row))
            return source;
        int start = source.IndexOf(direct, StringComparison.Ordinal);
        if (start < 0)
            return row[column];
        return source.Substring(0, start) + row[column] + source.Substring(start + direct.Length);
    }

    public static string T(string source)
    {
        return For(Language, source);
    }

    static bool subscribed;
    public static string RankMenu()
    {
        if (!subscribed)
        {
            LocalizationSystem.languageChanged += RefreshRankMenu;
            subscribed = true;
        }

        return T("综合国力");
    }

    static void RefreshRankMenu()
    {
        try
        {
            var manager = StatsManager.Instance;
            if (manager == null)
                return;
            var menu = (TMP_Dropdown)typeof(StatsManager).GetField("dropdown", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(manager);
            if (menu != null && menu.options.Count > Prestige.Graph)
            {
                menu.options[Prestige.Graph].text = T("综合国力");
                menu.RefreshShownValue();
            }
        }
        catch (Exception e)
        {
            UnityEngine.Debug.LogWarning("Conflict Balance language refresh: " + e.Message);
        }
    }

    public static string RankLine(int rank, int count, bool world)
    {
        return T(world ? "世界排名" : "本榜第") + " " + rank.ToString("N0", Culture) + " / " + count.ToString("N0", Culture);
    }

    public static string Compact(double value)
    {
        int l = Language;
        CultureInfo c = Culture;
        if (l == 11 || l == 13 || l == 14)
        {
            if (value >= 1e12)
                return (value / 1e12).ToString("0.00", c) + (l == 11 ? " 万亿" : l == 13 ? " 兆" : " 조");
            if (value >= 1e8)
                return (value / 1e8).ToString("0.00", c) + (l == 11 ? " 亿" : l == 13 ? " 億" : " 억");
            if (value >= 1e4)
                return (value / 1e4).ToString("0.0", c) + (l == 14 ? " 만" : " 万");
        }
        else
        {
            // Short forms aligned with each language's number scale.
            string[] u = l == 1 ? new[]
            {
                " Tsd.",
                " Mio.",
                " Mrd.",
                " Bio."
            }

            : l == 2 ? new[]
            {
                " k",
                " M",
                " Md",
                " T"
            }

            : l == 4 ? new[]
            {
                " mil",
                " mi",
                " bi",
                " tri"
            }

            : l == 5 || l == 6 ? new[]
            {
                " mil",
                " M",
                " mil M",
                " B"
            }

            : l == 7 ? new[]
            {
                " t.",
                " milj.",
                " mrd.",
                " bil."
            }

            : l == 8 ? new[]
            {
                " bin",
                " mn",
                " mlr",
                " tr"
            }

            : l == 9 ? new[]
            {
                " tys.",
                " mln",
                " mld",
                " bln"
            }

            : l == 10 ? new[]
            {
                " тыс.",
                " млн",
                " млрд",
                " трлн"
            }

            : l == 12 ? new[]
            {
                " тис.",
                " млн",
                " млрд",
                " трлн"
            }

            : new[]
            {
                " K",
                " M",
                " B",
                " T"
            };
            if (value >= 1e12)
                return (value / 1e12).ToString("0.00", c) + u[3];
            if (value >= 1e9)
                return (value / 1e9).ToString("0.00", c) + u[2];
            if (value >= 1e6)
                return (value / 1e6).ToString("0.00", c) + u[1];
            if (value >= 1e3)
                return (value / 1e3).ToString("0.0", c) + u[0];
        }

        return value.ToString("N0", c);
    }

    public static string[] FontNames()
    {
        switch (Language)
        {
            case 11:
                return new[]
                {
                    "Microsoft YaHei",
                    "SimHei",
                    "Arial"
                };
            case 13:
                return new[]
                {
                    "Yu Gothic",
                    "Meiryo",
                    "MS Gothic",
                    "Arial"
                };
            case 14:
                return new[]
                {
                    "Malgun Gothic",
                    "Gulim",
                    "Arial"
                };
            default:
                return new[]
                {
                    "Arial",
                    "Segoe UI",
                    "DejaVu Sans"
                };
        }
    }

    public static int EntryCount
    {
        get
        {
            return ModTranslationData.Rows.Count;
        }
    }
}
