using System;
using TeviFitMod;
class TestChoices
{
    static int count;
    static void Check(bool ok)
    {
        count++;
        if (!ok)
            throw new Exception("check " + count);
    }
    static void Main()
    {
        var modes = new[] { new Size(1280, 720), new Size(1280, 720), new Size(1920, 1080), new Size(1920, 1200), new Size(2560, 1440), new Size(3200, 2000) };
        foreach (var s in new[] { new Size(1280, 720), new Size(1280, 800), new Size(1366, 768), new Size(1440, 900), new Size(1920, 1080), new Size(1920, 1200), new Size(2560, 1440), new Size(2880, 1800), new Size(3200, 2000), new Size(3440, 1440), new Size(3840, 2160), new Size(5120, 1440), new Size(7680, 4320) })
        {
            for (int m = 0; m < 3; m++)
            foreach (bool wide in new[] { true, false })
            {
                var c = new Choices(s.W, s.H, 16384, m, wide, modes);
                Check(c.Max >= 1);
                Check(c.Index("9000x5000") == 0);
                var draft = new Draft();
                for (int i = 0; i <= c.Max; i++)
                {
                    var x = c.At(i);
                    Check(x.W <= s.W && x.H <= s.H && x.W <= 3840 && x.H <= 2160);
                    Check(!(m == 2 || wide) || x.Wide);
                    Check(c.Index(c.Key(i)) == i);
                    if (m == 1)
                        Check(Array.Exists(modes, z => z.Key == x.Key));
                    draft.Pick(c, i);
                    draft.PendingEffects = false;
                    draft.Reset();
                    Check(draft.PendingEffects && draft.PendingResolution == "Auto");
                    draft.Pick(c, i);
                    draft.Commit();
                    draft.Pick(c, 0);
                    draft.Reset();
                    Check(draft.Index(c) == i);
                    draft = new Draft();
                }
                if (m == 0 && wide)
                    Console.WriteLine(s.Key + " -> " + c.At(0).Key);
            }
        }
        Console.WriteLine("PASS choices " + count);
    }
}
