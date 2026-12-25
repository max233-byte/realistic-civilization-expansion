using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;

internal sealed class SetupForm : Form
{
    readonly Color bg = ColorTranslator.FromHtml("#201b17"), panel = ColorTranslator.FromHtml("#342a22"), gold = ColorTranslator.FromHtml("#ddb87b"), text = ColorTranslator.FromHtml("#f1e6d6"), muted = ColorTranslator.FromHtml("#b9ac97"), green = ColorTranslator.FromHtml("#90be94");
    readonly TextBox path = new TextBox();
    readonly Label badge = new Label(), status = new Label();
    readonly Button install = new Button(), uninstall = new Button(), browse = new Button();
    readonly ProgressBar progress = new ProgressBar();
    readonly Button language = new Button();
    readonly ContextMenuStrip languageMenu = new ContextMenuStrip();
    Label subtitle, folderCaption, footer, languageCaption;
    LinkLabel license;
    int selectedLanguage;
    bool busy;
    string S(int id)
    {
        return SetupText.Get(selectedLanguage, id);
    }

    Label L(string s, int x, int y, int width, int height, Font font, Color color)
    {
        var a = new Label
        {
            Text = s,
            Location = new Point(x, y),
            Size = new Size(width, height),
            Font = font,
            ForeColor = color,
            BackColor = Color.Transparent
        };
        Controls.Add(a);
        return a;
    }

    Button B(Button b, string label, int x, int y, int width, int height, bool main)
    {
        b.Text = label;
        b.Location = new Point(x, y);
        b.Size = new Size(width, height);
        b.FlatStyle = FlatStyle.Flat;
        b.FlatAppearance.BorderSize = main ? 0 : 1;
        b.FlatAppearance.BorderColor = gold;
        b.BackColor = main ? gold : panel;
        b.ForeColor = main ? bg : text;
        b.Font = new Font("Microsoft YaHei UI", 11, FontStyle.Bold);
        Controls.Add(b);
        return b;
    }

    internal SetupForm(string selected, int initialLanguage = -1)
    {
        selectedLanguage = initialLanguage >= 0 && initialLanguage < 15 ? initialLanguage : SetupText.Detect();
        Text = "Realistic Civilization Expansion V1.0 | Setup";
        StartPosition = FormStartPosition.CenterScreen;
        ClientSize = new Size(760, 458);
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = true;
        BackColor = bg;
        ForeColor = text;
        Font = new Font("Microsoft YaHei UI", 10);
        AutoScaleMode = AutoScaleMode.Dpi;
        L("REALISTIC CIVILIZATION EXPANSION", 28, 25, 510, 42, new Font("Segoe UI", 18, FontStyle.Bold), gold);
        subtitle = L(S(0), 30, 72, 690, 26, new Font("Microsoft YaHei UI", 12), text);
        var divider = new Panel
        {
            Location = new Point(30, 109),
            Size = new Size(700, 2),
            BackColor = ColorTranslator.FromHtml("#6a5136")
        };
        Controls.Add(divider);
        folderCaption = L(S(1), 30, 125, 500, 24, new Font("Microsoft YaHei UI", 11, FontStyle.Bold), muted);
        path.Location = new Point(30, 155);
        path.Size = new Size(570, 31);
        path.Font = new Font("Microsoft YaHei UI", 11);
        path.BackColor = panel;
        path.ForeColor = text;
        path.BorderStyle = BorderStyle.FixedSingle;
        Controls.Add(path);
        B(browse, S(2), 612, 153, 118, 33, false);
        badge.Location = new Point(30, 201);
        badge.Size = new Size(700, 36);
        badge.Font = new Font("Microsoft YaHei UI", 12, FontStyle.Bold);
        Controls.Add(badge);
        status.Location = new Point(30, 244);
        status.Size = new Size(700, 74);
        status.Font = new Font("Microsoft YaHei UI", 10);
        status.ForeColor = muted;
        Controls.Add(status);
        progress.Location = new Point(30, 319);
        progress.Size = new Size(700, 12);
        progress.Visible = false;
        Controls.Add(progress);
        B(install, S(3), 30, 348, 343, 45, true);
        B(uninstall, S(4), 387, 348, 343, 45, false);
        footer = L(S(5), 30, 409, 595, 38, new Font("Microsoft YaHei UI", 9), muted);
        license = new LinkLabel
        {
            Text = S(6),
            Location = new Point(628, 409),
            Size = new Size(102, 32),
            LinkColor = gold,
            ActiveLinkColor = text,
            BackColor = Color.Transparent,
            Font = new Font("Microsoft YaHei UI", 9)
        };
        Controls.Add(license);
        license.BringToFront();
        license.LinkClicked += delegate
        {
            MessageBox.Show(this, System.Text.Encoding.UTF8.GetString(InstallCore.Resource("THIRD-PARTY-NOTICES.txt")), "Mono.Cecil license", MessageBoxButtons.OK, MessageBoxIcon.Information);
        };
        languageCaption = L(S(35), 550, 10, 180, 20, new Font("Segoe UI", 10), muted);
        B(language, SetupText.Names[selectedLanguage].ToString() + "  ▾", 550, 32, 180, 32, false);
        language.Font = new Font("Segoe UI", 10, FontStyle.Regular);
        languageMenu.Font = new Font("Segoe UI", 10);
        languageMenu.ShowCheckMargin = true;
        for (int i = 0; i < SetupText.Names.Length; i++)
        {
            int index = i;
            var item = new ToolStripMenuItem(SetupText.Names[i].ToString());
            item.Checked = i == selectedLanguage;
            item.Click += delegate
            {
                SelectLanguage(index);
            };
            languageMenu.Items.Add(item);
        }

        language.Click += delegate
        {
            languageMenu.Show(language, new Point(0, language.Height));
        };
        browse.Click += delegate
        {
            using (var d = new FolderBrowserDialog())
            {
                d.Description = S(7);
                if (Directory.Exists(path.Text))
                    d.SelectedPath = path.Text;
                if (d.ShowDialog(this) == DialogResult.OK)
                    path.Text = d.SelectedPath;
            }
        };
        path.TextChanged += delegate
        {
            if (!busy)
                RefreshStatus();
        };
        install.Click += async delegate
        {
            await Run(true);
        };
        uninstall.Click += async delegate
        {
            await Run(false);
        };
        FormClosing += delegate (object sender, FormClosingEventArgs e)
        {
            if (busy)
            {
                e.Cancel = true;
            }
        };
        var results = InstallCore.Detect();
        if (selected != null)
            path.Text = selected;
        else if (results.Count > 0)
            path.Text = results[0];
        RefreshStatus();
    }

    internal void SelectLanguage(int index)
    {
        if (index < 0 || index >= SetupText.Names.Length)
            return;
        selectedLanguage = index;
        for (int i = 0; i < languageMenu.Items.Count; i++)
            ((ToolStripMenuItem)languageMenu.Items[i]).Checked = i == index;
        RefreshLanguage();
    }

    void RefreshLanguage()
    {
        languageCaption.Text = S(35);
        language.Text = SetupText.Names[selectedLanguage].ToString() + "  ▾";
        subtitle.Text = S(0);
        folderCaption.Text = S(1);
        browse.Text = S(2);
        uninstall.Text = S(4);
        footer.Text = S(5);
        license.Text = S(6);
        RefreshStatus();
    }

    void RefreshStatus()
    {
        string s = InstallCore.Status(path.Text.Trim());
        install.Enabled = s == "ready" || s == "recoverable" || s == "upgrade";
        uninstall.Enabled = s == "installed" || s == "recoverable" || s == "upgrade";
        install.Text = s == "upgrade" ? S(27) : S(3);
        install.BackColor = install.Enabled ? gold : ColorTranslator.FromHtml("#413831");
        if (s == "ready")
        {
            badge.Text = S(8);
            badge.ForeColor = green;
            status.Text = S(9);
        }
        else if (s == "upgrade")
        {
            badge.Text = S(25);
            badge.ForeColor = green;
            status.Text = S(26);
        }
        else if (s == "installed")
        {
            badge.Text = S(10);
            badge.ForeColor = green;
            status.Text = S(11);
        }
        else if (s == "external")
        {
            badge.Text = S(12);
            badge.ForeColor = green;
            status.Text = S(13);
        }
        else if (s == "recoverable")
        {
            badge.Text = S(14);
            badge.ForeColor = gold;
            status.Text = S(15);
        }
        else if (s == "missing")
        {
            badge.Text = S(16);
            badge.ForeColor = gold;
            status.Text = S(17);
        }
        else
        {
            badge.Text = S(18);
            badge.ForeColor = gold;
            status.Text = S(19);
        }
    }

    async Task Run(bool add)
    {
        if (busy)
            return;
        if (!add && MessageBox.Show(this, S(20), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            return;
        busy = true;
        install.Enabled = uninstall.Enabled = browse.Enabled = path.Enabled = language.Enabled = false;
        progress.Visible = true;
        progress.Style = ProgressBarStyle.Marquee;
        bool closeAfter = false;
        string root = path.Text.Trim();
        badge.Text = S(21);
        badge.ForeColor = gold;
        try
        {
            await Task.Run(() =>
            {
                Action<string> p = s => BeginInvoke(new Action(() => status.Text = SetupText.Progress(selectedLanguage, s)));
                if (add)
                    InstallCore.Install(root, p);
                else
                    InstallCore.Uninstall(root, p);
            });
            MessageBox.Show(this, add ? S(22) : S(23), Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (UnauthorizedAccessException e)
        {
            if (MessageBox.Show(this, S(24), Text, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                try
                {
                    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Application.ExecutablePath, "--gui \"" + root + "\" " + selectedLanguage) { UseShellExecute = true, Verb = "runas" });
                    closeAfter = true;
                }
                catch (Exception error)
                {
                    MessageBox.Show(this, SetupText.Error(selectedLanguage, error), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            else
                MessageBox.Show(this, SetupText.Error(selectedLanguage, e), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        catch (Exception e)
        {
            MessageBox.Show(this, SetupText.Error(selectedLanguage, e), Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally
        {
            busy = false;
            if (closeAfter)
                Close();
            else
            {
                progress.Visible = false;
                browse.Enabled = path.Enabled = language.Enabled = true;
                RefreshStatus();
            }
        }
    }
}
