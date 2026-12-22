using UnityEngine;
public static partial class TeviFit
{
    static bool reduced;
    static void CheckAnimation(RenderTexture rt)
    {
        if (!plan.TrackTransitions || rt == null)
            return;
        if (!reduced && rt.width < plan.RenderWidth / 2)
        {
            reduced = true;
            Debug.Log("[TEVI Fit] reduced " + rt.width + "x" + rt.height);
        }
        else if (reduced && rt.width == Width() && rt.height == Height())
        {
            reduced = false;
            Debug.Log("[TEVI Fit] restored " + rt.width + "x" + rt.height);
        }
    }

#if GAME
    static UnityEngine.UI.Image[] portraits;
    static UnityEngine.UI.Image level;
    static int menuWait;
    public static void Menu(UnityEngine.UI.Image[] list, UnityEngine.UI.Image badge)
    {
        portraits = list;
        level = badge;
        menuWait = 30;
    }
    static void Inspect(UnityEngine.UI.Image image)
    {
        if (image == null || !image.isActiveAndEnabled || image.sprite == null || image.canvas == null)
            return;
        Canvas root = image.canvas.rootCanvas;
        Camera cam = root.worldCamera;
        if (cam == null && root.renderMode != RenderMode.ScreenSpaceOverlay)
            return;
        Vector3[] points = new Vector3[4];
        image.rectTransform.GetWorldCorners(points);
        Vector2 p = RectTransformUtility.WorldToScreenPoint(cam, points[0]);
        Vector2 q = RectTransformUtility.WorldToScreenPoint(cam, points[2]);
        Sprite sprite = image.sprite;
        Debug.Log("[TEVI Fit] UI " + image.name + " source=" + sprite.rect.width + "x" + sprite.rect.height + " bounds=" + Mathf.RoundToInt(Mathf.Abs(q.x - p.x)) + "x" + Mathf.RoundToInt(Mathf.Abs(q.y - p.y)) + " filter=" + sprite.texture.filterMode);
    }
    public static void Tick()
    {
        Masks();
        ReportMenu();
    }
    static void ReportMenu()
    {
        if (menuWait <= 0 || --menuWait != 0)
            return;
        try
        {
            Inspect(level);
            if (portraits != null)
            foreach (var x in portraits)
                Inspect(x);
        }
        catch (System.Exception) { Debug.Log("[TEVI Fit] UI sample unavailable"); }
        level = null;
        portraits = null;
    }
#endif

    // Unity can leave the previous framebuffer active after exiting exclusive mode.
    // Only retry an explicit borderless request once. A newer request supersedes it.
    static int retryFrames, pendingWidth, pendingHeight;
    public static void RequestOutput(int width, int height, FullScreenMode mode)
    {
        retryFrames = 0;
        Screen.SetResolution(width, height, mode);
        if (mode != FullScreenMode.FullScreenWindow)
            return;
        pendingWidth = width;
        pendingHeight = height;
        retryFrames = 30;
    }
    static void VerifyBorderless()
    {
        if (retryFrames <= 0 || --retryFrames != 0 ||
            Screen.fullScreenMode != FullScreenMode.FullScreenWindow ||
            !plan.Matches(pendingWidth, pendingHeight) ||
            (Screen.width == pendingWidth && Screen.height == pendingHeight))
            return;
        int w, h;
        Desktop(out w, out h);
        if (w < pendingWidth || h < pendingHeight)
            return;
        Debug.Log("[TEVI Fit] Retrying borderless " + pendingWidth + "x" + pendingHeight);
        Screen.SetResolution(pendingWidth, pendingHeight, FullScreenMode.FullScreenWindow);
        wait = 90;
    }

    public static void Observe(RenderTexture rt)
    {
#if GAME
        CheckAnimation(rt);
#endif
        VerifyBorderless();
        if (wait <= 0 || --wait != 0 || rt == null)
            return;
        int desktopWidth, desktopHeight;
        Desktop(out desktopWidth, out desktopHeight);
        bool match = plan.Matches(Screen.width, Screen.height);
        Debug.Log("[TEVI Fit] desktop=" + desktopWidth + "x" + desktopHeight + " output=" + Screen.width + "x" + Screen.height + " internal=" + rt.width + "x" + rt.height + " mode=" + Screen.fullScreenMode + " outputMatch=" + match);
    }
}
