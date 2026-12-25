using System;
using System.Collections;
using System.Reflection;

class LocalizationTest
{
    static void Need(bool b, string msg)
    {
        if (!b)
            throw new Exception(msg);
    }

    static void Main()
    {
        var t = typeof(ModLoc).Assembly.GetType("ModTranslationData");
        var dict = (IDictionary)t.GetField("Rows", BindingFlags.Static | BindingFlags.NonPublic).GetValue(null);
        Need(dict.Count == 97, "Every translation key");
        for (int i = 0; i < 15; i++)
        {
            foreach (DictionaryEntry entry in dict)
            {
                string key = (string)entry.Key;
                string translated = ModLoc.For(i, key);
                Need(!String.IsNullOrWhiteSpace(translated), "Empty translation " + i + " " + key);
                Need(ModLoc.For(i, "  " + key + " ·  ") == "  " + translated + " ·  ", "Affix translation " + i + " " + key);
            }
        }

        Need(ModLoc.For(0, "综合国力") == "National power" && ModLoc.For(10, "综合国力") == "Мощь державы" && ModLoc.For(11, "综合国力") == "综合国力" && ModLoc.For(13, "综合国力") == "総合国力" && ModLoc.For(14, "综合国力") == "종합 국력", "Correct native language mapping");
        Need(ModLoc.For(5, "经济") == ModLoc.For(6, "经济") && ModLoc.For(999, "经济") == ModLoc.For(0, "经济"), "Regional Spanish and unknown fallback");
        Console.WriteLine("PASS 15 languages × 97 keys, affixes and fallback");
    }
}
