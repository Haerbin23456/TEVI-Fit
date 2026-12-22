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
        static int Language()
        {
            switch (Localize.CurrentLanguage.ToString())
            {
                case "sc":
                    return 1;
                case "tc":
                    return 2;
                case "jp":
                    return 3;
                case "korean":
                    return 4;
                case "spanish":
                    return 5;
                case "russian":
                    return 6;
                case "ukrainian":
                    return 7;
                default:
                    return 0;
            }
        }
        static readonly string[][] Labels ={
   new[]{"Resolution","分辨率","解析度","解像度","해상도","Resolución","Разрешение","Роздільність"},
   new[]{"Effect scaling","特效比例还原","特效比例還原","エフェクト補正","효과 배율 보정","Escala de efectos","Масштаб эффектов","Масштаб ефектів"},
   new[]{"Auto","自动","自動","自動","자동","Auto","Авто","Авто"},
   new[]{"On","开启","開啟","オン","켜기","Sí","Вкл.","Увімк."},
   new[]{"Off","关闭","關閉","オフ","끄기","No","Выкл.","Вимк."},
   new[]{"Output and render size","输出和渲染分辨率","輸出及渲染解析度","出力・描画解像度","출력 및 렌더링 해상도","Resolución de salida y renderizado","Вывод и рендеринг","Виведення й рендеринг"},
   new[]{"Keep blur, glow and pixel effects close to their original size.","让模糊、光晕和像素化演出保持接近原版的视觉比例。","讓模糊、光暈與像素化演出維持接近原版的比例。","ぼかし、発光、モザイクの大きさを補正します。","블러, 발광, 픽셀 효과의 크기를 보정합니다.","Ajusta el desenfoque, el brillo y el pixelado.","Коррекция размытия, свечения и пикселизации.","Корекція розмиття, сяйва й пікселізації."}
  };
        static void Redraw(object __instance)
        {
            if (!nativeMenuEnabled)
                return;
            var k = ((GemaSettingSlot)__instance).GetSettingName();
            if (k != ResolutionKey && k != EffectsKey)
                return;
            var sm = SettingManager.Instance;
            if (sm == null)
                return;
            var label = (TMP_Text)nameField.GetValue(__instance);
            var text = (TMP_Text)valueField.GetValue(__instance);
            if (label == null || text == null)
                return;
            int lang = Language();
            label.text = Labels[k == ResolutionKey ? 0 : 1][lang];
            text.enableWordWrapping = false;
            text.enableAutoSizing = true;
            text.fontSizeMin = 9f;
            text.fontSizeMax = 14f;
            if (k == EffectsKey)
            {
                text.text = Labels[draft.PendingEffects ? 3 : 4][lang];
                return;
            }
            var choices = ChoicesFor(sm);
            int n = draft.Index(choices);
            text.text = (n == 0 ? Labels[2][lang] + " " : "") + choices.At(n).Key;
        }
        static void Describe(object __instance)
        {
            if (!nativeMenuEnabled || SettingManager.Instance == null)
                return;
            var list = ListOf(__instance);
            int i = (byte)selectedField.GetValue(__instance);
            if (i >= list.Count)
                return;
            var k = list[i].GetSettingName();
            if (k != ResolutionKey && k != EffectsKey)
                return;
            var desc = (TMP_Text)descField.GetValue(__instance);
            int lang = Language();
            if (k == EffectsKey)
            {
                desc.text = Labels[6][lang];
                return;
            }
            Size p = Pick(SettingManager.Instance, true);
            desc.text = Labels[5][lang] + "  " + p.Key + (exclusiveFallback ? "  (Borderless)" : "");
        }

    }
}
