// Planet Crafter VR - VR motion controller support for The Planet Crafter, on top of UUVR.
// Copyright (C) 2026 ZackMcKraken
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Reflection;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using UnityEngine;

[assembly: AssemblyTitle("PlanetCrafterVR")]
[assembly: AssemblyProduct("PlanetCrafterVR")]
[assembly: AssemblyCopyright("Copyright (C) 2026 ZackMcKraken - GPL-3.0-or-later")]
[assembly: AssemblyVersion(PlanetCrafterVR.Plugin.Version + ".0")]

namespace PlanetCrafterVR
{
    [BepInPlugin(Guid, "Planet Crafter VR", Version)]
    [BepInDependency(UuvrSetup.UuvrGuid, BepInDependency.DependencyFlags.HardDependency)]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "zackmckraken.planetcraftervr";
        public const string Version = "1.2.0";

        internal static ManualLogSource Log;
        internal static bool UseOpenXr; // false: OpenVR / SteamVR

        private static Harmony harmony;
        private VrButtons buttons;
        private ConfigWindow configWindow;
        private MenuPointer menuPointer;
        private ToolInHand toolInHand;
        private XrIsolation isolation;
        private IntroScreen introScreen;
        private UiClearFix uiClearFix;
        private MenuBlur menuBlur;

        private void Awake()
        {
            Log = Logger;
            Settings.Bind(Config);
            harmony = new Harmony(Guid);

            // UUVR is already loaded (hard dependency) but only starts VR on the next frame.
            UseOpenXr = UuvrSetup.Configure();
            if (UseOpenXr) OpenXrActions.Install(harmony);

            HandAim.Install();
            ViewRotation.Install();
            HeadPosition.Install();
            GameTweaks.Install();
            IntroScreen.Install();

            buttons = new VrButtons();
            configWindow = new ConfigWindow();
            menuPointer = new MenuPointer();
            toolInHand = new ToolInHand();
            isolation = new XrIsolation();
            introScreen = new IntroScreen();
            uiClearFix = new UiClearFix();
            menuBlur = new MenuBlur();
            Log.LogInfo("Planet Crafter VR " + Version + " loaded (" + (UseOpenXr ? "OpenXR" : "OpenVR / SteamVR") + ").");
        }

        private void Update()
        {
            ViewRotation.CheckMainMenu();
            introScreen.Update();
            uiClearFix.Update();
            menuBlur.Update();
            isolation.Update();
            configWindow.Update();
            menuPointer.Update();
            if (Settings.UseButtons.Value) buttons.Update();
            else buttons.ReleaseAll();
        }

        private void LateUpdate()
        {
            GameTweaks.RemoveFrameCap();
            if (HandAim.GameCamera != null) toolInHand.LateUpdate(HandAim.GameCamera);
        }

        // Patches one method. A failure (for example after a game update) only disables that feature.
        internal static bool Patch(Type type, string method, Type owner, string prefix, string postfix)
        {
            try
            {
                MethodInfo m = type != null ? AccessTools.Method(type, method) : null;
                if (m == null)
                {
                    Log.LogWarning("Method not found, feature disabled: " + (type != null ? type.Name : "?") + "." + method);
                    return false;
                }
                harmony.Patch(m,
                    prefix != null ? new HarmonyMethod(owner, prefix) : null,
                    postfix != null ? new HarmonyMethod(owner, postfix) : null);
                return true;
            }
            catch (Exception e)
            {
                Log.LogWarning("Could not patch " + method + ": " + e.Message);
                return false;
            }
        }
    }
}
