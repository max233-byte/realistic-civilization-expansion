using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Microsoft.Win32;

internal static partial class InstallCore
{
    internal static bool Valid(string path)
    {
        try
        {
            return Directory.Exists(path) && File.Exists(Path.Combine(path, "Ages of Conflict.exe")) && File.Exists(Path.Combine(path, "Ages of Conflict_Data", "Managed", "Assembly-CSharp.dll"));
        }
        catch
        {
            return false;
        }
    }

    internal static List<string> Detect()
    {
        var libs = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var key in new[]
        {
            @"HKEY_CURRENT_USER\Software\Valve\Steam",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",
            @"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"
        }

        )
            foreach (var value in new[]
            {
                "SteamPath",
                "InstallPath"
            }

            )
                try
                {
                    var p = Registry.GetValue(key, value, null) as string;
                    if (!String.IsNullOrWhiteSpace(p))
                        libs.Add(p.Replace('/', '\\'));
                }
                catch
                {
                }

        foreach (var p in libs.ToArray())
            try
            {
                string vdf = Path.Combine(p, "steamapps", "libraryfolders.vdf");
                if (File.Exists(vdf))
                    foreach (Match m in Regex.Matches(File.ReadAllText(vdf), @"""path""\s+""([^""]+)""", RegexOptions.IgnoreCase))
                        libs.Add(m.Groups[1].Value.Replace(@"\\", @"\"));
            }
            catch
            {
            }

        var found = new List<string>();
        foreach (var p in libs)
            try
            {
                string apps = Path.Combine(p, "steamapps"), manifest = Path.Combine(apps, "appmanifest_2186320.acf");
                string dirname = "Ages of Conflict World War Simulator";
                if (File.Exists(manifest))
                {
                    var m = Regex.Match(File.ReadAllText(manifest), @"""installdir""\s+""([^""]+)""", RegexOptions.IgnoreCase);
                    if (m.Success)
                        dirname = m.Groups[1].Value;
                }

                string path = Path.GetFullPath(Path.Combine(apps, "common", dirname));
                if (Valid(path))
                    found.Add(path);
            }
            catch
            {
            }

        string own = AppDomain.CurrentDomain.BaseDirectory;
        if (Valid(own))
            found.Add(own);
        return found.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
}
