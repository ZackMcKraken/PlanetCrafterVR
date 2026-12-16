// SPDX-License-Identifier: GPL-3.0-or-later
// Small game changes for VR: build rotation steps, hidden mining chunks, hidden crosshair, frame cap.
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PlanetCrafterVR
{
    internal static class GameTweaks
    {
        internal static int StickScrollFrame = -100; // set when the right stick sends a scroll step

        private static FieldInfo ghostField, ghostGroupField, lastRotationField, rocksField, crosshairField, toolIconField;
        private static Component crosshair;
        private static readonly List<Behaviour> crosshairImages = new List<Behaviour>();

        internal static void Install()
        {
            System.Type builder = AccessTools.TypeByName("SpaceCraft.PlayerBuilder");
            if (builder != null)
            {
                ghostField = AccessTools.Field(builder, "_ghost");
                ghostGroupField = AccessTools.Field(builder, "_ghostGroupConstructible");
                lastRotationField = AccessTools.Field(builder, "_lastRotation");
            }
            Plugin.Patch(builder, "InputOnRotateObject", typeof(GameTweaks), "BuildRotatePrefix", null);

            System.Type mine = AccessTools.TypeByName("SpaceCraft.MultiToolMine");
            if (mine != null) rocksField = AccessTools.Field(mine, "particlesRocks");
            Plugin.Patch(mine, "StartMining", typeof(GameTweaks), "HideRocks", null);
            Plugin.Patch(mine, "SetParticlesOrientation", typeof(GameTweaks), null, "HideRocks");

            System.Type hud = AccessTools.TypeByName("SpaceCraft.BaseHudHandler");
            if (hud != null)
            {
                crosshairField = AccessTools.Field(hud, "crosshair");
                toolIconField = AccessTools.Field(hud, "toolImageContainer");
            }
            if (crosshairField != null) Plugin.Patch(hud, "Update", typeof(GameTweaks), null, "CrosshairPostfix");
        }

        // Stick steps snap to multiples of the configured angle. A real mouse wheel keeps the game behavior.
        private static bool BuildRotatePrefix(object __instance, Vector2 __0)
        {
            if (Time.frameCount - StickScrollFrame > 3) return true;
            try
            {
                Component ghost = ghostField != null ? ghostField.GetValue(__instance) as Component : null;
                if (ghost == null) return true;
                object group = ghostGroupField != null ? ghostGroupField.GetValue(__instance) : null;
                MethodInfo isFixed = group != null ? group.GetType().GetMethod("GetRotationFixed") : null;
                if (isFixed != null && (bool)isFixed.Invoke(group, null)) return false;
                StickScrollFrame = -100;
                float step = Mathf.Max(1f, Settings.BuildRotationStep.Value);
                Transform t = ghost.transform;
                float y = t.localEulerAngles.y;
                float target = __0.y > 0f ? (Mathf.Floor(y / step + 0.001f) + 1f) * step
                                          : (Mathf.Ceil(y / step - 0.001f) - 1f) * step;
                t.Rotate(0f, target - y, 0f);
                if (lastRotationField != null) lastRotationField.SetValue(__instance, t.rotation.eulerAngles);
                return false;
            }
            catch { return true; }
        }

        private static void HideRocks(object __instance)
        {
            ParticleSystem rocks = rocksField != null ? rocksField.GetValue(__instance) as ParticleSystem : null;
            ParticleSystemRenderer r = rocks != null ? rocks.GetComponent<ParticleSystemRenderer>() : null;
            if (r != null && r.enabled == Settings.HideMinedRocks.Value) r.enabled = !Settings.HideMinedRocks.Value;
        }

        // Only the images are hidden: the game uses the active state of the object itself.
        private static void CrosshairPostfix(object __instance)
        {
            Component c = crosshairField.GetValue(__instance) as Component;
            if (c == null) return;
            if (c != crosshair)
            {
                crosshair = c;
                crosshairImages.Clear();
                object toolIcon = toolIconField != null ? toolIconField.GetValue(__instance) : null;
                foreach (Behaviour b in c.GetComponentsInChildren<Behaviour>(true))
                {
                    if (b == null || ReferenceEquals(b, toolIcon) || !b.enabled) continue;
                    string n = b.GetType().Name;
                    if (n == "Image" || n == "RawImage") crosshairImages.Add(b);
                }
            }
            bool show = !Settings.HideCrosshair.Value;
            for (int i = 0; i < crosshairImages.Count; i++)
                if (crosshairImages[i] != null && crosshairImages[i].enabled != show) crosshairImages[i].enabled = show;
        }

        internal static void RemoveFrameCap()
        {
            if (Settings.RemoveFrameCap.Value && Application.targetFrameRate > 0) Application.targetFrameRate = -1;
        }
    }
}
