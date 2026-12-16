// SPDX-License-Identifier: GPL-3.0-or-later
// Reads UUVR's settings and, on first launch, applies the ones this mod needs.
using System;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;

namespace PlanetCrafterVR
{
    internal static class UuvrSetup
    {
        internal const string UuvrGuid = "raicuparta.uuvr-modern";

        // Returns true when UUVR is set to OpenXR.
        internal static bool Configure()
        {
            try
            {
                PluginInfo info;
                if (!Chainloader.PluginInfos.TryGetValue(UuvrGuid, out info) || info.Instance == null) return true;
                ConfigFile cfg = info.Instance.Config;
                if (Settings.SetUpUuvr.Value)
                {
                    Set(cfg, "General", "Preferred VR APi", "OpenXr");
                    Set(cfg, "Camera", "Camera Tracking Mode", "RelativeTransform");
                    Set(cfg, "UI", "UI Patch Mode", "Mirror");
                    Set(cfg, "UI", "VR UI Layer Override", "0");
                    Set(cfg, "UI", "Screen-space UI Elements to Patch", "All");
                    Set(cfg, "UI", "Preferred UI Plane Render Mode", "InWorld");
                    Settings.SetUpUuvr.Value = false;
                }
                ConfigEntryBase api = cfg[new ConfigDefinition("General", "Preferred VR APi")];
                return api.BoxedValue.ToString().Equals("OpenXr", StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("Could not read UUVR settings, assuming OpenXR: " + e.Message);
                return true;
            }
        }

        private static void Set(ConfigFile cfg, string section, string key, string value)
        {
            try
            {
                ConfigEntryBase e = cfg[new ConfigDefinition(section, key)];
                string old = e.GetSerializedValue();
                if (old == value) return;
                Plugin.Log.LogInfo("UUVR setting '" + key + "': " + old + " -> " + value);
                e.SetSerializedValue(value);
            }
            catch (Exception ex) { Plugin.Log.LogWarning("UUVR setting '" + key + "' not applied: " + ex.Message); }
        }
    }
}
