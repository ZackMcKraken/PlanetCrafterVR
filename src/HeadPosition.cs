// SPDX-License-Identifier: GPL-3.0-or-later
// Leaning and crouching. UUVR only applies the rotation of the headset to the game camera, so the whole
// world would follow your head when you lean. The missing movement is added here while rendering, and
// removed afterwards: the game itself never sees the camera move away from the character.
using System.Collections.Generic;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

namespace PlanetCrafterVR
{
    internal static class HeadPosition
    {
        private const float MaxUp = 0.25f, MaxDown = 0.8f; // meters
        private const float Jump = 0.3f; // meters in one frame: the headset moved its origin, not you

        // Head position, in tracking space, that matches the game camera.
        private static Vector3 origin;
        private static Vector3 lastHead;
        private static bool hasOrigin, leanLogged;
        private static int refreshFrame = -1;
        private static Camera lastGameCamera;
        private static ConfigEntryBase trackingMode;
        private static readonly Dictionary<Component, Vector3> moved = new Dictionary<Component, Vector3>();

        internal static void Install()
        {
            PluginInfo info;
            if (Chainloader.PluginInfos.TryGetValue(UuvrSetup.UuvrGuid, out info) && info.Instance != null)
            {
                try { trackingMode = info.Instance.Config[new ConfigDefinition("Camera", "Camera Tracking Mode")]; }
                catch (System.Exception e) { Plugin.Log.LogWarning("UUVR camera mode not found: " + e.Message); }
            }
            System.Type t = AccessTools.TypeByName("Uuvr.VrCamera.VrCamera");
            // Without the second patch the camera would drift away, so it goes first.
            if (Plugin.Patch(t, "OnEndFrameRendering", typeof(HeadPosition), "EndPrefix", null))
                Plugin.Patch(t, "OnBeginFrameRendering", typeof(HeadPosition), null, "BeginPostfix");
        }

        // The current head position becomes the position of the game camera.
        internal static void Reset() { hasOrigin = false; refreshFrame = -1; }

        // Point of the tracking space located at the game camera. Controllers are placed relative to it.
        internal static bool TryGetOrigin(out Vector3 pos)
        {
            if (!Active) return TryRead(out pos);
            Refresh();
            pos = origin;
            return hasOrigin;
        }

        // The other UUVR camera modes do not keep the rotation this code needs.
        private static bool Active
        {
            get
            {
                return Settings.HeadMovement.Value && trackingMode != null
                    && trackingMode.BoxedValue.ToString() == "RelativeTransform";
            }
        }

        private static bool TryRead(out Vector3 pos)
        {
            // Same source as the rotation used by UUVR. Exactly zero means no data.
            pos = InputTracking.GetLocalPosition(XRNode.CenterEye);
            if (pos != Vector3.zero) return true;
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            return head.isValid && head.TryGetFeatureValue(CommonUsages.devicePosition, out pos);
        }

        private static void Refresh()
        {
            if (refreshFrame == Time.frameCount) return;
            refreshFrame = Time.frameCount;
            if (lastGameCamera != HandAim.GameCamera)
            {
                lastGameCamera = HandAim.GameCamera;
                hasOrigin = false;
            }
            Vector3 head;
            if (!TryRead(out head)) return;
            if (!hasOrigin) { origin = head; hasOrigin = true; }
            else if ((head - lastHead).magnitude > Jump) origin += head - lastHead;
            lastHead = head;
            // Beyond the limit the origin follows, so that you cannot walk away from your character.
            Vector3 lean = head - origin;
            origin += lean - Limit(lean);
            if (!leanLogged && lean.magnitude > 0.15f)
            {
                leanLogged = true;
                Plugin.Log.LogInfo("Head movement works: " + lean.ToString("F2") + " m.");
            }
        }

        private static Vector3 Limit(Vector3 lean)
        {
            Vector2 flat = Vector2.ClampMagnitude(new Vector2(lean.x, lean.z), Settings.HeadRange.Value * 0.01f);
            return new Vector3(flat.x, Mathf.Clamp(lean.y, -MaxDown, MaxUp), flat.y);
        }

        // UUVR has just saved the rotation of the game camera and replaced it with the one of the headset.
        private static void BeginPostfix(Component __instance, Quaternion ____rotationBeforeRender)
        {
            if (!Active) return;
            Refresh();
            Vector3 head;
            if (!hasOrigin || !TryRead(out head)) return;
            Transform t = __instance.transform;
            Vector3 start;
            if (!moved.TryGetValue(__instance, out start)) { start = t.position; moved[__instance] = start; }
            Quaternion trackingToWorld = ____rotationBeforeRender * Quaternion.Euler(0f, ViewRotation.TotalYaw, 0f);
            t.position = start + trackingToWorld * Limit(head - origin);
        }

        private static void EndPrefix(Component __instance)
        {
            Vector3 start;
            if (!moved.TryGetValue(__instance, out start)) return;
            moved.Remove(__instance);
            __instance.transform.position = start;
        }
    }
}