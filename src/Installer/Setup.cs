using System;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Collections.Generic;
[assembly: System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.6.2")]
partial class Setup
{
    const string loader = "BepInEx_win_x64_5.4.23.6.zip";
    const string checksum = "6C57A714A892EFB4E9E1FEF63D608A3391F30EC984031C465404E4EE381A0755";
    const string legacy = "A76EBFFC842B953B210FE757DACDB386E5B456C01CB78989D367C762BC492E0F";
    const string stock = "BA08C9AB42A1AF79958EC597E24B2B688126DE2895CEE12300734F2617BE7A95";
    const string PluginFile = "TEVIFit.dll";
    const string SourceArchive = "UnityDoorstop-4.6.0.zip";
    static Stream Resource(string name)
    {
        var stream = typeof(Setup).Assembly.GetManifestResourceStream(name);
        Check(stream != null, "安装器缺少内置文件 " + name + "，请重新下载。");
        return stream;
    }
    static string Digest(Stream stream)
    {
        using (var sha = SHA256.Create())
            return BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "");
    }
    static string Hash(string path)
    {
        using (var stream = File.OpenRead(path)) return Digest(stream);
    }
    static string ResourceHash(string name)
    {
        using (var stream = Resource(name)) return Digest(stream);
    }
    static void WritePlugin(string path)
    {
        using (var source = Resource(PluginFile))
        using (var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write))
            source.CopyTo(output);
    }
    static void Check(bool ok, string msg)
    {
        if (!ok)
            throw new Exception(msg);
    }
    static void Idle()
    {
        Check(Process.GetProcessesByName("TEVI").Length == 0, "请保存并退出游戏。");
    }
    static void Move(string a, string b)
    {
        Idle();
        File.Move(a, b);
    }
    static void Swap(string path, string from, string backup)
    {
        Idle();
        string tmp = path + "." + Guid.NewGuid() + ".tmp";
        try
        {
            if (from == null) WritePlugin(tmp); else File.Copy(from, tmp);
            File.Replace(tmp, path, backup);
        }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }

    // The .fit03 names are part of the on-disk migration contract.
    sealed class Installation
    {
        readonly string root, dll, previous, plugin, proxy, off, marker, current;
        string path(string relative)
        {
            return Path.Combine(root, relative);
        }
        public Installation(string location)
        {
            root = Path.GetFullPath(location);
            dll = path(@"TEVI_Data\Managed\Assembly-CSharp.dll");
            previous = dll + ".fit03.previous";
            plugin = path(@"BepInEx\plugins\TEVIFit\TEVIFit.dll");
            proxy = path("winhttp.dll");
            off = proxy + ".fit03.disabled";
            marker = path(@"BepInEx\.tevifit03-loader");
            Check(File.Exists(path("TEVI.exe")) && File.Exists(dll), "请选择含 TEVI.exe 的游戏目录。");
            current = Hash(dll);
            Console.WriteLine(root);
        }
        public bool NeedsLoader { get { return !File.Exists(proxy) && !(File.Exists(off) && File.Exists(marker)); } }
        public bool Migrating { get { return current == legacy; } }
        public bool Disabled { get { return File.Exists(plugin + ".disabled"); } }
        public string Version()
        {
            if (!File.Exists(plugin)) return "";
            string hash = Hash(plugin);
            if (hash == ResourceHash(PluginFile)) return "0.5.2";
            if (hash == "DF1A479B382D3D3133FE79E00160CCD34E397539FF18C434712DFE36621318C4") return "0.5.1";
            if (hash == "999D90294E9AD9FC254980D1A54C39BB86081F3A6CA53752FEABD44F580D942E") return "0.5.0";
            if (hash == "BDE3A8291F82592D30145B0E5A727536F7CDCFD0E0C9DDB2E88F3C9DBEB31E47") return "0.4.0";
            if (hash == "7DBB2CA5FC261CF5B90F06B518224083A8C3A4F7A91F295B922CB70429843473") return "0.4.1";
            throw new Exception("发现其他版本的 TEVIFit.dll。请用原安装器停用后再试。");
        }
        public void Disable()
        {
            string disabled = plugin + ".disabled";
            if (File.Exists(plugin))
            {
                Version(); // Only the bundled build and recognized releases can be disabled.
                if (File.Exists(disabled) && Hash(disabled) != Hash(plugin))
                    disabled = plugin + "." + Hash(plugin) + ".disabled";
                if (File.Exists(disabled))
                {
                    Check(Hash(disabled) == Hash(plugin), "存在其他禁用文件。");
                    File.Delete(disabled);
                }
                Move(plugin, disabled);
            }
            if (File.Exists(marker) && File.Exists(proxy) && Hash(proxy) == File.ReadAllText(marker) && !File.Exists(off)
             && Directory.GetFiles(path(@"BepInEx\plugins"), "*.dll", SearchOption.AllDirectories).Length == 0
             && (!Directory.Exists(path(@"BepInEx\patchers")) || Directory.GetFiles(path(@"BepInEx\patchers"), "*.dll", SearchOption.AllDirectories).Length == 0))
            {
                Move(proxy, off);
                Console.WriteLine("已停用本工具安装的加载器。");
            }
            if (current == stock && File.Exists(previous) && Hash(previous) == legacy && !File.Exists(proxy))
            {
                Swap(dll, previous, null);
                Console.WriteLine("已恢复原来的 1800p 专版。");
            }
            Console.WriteLine("TEVI Fit 已停用。保留配置与备份。");

        }
        void ExtractLoader(string core, List<string> added)
        {
            using (var stream = Resource(loader))
            using (var z = new ZipArchive(stream, ZipArchiveMode.Read))
            {
                foreach (var e in z.Entries)
                {
                    string name = e.FullName.Replace('/', '\\');
                    if (e.Name.Length == 0 || !(name.StartsWith(@"BepInEx\core\") || name == "doorstop_config.ini" || name == ".doorstop_version" || name == "winhttp.dll"))
                        continue;
                    var target = name == "winhttp.dll" ? off : path(name);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    e.ExtractToFile(target);
                    added.Add(target);
                }
            }
            Check(File.Exists(core) && File.Exists(off), "加载器文件不全。");
            File.WriteAllText(marker, Hash(off));
            added.Add(marker);

        }
        public void Install()
        {
            if (File.Exists(dll + ".tevifit.bak.txt"))
                Check(current != File.ReadAllText(dll + ".tevifit.bak.txt").Trim(), "请用原安装器先卸载 0.1/0.2。");
            string version = Version();
            bool old = current == legacy;
            if (old)
            {
                Check(Hash(dll + ".native1800.original") == stock, "原始备份校验不通过。");
                if (File.Exists(previous))
                    Check(Hash(previous) == legacy, "迁移备份不匹配。");
            }
            bool existing = File.Exists(proxy), resume = !existing && File.Exists(off) && File.Exists(marker);
            string core = path(@"BepInEx\core\BepInEx.dll");
            if (existing || resume)
            {
                Check(File.Exists(core) && File.Exists(path(@"BepInEx\core\0Harmony.dll")) && System.Reflection.AssemblyName.GetAssemblyName(core).Version.Major == 5, "加载器不兼容，未覆盖。");
                if (resume)
                    Check(Hash(off) == File.ReadAllText(marker), "加载器备份不匹配。");
            }
            else
            {
                Check(!Directory.Exists(path("BepInEx")) && !File.Exists(path("doorstop_config.ini")) && !File.Exists(path(".doorstop_version")) && !File.Exists(off), "已有加载器文件，请手动核对。");
                Check(ResourceHash(loader) == checksum, "内置加载器校验失败，请重新下载安装器。");
            }

            Deploy(existing, resume, old, core, version);
        }
        void Deploy(bool existing, bool resume, bool old, string core, string version)
        {
            var added = new List<string>();
            bool swapped = false, reactivated = false;
            string backup = null;
            Idle();
            try
            {
                if (!existing && !resume)
                {
                    ExtractLoader(core, added);
                }
                if (old)
                {
                    Check(Hash(dll) == legacy, "游戏版本发生变化。");
                    Swap(dll, dll + ".native1800.original", File.Exists(previous) ? null : previous);
                    swapped = true;
                }
                if (version != "" && version != "0.5.2")
                {
                    Check(Version() == version, "插件已变化，请重新打开安装器。");
                    string saved = plugin + "." + version + "." + Guid.NewGuid() + ".bak";
                    Swap(plugin, null, saved);
                    backup = saved;
                }
                else if (!File.Exists(plugin))
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(plugin));
                    WritePlugin(plugin);
                    added.Add(plugin);
                }
                Check(Hash(plugin) == ResourceHash(PluginFile), "插件校验失败。");
                if (!existing)
                {
                    Move(off, proxy);
                    reactivated = true;
                }
                Console.WriteLine("TEVI Fit 0.5.2 已就绪。照常从 Steam 启动。");
            }
            catch
            {
                if (reactivated)
                    Move(proxy, off);
                if (backup != null) Swap(plugin, backup, null);
                if (swapped && Hash(dll) == stock && Hash(previous) == legacy)
                    Swap(dll, previous, null);
                foreach (var f in added)
                    if (File.Exists(f))
                        File.Delete(f);
                throw;
            }
        }

    }
    static void Run(string root, string action)
    {
        Idle();
        if (File.Exists(root))
            root = Path.GetDirectoryName(Path.GetFullPath(root));
        var target = new Installation(root);
        if (action == "remove")
            target.Disable();
        else if (action == "install")
            target.Install();
        else
            throw new Exception("已取消。");
    }
    [STAThread]
    static int Main(string[] args)
    {
        try
        {
            if (args.Length >= 2) Run(args[0], args[1]);
            else ShowSetup(args.Length == 1 ? args[0] : null);
            return 0;
        }
        catch (Exception ex)
        {
            if (args.Length >= 2) Console.Error.WriteLine(ex.Message);
            else System.Windows.MessageBox.Show(ex.Message, "TEVI Fit");
            return 1;
        }
    }
}
