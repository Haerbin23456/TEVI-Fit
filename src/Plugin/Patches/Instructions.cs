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
        static bool IsField(CodeInstruction ins, string name)
        {
            var f = ins.operand as FieldInfo;
            return f != null && f.Name == name;
        }
        static MethodInfo FitMethod(string name)
        {
            return typeof(Fit).GetMethod(name, All);
        }
        static void Call(CodeInstruction i, MethodInfo method)
        {
            i.opcode = Op.Call;
            i.operand = method;
        }
        static List<CodeInstruction> Copy(IEnumerable<CodeInstruction> source)
        {
            var result = new List<CodeInstruction>();
            foreach (var i in source)
                result.Add(new CodeInstruction(i));
            return result;
        }
        static void Require(bool valid)
        {
            if (!valid)
                throw new InvalidOperationException("unrecognized instruction pattern");
        }
        static IEnumerable<CodeInstruction> Scale(IEnumerable<CodeInstruction> instructions)
        {
            var list = Copy(instructions);
            int w = 0, h = 0;
            for (int i = list.Count - 5; i >= 0; i--)
            {
                var x = list[i];
                if (x.opcode != Op.Ldc_R4 || list[i + 1].opcode != Op.Ldarg_0 || !IsField(list[i + 2], "factor") || list[i + 3].opcode != Op.Mul || list[i + 4].opcode != Op.Conv_I4)
                    continue;
                float c = (float)x.operand;
                if (c != 1280f && c != 720f)
                    continue;
                if (c == 1280f)
                    w++;
                else
                    h++;
                x.opcode = Op.Ldarg_1;
                x.operand = null;
                list.Insert(i + 1, new CodeInstruction(Op.Ldarg_2));
                list.Insert(i + 2, new CodeInstruction(Op.Call, FitMethod(c == 1280 ? "BaseWidth" : "BaseHeight")));
            }
            Require(w == 1 && h == 1);
            return list;
        }
        static IEnumerable<CodeInstruction> Preview(IEnumerable<CodeInstruction> instructions)
        {
            var list = Copy(instructions);
            int w = 0, h = 0;
            for (int i = 1; i < list.Count; i++)
            {
                var x = list[i];
                var p = list[i - 1];
                if (p.opcode != Op.Ldsfld || x.opcode != Op.Ldfld || !IsField(p, "instance"))
                    continue;
                bool width = IsField(x, "SCREEN_WIDTH");
                if (!width && !IsField(x, "SCREEN_HEIGHT"))
                    continue;
                if (width)
                    w++;
                else
                    h++;
                p.opcode = Op.Nop;
                p.operand = null;
                Call(x, typeof(Hooks).GetMethod(width ? "PreviewW" : "PreviewH"));
            }
            Require(w == 1 && h == 1);
            return list;
        }
        static IEnumerable<CodeInstruction> Replace(IEnumerable<CodeInstruction> instructions, MethodInfo target, string name)
        {
            var list = Copy(instructions);
            int count = 0;
            foreach (var x in list)
                if (target != null && target.Equals(x.operand))
                {
                    Call(x, FitMethod(name));
                    count++;
                }
            Require(count == 1);
            return list;
        }
        static IEnumerable<CodeInstruction> Render(IEnumerable<CodeInstruction> instructions)
        {
            return Replace(instructions, typeof(Camera).GetMethod("Render", Type.EmptyTypes), "Render");
        }
        static IEnumerable<CodeInstruction> Fade(IEnumerable<CodeInstruction> instructions)
        {
            return Replace(instructions, typeof(Material).GetMethod("SetFloat", new[] { typeof(string), typeof(float) }), "Fade");
        }
        static IEnumerable<CodeInstruction> ShieldPass(IEnumerable<CodeInstruction> instructions)
        {
            var list = Copy(instructions);
            int w = 0, h = 0, b = 0;
            var blit = typeof(Graphics).GetMethod("Blit", new[] { typeof(Texture), typeof(RenderTexture), typeof(Material) });
            for (int i = 1; i < list.Count - 2; i++)
            {
                var x = list[i];
                var mi = x.operand as MethodInfo;
                if (mi == null)
                    continue;
                if (mi.Equals(blit))
                {
                    if (++b == 1)
                    {
                        Require(i >= 4 && IsField(list[i - 4], "screenTex"));
                        Call(x, FitMethod("FirstShield"));
                    }
                    continue;
                }
                if (!IsField(list[i - 1], "screenTex") || list[i + 1].opcode != Op.Ldc_I4_2 || list[i + 2].opcode != Op.Div)
                    continue;
                if (mi.Name == "get_width")
                {
                    Call(x, FitMethod("ShieldW"));
                    w++;
                }
                if (mi.Name == "get_height")
                {
                    Call(x, FitMethod("ShieldH"));
                    h++;
                }
            }
            Require(w == 1 && h == 1 && b == 9);
            return list;
        }
    }
}
