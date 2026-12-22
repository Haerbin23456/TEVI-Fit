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
        public static Action<string> Log;
        public static Func<string, bool> Enabled;
        static Assembly game;
        static Type settings, sampleType;
        static FieldInfo renewDisplayField, settingValuesField, manager;
        static int[] fallbackIndices;
        static bool ready;
        const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static | BindingFlags.Instance;
        static Type GameType(string name)
        {
            return game.GetType(name, true);
        }
        static FieldInfo Field(Type t, string name, Type ft)
        {
            var f = t.GetField(name, All);
            if (f == null || f.FieldType != ft)
                throw new MissingFieldException(t.Name, name);
            return f;
        }
        static MethodInfo GameMethod(Type t, string name, Type result, params Type[] args)
        {
            var m = t.GetMethod(name, All, null, args, null);
            if (m == null || m.IsStatic || m.ReturnType != result || m.GetMethodBody() == null)
                throw new MissingMethodException(t.Name, name);
            return m;
        }
        static HarmonyMethod PatchHandler(string name)
        {
            return name == null ? null : new HarmonyMethod(typeof(Hooks).GetMethod(name, All));
        }
        static void PatchMethod(Harmony h, MethodInfo m, string pre, string trans = null)
        {
            if (trans != null)
            {
                var il = PatchProcessor.GetCurrentInstructions(m);
                typeof(Hooks).GetMethod(trans, All).Invoke(null, new object[] { il });
            }
            h.Patch(m, PatchHandler(pre), null, PatchHandler(trans));
        }
        static bool TryEnable(string name, Action<Harmony> patch)
        {
            if (!Enabled(name))
            {
                Log("OFF " + name);
                return false;
            }
            var h = new Harmony("local.tevifit.runtime." + name);
            try
            {
                patch(h);
                Log("ON " + name);
                return true;
            }
            catch (Exception e)
            {
                try
                {
                    h.UnpatchSelf();
                }
                catch (Exception err) { Log("rollback: " + err.Message); }
                Log("SKIP " + name + " " + e.GetBaseException().Message);
                return false;
            }
        }
        public static void Start(Assembly a)
        {
            game = a;
            if (a.GetType("TeviFit") != null || (a.GetType("SettingManager") != null && a.GetType("SettingManager").GetMethod("Native1800Enabled", All) != null))
            {
                Log("SKIP legacy DLL detected. Restore original first.");
                return;
            }
            ready = TryEnable("Resolution", delegate (Harmony h)
            {
                settings = GameType("SettingManager");
                sampleType = GameType("GemaSuperSample");
                settingValuesField = Field(settings, "settingValues", typeof(int[]));
                renewDisplayField = Field(settings, "NeedToRenewDisplayMode", typeof(bool));
                var en = GameType("Game.SettingName");
                var keys = new[] { "SCREENMODE", "FULLSCREEN_169", "FULLSCREEN_SIZE", "RENDERSCALE_SLIDE" };
                fallbackIndices = new int[keys.Length];
                for (int i = 0; i < fallbackIndices.Length; i++)
                    fallbackIndices[i] = Convert.ToInt32(Enum.Parse(en, "S_VIDEO_" + keys[i]));
                PatchMethod(h, GameMethod(sampleType, "ChangeRenderScale", typeof(void), typeof(float), typeof(bool)), null, "Scale");
                PatchMethod(h, GameMethod(settings, "RenewDisplayMode", typeof(int), typeof(byte)), "Mode");
                PatchMethod(h, GameMethod(settings, "ApplySetting", typeof(void), typeof(bool)), "Apply");
                PatchMethod(h, GameMethod(settings, "_ApplySetting", typeof(void)), "Boot");
            });
            if (!ready)
            {
                Log("Runtime inactive: core switched off or incompatible");
                return;
            }
            Fit.Pixel = Enabled("PixelTransition");
            Fit.Glass = Enabled("Glass");
            Log("PixelTransition=" + Fit.Pixel + " Glass=" + Fit.Glass);
            nativeMenuEnabled = TryEnable("NativeMenu", InstallNative);
            if (!nativeMenuEnabled)
                TryEnable("Preview", delegate (Harmony h)
                {
                    manager = Field(settings, "Instance", settings);
                    if (!manager.IsStatic)
                        throw new Exception("Instance");
                    PatchMethod(h, GameMethod(GameType("GemaSettingScreen"), "UpdateDesc", typeof(void)), null, "Preview");
                });
            TryEnable("Monitor", delegate (Harmony h)
            {
                Field(sampleType, "rt", typeof(RenderTexture));
                PatchMethod(h, Draw(), "Observe");
            });
            TryEnable("MenuDiagnostics", delegate (Harmony h)
            {
                var t = GameType("GemaUIPauseMenu_CharactersPage");
                Field(t, "MainVisualImage", typeof(Image[]));
                Field(t, "levelvaluebg", typeof(Image));
                PatchMethod(h, GameMethod(t, "OnEnable", typeof(void)), "Menu");
            });
            if (Fit.Glass)
            {
                TryEnable("GlassScene", h => PatchMethod(h, GameMethod(sampleType, "Start", typeof(void)), "Schedule"));
                TryEnable("GlassSave", h => PatchMethod(h, GameMethod(GameType("HUDSaveMenu"), "OpenSaveMenu", typeof(void), typeof(bool), typeof(bool)), "Schedule"));
                TryEnable("GlassChapter", h => PatchMethod(h, GameMethod(GameType("GemaChapterScreen"), "Start", typeof(void)), "Schedule"));
                TryEnable("GlassTitle", h => PatchMethod(h, GameMethod(GameType("GemaTitleScreenManager"), "delayAwake", typeof(void)), "Schedule"));
            }
            TryEnable("Fade", h => PatchMethod(h, GameMethod(GameType("GemaBlurFade"), "Update", typeof(void)), null, "Fade"));
            TryEnable("PauseBlur", delegate (Harmony h)
            {
                var t = Type.GetType("UnityStandardAssets.ImageEffects.BlurOptimized, Assembly-CSharp-firstpass", true);
                Field(t, "downsample", typeof(int));
                Field(t, "blurSize", typeof(float));
                Field(t, "blurIterations", typeof(int));
                PatchMethod(h, Draw(), null, "Render");
            });
            TryEnable("Shield", delegate (Harmony h)
            {
                var t = GameType("FXV.FXVShieldPostprocess");
                Field(t, "screenTex", typeof(RenderTexture));
                PatchMethod(h, GameMethod(t, "OnRenderImage", typeof(void), typeof(RenderTexture), typeof(RenderTexture)), "Shield", "ShieldPass");
            });
        }

    }
}
