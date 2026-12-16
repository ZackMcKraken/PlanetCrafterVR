// SPDX-License-Identifier: GPL-3.0-or-later
// The game aims (mining, containers, building) from the controller instead of the screen center,
// and a laser shows where.
using System.Reflection;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

namespace PlanetCrafterVR
{
    internal static class HandAim
    {
        internal static Camera GameCamera;
        // Controller pose computed together with the laser, reused by the tool model.
        internal static Vector3 HandPos;
        internal static Quaternion HandRot = Quaternion.identity;
        internal static int HandFrame = -10;

        private static Vector3 aimPos, aimDir = Vector3.forward;
        private static Vector3 camPos;
        private static Quaternion camRot = Quaternion.identity;
        private static int camFrame = -10;
        private static FieldInfo aimingRayField, cameraField;
        private static LineRenderer laser;

        internal static void Install()
        {
            System.Type t = AccessTools.TypeByName("SpaceCraft.PlayerAimController");
            if (t == null) { Plugin.Log.LogError("PlayerAimController not found: controller aiming disabled."); return; }
            aimingRayField = AccessTools.Field(t, "_aimingRay");
            cameraField = AccessTools.Field(t, "_camera");
            Plugin.Patch(t, "Update", typeof(HandAim), null, "AimPostfix");
        }

        private static void AimPostfix(object __instance)
        {
            if (!Settings.AimWithHand.Value || aimingRayField == null) return;
            Camera cam = cameraField != null ? cameraField.GetValue(__instance) as Camera : null;
            if (cam != null) GameCamera = cam;
            Vector3 pos; Quaternion rot;
            if (!TryGetHandPose(cam, out pos, out rot)) return;
            HandPos = pos;
            HandRot = rot;
            HandFrame = Time.frameCount;
            ApplyToolAim(ref pos, ref rot);
            aimPos = pos;
            aimDir = rot * Vector3.forward;
            aimingRayField.SetValue(__instance, new Ray(aimPos, aimDir));
            UpdateLaser(aimPos, aimDir);
        }

        // Controller pose in the game world. UUVR only adds the head pose to the game camera while
        // rendering, so during Update the camera is still aligned with the tracking space.
        private static bool TryGetHandPose(Camera cam, out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            if (cam == null) return false;
            camPos = cam.transform.position;
            camRot = cam.transform.rotation;
            camFrame = Time.frameCount;
            return TryGetHandPose(out pos, out rot);
        }

        private static bool TryGetHandPose(out Vector3 pos, out Quaternion rot)
        {
            pos = Vector3.zero; rot = Quaternion.identity;
            InputDevice head = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            InputDevice hand = InputDevices.GetDeviceAtXRNode(Settings.LeftHanded.Value ? XRNode.LeftHand : XRNode.RightHand);
            Vector3 headPos, handPos; Quaternion handRot;
            if (!head.isValid || !hand.isValid) return false;
            if (!head.TryGetFeatureValue(CommonUsages.devicePosition, out headPos)) return false;
            if (!hand.TryGetFeatureValue(CommonUsages.devicePosition, out handPos)) return false;
            if (!hand.TryGetFeatureValue(CommonUsages.deviceRotation, out handRot)) return false;
            Quaternion trackingToWorld = camRot * Quaternion.Euler(0f, ViewRotation.TotalYaw, 0f);
            pos = camPos + trackingToWorld * (handPos - headPos);
            rot = trackingToWorld * handRot * Quaternion.Euler(Settings.RayPitch.Value, 0f, 0f);
            return true;
        }

        // With the tool in hand, aiming follows the barrel of the tool.
        private static void ApplyToolAim(ref Vector3 pos, ref Quaternion rot)
        {
            if (!Settings.ToolInHand.Value) return;
            Quaternion hand = rot;
            Quaternion tool = hand * Quaternion.Euler(Settings.ToolRotation.Value);
            pos = pos + hand * Settings.ToolOffset.Value + tool * (Settings.LaserOffset.Value * 0.01f);
            rot = tool * Quaternion.Euler(Settings.LaserRotation.Value);
        }

        // Aiming ray for menus. The game does not aim in the main menu, so it is computed here.
        internal static bool TryGetRay(out Vector3 o, out Vector3 d)
        {
            o = aimPos; d = aimDir;
            if (HandFrame >= Time.frameCount - 2) return true;
            Vector3 pos; Quaternion rot;
            if (!TryGetHandPose(Camera.main, out pos, out rot)) return false;
            o = pos; d = rot * Vector3.forward;
            UpdateLaser(o, d);
            return true;
        }

        // Same ray with the latest controller pose, right before rendering. Uses the camera pose saved
        // during Update, because UUVR has added the head pose to the camera by now.
        internal static bool TryGetFreshRay(out Vector3 o, out Vector3 d)
        {
            o = Vector3.zero; d = Vector3.forward;
            if (camFrame < Time.frameCount - 1) return false;
            Vector3 pos; Quaternion rot;
            if (!TryGetHandPose(out pos, out rot)) return false;
            if (HandFrame >= Time.frameCount - 2) ApplyToolAim(ref pos, ref rot);
            o = pos; d = rot * Vector3.forward;
            return true;
        }

        internal static void SetLaserEnd(Vector3 from, Vector3 to)
        {
            if (!Settings.ShowLaser.Value || laser == null) return;
            laser.enabled = true;
            laser.SetPosition(0, from);
            laser.SetPosition(1, to);
        }

        private static void UpdateLaser(Vector3 origin, Vector3 dir)
        {
            if (!Settings.ShowLaser.Value)
            {
                if (laser != null) laser.enabled = false;
                return;
            }
            if (laser == null) CreateLaser();
            SetLaserEnd(origin, origin + dir * Settings.LaserLength.Value);
        }

        private static void CreateLaser()
        {
            GameObject go = new GameObject("PlanetCrafterVR Laser");
            Object.DontDestroyOnLoad(go);
            laser = go.AddComponent<LineRenderer>();
            laser.positionCount = 2;
            laser.startWidth = 0.004f;
            laser.endWidth = 0.001f;
            laser.useWorldSpace = true;
            laser.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            laser.receiveShadows = false;
            Color c = new Color(0.3f, 0.9f, 1f, 1f);
            Shader s = Shader.Find("Universal Render Pipeline/Unlit");
            if (s == null) s = Shader.Find("Sprites/Default");
            if (s != null)
            {
                Material m = new Material(s);
                m.color = c;
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", c);
                laser.material = m;
            }
            laser.startColor = c;
            laser.endColor = new Color(0.3f, 0.9f, 1f, 0.2f);
        }
    }
}
