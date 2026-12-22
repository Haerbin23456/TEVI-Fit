using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using Op = System.Reflection.Emit.OpCodes;
using Fit = TeviFit;

namespace TeviFitMod
{
    public static partial class Hooks
    {
        static MethodInfo Draw()
        {
            return GameMethod(sampleType, "OnRenderImage", typeof(void), typeof(RenderTexture), typeof(RenderTexture));
        }
        static int[] ReadFallbackSettings(object obj)
        {
            int[] a = settingValuesField.GetValue(obj) as int[];
            if (a == null)
                return null;
            var s = new int[TeviFit.FallbackSettingsLength];
            for (int i = 0; i < fallbackIndices.Length; i++)
            {
                if (fallbackIndices[i] < 0 || fallbackIndices[i] >= a.Length)
                    return null;
                s[TeviFit.FallbackSlots[i]] = a[fallbackIndices[i]];
            }
            return s;
        }
        static void Boot(object __instance)
        {
            if (ready && (nativeMenuEnabled || Fit.Target(ReadFallbackSettings(__instance)) > 0))
                renewDisplayField.SetValue(__instance, true);
        }
        static void Apply(object __instance, bool __0)
        {
            if (ready && !__0)
            {
                if (nativeMenuEnabled)
                    PrepareNative((SettingManager)__instance);
                else
                    Fit.Prepare(ReadFallbackSettings(__instance));
            }
        }
        static bool Mode(object __instance, byte __0, ref int __result)
        {
            if (!ready || __0 > 2)
                return true;
            int n = nativeMenuEnabled ? SetOutput((SettingManager)__instance, __0) : Fit.Mode(ReadFallbackSettings(__instance), __0);
            if (n < 0)
                return true;
            __result = n;
            return false;
        }
        static void Observe(RenderTexture ___rt)
        {
            Fit.Observe(___rt);
        }
        static void Schedule()
        {
            Fit.Schedule();
        }
        static void Menu(Image[] ___MainVisualImage, Image ___levelvaluebg)
        {
            Fit.Menu(___MainVisualImage, ___levelvaluebg);
        }
        static void Shield(ref RenderTexture ___screenTex, RenderTexture __0)
        {
            Fit.Shield(ref ___screenTex, __0);
        }
        public static float PreviewW()
        {
            return PreviewDim(16);
        }
        public static float PreviewH()
        {
            return PreviewDim(9);
        }
        static float PreviewDim(int axis)
        {
            var s = ReadFallbackSettings(manager.GetValue(null));
            int n = Fit.Target(s);
            return axis * ((n > 0 && s[TeviFit.RenderScaleSlot] == 10) ? n : 80);
        }

    }
}
