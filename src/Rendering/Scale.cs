using UnityEngine;
public static partial class TeviFit
{
    public static bool Pixel = true, Glass = true;

    static RenderPlan plan = RenderPlan.Fallback(0, false);
    static int wait;
    static void ApplyPlan(RenderPlan next)
    {
        plan = next;
        reduced = false;
        wait = plan.OutputWidth > 0 ? 90 : 0;
#if GAME
        if (Glass && (ShouldCompensate() || edited))
            Schedule();
#endif
    }
    public static void NativeSize(int w, int h, bool fx, float sample, int limit)
    {
        ApplyPlan(RenderPlan.Native(w, h, fx, sample, limit));
    }
    public static float Width()
    {
        return plan.RenderWidth;
    }
    public static float Height()
    {
        return plan.RenderHeight;
    }
    static bool ShouldCompensate()
    {
        return plan.Compensate;
    }
    public static float BaseWidth(float factor, bool save)
    {
        return Pixel && ShouldCompensate() && !save && factor < 1f ? 1280f : Width();
    }
    public static float BaseHeight(float factor, bool save)
    {
        return Pixel && ShouldCompensate() && !save && factor < 1f ? 720f : Height();
    }
    // BlurOptimized's two separable iterations use offsets b/2 and b/2+1.
    // Match the RMS offset in normalized coordinates, not the stored transition state.
    public static int Down(int height)
    {
        return height >= 1440 ? 2 : 1;
    }
    public static float Kernel(float b, float ratio)
    {
        if (ratio <= 1f || b < 0f)
            return b;
        double t = b + 1.0;
        return (float)(System.Math.Sqrt(ratio * ratio * (t * t + 1.0) - 1.0) - 1.0);
    }
    public static int BlurDim(int input, int baseline)
    {
        return ShouldCompensate() && input > baseline ? baseline : input;
    }

}
