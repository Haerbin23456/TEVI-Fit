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
        static bool nativeMenuEnabled;
        internal static ConfigFile cfg;
        static ConfigEntry<string> resolutionConfig;
        static ConfigEntry<bool> effectsConfig;
        static ConfigEntry<float> samplingConfig;
        static Draft draft = new Draft();
        static Choices options;
        static int cachedMode = -1;
        static bool cachedWide;
        static FieldInfo listField, selectedField, nameField, valueField, sliderField, descField;
        static SettingName ResolutionKey, WindowSizeKey, EffectsKey, AspectKey, DisplayMode;

        // Resolve at installation time. Game updates may reorder enum values.
        static SettingName VideoSetting(string suffix)
        {
            return (SettingName)Enum.Parse(typeof(SettingName), "S_VIDEO_" + suffix);
        }

        static void InstallNative(Harmony h)
        {
            if (cfg != null)
            {
                resolutionConfig = cfg.Bind("Display", "Resolution", "Auto", "Auto or a listed widthxheight.");
                effectsConfig = cfg.Bind("Display", "RestoreEffects", true, "Compensate for screen-space effect scale.");
                samplingConfig = cfg.Bind("Advanced", "Supersampling", 1f, "1 = match output. Optional 1 to 3, maximum 7680 x 4320.");
                draft.SavedResolution = resolutionConfig.Value;
                draft.SavedEffects = effectsConfig.Value;
                draft.Reset();
            }
            Type screen = GameType("GemaSettingScreen"), slot = GameType("GemaSettingSlot");
            ResolutionKey = VideoSetting("FULLSCREEN_SIZE");
            WindowSizeKey = VideoSetting("WINDOWED_SIZE_SLIDE");
            EffectsKey = VideoSetting("RENDERSCALE_SLIDE");
            AspectKey = VideoSetting("FULLSCREEN_169");
            DisplayMode = VideoSetting("SCREENMODE");
            listField = Field(screen, "settingList", typeof(List<GemaSettingSlot>));
            selectedField = Field(screen, "selected", typeof(byte));
            nameField = Field(slot, "nameText", typeof(TextMeshProUGUI));
            valueField = Field(slot, "valueText", typeof(TextMeshProUGUI));
            sliderField = Field(slot, "slider", typeof(Slider));
            descField = Field(screen, "Setting_Desc", typeof(TextMeshProUGUI));
            manager = Field(settings, "Instance", settings);
            PatchMethod(h, GameMethod(screen, "Update", typeof(void)), null, "Input");
            PatchMethod(h, GameMethod(settings, "ApplySetting", typeof(void), typeof(bool)), null, "MatchScale");
            h.Patch(GameMethod(screen, "Awake", typeof(void)), null, PatchHandler("Layout"));
            h.Patch(GameMethod(screen, "OnEnable", typeof(void)), null, PatchHandler("Open"));
            h.Patch(GameMethod(slot, "SetName", typeof(void)), null, PatchHandler("Redraw"));
            h.Patch(GameMethod(slot, "SetValue", typeof(void), typeof(int)), null, PatchHandler("Redraw"));
            h.Patch(GameMethod(slot, "Update", typeof(void)), null, PatchHandler("Tint"));
            h.Patch(GameMethod(slot, "isSlide", typeof(bool)), null, PatchHandler("Slide"));
            h.Patch(GameMethod(screen, "UpdateDesc", typeof(void)), null, PatchHandler("Describe"));
        }

    }
}
