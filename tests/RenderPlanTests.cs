using System;

class RenderPlanTests
{
    private static int checks;

    static void Assert(bool condition)
    {
        checks++;
        if (!condition) throw new Exception("Render plan assertion " + checks);
    }

    static void Main()
    {
        foreach (var width in new[] { 640, 1280, 1360, 1920, 2560, 3200, 3840 })
        {
            int height = width * 9 / 16;
            foreach (var sample in new[] { float.NaN, -1f, 1f, 1.5f, 2f, 3f, 10f })
            {
                RenderPlan plan = RenderPlan.Native(width, height, true, sample, 8192);
                Assert(plan.Matches(width, height));
                Assert(!plan.Matches(width, height + 1));
                Assert(plan.RenderWidth >= width && plan.RenderWidth <= Math.Min(width * 3, 7680));
                Assert(plan.RenderHeight >= height && plan.RenderHeight <= Math.Min(height * 3, 4320));
                Assert(plan.Compensate == (plan.RenderHeight > 720));
                if (!(sample > 1)) Assert(plan.RenderWidth == width && plan.RenderHeight == height);
            }
        }
        Assert(RenderPlan.Native(3200, 1800, true, 2, 4096).RenderWidth == 4096);
        Assert(!RenderPlan.Native(3200, 1800, false, 2, 8192).Compensate);
        Assert(RenderPlan.Fallback(200, true).RenderWidth == 3200);
        Assert(RenderPlan.Fallback(200, false).RenderWidth == 1280);
        Assert(!RenderPlan.Fallback(0, false).TrackTransitions);
        Console.WriteLine("PASS render plans " + checks);
    }
}
