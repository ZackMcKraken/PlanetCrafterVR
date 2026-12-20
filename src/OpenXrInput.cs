// SPDX-License-Identifier: GPL-3.0-or-later
// Controllers in OpenXR. The OpenXR module shipped with UUVR is a reduced version of Unity's and
// declares no controllers, so only the headset is tracked. The native UnityOpenXR library still has
// everything needed, so controllers and actions are declared here, at the one allowed moment: after
// the session begins and before the XR subsystems start.
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.InteropServices;
using HarmonyLib;
using UnityEngine;
using UnityEngine.XR;

namespace PlanetCrafterVR
{
    internal static class OpenXrActions
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct SerializedGuid { public ulong A, B; }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        private struct SerializedBinding { public ulong ActionId; public string Path; }

        [DllImport("UnityOpenXR", EntryPoint = "OpenXRInputProvider_RegisterDeviceDefinition", CharSet = CharSet.Ansi)]
        private static extern ulong RegisterDeviceDefinition(string userPath, string interactionProfile, uint characteristics,
            string name, string manufacturer, string serialNumber);
        [DllImport("UnityOpenXR", EntryPoint = "OpenXRInputProvider_CreateActionSet", CharSet = CharSet.Ansi)]
        private static extern ulong CreateActionSet(string name, string localizedName, SerializedGuid guid);
        [DllImport("UnityOpenXR", EntryPoint = "OpenXRInputProvider_CreateAction", CharSet = CharSet.Ansi)]
        private static extern ulong CreateAction(ulong actionSetId, string name, string localizedName, uint actionType,
            SerializedGuid guid, string[] userPaths, uint userPathCount, string[] usages, uint usageCount);
        [DllImport("UnityOpenXR", EntryPoint = "OpenXRInputProvider_SuggestBindings", CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool SuggestBindings(string interactionProfile, SerializedBinding[] bindings, uint count);
        [DllImport("UnityOpenXR", EntryPoint = "OpenXRInputProvider_AttachActionSets", CharSet = CharSet.Ansi)]
        [return: MarshalAs(UnmanagedType.U1)]
        private static extern bool AttachActionSets();

        private const string Left = "/user/hand/left", Right = "/user/hand/right";
        private const uint Binary = 0, Axis1D = 1, Axis2D = 2, Pose = 3;

        private class Act
        {
            public readonly string Name, Usage, LeftPath, RightPath;
            public readonly uint Type;
            public Act(string name, uint type, string usage, string left, string right)
            { Name = name; Type = type; Usage = usage; LeftPath = left; RightPath = right; }
        }

        // All action names used by VrButtons exist on these controllers.
        private static readonly Act[] touch =
        {
            new Act("thumbstick", Axis2D, "Primary2DAxis", "/input/thumbstick", "/input/thumbstick"),
            new Act("thumbstickclicked", Binary, "Primary2DAxisClick", "/input/thumbstick/click", "/input/thumbstick/click"),
            new Act("grip", Axis1D, "Grip", "/input/squeeze/value", "/input/squeeze/value"),
            new Act("trigger", Axis1D, "Trigger", "/input/trigger/value", "/input/trigger/value"),
            new Act("primarybutton", Binary, "PrimaryButton", "/input/x/click", "/input/a/click"),
            new Act("secondarybutton", Binary, "SecondaryButton", "/input/y/click", "/input/b/click"),
            new Act("menu", Binary, "MenuButton", "/input/menu/click", null),
            new Act("devicepose", Pose, "Device", "/input/grip/pose", "/input/grip/pose"),
            new Act("pointer", Pose, "Pointer", "/input/aim/pose", "/input/aim/pose")
        };

        // Fallback profile supported by every runtime: aiming and trigger only.
        private static readonly Act[] simple =
        {
            new Act("select", Binary, "TriggerButton", "/input/select/click", "/input/select/click"),
            new Act("menu", Binary, "MenuButton", "/input/menu/click", "/input/menu/click"),
            new Act("devicepose", Pose, "Device", "/input/grip/pose", "/input/grip/pose"),
            new Act("pointer", Pose, "Pointer", "/input/aim/pose", "/input/aim/pose")
        };

        internal static void Install(Harmony harmony)
        {
            try
            {
                Type loader = Assembly.Load("Uuvr.XR.OpenXR").GetType("UnityEngine.XR.OpenXR.OpenXRLoaderBase", true);
                harmony.Patch(AccessTools.Method(loader, "StartInternal"), null, null,
                    new HarmonyMethod(typeof(OpenXrActions), "StartTranspiler"));
            }
            catch (Exception e) { Plugin.Log.LogError("OpenXR controllers unavailable: " + e); }
        }

        // The reduced loader still sets "actionSetsAttached = true", once per session, where Unity's
        // original declares the controllers. Our call goes right after it.
        private static IEnumerable<CodeInstruction> StartTranspiler(IEnumerable<CodeInstruction> code)
        {
            bool done = false;
            foreach (CodeInstruction c in code)
            {
                yield return c;
                FieldInfo f = c.operand as FieldInfo;
                if (done || c.opcode != OpCodes.Stfld || f == null || f.Name != "actionSetsAttached") continue;
                done = true;
                yield return new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(OpenXrActions), "Declare"));
            }
            if (!done) Plugin.Log.LogError("OpenXR controllers unavailable: this UUVR version is not supported.");
        }

        public static void Declare()
        {
            try
            {
                bool t = DeclareProfile("pcvrtouch", "PlanetCrafterVR Touch Controller", "Oculus", "/interaction_profiles/oculus/touch_controller", touch);
                bool s = DeclareProfile("pcvrsimple", "PlanetCrafterVR Simple Controller", "Khronos", "/interaction_profiles/khr/simple_controller", simple);
                bool attached = AttachActionSets();
                Plugin.Log.LogInfo("OpenXR controllers declared: touch=" + t + " simple=" + s + " attached=" + attached);
            }
            catch (Exception e) { Plugin.Log.LogError("OpenXR controllers could not be declared: " + e); }
        }

        private static bool DeclareProfile(string setName, string label, string maker, string profile, Act[] acts)
        {
            uint common = (uint)(InputDeviceCharacteristics.HeldInHand | InputDeviceCharacteristics.TrackedDevice | InputDeviceCharacteristics.Controller);
            ulong l = RegisterDeviceDefinition(Left, profile, common | (uint)InputDeviceCharacteristics.Left, label, maker, "");
            ulong r = RegisterDeviceDefinition(Right, profile, common | (uint)InputDeviceCharacteristics.Right, label, maker, "");
            ulong set = CreateActionSet(setName, label, new SerializedGuid());
            if (l == 0 || r == 0 || set == 0) return false;
            List<SerializedBinding> bindings = new List<SerializedBinding>();
            string[] both = { Left, Right };
            foreach (Act a in acts)
            {
                ulong id = CreateAction(set, a.Name, a.Name, a.Type, new SerializedGuid(), both, 2, new string[] { a.Usage }, 1);
                if (id == 0) { Plugin.Log.LogWarning("OpenXR action refused: " + a.Name); continue; }
                if (a.LeftPath != null) bindings.Add(new SerializedBinding { ActionId = id, Path = Left + a.LeftPath });
                if (a.RightPath != null) bindings.Add(new SerializedBinding { ActionId = id, Path = Right + a.RightPath });
            }
            return SuggestBindings(profile, bindings.ToArray(), (uint)bindings.Count);
        }
    }

    internal class OpenXrInput : IVrInput
    {
        private InputDevice left, right;
        private bool leftFound, rightFound;

        public bool Ready { get { return left.isValid || right.isValid; } }

        public void Update()
        {
            Connect(ref left, XRNode.LeftHand, "Left", ref leftFound);
            Connect(ref right, XRNode.RightHand, "Right", ref rightFound);
        }

        private static void Connect(ref InputDevice d, XRNode node, string hand, ref bool found)
        {
            if (d.isValid) return;
            d = InputDevices.GetDeviceAtXRNode(node);
            if (!d.isValid || found) return;
            found = true;
            Plugin.Log.LogInfo(hand + " controller found: " + d.name);
        }

        public bool GetButton(string action)
        {
            switch (action)
            {
                case "A": return Button(right, CommonUsages.primaryButton);
                case "B": return Button(right, CommonUsages.secondaryButton);
                case "X": return Button(left, CommonUsages.primaryButton);
                case "Y": return Button(left, CommonUsages.secondaryButton);
                case "StickLeftClick": return Button(left, CommonUsages.primary2DAxisClick);
                case "StickRightClick": return Button(right, CommonUsages.primary2DAxisClick);
            }
            return false;
        }

        public Vector2 GetAxis(string action)
        {
            switch (action)
            {
                case "RT": return new Vector2(Trigger(right), 0f);
                case "LT": return new Vector2(Trigger(left), 0f);
                case "GripRight": return new Vector2(Grip(right), 0f);
                case "GripLeft": return new Vector2(Grip(left), 0f);
                case "StickLeft": return Stick(left);
                case "StickRight": return Stick(right);
            }
            return Vector2.zero;
        }

        private static bool Button(InputDevice d, InputFeatureUsage<bool> u)
        {
            bool v;
            return d.isValid && d.TryGetFeatureValue(u, out v) && v;
        }

        private static float Trigger(InputDevice d)
        {
            float v;
            if (d.isValid && d.TryGetFeatureValue(CommonUsages.trigger, out v)) return v;
            return Button(d, CommonUsages.triggerButton) ? 1f : 0f;
        }

        private static float Grip(InputDevice d)
        {
            float v;
            if (d.isValid && d.TryGetFeatureValue(CommonUsages.grip, out v)) return v;
            return Button(d, CommonUsages.gripButton) ? 1f : 0f;
        }

        private static Vector2 Stick(InputDevice d)
        {
            Vector2 v;
            return d.isValid && d.TryGetFeatureValue(CommonUsages.primary2DAxis, out v) ? v : Vector2.zero;
        }
    }
}
