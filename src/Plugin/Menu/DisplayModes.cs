using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using Game;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Op = System.Reflection.Emit.OpCodes;
using Fit = TeviFit;
namespace TeviFitMod
{
    public static partial class Hooks
    {
        static Choices ChoicesFor(SettingManager sm)
        {
            int mode = sm.GetSettingValue(DisplayMode);
            bool wide = sm.GetSettingValue(AspectKey) != 0;
            if (options != null && mode == cachedMode && wide == cachedWide)
                return options;
            int desktopW, desktopH;
            Fit.Desktop(out desktopW, out desktopH);
            var modes = Screen.resolutions;
            var sizes = new Size[modes.Length];
            for (int i = 0; i < modes.Length; i++)
                sizes[i] = new Size(modes[i].width, modes[i].height);
            cachedMode = mode;
            cachedWide = wide;
            options = new Choices(desktopW, desktopH, SystemInfo.maxTextureSize, mode, wide, sizes);
            if (mode == 1 && options.Max == 0)
            {
                options = new Choices(desktopW, desktopH, SystemInfo.maxTextureSize, 0, wide, sizes);
                Log("No compatible exclusive mode. Using borderless.");
                exclusiveFallback = true;
            }
            else
                exclusiveFallback = false;
            Log("Display " + desktopW + "x" + desktopH + " mode=" + mode + " auto=" + options.Automatic.Key);
            return options;
        }
        static bool exclusiveFallback;
        static Size Pick(SettingManager sm, bool editing)
        {
            var c = ChoicesFor(sm);
            return c.At(c.Index(editing ? draft.PendingResolution : draft.SavedResolution));
        }
        static void PrepareNative(SettingManager sm)
        {
            options = null;
            var x = Pick(sm, false);
            Fit.NativeSize(x.W, x.H, draft.SavedEffects, samplingConfig == null ? 1f : samplingConfig.Value, SystemInfo.maxTextureSize);
        }
        static int SetOutput(SettingManager sm, int query)
        {
            Size x = Pick(sm, query != 0);
            if (query == 1)
                return x.W;
            if (query == 2)
                return x.H;
            if (x.W <= 0 || x.H <= 0)
                return -1;
            int mode = sm.GetSettingValue(DisplayMode);
            FullScreenMode output = mode == 2 ? FullScreenMode.Windowed : mode == 1 && !exclusiveFallback ? FullScreenMode.ExclusiveFullScreen : FullScreenMode.FullScreenWindow;
            Fit.RequestOutput(x.W, x.H, output);
            Log("Requested " + x.Key + " " + output + " internal " + Fit.Width() + "x" + Fit.Height() + " FX=" + draft.SavedEffects);
            return 0;
        }

    }
}
