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
    [BepInPlugin("local.tevifit.runtime", "TEVI Fit", "0.5.2")]
    [BepInProcess("TEVI.exe")]
    public sealed class Plugin : BaseUnityPlugin
    {
        void LateUpdate()
        {
            TeviFit.Tick();
        }
        void Awake()
        {
            TeviFit.ResolveDesktop = WindowsDesktop.Resolve;
            Hooks.cfg = Config;
            Hooks.Log = msg => Logger.LogInfo(msg);
            Hooks.Enabled = name => Config.Bind("Features", name, true, "Restart TEVI after changes").Value;
            try
            {
                foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
                    if (a.GetName().Name == "Assembly-CSharp")
                    {
                        Hooks.Start(a);
                        return;
                    }
                Hooks.Start(Assembly.Load("Assembly-CSharp"));
            }
            catch (Exception ex) { Logger.LogWarning("Skipped: " + ex.Message); }
        }
    }
}
