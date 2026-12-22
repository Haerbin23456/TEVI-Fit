using System;
using System.IO;
using System.Reflection;
using System.Runtime.Serialization;
using TeviFitMod;
using Game;
class MenuTest
{
    static int count;
    static void Eq(bool pass)
    {
        if (!pass)
            throw new Exception("failed " + count);
        count++;
    }
    static void Main(string[] args)
    {
        AppDomain.CurrentDomain.AssemblyResolve += delegate (object sender, ResolveEventArgs e)
        {
            string file = Path.Combine(args[0], new AssemblyName(e.Name).Name + ".dll");
            return File.Exists(file) ? Assembly.LoadFrom(file) : null;
        };
        Run();
    }
    static void Run()
    {
        string path = Path.GetFullPath("menu-" + Guid.NewGuid().ToString("N") + ".cfg");
        var cf = new BepInEx.Configuration.ConfigFile(path, false);
        typeof(Hooks).GetField("cfg", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, cf);
        Hooks.Log = Console.WriteLine;
        Hooks.Enabled = k => true;
        Hooks.Start(typeof(SettingManager).Assembly);
        var sm = (SettingManager)FormatterServices.GetUninitializedObject(typeof(SettingManager));
        var values = new int[51];
        values[21] = 1;
        values[22] = 6;
        values[24] = 20;
        typeof(SettingManager).GetField("settingValues", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(sm, values);
        SettingManager.Instance = sm;
        var key = SettingName.S_VIDEO_FULLSCREEN_SIZE;
        var fx = SettingName.S_VIDEO_RENDERSCALE_SLIDE;
        var apply = typeof(Hooks).GetMethod("Apply", BindingFlags.Static | BindingFlags.NonPublic);
        apply.Invoke(null, new object[] { sm, false });
        Eq(Hooks.Factor(2f) == 1f);
        Eq(TeviFit.Width() == 3200 && TeviFit.Height() == 1800);
        Eq(sm.RenewDisplayMode(1) == 3200 && sm.RenewDisplayMode(2) == 1800);
        int max = Hooks.VMax(sm, key);
        Eq(max > 5);
        int last = 0;
        for (int i = 0; i <= max; i++)
        {
            Hooks.VSet(sm, key, i);
            Eq(Hooks.VGet(sm, key) == i);
            Eq(Hooks.VQuery(sm, 1) != last);
            last = Hooks.VQuery(sm, 1);
            Eq(values[22] == 6);
            if (sm.RenewDisplayMode(1) == 1920)
            {
                Hooks.VSet(sm, fx, 0);
                Hooks.VSave(sm);
                apply.Invoke(null, new object[] { sm, false });
                Eq(File.ReadAllText(path).Contains("Resolution = 1920x1080"));
                Eq(File.ReadAllText(path).Contains("RestoreEffects = false"));
                Eq(TeviFit.Width() == 1920 && TeviFit.Height() == 1080);
                Eq(TeviFit.BaseHeight(.02f, false) == 1080);
            }
        }
        Hooks.VSet(sm, fx, 1);
        Hooks.VLoad(sm);
        Eq(Hooks.VGet(sm, fx) == 0);
        Eq(sm.RenewDisplayMode(1) == 1920 && values[24] == 20);
        Hooks.VSet(sm, key, 0);
        Hooks.VSet(sm, fx, 1);
        Hooks.VSave(sm);
        apply.Invoke(null, new object[] { sm, false });
        Eq(TeviFit.Width() == 3200 && TeviFit.BaseHeight(.02f, false) == 720);
        TeviFit.ResolveDesktop = delegate(bool exclusive, ref int w, ref int h) { w = 2560; h = 1600; };
        foreach (int mode in new[] { 0, 2, 0, 2, 0 })
        {
            Hooks.VSet(sm, SettingName.S_VIDEO_SCREENMODE, mode);
            apply.Invoke(null, new object[] { sm, false });
            int width = mode == 2 ? 2528 : 2560;
            Eq(sm.RenewDisplayMode(1) == width && TeviFit.Width() == width);
            Eq(sm.RenewDisplayMode(2) == width / 16 * 9 && TeviFit.Height() == width / 16 * 9);
            Eq(Hooks.VMax(sm, key) > 5);
        }
        TeviFit.ResolveDesktop = null;
        Hooks.VSet(sm, SettingName.S_VIDEO_FULLSCREEN_169, 0);
        Eq(sm.RenewDisplayMode(2) == 2000);
        Hooks.VSet(sm, SettingName.S_VIDEO_SCREENMODE, 2);
        Eq(sm.RenewDisplayMode(1) < 3200);
        Eq(File.ReadAllText(path).Contains("Resolution = Auto"));
        var screen = (GemaSettingScreen)FormatterServices.GetUninitializedObject(typeof(GemaSettingScreen));
        var items = new System.Collections.Generic.List<GemaSettingSlot>();
        for (int j = 0; j < 51; j++)
        {
            var slot = (GemaSettingSlot)FormatterServices.GetUninitializedObject(typeof(GemaSettingSlot));
            typeof(GemaSettingSlot).GetField("settingName", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(slot, (SettingName)j);
            items.Add(slot);
        }
        var fld = typeof(GemaSettingScreen).GetField("selected", BindingFlags.NonPublic | BindingFlags.Instance);
        typeof(GemaSettingScreen).GetField("settingList", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(screen, items);
        Hooks.SelectSlot(screen, 22);
        Hooks.SelectSlot(screen, 23);
        Eq((byte)fld.GetValue(screen) == 24);
        Hooks.SelectSlot(screen, 23);
        Eq((byte)fld.GetValue(screen) == 22);
        for (byte j = 47; j <= 50; j++)
        {
            Hooks.SelectSlot(screen, j);
            Eq((byte)fld.GetValue(screen) == j);
        }
        Console.WriteLine("PASS menu " + count);
    }
}
