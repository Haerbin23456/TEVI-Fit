using System;
using System.IO;
using System.Net;
using System.Drawing;
using System.Windows.Forms;
using System.Collections.Generic;
using Microsoft.Win32;

partial class Setup
{
    const string url = "https://github.com/BepInEx/BepInEx/releases/download/v5.4.23.6/" + loader;
    static IEnumerable<string> Libraries(string steam)
    {
        yield return steam;
        string file = Path.Combine(steam, @"steamapps\libraryfolders.vdf");
        if (!File.Exists(file)) yield break;
        foreach (var line in File.ReadAllLines(file))
        {
            var fields = line.Split('"');
            if (fields.Length >= 5 && fields[1] == "path")
                yield return fields[3].Replace(@"\\", @"\");
        }
    }
    static string Detect()
    {
        var roots = new List<string> { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Steam") };
        try
        {
            string steam = Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null) as string;
            if (!String.IsNullOrEmpty(steam)) roots.Insert(0, steam);
        }
        catch (System.Security.SecurityException) { }
        foreach (string root in roots)
        {
            try
            {
                foreach (string library in Libraries(root))
                {
                    string dir = Path.Combine(library, @"steamapps\common\TEVI");
                    if (File.Exists(Path.Combine(dir,"TEVI.exe")) && File.Exists(Path.Combine(dir,@"TEVI_Data\Managed\Assembly-CSharp.dll")))
                        return Path.GetFullPath(dir);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
        return "";
    }

    static void ShowSetup(string path)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new Window(path ?? Detect()));
    }

    sealed class Window : Form
    {
        readonly TextBox folder = new TextBox();
        readonly Label state, hint;
        readonly Button install, disable, browse;
        readonly Color teal = Color.FromArgb(0,105,98);
        readonly Color ink = Color.FromArgb(26,44,53);
        WebClient client;
        bool busy;
        Label Caption(string text, int y, int h, float size, bool bold)
        {
            var label = new Label { Text = text, ForeColor = ink, Font = new Font(Font.FontFamily, size, bold ? FontStyle.Bold : FontStyle.Regular) };
            label.SetBounds(28,y,508,h);
            Controls.Add(label);
            return label;
        }
        Button ActionButton(string title, int x, int y, int w, bool primary)
        {
            var b = new Button { Text = title, FlatStyle = FlatStyle.Flat, BackColor = primary ? teal : Color.White,
                ForeColor = primary ? Color.White : ink, Cursor = Cursors.Hand };
            b.FlatAppearance.BorderColor = primary ? teal : Color.FromArgb(184,201,205);
            b.SetBounds(x,y,w,38);
            b.EnabledChanged += delegate {
                b.BackColor = b.Enabled ? (primary ? teal : Color.White) : Color.FromArgb(240,243,244);
                b.FlatAppearance.BorderColor = b.Enabled && primary ? teal : Color.FromArgb(184,201,205);
            };
            Controls.Add(b);
            return b;
        }
        public Window(string path)
        {
            SuspendLayout();
            Text = "TEVI Fit   ·   0.5.1 Beta";
            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            ShowIcon = false;
            Font = new Font("Microsoft YaHei UI", 10);
            BackColor = Color.White;
            AutoScaleDimensions = new SizeF(96,96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(564,520);
            Caption("TEVI Fit",20,44,21,true).ForeColor = teal;
            Caption("原生高分辨率渲染    /    Windows · Steam    /    非官方",67,28,10,false);
            Caption("原版 TEVI 在 100% 渲染倍率下先以 720p 渲染，再放大显示。\n因此，即使调高显示分辨率，画面也可能依然模糊。",102,44,10,false);
            Caption("TEVI Fit 让游戏直接按所选的高分辨率渲染。\n文字和部分 UI 会明显更清晰，像素边缘也会更锐利。",151,44,10,true).ForeColor = teal;
            Caption("部分美术贴图和视频素材只有 720p，放大后仍可能模糊。\n本插件无法补回原始素材中缺失的细节。",200,44,10,false);
            Caption("游戏目录",249,25,10,true);
            folder.SetBounds(30,285,396,30);
            folder.AccessibleName = "游戏目录";
            Controls.Add(folder);
            browse = ActionButton("选择游戏",438,279,96,false);
            state = Caption("",343,27,11,true);
            hint = Caption("",377,66,10,false);
            install = ActionButton("安装插件",30,456,172,true);
            disable = ActionButton("停用插件",214,456,118,false);
            var close = ActionButton("关闭",438,456,96,false);
            close.Click += delegate { Close(); };
            CancelButton = close;
            browse.Click += delegate {
                using (var dialog = new OpenFileDialog { Title = "选择游戏目录中的 TEVI.exe", Filter = "TEVI|TEVI.exe" })
                    if (dialog.ShowDialog(this) == DialogResult.OK) folder.Text = Path.GetDirectoryName(dialog.FileName);
            };
            folder.TextChanged += delegate { Inspect(); };
            install.Click += delegate { Execute(false); };
            disable.Click += delegate { Execute(true); };
            FormClosing += delegate(object sender, FormClosingEventArgs e) {
                if (busy) { e.Cancel = true; if (client != null) client.CancelAsync(); }
            };
            AllowDrop = true;
            DragEnter += delegate(object sender, DragEventArgs e) {
                if (!busy && e.Data.GetDataPresent(DataFormats.FileDrop)) e.Effect = DragDropEffects.Copy;
            };
            DragDrop += delegate(object sender, DragEventArgs e) {
                if (!busy) folder.Text = ((string[])e.Data.GetData(DataFormats.FileDrop))[0];
            };
            if (File.Exists(path)) path = Path.GetDirectoryName(Path.GetFullPath(path));
            folder.Text = path;
            Inspect();
            ActiveControl = browse;
            ResumeLayout(true);
        }
        string Root()
        {
            string s = folder.Text.Trim().Trim('"');
            if (File.Exists(s) && String.Equals(Path.GetFileName(s),"TEVI.exe",StringComparison.OrdinalIgnoreCase))
                s = Path.GetDirectoryName(Path.GetFullPath(s));
            Check(Directory.Exists(s), "选择或拖入 TEVI.exe，也可以粘贴游戏目录。");
            return s;
        }
        void Status(string title, string info, bool error)
        {
            state.ForeColor = error ? Color.Sienna : teal;
            state.Text = title;
            hint.Text = info;
        }
        bool Online(Installation game)
        {
            return game.NeedsLoader && !File.Exists(Path.Combine(here,loader));
        }
        void Inspect()
        {
            install.Enabled = disable.Enabled = false;
            install.Text = "安装插件";
            try
            {
                Check(File.Exists(Path.Combine(here,"TEVIFit.dll")), "缺少 TEVIFit.dll，请完整解压安装包后运行。");
                var target = new Installation(Root());
                string version = target.Version();
                bool active = version == "0.5.1" && !target.NeedsLoader && File.Exists(Path.Combine(Root(),"winhttp.dll"));
                disable.Enabled = version != "";
                install.Enabled = !active;
                install.Text = active ? "已安装" : version != "" ? "更新插件" : target.Disabled ? "重新启用" : "安装插件";
                string title = version != "" ? "已安装 TEVI Fit " + version : target.Disabled ? "插件已停用" : "已找到 TEVI";
                string info = active ? "从 Steam 启动游戏，在画面设置中选择以下选项并应用。\n无边框全屏  ·  16:9 开启  ·  分辨率自动" :
                    Online(target) ? "安装时将从 GitHub 下载并校验 BepInEx 5。离线安装可将官方压缩包放在 Setup.exe 旁。" :
                    target.NeedsLoader ? "将校验并安装随附的 BepInEx 5 和插件。" : "将使用本机的 BepInEx 5，保留已有设置。";
                if (target.Migrating) info = "将备份并迁移旧 1800p 专版。" + info;
                Status(title,info,false);
            }
            catch (Exception ex) { Status("请检查安装位置",ex.Message,true); }
        }
        async void Execute(bool remove)
        {
            if (busy) return;
            if (remove && MessageBox.Show(this,"停用 TEVI Fit 并保留配置？从旧专版迁移的用户可能恢复到 1800p 专版。","停用插件",MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            busy = true;
            folder.Enabled = browse.Enabled = install.Enabled = disable.Enabled = false;
            string temp = null, error = null;
            try
            {
                Idle();
                var target = new Installation(Root());
                if (remove) target.Disable();
                else
                {
                    if (Online(target))
                    {
                        temp = Path.GetTempFileName();
                        Status("正在下载 BepInEx 5","下载完成后会校验文件。点击关闭可取消下载。",false);
                        ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                        using (client = new WebClient())
                        {
                            client.DownloadProgressChanged += delegate(object sender, DownloadProgressChangedEventArgs e) {
                                state.Text = "正在下载 BepInEx 5    " + e.ProgressPercentage + "%";
                            };
                            await client.DownloadFileTaskAsync(new Uri(url),temp);
                        }
                        client = null;
                        Idle();
                        target = new Installation(Root());
                    }
                    target.Install(temp);
                }
            }
            catch (OperationCanceledException) { error = "下载已取消。"; }
            catch (WebException) { error = "下载失败。请重试，或按使用说明下载 " + loader + " 放在安装器旁。"; }
            catch (Exception ex) { error = ex.Message; }
            finally
            {
                client = null;
                busy = false;
                folder.Enabled = browse.Enabled = true;
                if (temp != null) try { File.Delete(temp); } catch (IOException) { } catch (UnauthorizedAccessException) { }
                Inspect();
                if (error != null) Status("操作未完成",error,true);
                else if (remove) Status("已停用 TEVI Fit","配置和备份已保留。需要时可在这里重新启用。",false);
            }
        }
    }
}
