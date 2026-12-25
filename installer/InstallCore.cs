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

internal static class InstallCore
{
    internal const string Vanilla="08E83D5D569401144AF960B36B48ADB5D95E1A47F4A19B4BA27EC1B1C9F160F1";
    internal static string Hash(string path){using(var h=SHA256.Create())using(var f=File.OpenRead(path))return BitConverter.ToString(h.ComputeHash(f)).Replace("-","");}
    internal static byte[] Resource(string name){using(var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name)){if(s==null)throw new InvalidDataException("Missing installer resource: "+name);using(var m=new MemoryStream()){s.CopyTo(m);return m.ToArray();}}}
    static string PayloadHash(){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(Resource("ConflictBalance.dll"))).Replace("-","");}
    static bool IsHash(string path,string expected){return File.Exists(path)&&String.Equals(Hash(path),expected,StringComparison.OrdinalIgnoreCase);}
    static void Require(string path,string expected){if(!IsHash(path,expected))throw new InvalidOperationException("Unexpected version: "+Path.GetFileName(path)+". No unknown files will be overwritten.");}
    internal static bool Valid(string path){try{return Directory.Exists(path)&&File.Exists(Path.Combine(path,"Ages of Conflict.exe"))&&File.Exists(Path.Combine(path,"Ages of Conflict_Data","Managed","Assembly-CSharp.dll"));}catch{return false;}}
    internal static List<string> Detect()
    {
        var libs=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\Valve\Steam"})
            foreach(var value in new[]{"SteamPath","InstallPath"})try{var p=Registry.GetValue(key,value,null) as string;if(!String.IsNullOrWhiteSpace(p))libs.Add(p.Replace('/','\\'));}catch{}
        foreach(var p in libs.ToArray())try{
            string vdf=Path.Combine(p,"steamapps","libraryfolders.vdf");
            if(File.Exists(vdf))foreach(Match m in Regex.Matches(File.ReadAllText(vdf),@"""path""\s+""([^""]+)""",RegexOptions.IgnoreCase))libs.Add(m.Groups[1].Value.Replace(@"\\",@"\"));
        }catch{}
        var found=new List<string>();
        foreach(var p in libs)try{
            string apps=Path.Combine(p,"steamapps"), manifest=Path.Combine(apps,"appmanifest_2186320.acf");
            string dirname="Ages of Conflict World War Simulator";
            if(File.Exists(manifest)){var m=Regex.Match(File.ReadAllText(manifest),@"""installdir""\s+""([^""]+)""",RegexOptions.IgnoreCase);if(m.Success)dirname=m.Groups[1].Value;}
            string path=Path.GetFullPath(Path.Combine(apps,"common",dirname));if(Valid(path))found.Add(path);
        }catch{}
        string own=AppDomain.CurrentDomain.BaseDirectory;if(Valid(own))found.Add(own);
        return found.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
    }
    sealed class Paths
    {
        public string Managed,Game,Helper,Backup,Original,State;
        public Paths(string path){
            if(!Valid(path))throw new ArgumentException("Select the game installation folder.");
            Managed=Path.Combine(Path.GetFullPath(path),"Ages of Conflict_Data","Managed");Game=Path.Combine(Managed,"Assembly-CSharp.dll");Helper=Path.Combine(Managed,"ConflictBalance.dll");Backup=Path.Combine(Managed,"ConflictBalance.backup");Original=Path.Combine(Backup,"Assembly-CSharp.dll");State=Path.Combine(Backup,"state.json");
        }
    }
    class Manifest{public string version{get;set;}public string original{get;set;}public string patched{get;set;}public string helper{get;set;}}
    static JavaScriptSerializer Json=new JavaScriptSerializer();
    static Manifest Read(Paths p){if(!File.Exists(p.State))return null;var m=Json.Deserialize<Manifest>(File.ReadAllText(p.State));if(m==null||m.original!=Vanilla||m.patched==null||m.helper==null)throw new InvalidDataException("Unrecognized installation manifest.");return m;}
    static void Save(Paths p,Manifest m){string tmp=p.State+"."+Guid.NewGuid().ToString("N");File.WriteAllText(tmp,Json.Serialize(m),Encoding.UTF8);if(File.Exists(p.State))File.Replace(tmp,p.State,null);else File.Move(tmp,p.State);}
    static void CheckClosed(){if(Process.GetProcessesByName("Ages of Conflict").Any())throw new InvalidOperationException("Close Ages of Conflict first. / 请先关闭游戏。");}
    internal static string Status(string root)
    {
        if(!Valid(root))return "missing";
        try{var p=new Paths(root);var s=Read(p);if(IsHash(p.Game,Vanilla)&&!File.Exists(p.Helper))return "ready";
            if(s!=null&&IsHash(p.Original,Vanilla)&&IsHash(p.Game,s.patched)&&IsHash(p.Helper,s.helper))return String.Equals(s.helper,PayloadHash(),StringComparison.OrdinalIgnoreCase)?"installed":"upgrade";
            if(s!=null&&IsHash(p.Original,Vanilla)&&IsHash(p.Game,Vanilla)&&IsHash(p.Helper,s.helper))return "recoverable";
            if(s==null&&IsHash(p.Game,"F5D2845853C1DE4840E74E1572B7225FDDDB593D3D68BDFD284A1A164362BD73")&&IsHash(p.Helper,"1E7E973675BE3085ADF017AE947980775CAA230355B1C9FA56B7F62BFF590149"))return "external";
            return "unsupported";
        }catch{return "unsupported";}
    }
    internal static void Install(string root,Action<string> progress)
    {
        CheckClosed();var p=new Paths(root);progress("Checking original game files...");
        var last=Read(p);
        bool upgrade=last!=null&&IsHash(p.Game,last.patched)&&IsHash(p.Helper,last.helper)&&IsHash(p.Original,Vanilla);
        if(upgrade&&String.Equals(last.helper,PayloadHash(),StringComparison.OrdinalIgnoreCase)){progress("Already installed.");return;}
        if(!upgrade){
            Require(p.Game,Vanilla);
            if(File.Exists(p.Helper)){
                if(last==null||!IsHash(p.Helper,last.helper)||!IsHash(p.Original,Vanilla))throw new InvalidOperationException("An unknown MOD helper already exists.");
                File.Delete(p.Helper);
            }
        }
        Directory.CreateDirectory(p.Backup);if(!File.Exists(p.Original))File.Copy(p.Game,p.Original,false);Require(p.Original,Vanilla);
        string build=Path.Combine(p.Backup,"transaction-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(build);
        string rules=Path.Combine(build,"ConflictBalance.dll"),patched=Path.Combine(build,"Assembly-CSharp.dll"),prev=Path.Combine(build,"previous.dll"),prevHelper=Path.Combine(build,"previous-helper.dll");
        try{
            progress("Building the local patch...");
            File.WriteAllBytes(rules,Resource("ConflictBalance.dll"));PatchEngine.Apply(p.Original,rules,patched,p.Managed,Resource("patch.json"));
            var state=new Manifest{version="13.1",original=Vanilla,patched=Hash(patched),helper=Hash(rules)};
            if(upgrade){Require(p.Game,last.patched);Require(p.Helper,last.helper);}else Require(p.Game,Vanilla);
            CheckClosed();
            if(!upgrade)Save(p,state); // fresh install: recognize partial own transactions
            try{
                if(upgrade)File.Replace(rules,p.Helper,prevHelper);else File.Move(rules,p.Helper);
                File.Replace(patched,p.Game,prev);Require(p.Game,state.patched);Require(p.Helper,state.helper);
                if(upgrade)Save(p,state);
            }catch{
                if(File.Exists(prev)&&IsHash(prev,upgrade?last.patched:Vanilla))File.Copy(prev,p.Game,true);
                if(upgrade&&File.Exists(prevHelper)&&IsHash(prevHelper,last.helper))File.Copy(prevHelper,p.Helper,true);
                else if(!upgrade&&IsHash(p.Helper,state.helper))File.Delete(p.Helper);
                if(upgrade)Save(p,last);
                throw;
            }
            progress("Installed successfully.");
        }finally{
            // Only remove files under this transaction's own unique directory; retain clean original and manifest.
            bool stable=File.Exists(p.Game)&&(IsHash(p.Game,Vanilla)||(File.Exists(p.State)&&Status(root)=="installed")||(upgrade&&IsHash(p.Game,last.patched)&&IsHash(p.Helper,last.helper)));
            if(stable)foreach(var f in new[]{rules,patched,prev,prevHelper})if(File.Exists(f))File.Delete(f);
            if(Directory.Exists(build)&&!Directory.EnumerateFileSystemEntries(build).Any())Directory.Delete(build);
        }
    }
    internal static void Uninstall(string root,Action<string> progress)
    {
        CheckClosed();var p=new Paths(root);var state=Read(p);if(state==null)throw new InvalidOperationException("No recognized backup. Refusing to alter unknown files.");
        Require(p.Original,Vanilla);Require(p.Helper,state.helper);
        if(!IsHash(p.Game,Vanilla)){
            Require(p.Game,state.patched);string stage=Path.Combine(p.Backup,"restore-"+Guid.NewGuid().ToString("N")),prev=stage+".previous";
            File.Copy(p.Original,stage,false);File.Replace(stage,p.Game,prev);Require(p.Game,Vanilla);File.Delete(prev);
        }
        File.Delete(p.Helper);File.Delete(p.State);progress("Original game restored. Backup retained.");
    }
}


