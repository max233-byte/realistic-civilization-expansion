using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;
using Microsoft.Win32;

internal static partial class InstallCore
{
    internal const string Vanilla = "F9FA22C9B3576D23EF4AA06FADF0D51C018A76DED588A72C3A6CC8DAB7E46A14";
    internal static string Hash(string path)
    {
        using (var h = SHA256.Create())
        using (var f = File.OpenRead(path))
            return BitConverter.ToString(h.ComputeHash(f)).Replace("-", "");
    }

    internal static byte[] Resource(string name)
    {
        using (var s = Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
        {
            if (s == null)
                throw new InvalidDataException("Missing installer resource: " + name);
            using (var m = new MemoryStream())
            {
                s.CopyTo(m);
                return m.ToArray();
            }
        }
    }

    static string PayloadHash()
    {
        using (var h = SHA256.Create())
            return BitConverter.ToString(h.ComputeHash(Resource("ConflictBalance.dll"))).Replace("-", "");
    }

    static bool IsHash(string path, string expected)
    {
        return File.Exists(path) && String.Equals(Hash(path), expected, StringComparison.OrdinalIgnoreCase);
    }

    static void Require(string path, string expected)
    {
        if (!IsHash(path, expected))
            throw new InvalidOperationException("Unexpected version: " + Path.GetFileName(path) + ". No unknown files will be overwritten.");
    }

    sealed class Paths
    {
        public string Managed, Game, Helper, Backup, Original, State;
        public Paths(string path)
        {
            if (!Valid(path))
                throw new ArgumentException("Select the game installation folder.");
            Managed = Path.Combine(Path.GetFullPath(path), "Ages of Conflict_Data", "Managed");
            Game = Path.Combine(Managed, "Assembly-CSharp.dll");
            Helper = Path.Combine(Managed, "ConflictBalance.dll");
            Backup = Path.Combine(Managed, "ConflictBalance.backup");
            Original = Path.Combine(Backup, "Assembly-CSharp.dll");
            State = Path.Combine(Backup, "state.json");
        }
    }

    class Manifest
    {
        public string version { get; set; }
        public string original { get; set; }
        public string patched { get; set; }
        public string helper { get; set; }
    }

    static JavaScriptSerializer Json = new JavaScriptSerializer();
    static bool IsPreviousInstallation(Paths p, Manifest state)
    {
        const string previousGame = "08E83D5D569401144AF960B36B48ADB5D95E1A47F4A19B4BA27EC1B1C9F160F1";
        const string previousHelper = "48D21EEACBEAA4970CA08F9112286E5FE2409FEA5DFC001490ADBFD0FDC12EBD";
        return state != null && state.original == previousGame && state.helper == previousHelper &&
            state.patched == "2D2D3A60DDA5F51AF30D88CBE8E20983BCA61C7608C26A5E2719C69C70AA00E0" &&
            IsHash(p.Original, previousGame) && IsHash(p.Game, Vanilla) && IsHash(p.Helper, previousHelper);
    }

    static Manifest Read(Paths p)
    {
        if (!File.Exists(p.State))
            return null;
        var m = Json.Deserialize<Manifest>(File.ReadAllText(p.State));
        if (m == null || (m.original != Vanilla && !IsPreviousInstallation(p, m)) || m.patched == null || m.helper == null)
            throw new InvalidDataException("Unrecognized installation manifest.");
        return m;
    }

    static void Save(Paths p, Manifest m)
    {
        string tmp = p.State + "." + Guid.NewGuid().ToString("N");
        File.WriteAllText(tmp, Json.Serialize(m), Encoding.UTF8);
        if (File.Exists(p.State))
            File.Replace(tmp, p.State, null);
        else
            File.Move(tmp, p.State);
    }

    static void CheckClosed()
    {
        if (Process.GetProcessesByName("Ages of Conflict").Any())
            throw new InvalidOperationException("Close Ages of Conflict first. / 请先关闭游戏。");
    }

    internal static string Status(string root)
    {
        if (!Valid(root))
            return "missing";
        try
        {
            var p = new Paths(root);
            var s = Read(p);
            if (IsPreviousInstallation(p, s)) return "recoverable";
            if (IsHash(p.Game, Vanilla) && !File.Exists(p.Helper))
                return "ready";
            if (s != null && IsHash(p.Original, Vanilla) && IsHash(p.Game, s.patched) && IsHash(p.Helper, s.helper))
                return String.Equals(s.helper, PayloadHash(), StringComparison.OrdinalIgnoreCase) ? "installed" : "upgrade";
            if (s != null && IsHash(p.Original, Vanilla) && IsHash(p.Game, Vanilla) && IsHash(p.Helper, s.helper))
                return "recoverable";
            if (s == null && IsHash(p.Game, "F5D2845853C1DE4840E74E1572B7225FDDDB593D3D68BDFD284A1A164362BD73") && IsHash(p.Helper, "1E7E973675BE3085ADF017AE947980775CAA230355B1C9FA56B7F62BFF590149"))
                return "external";
            return "unsupported";
        }
        catch
        {
            return "unsupported";
        }
    }

    internal static void Install(string root, Action<string> progress)
    {
        CheckClosed();
        var p = new Paths(root);
        progress("Checking original game files...");
        var last = Read(p);
        if (IsPreviousInstallation(p, last))
        {
            string previous = p.Backup + ".previous-" + Guid.NewGuid().ToString("N");
            Directory.Move(p.Backup, previous);
            string helperArchive = Path.Combine(previous, "ConflictBalance.dll");
            try
            {
                File.Move(p.Helper, helperArchive);
                Install(root, progress);
            }
            catch
            {
                if (IsHash(p.Game, Vanilla) && !File.Exists(p.Helper))
                {
                    if (Directory.Exists(p.Backup))
                        Directory.Move(p.Backup, p.Backup + ".failed-" + Guid.NewGuid().ToString("N"));
                    if (File.Exists(helperArchive))
                        File.Move(helperArchive, p.Helper);
                    Directory.Move(previous, p.Backup);
                }
                throw;
            }
            return;
        }
        bool upgrade = last != null && IsHash(p.Game, last.patched) && IsHash(p.Helper, last.helper) && IsHash(p.Original, Vanilla);
        if (upgrade && String.Equals(last.helper, PayloadHash(), StringComparison.OrdinalIgnoreCase))
        {
            progress("Already installed.");
            return;
        }

        if (!upgrade)
        {
            Require(p.Game, Vanilla);
            if (File.Exists(p.Helper))
            {
                if (last == null || !IsHash(p.Helper, last.helper) || !IsHash(p.Original, Vanilla))
                    throw new InvalidOperationException("An unknown MOD helper already exists.");
                File.Delete(p.Helper);
            }
        }

        Directory.CreateDirectory(p.Backup);
        if (!File.Exists(p.Original))
            File.Copy(p.Game, p.Original, false);
        Require(p.Original, Vanilla);
        string build = Path.Combine(p.Backup, "transaction-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(build);
        string rules = Path.Combine(build, "ConflictBalance.dll"), patched = Path.Combine(build, "Assembly-CSharp.dll"), prev = Path.Combine(build, "previous.dll"), prevHelper = Path.Combine(build, "previous-helper.dll");
        try
        {
            progress("Building the local patch...");
            File.WriteAllBytes(rules, Resource("ConflictBalance.dll"));
            PatchEngine.Apply(p.Original, rules, patched, p.Managed, Resource("patch.json"));
            var state = new Manifest
            {
                version = "13.3",
                original = Vanilla,
                patched = Hash(patched),
                helper = Hash(rules)
            };
            if (upgrade)
            {
                Require(p.Game, last.patched);
                Require(p.Helper, last.helper);
            }
            else
                Require(p.Game, Vanilla);
            CheckClosed();
            if (!upgrade)
                Save(p, state); // fresh install: recognize partial own transactions
            try
            {
                if (upgrade)
                    File.Replace(rules, p.Helper, prevHelper);
                else
                    File.Move(rules, p.Helper);
                File.Replace(patched, p.Game, prev);
                Require(p.Game, state.patched);
                Require(p.Helper, state.helper);
                if (upgrade)
                    Save(p, state);
            }
            catch
            {
                if (File.Exists(prev) && IsHash(prev, upgrade ? last.patched : Vanilla))
                    File.Copy(prev, p.Game, true);
                if (upgrade && File.Exists(prevHelper) && IsHash(prevHelper, last.helper))
                    File.Copy(prevHelper, p.Helper, true);
                else if (!upgrade && IsHash(p.Helper, state.helper))
                    File.Delete(p.Helper);
                if (upgrade)
                    Save(p, last);
                throw;
            }

            progress("Installed successfully.");
        }
        finally
        {
            // Only remove files under this transaction's own unique directory; retain clean original and manifest.
            bool stable = File.Exists(p.Game) && (IsHash(p.Game, Vanilla) || (File.Exists(p.State) && Status(root) == "installed") || (upgrade && IsHash(p.Game, last.patched) && IsHash(p.Helper, last.helper)));
            if (stable)
                foreach (var f in new[]
                {
                    rules,
                    patched,
                    prev,
                    prevHelper
                }

                )
                    if (File.Exists(f))
                        File.Delete(f);
            if (Directory.Exists(build) && !Directory.EnumerateFileSystemEntries(build).Any())
                Directory.Delete(build);
        }
    }

    internal static void Uninstall(string root, Action<string> progress)
    {
        CheckClosed();
        var p = new Paths(root);
        var state = Read(p);
        if (state == null)
            throw new InvalidOperationException("No recognized backup. Refusing to alter unknown files.");
        Require(p.Original, Vanilla);
        Require(p.Helper, state.helper);
        if (!IsHash(p.Game, Vanilla))
        {
            Require(p.Game, state.patched);
            string stage = Path.Combine(p.Backup, "restore-" + Guid.NewGuid().ToString("N")), prev = stage + ".previous";
            File.Copy(p.Original, stage, false);
            File.Replace(stage, p.Game, prev);
            Require(p.Game, Vanilla);
            File.Delete(prev);
        }

        File.Delete(p.Helper);
        File.Delete(p.State);
        progress("Original game restored. Backup retained.");
    }
}
