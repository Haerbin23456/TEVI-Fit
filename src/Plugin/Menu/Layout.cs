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
        static List<GemaSettingSlot> ListOf(object obj)
        {
            return (List<GemaSettingSlot>)listField.GetValue(obj);
        }
        static void Layout(object __instance)
        {
            if (!nativeMenuEnabled)
                return;
            var items = ListOf(__instance);
            int index = items.FindIndex(s => s.GetSettingName() == WindowSizeKey);
            if (index < 0 || index + 1 >= items.Count)
                return;
            Transform hidden = items[index].transform;
            float gap = hidden.localPosition.y - items[index + 1].transform.localPosition.y;
            if (gap > 0 && gap < 100)
                foreach (Transform child in hidden.parent)
                {
                    if (child.localPosition.y < hidden.localPosition.y - 0.5f)
                        child.localPosition += Vector3.up * gap;
                }
            hidden.gameObject.SetActive(false);
            var fx = items.Find(s => s.GetSettingName() == EffectsKey);
            var res = items.Find(s => s.GetSettingName() == ResolutionKey);
            if (fx != null && res != null)
            {
                var slider = (Slider)sliderField.GetValue(fx);
                if (slider)
                    slider.gameObject.SetActive(false);
                var src = ((TMP_Text)valueField.GetValue(res)).rectTransform;
                var dst = ((TMP_Text)valueField.GetValue(fx)).rectTransform;
                dst.anchoredPosition = src.anchoredPosition;
                dst.sizeDelta = src.sizeDelta;
            }
        }
        static void Open(object __instance)
        {
            if (!nativeMenuEnabled)
                return;
            draft.Reset();
            options = null;
            Refresh(__instance);
        }
        static void Refresh(object screen)
        {
            if (screen == null)
                return;
            foreach (var slot in ListOf(screen))
                if (slot.GetSettingName() == ResolutionKey || slot.GetSettingName() == EffectsKey)
                    Redraw(slot);
            Describe(screen);
        }
        static void Slide(object __instance, ref bool __result)
        {
            if (nativeMenuEnabled && ((GemaSettingSlot)__instance).GetSettingName() == EffectsKey)
                __result = false;
        }
        static void Tint(object __instance)
        {
            if (nativeMenuEnabled && ((GemaSettingSlot)__instance).GetSettingName() == ResolutionKey)
                ((TMP_Text)nameField.GetValue(__instance)).color = Color.white;
        }

    }
}
