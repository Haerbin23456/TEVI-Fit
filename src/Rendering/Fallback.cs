using UnityEngine;
public static partial class TeviFit
{

    // Normalized compatibility slots only. Hooks resolves the actual game indices by enum name.
    public const int FallbackSettingsLength = 26, RenderScaleSlot = 24;
    public static readonly int[] FallbackSlots = { 20, 21, 22, RenderScaleSlot };
    public delegate void DesktopReader(bool exclusive, ref int width, ref int height);
    public static DesktopReader ResolveDesktop;

    public static void Desktop(out int width, out int height)
    {
        var current = Screen.currentResolution;
        width = current.width;
        height = current.height;
        if (ResolveDesktop != null)
            ResolveDesktop(Screen.fullScreenMode == FullScreenMode.ExclusiveFullScreen, ref width, ref height);
    }

    static int[] active;
    public static float PreviewWidth()
    {
        int n = Target(active);
        return n != 0 && active[RenderScaleSlot] == 10 ? n * 16 : 1280;
    }
    public static float PreviewHeight()
    {
        int n = Target(active);
        return n != 0 && active[RenderScaleSlot] == 10 ? n * 9 : 720;
    }
    // Largest exact 16:9 rectangle in the current desktop. Limit automatic GPU cost to UHD.
    public static int Units(int w, int h, int limit)
    {
        if (w < 1280 || h < 720 || limit < 1280)
            return 0;
        int n = w / 16;
        if (h / 9 < n)
            n = h / 9;
        if (n > 240)
            n = 240;
        if (limit / 16 < n)
            n = limit / 16;
        return n;
    }
    public static int Target(int[] s)
    {
        if (s == null || s.Length < FallbackSettingsLength || s[20] != 0 || s[21] != 1 || s[22] != 10)
            return 0;
        int width, height;
        Desktop(out width, out height);
        return Units(width, height, SystemInfo.maxTextureSize);
    }
    public static int Mode(int[] s, int query)
    {
        int n = Target(s);
        if (n == 0)
            return -1;
        if (query == 1)
            return 16 * n;
        if (query == 2)
            return 9 * n;
        Screen.SetResolution(16 * n, 9 * n, FullScreenMode.FullScreenWindow);
        Debug.Log("[TEVI Fit] request " + (16 * n) + "x" + (9 * n));
        return 0;
    }
    public static bool Startup(int[] s, bool old)
    {
        return old || Target(s) > 0;
    }

    public static void Prepare(int[] s)
    {
        active = s;
        int n = Target(s);
        ApplyPlan(RenderPlan.Fallback(n, n > 0 && s[RenderScaleSlot] == 10));
    }

}
