// SPDX-License-Identifier: GPL-3.0-or-later
// Recentering, main menu rotation and vertical look lock.
using System.Reflection;
using HarmonyLib;
using UnityEngine;

namespace PlanetCrafterVR
{
    internal static class ViewRotation
    {
        private static float recenterYaw;
        private static bool inMainMenu;
        private static float nextMenuCheck;
        private static System.Type aimType;
        private static FieldInfo pitchField, lookCameraField;

        private static float MenuYaw { get { return inMainMenu ? Settings.MainMenuYaw.Value : 0f; } }
        internal static float TotalYaw { get { return recenterYaw + MenuYaw; } }

        internal static void Install()
        {
            aimType = AccessTools.TypeByName("SpaceCraft.PlayerAimController");
            System.Type look = AccessTools.TypeByName("SpaceCraft.PlayerLookable");
            if (look != null)
            {
                pitchField = AccessTools.Field(look, "_pitch");
                lookCameraField = AccessTools.Field(look, "m_Camera");
            }
            Plugin.Patch(look, "Update", typeof(ViewRotation), null, "LookPostfix");
            // Cinemachine overwrites the game camera every frame, and UUVR resets its own offset object
            // every frame, so the extra yaw is added right after UUVR's update.
            Plugin.Patch(AccessTools.TypeByName("Uuvr.VrCamera.VrCameraOffset"), "UpdateTransform",
                typeof(ViewRotation), null, "OffsetPostfix");
            Plugin.Patch(AccessTools.TypeByName("Uuvr.FollowTarget"), "OnBeforeRender",
                typeof(ViewRotation), null, "FollowPostfix");
        }

        // The main menu is the only place without any player object, even an inactive one.
        internal static void CheckMainMenu()
        {
            if (aimType == null || Time.unscaledTime < nextMenuCheck) return;
            nextMenuCheck = Time.unscaledTime + 1f;
            bool menu = true;
            foreach (Object o in Resources.FindObjectsOfTypeAll(aimType))
            {
                Component c = o as Component;
                if (c != null && c.gameObject.scene.IsValid()) { menu = false; break; }
            }
            if (menu != inMainMenu) HeadPosition.Reset();
            inMainMenu = menu;
        }

        private static void OffsetPostfix(Component __instance)
        {
            if (TotalYaw == 0f || __instance == null) return;
            __instance.transform.localRotation = __instance.transform.localRotation * Quaternion.Euler(0f, TotalYaw, 0f);
        }

        // Keeps UUVR's menu panel in front of the rotated main menu view.
        private static void FollowPostfix(Component __instance, Transform ___Target, Vector3 ___LocalPosition, Quaternion ___LocalRotation)
        {
            float yaw = MenuYaw;
            if (yaw == 0f || ___Target == null) return;
            Quaternion q = Quaternion.Euler(0f, yaw, 0f);
            __instance.transform.position = ___Target.TransformPoint(q * ___LocalPosition);
            __instance.transform.rotation = ___Target.rotation * q * ___LocalRotation;
        }

        private static void LookPostfix(object __instance)
        {
            if (!Settings.LockPitch.Value || pitchField == null) return;
            pitchField.SetValue(__instance, 0f);
            Transform cam = lookCameraField != null ? lookCameraField.GetValue(__instance) as Transform : null;
            if (cam == null) return;
            Vector3 e = cam.localEulerAngles;
            if (e.x != 0f) cam.localEulerAngles = new Vector3(0f, e.y, e.z);
        }

        // Makes the direction the headset is facing the forward direction of the game, and puts your head
        // back at the position of the game camera.
        internal static void Recenter()
        {
            HeadPosition.Reset();
            Camera vr = null;
            foreach (Camera c in Camera.allCameras)
                if (c != null && c.stereoEnabled && (vr == null || c.name == "VrChildCamera")) vr = c;
            if (vr == null) { Plugin.Log.LogWarning("Recenter: no VR camera found."); return; }
            Transform offset = vr.transform.parent;
            Transform game = offset != null && offset.name == "VrCameraOffset" ? offset.parent : null;
            if (game == null && HandAim.GameCamera != null) game = HandAim.GameCamera.transform;
            if (game == null) { Plugin.Log.LogWarning("Recenter: game camera not found."); return; }
            // View relative to the game camera = extra yaw + head yaw. Use the transform, not the
            // stereo view matrix, which counts the head twice.
            Vector3 f = Quaternion.Inverse(game.rotation) * vr.transform.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            recenterYaw = Mathf.DeltaAngle(0f, recenterYaw + MenuYaw - yaw);
            Plugin.Log.LogInfo("View recentered.");
        }
    }
}
