using System;
using System.IO;
using System.Windows.Controls;
using System.Windows;
using System.Windows.Media;
using System.Windows.Markup;
using System.Collections.Generic;
using Microsoft.Win32;

partial class Setup
{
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
        var app = new Application();
        app.Run(new Window(path ?? Detect()));
    }

    sealed class Window : System.Windows.Window
    {
        readonly TextBox folder;
        readonly TextBlock state, hint;
        readonly Button install, disable, browse, close;
        readonly Border notice;
        readonly Grid layout;
        bool busy;
        static SolidColorBrush ColorBrush(string hex)
        {
            return new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        }
        public Window(string path)
        {
            Title = "TEVI Fit   ·   0.5.2 Beta";
            FontFamily = new FontFamily("Microsoft YaHei UI");
            FontSize = 15;
            Foreground = ColorBrush("#173640");
            UseLayoutRounding = true;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;
            SizeToContent = SizeToContent.Height;
            Width = 664;
            MinWidth = 480;
            MaxHeight = SystemParameters.WorkArea.Height;
            using (var stream = typeof(Setup).Assembly.GetManifestResourceStream("Window.xaml"))
                layout = (Grid)XamlReader.Load(stream);
            Content = layout;
            folder = (TextBox)layout.FindName("Folder");
            state = (TextBlock)layout.FindName("State");
            hint = (TextBlock)layout.FindName("Hint");
            install = (Button)layout.FindName("Install");
            disable = (Button)layout.FindName("Disable");
            browse = (Button)layout.FindName("Browse");
            close = (Button)layout.FindName("CloseButton");
            notice = (Border)layout.FindName("Notice");
            var link = (System.Windows.Documents.Hyperlink)layout.FindName("Project");
            ((System.Windows.Documents.Hyperlink)layout.FindName("Licenses")).Click += delegate { Licenses(); };
            link.Click += delegate {
                const string url = "https://github.com/Haerbin23456/TEVI-Fit";
                try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
                catch (System.ComponentModel.Win32Exception)
                {
                    MessageBox.Show(this, "无法打开默认浏览器，请手动访问\n" + url, "TEVI Fit");
                }
            };
            close.Click += delegate { Close(); };
            browse.Click += delegate {
                var dialog = new OpenFileDialog { Title = "选择游戏目录中的 TEVI.exe", Filter = "TEVI|TEVI.exe" };
                if (dialog.ShowDialog(this) == true) folder.Text = Path.GetDirectoryName(dialog.FileName);
            };
            install.Click += delegate { Execute(false); };
            disable.Click += delegate { Execute(true); };
            Closing += delegate(object sender, System.ComponentModel.CancelEventArgs e) {
                if (busy) e.Cancel = true;
            };
            AllowDrop = true;
            PreviewDragOver += delegate(object sender, DragEventArgs e) {
                if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                e.Effects = busy ? DragDropEffects.None : DragDropEffects.Copy;
                e.Handled = true;
            };
            PreviewDrop += delegate(object sender, DragEventArgs e) {
                if (busy || !e.Data.GetDataPresent(DataFormats.FileDrop)) return;
                var files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files.Length > 0) folder.Text = files[0];
                e.Handled = true;
            };
            if (File.Exists(path)) path = Path.GetDirectoryName(Path.GetFullPath(path));
            folder.Text = path;
            folder.TextChanged += delegate { Inspect(); };
            Inspect();
        }
        void Actions(bool active, bool installed)
        {
            disable.Visibility = installed ? Visibility.Visible : Visibility.Collapsed;
            disable.IsEnabled = installed;
            install.Visibility = active ? Visibility.Collapsed : Visibility.Visible;
            close.Content = active ? "完成" : "关闭";
            close.Style = (Style)layout.FindResource(active ? (object)"Primary" : typeof(Button));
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
            notice.Background = ColorBrush(error ? "#FFF5E5" : "#E7F7F3");
            state.Foreground = ColorBrush(error ? "#944511" : "#006B61");
            state.Text = title;
            hint.Text = info;
        }
        static string ReadText(string name)
        {
            using (var reader = new StreamReader(Resource(name))) return reader.ReadToEnd();
        }
        void Licenses()
        {
            var dialog = new System.Windows.Window {
                Owner = this, Title = "TEVI Fit · 开源许可", Width = 640, Height = 480,
                WindowStartupLocation = WindowStartupLocation.CenterOwner
            };
            var panel = new DockPanel { Margin = new Thickness(14) };
            var save = new Button { Content = "保存 UnityDoorstop 4.6.0 源码", Padding = new Thickness(12,7,12,7),
                HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0,10,0,0) };
            save.Click += delegate {
                var pick = new SaveFileDialog { FileName = SourceArchive, Filter = "ZIP|*.zip" };
                if (pick.ShowDialog(dialog) != true) return;
                try
                {
                    using (var input = Resource(SourceArchive))
                    using (var output = pick.OpenFile()) input.CopyTo(output);
                }
                catch (Exception ex) { MessageBox.Show(dialog, ex.Message, "保存失败"); }
            };
            DockPanel.SetDock(save, Dock.Bottom);
            panel.Children.Add(save);
            panel.Children.Add(new TextBox {
                Text = ReadText("LICENSE") + "\n\n" + ReadText("THIRD-PARTY-NOTICES.txt"),
                IsReadOnly = true, TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Padding = new Thickness(10)
            });
            dialog.Content = panel;
            dialog.ShowDialog();
        }
        void Inspect()
        {
            Actions(false, false);
            install.IsEnabled = disable.IsEnabled = false;
            install.Content = "安装插件";
            try
            {
                var target = new Installation(Root());
                string version = target.Version();
                bool active = version == "0.5.2" && !target.NeedsLoader && File.Exists(Path.Combine(Root(),"winhttp.dll"));
                Actions(active, version != "");
                install.IsEnabled = !active;
                install.Content = active ? "已安装" : version != "" ? "更新插件" : target.Disabled ? "重新启用" : "安装插件";
                string title = version != "" ? "已安装 TEVI Fit " + version : target.Disabled ? "插件已停用" : "已找到 TEVI";
                string info = active ? "从 Steam 启动游戏，在画面设置中选择以下选项并应用。\n无边框全屏  ·  16:9 开启  ·  分辨率自动" :
                    target.NeedsLoader ? "安装器已内置 BepInEx 5 和 TEVI Fit，无需联网。" : "将使用本机的 BepInEx 5，保留已有设置。";
                if (target.Migrating) info = "将备份并迁移旧 1800p 专版。" + info;
                Status(title,info,false);
            }
            catch (Exception ex) { Status("请检查安装位置",ex.Message,true); }
        }
        void Execute(bool remove)
        {
            if (busy) return;
            if (remove && MessageBox.Show(this,"停用 TEVI Fit 并保留配置？从旧专版迁移的用户可能恢复到 1800p 专版。","停用插件",MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
            busy = true;
            folder.IsEnabled = browse.IsEnabled = install.IsEnabled = disable.IsEnabled = false;
            string error = null;
            try
            {
                Idle();
                var target = new Installation(Root());
                if (remove) target.Disable();
                else target.Install();
            }
            catch (Exception ex) { error = ex.Message; }
            finally
            {
                busy = false;
                folder.IsEnabled = browse.IsEnabled = true;
                Inspect();
                if (error != null) Status("操作未完成",error,true);
                else if (remove) Status("已停用 TEVI Fit","配置和备份已保留。需要时可在这里重新启用。",false);
            }
        }
    }
}
