using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;
#if SETUP_QA
using System.Drawing;
using System.Drawing.Imaging;
#endif

internal static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate (object sender, ResolveEventArgs e)
        {
            if (new AssemblyName(e.Name).Name == "Mono.Cecil")
                return Assembly.Load(InstallCore.Resource("Mono.Cecil.dll"));
            return null;
        };
        if (args.Length > 0 && args[0] != "--gui")
        {
            try
            {
#if SETUP_QA
                if (args[0] == "--locale-test" && args.Length == 2)
                {
                    File.WriteAllText(args[1], SetupText.Test());
                    return 0;
                }

#endif
                if (args[0] == "--detect" && args.Length == 2)
                {
                    File.WriteAllLines(args[1], InstallCore.Detect());
                    return 0;
                }

                if (args[0] == "--status" && args.Length == 3)
                {
                    File.WriteAllText(args[2], InstallCore.Status(args[1]));
                    return 0;
                }

                if (args[0] == "--install" && args.Length == 3)
                {
                    InstallCore.Install(args[1], s => File.AppendAllText(args[2], s + Environment.NewLine));
                    return 0;
                }

                if (args[0] == "--uninstall" && args.Length == 3)
                {
                    InstallCore.Uninstall(args[1], s => File.AppendAllText(args[2], s + Environment.NewLine));
                    return 0;
                }

#if SETUP_QA
                if (args[0] == "--preview" && (args.Length == 3 || args.Length == 4))
                {
                    Application.EnableVisualStyles();
                    Application.SetCompatibleTextRenderingDefault(false);
                    using (var f = new SetupForm(args[1]))
                    {
                        f.Show();
                        if (args.Length == 4)
                            f.SelectLanguage(int.Parse(args[3]));
                        Application.DoEvents();
                        using (var b = new Bitmap(f.Width, f.Height))
                        {
                            f.DrawToBitmap(b, new Rectangle(0, 0, b.Width, b.Height));
                            b.Save(args[2], ImageFormat.Png);
                        }

                        f.Close();
                    }

                    return 0;
                }

#endif
                return 2;
            }
            catch (Exception ex)
            {
                if (args.Length >= 3)
                    try
                    {
                        File.AppendAllText(args[2], ex.Message + Environment.NewLine);
                    }
                    catch
                    {
                    }

                return 1;
            }
        }

        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new SetupForm(args.Length >= 2 && args[0] == "--gui" ? args[1] : null, args.Length == 3 && args[0] == "--gui" ? int.Parse(args[2]) : -1));
        return 0;
    }
}
