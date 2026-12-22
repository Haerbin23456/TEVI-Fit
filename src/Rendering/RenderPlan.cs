using System;

// A single snapshot drives rendering, effect scaling and output diagnostics.
public struct RenderPlan
{
    public readonly int OutputWidth, OutputHeight, RenderWidth, RenderHeight;
    public readonly bool Compensate, TrackTransitions;

    private RenderPlan(int w, int h, int rw, int rh, bool restore, bool track)
    {
        OutputWidth = w;
        OutputHeight = h;
        RenderWidth = rw;
        RenderHeight = rh;
        Compensate = restore && rh > 720;
        TrackTransitions = track;
    }

    public static RenderPlan Native(int width, int height, bool restore, float sample, int textureLimit)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentOutOfRangeException("width", "Output dimensions must be positive.");
        // Cap the multiplier, never reduce the requested output if the driver limit changes.
        if (!(sample >= 1f))
            sample = 1f;
        float maxX = (float)Math.Min(7680, textureLimit) / width;
        float maxY = (float)Math.Min(4320, textureLimit) / height;
        float factor = Math.Max(1f, Math.Min(Math.Min(sample, 3f), Math.Min(maxX, maxY)));
        return new RenderPlan(width, height, (int)Math.Round(width * factor), (int)Math.Round(height * factor), restore, true);
    }

    public static RenderPlan Fallback(int units, bool automatic)
    {
        // In manual mode the original game multiplies the 720p base itself.
        int render = automatic && units > 0 ? units : 80;
        return new RenderPlan(units * 16, units * 9, render * 16, render * 9, automatic, units > 0 && units == render);
    }

    public bool Matches(int width, int height)
    {
        return OutputWidth == width && OutputHeight == height;
    }
}
