using System;
using System.Globalization;

internal static class SetupText
{
    // Dropdown order mirrors the native game enum.
    internal static readonly object[] Names =
    {
        "English",
        "Deutsch",
        "Français",
        "Italiano",
        "Português (Brasil)",
        "Español (España)",
        "Español (Latinoamérica)",
        "Suomi",
        "Türkçe",
        "Polski",
        "Русский",
        "简体中文",
        "Українська",
        "日本語",
        "한국어"
    };
    static readonly int[] Col =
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
        10,
        11,
        12,
        13
    };
    internal static string Get(int lang, int id)
    {
        return SetupTranslationData.Rows[id][Col[lang >= 0 && lang < 15 ? lang : 0]];
    }

    internal static int Detect()
    {
        var c = CultureInfo.CurrentUICulture;
        switch (c.TwoLetterISOLanguageName)
        {
            case "de":
                return 1;
            case "fr":
                return 2;
            case "it":
                return 3;
            case "pt":
                return 4;
            case "es":
                return c.Name == "es-ES" ? 5 : 6;
            case "fi":
                return 7;
            case "tr":
                return 8;
            case "pl":
                return 9;
            case "ru":
                return 10;
            case "zh":
                return 11;
            case "uk":
                return 12;
            case "ja":
                return 13;
            case "ko":
                return 14;
            default:
                return 0;
        }
    }

    internal static string Progress(int lang, string status)
    {
        switch (status)
        {
            case "Checking original game files...":
                return Get(lang, 29);
            case "Building the local patch...":
                return Get(lang, 30);
            case "Installed successfully.":
                return Get(lang, 22);
            case "Already installed.":
                return Get(lang, 10);
            case "Original game restored. Backup retained.":
                return Get(lang, 23);
            default:
                return Get(lang, 21);
        }
    }

    internal static string Error(int lang, Exception e)
    {
        string m = e.Message;
        if (m.Contains("Close Ages of Conflict"))
            return Get(lang, 28);
        if (m.Contains("Unexpected version"))
            return Get(lang, 32);
        if (m.Contains("unknown MOD helper"))
            return Get(lang, 33);
        if (m.Contains("No recognized backup"))
            return Get(lang, 34);
        return Get(lang, 31) + "\r\n\r\n" + m;
    }

    internal static string Test()
    {
        int total = 0;
        for (int l = 0; l < 15; l++)
            for (int k = 0; k < SetupTranslationData.Rows.Length; k++)
            {
                if (String.IsNullOrWhiteSpace(Get(l, k)))
                    throw new Exception("Missing installer translation");
                total++;
            }

        if (Get(0, 3) != "Install mod" || Get(11, 3) != "安装 MOD" || Get(13, 3) != "MODをインストール" || Get(14, 3) != "MOD 설치")
            throw new Exception("Incorrect locale mapping.");
        return "PASS " + Names.Length + " selectable languages × " + SetupTranslationData.Rows.Length + " strings (" + total + " nonempty entries)";
    }
}
