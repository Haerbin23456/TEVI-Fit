using System;
using UnityEngine;
namespace UnityEngine
{
    public struct Resolution
    {
        public int width, height;
    }
    public class RenderTexture
    {
        public int width, height;
    }
    public enum FullScreenMode
    {
        ExclusiveFullScreen, FullScreenWindow, MaximizedWindow, Windowed
    }
    public static class Screen
    {
        public static Resolution currentResolution; public static int width, height; public static FullScreenMode fullScreenMode;
        public static void SetResolution(int w, int h, FullScreenMode m)
        {
            width = w;
            height = h;
            fullScreenMode = m;
        }
    }
    public static class SystemInfo
    {
        public static int maxTextureSize = 16384;
    }
    public static class Debug
    {
        public static string last; public static void Log(string s)
        {
            last = s;
        }
    }
}
class Test
{
    static int count;
    static void Eq(bool ok)
    {
        count++;
        if (!ok)
            throw new Exception("Test " + count);
    }
    static void Main()
    {
        var s = new int[51];
        s[21] = 1;
        s[22] = 10;
        s[24] = 10;
        foreach (string pair in "1280x720 1280x800 1366x768 1440x900 1536x864 1600x900 1920x1080 1920x1200 2048x1536 2160x1440 2256x1504 2560x1080 2560x1440 2560x1600 2880x1800 3000x2000 3072x1920 3200x2000 3440x1440 3840x1600 3840x2160 3840x2400 4096x2160 5120x1440 5120x2880 7680x4320 1024x768 1080x1920".Split(' '))
        {
            var z = pair.Split('x');
            int w = int.Parse(z[0]), h = int.Parse(z[1]);
            Screen.currentResolution = new Resolution { width = w, height = h };
            int n = TeviFit.Target(s);
            if (w < 1280 || h < 720)
            {
                Eq(n == 0 && TeviFit.Mode(s, 0) == -1);
                Console.WriteLine(pair + " fallback");
                continue;
            }
            Eq(TeviFit.Startup(s, false));
            Eq(n == Math.Min(240, Math.Min(w / 16, h / 9)));
            Eq(TeviFit.Mode(s, 1) == n * 16 && TeviFit.Mode(s, 2) == n * 9);
            TeviFit.Prepare(s);
            Eq(TeviFit.Mode(s, 0) == 0);
            Eq(TeviFit.PreviewWidth() == Screen.width && TeviFit.PreviewHeight() == Screen.height);
            Eq(TeviFit.Width() == Screen.width && TeviFit.Height() == Screen.height);
            Eq(Screen.width * 9 == Screen.height * 16 && Screen.width <= w && Screen.height <= h);
            var rt = new RenderTexture { width = Screen.width, height = Screen.height };
            for (int j = 0; j < 90; j++)
                TeviFit.Observe(rt);
            Eq(Debug.last.Contains("outputMatch=True"));
            int height = Screen.height;
            int down = TeviFit.Down(height);
            double ratio = (height >> down) / 360.0;
            foreach (float size in new float[] { 0.0f, 0.1f, 1, 2, 3 })
            {
                double b = TeviFit.Kernel(size, (float)ratio);
                double before = (size * size + (size + 2) * (size + 2));
                double after = (b * b + (b + 2) * (b + 2)) / (ratio * ratio);
                Eq(Math.Abs(after / before - 1) < 0.00001);
            }
            Eq(TeviFit.BlurDim(Screen.width, 1280) / 2 == 640 && TeviFit.BlurDim(height, 720) / 2 == 360);
            for (int step = 0; step < 27; step++)
            {
                float f = 0.02f + step * 0.0333f;
                Eq((int)(TeviFit.BaseWidth(f, false) * f) == (int)(1280f * f));
                Eq((int)(TeviFit.BaseHeight(f, false) * f) == (int)(720f * f));
            }
            Eq(TeviFit.BaseWidth(1, false) == Screen.width && TeviFit.BaseHeight(1, false) == height);
            Eq(TeviFit.BaseWidth(0.5f, true) == Screen.width);

            Console.WriteLine(pair + " " + Screen.width + "x" + Screen.height);
            s[24] = 15;
            Eq(TeviFit.PreviewWidth() == 1280 && TeviFit.PreviewHeight() == 720);
            TeviFit.Prepare(s);
            Eq(TeviFit.BlurDim(1920, 1280) == 1920);
            Eq(TeviFit.Width() * 1.5f == 1920 && TeviFit.Height() * 1.5f == 1080);
            s[24] = 10;
            foreach (int k in new[] { 20, 21, 22 })
            {
                int old = s[k];
                s[k] = k == 20 ? 1 : 0;
                TeviFit.Prepare(s);
                Eq(TeviFit.Mode(s, 0) == -1 && TeviFit.Width() == 1280);
                s[k] = old;
            }
        }
        Eq(TeviFit.Units(3200, 2000, 2048) == 128);
        Eq(TeviFit.Units(0, 0, 0) == 0);
        Eq(TeviFit.MaskBase("Fade Event Blur") == 0);
        Eq(TeviFit.MaskBase("Save Menu Blur") == 10);
        Eq(TeviFit.MaskBase("Title Blur Blur") == 3);
        Eq(TeviFit.MaskBase("UI Chapter Blur Background") == 2.125f);
        // Reproduce the reported 1080p -> window -> 640x360 feedback loop.
        TeviFit.ResolveDesktop = delegate(bool exclusive, ref int w, ref int h) { w = 3200; h = 2000; };
        foreach (int reported in new[] { 1920, 1744, 640, 640, 3200 })
        {
            Screen.currentResolution = new Resolution { width = reported, height = reported * 9 / 16 };
            Eq(TeviFit.Target(s) == 200);
        }
        TeviFit.NativeSize(3200, 1800, true, 1, 8192);
        var frame = new RenderTexture { width = 3200, height = 1800 };
        foreach (int stuck in new[] { 1920, 3200 })
        {
            TeviFit.RequestOutput(3200, 1800, FullScreenMode.FullScreenWindow);
            Screen.width = stuck;
            Screen.height = stuck == 1920 ? 1080 : 2000;
            for (int i = 0; i < 29; i++) TeviFit.Observe(frame);
            Eq(Screen.height != 1800);
            TeviFit.Observe(frame);
            Eq(Screen.width == 3200 && Screen.height == 1800);
            Screen.height = 2000;
            for (int i = 0; i < 150; i++) TeviFit.Observe(frame);
            Eq(Screen.height == 2000);
        }
        TeviFit.RequestOutput(3200, 1800, FullScreenMode.FullScreenWindow);
        TeviFit.RequestOutput(1920, 1080, FullScreenMode.Windowed);
        for (int i = 0; i < 60; i++) TeviFit.Observe(frame);
        Eq(Screen.width == 1920 && Screen.fullScreenMode == FullScreenMode.Windowed);
        Console.WriteLine("PASS " + count);
    }
}
