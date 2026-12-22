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
        public static void SelectSlot(object screen, byte value)
        {
            if (nativeMenuEnabled)
            {
                var list = ListOf(screen);
                if (value < list.Count && list[value].GetSettingName() == WindowSizeKey)
                    value = (byte)(value > ((byte)selectedField.GetValue(screen)) ? value + 1 : value - 1);
            }
            selectedField.SetValue(screen, value);
        }
        public static int VGet(SettingManager sm, SettingName k)
        {
            if (nativeMenuEnabled && k == ResolutionKey)
                return draft.Index(ChoicesFor(sm));
            if (nativeMenuEnabled && k == EffectsKey)
                return draft.PendingEffects ? 1 : 0;
            return sm.GetSettingValue(k);
        }
        public static int VMax(SettingManager sm, SettingName k)
        {
            if (nativeMenuEnabled && k == ResolutionKey)
                return ChoicesFor(sm).Max;
            if (nativeMenuEnabled && k == EffectsKey)
                return 1;
            return sm.GetSettingMaxValue(k);
        }
        public static int VMin(SettingManager sm, SettingName k)
        {
            return nativeMenuEnabled && (k == ResolutionKey || k == EffectsKey) ? 0 : sm.GetSettingMinValue(k);
        }
        public static void VSet(SettingManager sm, SettingName k, int value)
        {
            if (nativeMenuEnabled && k == ResolutionKey)
                draft.Pick(ChoicesFor(sm), value);
            else if (nativeMenuEnabled && k == EffectsKey)
                draft.PendingEffects = value != 0;
            else
                sm.SetSettingValue(k, value);
            if (nativeMenuEnabled && (k == ResolutionKey || k == EffectsKey || k == AspectKey || k == DisplayMode))
            {
                if (k == DisplayMode || k == AspectKey)
                    options = null;
                Refresh(GemaSettingScreen.Instance);
            }
        }
        public static int VQuery(SettingManager sm, byte query)
        {
            // Distinguish Auto from a manual mode with the same dimensions in the stock skip loop.
            if (nativeMenuEnabled && query == 1)
                return 1 + draft.Index(ChoicesFor(sm));
            return sm.RenewDisplayMode(query);
        }
        public static void VSave(SettingManager sm)
        {
            sm.SaveAllSetting();
            if (!nativeMenuEnabled)
                return;
            draft.Commit();
            if (resolutionConfig != null)
            {
                resolutionConfig.Value = draft.SavedResolution;
                effectsConfig.Value = draft.SavedEffects;
            }
        }
        public static void VLoad(SettingManager sm)
        {
            sm.LoadAllSetting();
            if (nativeMenuEnabled)
                draft.Reset();
        }
        public static float Factor(float original)
        {
            return nativeMenuEnabled ? 1f : original;
        }
        static IEnumerable<CodeInstruction> MatchScale(IEnumerable<CodeInstruction> instructions)
        {
            var list = Copy(instructions);
            int count = 0;
            for (int i = list.Count - 1; i >= 2; i--)
            {
                var m = list[i].operand as MethodInfo;
                if (m == null || m.Name != "SetRenderScale" || m.DeclaringType != sampleType)
                    continue;
                Require(list[i - 1].opcode == Op.Ldc_I4_1 && list[i - 2].opcode == Op.Mul);
                list.Insert(i - 1, new CodeInstruction(Op.Call, typeof(Hooks).GetMethod("Factor")));
                count++;
            }
            Require(count == 1);
            return list;
        }
        static IEnumerable<CodeInstruction> Input(IEnumerable<CodeInstruction> instructions)
        {
            var list = Copy(instructions);
            int count = 0;
            var names = new Dictionary<string, string> { { "GetSettingValue", "VGet" }, { "GetSettingMinValue", "VMin" }, { "GetSettingMaxValue", "VMax" }, { "SetSettingValue", "VSet" }, { "RenewDisplayMode", "VQuery" }, { "SaveAllSetting", "VSave" }, { "LoadAllSetting", "VLoad" } };
            var found = new HashSet<string>();
            foreach (var x in list)
            {
                if (x.opcode == Op.Stfld && selectedField.Equals(x.operand))
                {
                    Call(x, typeof(Hooks).GetMethod("SelectSlot"));
                    count++;
                    continue;
                }
                var m = x.operand as MethodInfo;
                if (m == null || m.DeclaringType != settings || !names.ContainsKey(m.Name))
                    continue;
                var target = typeof(Hooks).GetMethod(names[m.Name]);
                var p = m.GetParameters();
                var q = target.GetParameters();
                Require(target.ReturnType == m.ReturnType && q.Length == p.Length + 1 && q[0].ParameterType == settings);
                for (int j = 0; j < p.Length; j++)
                    Require(p[j].ParameterType == q[j + 1].ParameterType);
                found.Add(m.Name);
                Call(x, target);
            }
            Require(found.Count == names.Count && count == 4);
            return list;
        }
    }
}
