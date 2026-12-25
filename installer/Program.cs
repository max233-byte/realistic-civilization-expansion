using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

internal static class Program
{
    [STAThread] static int Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve+=delegate(object sender,ResolveEventArgs e){
            if(new AssemblyName(e.Name).Name=="Mono.Cecil")return Assembly.Load(InstallCore.Resource("Mono.Cecil.dll"));
            return null;
        };
        if(args.Length>0 && args[0]!="--gui"){
            try{
                if(args[0]=="--detect"&&args.Length==2){File.WriteAllLines(args[1],InstallCore.Detect());return 0;}
                if(args[0]=="--status"&&args.Length==3){File.WriteAllText(args[2],InstallCore.Status(args[1]));return 0;}
                if(args[0]=="--install"&&args.Length==3){InstallCore.Install(args[1],s=>File.AppendAllText(args[2],s+Environment.NewLine));return 0;}
                if(args[0]=="--uninstall"&&args.Length==3){InstallCore.Uninstall(args[1],s=>File.AppendAllText(args[2],s+Environment.NewLine));return 0;}
                if(args[0]=="--preview"&&args.Length==3){
                    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
                    using(var f=new SetupForm(args[1])){f.Show();Application.DoEvents();using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(0,0,b.Width,b.Height));b.Save(args[2],ImageFormat.Png);}f.Close();}return 0;
                }
                return 2;
            }catch(Exception ex){if(args.Length>=3)try{File.AppendAllText(args[2],ex.Message+Environment.NewLine);}catch{}return 1;}
        }
        Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.Run(new SetupForm(args.Length==2&&args[0]=="--gui"?args[1]:null));return 0;
    }
}
internal sealed class SetupForm:Form
{
    readonly Color bg=ColorTranslator.FromHtml("#201b17"),panel=ColorTranslator.FromHtml("#342a22"),gold=ColorTranslator.FromHtml("#ddb87b"),text=ColorTranslator.FromHtml("#f1e6d6"),muted=ColorTranslator.FromHtml("#b9ac97"),green=ColorTranslator.FromHtml("#90be94");
    readonly TextBox path=new TextBox();readonly Label badge=new Label(),status=new Label();readonly Button install=new Button(),uninstall=new Button(),browse=new Button();readonly ProgressBar progress=new ProgressBar();
    readonly bool zh=CultureInfo.CurrentUICulture.Name.StartsWith("zh",StringComparison.OrdinalIgnoreCase);
    bool busy;
    string T(string chinese,string english){return zh?chinese:english;}
    Label L(string s,int x,int y,int width,int height,Font font,Color color){var a=new Label{Text=s,Location=new Point(x,y),Size=new Size(width,height),Font=font,ForeColor=color,BackColor=Color.Transparent};Controls.Add(a);return a;}
    Button B(Button b,string label,int x,int y,int width,int height,bool main){
        b.Text=label;b.Location=new Point(x,y);b.Size=new Size(width,height);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=main?0:1;b.FlatAppearance.BorderColor=gold;b.BackColor=main?gold:panel;b.ForeColor=main?bg:text;b.Font=new Font("Microsoft YaHei UI",11,FontStyle.Bold);Controls.Add(b);return b;
    }
    internal SetupForm(string selected){
        Text="Conflict Balance | Setup";StartPosition=FormStartPosition.CenterScreen;ClientSize=new Size(760,440);FormBorderStyle=FormBorderStyle.FixedDialog;MaximizeBox=false;MinimizeBox=true;BackColor=bg;ForeColor=text;Font=new Font("Microsoft YaHei UI",10);AutoScaleMode=AutoScaleMode.Dpi;
        L("CONFLICT BALANCE",28,25,510,42,new Font("Segoe UI",25,FontStyle.Bold),gold);
        L(T("冲突时代 · 国家模拟增强 / V13","AGES OF CONFLICT  /  SIMULATION EXPANSION  /  V13"),30,72,690,26,new Font("Microsoft YaHei UI",12),text);
        var divider=new Panel{Location=new Point(30,109),Size=new Size(700,2),BackColor=ColorTranslator.FromHtml("#6a5136")};Controls.Add(divider);
        L(T("游戏目录","GAME INSTALLATION"),30,125,500,24,new Font("Microsoft YaHei UI",11,FontStyle.Bold),muted);
        path.Location=new Point(30,155);path.Size=new Size(570,31);path.Font=new Font("Microsoft YaHei UI",11);path.BackColor=panel;path.ForeColor=text;path.BorderStyle=BorderStyle.FixedSingle;Controls.Add(path);
        B(browse,T("浏览…","Browse"),612,153,118,33,false);
        badge.Location=new Point(30,201);badge.Size=new Size(700,36);badge.Font=new Font("Microsoft YaHei UI",12,FontStyle.Bold);Controls.Add(badge);
        status.Location=new Point(30,244);status.Size=new Size(700,74);status.Font=new Font("Microsoft YaHei UI",10);status.ForeColor=muted;Controls.Add(status);
        progress.Location=new Point(30,319);progress.Size=new Size(700,12);progress.Visible=false;Controls.Add(progress);
        B(install,T("安装 MOD","Install mod"),30,348,343,45,true);
        B(uninstall,T("卸载 / 恢复原版","Uninstall / restore"),387,348,343,45,false);
        L(T("无需 Mono 或 PowerShell  ·  自动备份原文件  ·  不修改存档","NO MONO OR POWERSHELL  ·  ORIGINAL BACKUP  ·  SAVES UNTOUCHED"),30,409,640,23,new Font("Microsoft YaHei UI",9),muted);
        var license=new LinkLabel{Text=T("许可","Licenses"),Location=new Point(675,409),Size=new Size(60,23),LinkColor=gold,ActiveLinkColor=text,BackColor=Color.Transparent,Font=new Font("Microsoft YaHei UI",9)};
        Controls.Add(license);license.BringToFront();license.LinkClicked+=delegate{MessageBox.Show(this,System.Text.Encoding.UTF8.GetString(InstallCore.Resource("THIRD-PARTY-NOTICES.txt")),"Mono.Cecil license",MessageBoxButtons.OK,MessageBoxIcon.Information);};
        browse.Click+=delegate{using(var d=new FolderBrowserDialog()){d.Description=T("选择包含 Ages of Conflict.exe 的目录","Select the folder containing Ages of Conflict.exe");if(Directory.Exists(path.Text))d.SelectedPath=path.Text;if(d.ShowDialog(this)==DialogResult.OK)path.Text=d.SelectedPath;}};
        path.TextChanged+=delegate{if(!busy)RefreshStatus();};
        install.Click+=async delegate{await Run(true);};uninstall.Click+=async delegate{await Run(false);};
        FormClosing+=delegate(object sender,FormClosingEventArgs e){if(busy){e.Cancel=true;}};
        var results=InstallCore.Detect();if(selected!=null)path.Text=selected;else if(results.Count>0)path.Text=results[0];RefreshStatus();
    }
    void RefreshStatus(){
        string s=InstallCore.Status(path.Text.Trim());install.Enabled=s=="ready"||s=="recoverable";uninstall.Enabled=s=="installed"||s=="recoverable";install.BackColor=install.Enabled?gold:ColorTranslator.FromHtml("#413831");
        if(s=="ready"){badge.Text=T("● 已找到兼容的原版游戏","● Compatible game found");badge.ForeColor=green;status.Text=T("点击安装即可。程序会在本机应用模组并保存原版备份，不需要额外下载。","Click Install. The mod is built locally, with a verified original backup. No additional downloads.");}
        else if(s=="installed"){badge.Text=T("● MOD 已安装","● MOD is installed");badge.ForeColor=green;status.Text=T("可直接启动游戏。需要恢复原版时，可以使用下方卸载按钮。","You can launch the game. Use Uninstall to restore the verified original.");}
        else if(s=="external"){badge.Text=T("● 已安装 V13（旧版方式）","● V13 installed outside this setup");badge.ForeColor=green;status.Text=T("当前 MOD 可以直接使用。旧版安装未创建此向导的卸载清单；若要改用新安装器，请备份存档并通过原有工具恢复原版。","Your mod is already installed. Restore the original with your earlier installer before using this one.");}
        else if(s=="recoverable"){badge.Text=T("● 检测到未完成的安装","● Interrupted installation");badge.ForeColor=gold;status.Text=T("可以继续安装或安全恢复原版。","Resume setup or safely restore the original.");}
        else if(s=="missing"){badge.Text=T("未找到游戏","Game not found");badge.ForeColor=gold;status.Text=T("请点击浏览，选择 Steam 中的 Ages of Conflict 安装目录。","Use Browse to select the Ages of Conflict installation directory.");}
        else{badge.Text=T("不兼容的游戏版本或其他 MOD","Unsupported game build or other mod");badge.ForeColor=gold;status.Text=T("为避免损坏游戏，安装器不会覆盖未知文件。请恢复受支持的 Steam 原版后重试。","Setup will not overwrite unknown files. Restore the supported original build before retrying.");}
    }
    async Task Run(bool add){
        if(busy)return;
        if(!add&&MessageBox.Show(this,T("恢复原版游戏文件？存档不会被删除。","Restore original game files? Your saves will not be deleted."),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
        busy=true;install.Enabled=uninstall.Enabled=browse.Enabled=path.Enabled=false;progress.Visible=true;progress.Style=ProgressBarStyle.Marquee;
        bool closeAfter=false;string root=path.Text.Trim();badge.Text=T("正在处理，请稍候…","Working, please wait...");badge.ForeColor=gold;
        try{
            await Task.Run(()=>{Action<string> p=s=>BeginInvoke(new Action(()=>status.Text=s));if(add)InstallCore.Install(root,p);else InstallCore.Uninstall(root,p);});
            MessageBox.Show(this,add?T("安装完成！现在可以启动游戏。","Installation complete! You can launch the game."):T("已恢复原版。","Original game restored."),Text,MessageBoxButtons.OK,MessageBoxIcon.Information);
        }catch(UnauthorizedAccessException e){
            if(MessageBox.Show(this,T("游戏目录需要管理员权限。是否以管理员身份重新打开安装器？","This folder needs administrator permission. Reopen setup with elevated rights?"),Text,MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes){
                try{System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath,"--gui \""+root+"\""){UseShellExecute=true,Verb="runas"});closeAfter=true;}catch(Exception error){MessageBox.Show(this,error.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
            }else MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);
        }
        catch(Exception e){MessageBox.Show(this,e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        finally{busy=false;if(closeAfter)Close();else{progress.Visible=false;browse.Enabled=path.Enabled=true;RefreshStatus();}}
    }
}



